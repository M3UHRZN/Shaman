using UnityEngine;
using System.Collections;

/// <summary>
/// Düşman spawner sistemi — tamamen GPU-driven.
/// GameObject oluşturmaz, EnemyGPUManager üzerinden GPU buffer'a yazar.
/// Wave sistemi, scaling formülleri ve spawn mantığı korunmuştur.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    // Spawn duraklatma (Ritual sistemi tarafından kullanılır)
    private bool _isPaused;

    [Header("Spawn Ayarları")]
    [SerializeField] private EnemyData[] enemyTypes;

    [Header("Harita Sınırları (Random Map Spawn)")]
    [SerializeField] private Vector2 mapCenter = Vector2.zero;
    [SerializeField] private Vector2 mapSize = new Vector2(100f, 100f);

    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private int maxEnemiesAtOnce = 10;

    public enum WaveScalingType { Linear, Polynomial, Exponential }

    [Header("Wave Ayarları")]
    [Tooltip("Wave sistemini aktif et. Eğer kapalıysa sürekli spawn olur.")]
    [SerializeField] private bool useWaves = false;
    [Tooltip("Bir wave bittikten sonra diğerinin başlaması için gereken bekleme süresi (saniye).")]
    [SerializeField] private float waveInterval = 10f;
    [Tooltip("Kullanılacak zorluk artış formülü.")]
    [SerializeField] private WaveScalingType scalingType = WaveScalingType.Linear;

    [Header("Scaling Parametreleri")]
    [Tooltip("İlk wave'de kaç düşman geleceğini belirler (Base Amount).")]
    [SerializeField] private int baseEnemies = 5;

    [Tooltip("LINEAR: Her wave eklenecek düşman sayısı (+).")]
    [SerializeField] private int linearIncrease = 2;

    [Tooltip("POLYNOMIAL: Kuvvet çarpanı (^). Örn: 1.5 veya 2.")]
    [SerializeField] private float polynomialPower = 1.1f;

    [Tooltip("EXPONENTIAL: Çarpım katsayısı (*). Örn: 1.2 (%20 artış).")]
    [SerializeField] private float exponentialFactor = 1.1f;

    [Header("Runtime")]
    [SerializeField] private int _activeEnemyCountDebug;
    [SerializeField] private float nextSpawnTime;
    [SerializeField] private int currentWave = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (enemyTypes == null || enemyTypes.Length == 0)
        {
            Debug.LogWarning("EnemySpawner: Enemy türü atanmamış!");
            enabled = false;
            return;
        }

        if (EnemyGPUManager.Instance == null)
        {
            Debug.LogError("EnemySpawner: EnemyGPUManager sahneye bulunamadı! GPU düşman sistemi çalışamaz.");
            enabled = false;
            return;
        }

        nextSpawnTime = Time.time + spawnInterval;
    }

    private bool _isSpawningWave = false;
    private float _waveTimer = 0f;
    private float _nextCleanupTime;
    private const float CLEANUP_INTERVAL = 0.5f;

    private void Update()
    {
        // Debug sayacı güncelle (paused olsa bile güncellenmeli)
        if (Time.time >= _nextCleanupTime)
        {
            _nextCleanupTime = Time.time + CLEANUP_INTERVAL;
            _activeEnemyCountDebug = ActiveEnemyCount;
        }

        if (_isPaused) return;

        if (useWaves)
        {
            HandleWaveLogic();
        }
        else
        {
            // Sürekli spawn modu
            if (Time.time >= nextSpawnTime)
            {
                if (ActiveEnemyCount < maxEnemiesAtOnce)
                {
                    SpawnEnemy();
                }
                nextSpawnTime = Time.time + spawnInterval;
            }
        }
    }

    private void HandleWaveLogic()
    {
        if (_isSpawningWave || ActiveEnemyCount > 0) return;

        _waveTimer += Time.deltaTime;

        if (_waveTimer >= waveInterval)
        {
            _waveTimer = 0f;
            currentWave++;

            int count = CalculateEnemyCount(currentWave);

            #if UNITY_EDITOR
            Debug.Log($"Wave {currentWave} Hesaplandı ({scalingType}): {count} düşman.");
            #endif

            StartCoroutine(SpawnWave(currentWave, count));
        }
    }

    /// <summary>
    /// Wave numarasına göre düşman sayısını hesaplar.
    /// </summary>
    private int CalculateEnemyCount(int wave)
    {
        if (wave <= 1) return baseEnemies;

        int waveIndex = wave - 1;
        float result = baseEnemies;

        switch (scalingType)
        {
            case WaveScalingType.Linear:
                result = baseEnemies + (waveIndex * linearIncrease);
                break;

            case WaveScalingType.Polynomial:
                float multiplier = Mathf.Max(1f, baseEnemies / 5f);
                result = baseEnemies + (Mathf.Pow(waveIndex, polynomialPower) * multiplier);
                break;

            case WaveScalingType.Exponential:
                result = baseEnemies * Mathf.Pow(exponentialFactor, waveIndex);
                break;
        }

        return Mathf.Max(1, Mathf.RoundToInt(result));
    }

    /// <summary>
    /// Düşman spawn et — GPU buffer'a yazar, GameObject oluşturmaz.
    /// </summary>
    public void SpawnEnemy()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        if (EnemyGPUManager.Instance == null) return;

        // Rastgele düşman türü seç
        EnemyData enemyData = enemyTypes[Random.Range(0, enemyTypes.Length)];

        // Harita sınırları içinde rastgele nokta
        float randomX = Random.Range(mapCenter.x - mapSize.x / 2f, mapCenter.x + mapSize.x / 2f);
        float randomZ = Random.Range(mapCenter.y - mapSize.y / 2f, mapCenter.y + mapSize.y / 2f);
        Vector3 spawnPos = new Vector3(randomX, 0f, randomZ);

        // Safe zone kontrolü
        if (SafeZone.Instance != null && SafeZone.Instance.IsInsideZone(spawnPos))
        {
            return;
        }

        EnemyGPUManager.Instance.SpawnEnemy(enemyData, spawnPos);
    }

    /// <summary>
    /// Wave başlat.
    /// </summary>
    public void StartWave(int waveNumber, int enemyCount)
    {
        StartCoroutine(SpawnWave(waveNumber, enemyCount));
    }

    private IEnumerator SpawnWave(int waveNumber, int enemyCount)
    {
        _isSpawningWave = true;
        currentWave = waveNumber;

        #if UNITY_EDITOR
        Debug.Log($"Wave {waveNumber} başladı! {enemyCount} düşman spawn edilecek.");
        #endif

        for (int i = 0; i < enemyCount; i++)
        {
            while (ActiveEnemyCount >= maxEnemiesAtOnce)
            {
                yield return new WaitForSeconds(1f);
            }

            SpawnEnemy();
            yield return new WaitForSeconds(spawnInterval);
        }

        _isSpawningWave = false;

        #if UNITY_EDITOR
        Debug.Log($"Wave {waveNumber} spawn işlemi tamamlandı.");
        #endif
    }

    /// <summary>
    /// Tüm düşmanları temizle — GPU buffer'daki tüm aktif proxy'leri despawn eder.
    /// </summary>
    public void ClearAllEnemies()
    {
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.DespawnAll();
        }
    }

    /// <summary>
    /// Spawn sistemini duraklatır/devam ettirir.
    /// </summary>
    public void SetPaused(bool paused) { _isPaused = paused; }

    /// <summary>
    /// Aktif dalga coroutine'ini durdurur.
    /// </summary>
    public void StopActiveWave()
    {
        StopAllCoroutines();
        _isSpawningWave = false;
    }

    public int ActiveEnemyCount => EnemyGPUManager.Instance != null ? EnemyGPUManager.Instance.ActiveCount : 0;
    public int CurrentWave => currentWave;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 center = new Vector3(mapCenter.x, 0f, mapCenter.y);
        Vector3 size = new Vector3(mapSize.x, 1f, mapSize.y);
        Gizmos.DrawWireCube(center, size);
    }
}
