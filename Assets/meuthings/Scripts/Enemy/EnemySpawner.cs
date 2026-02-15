using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Basit düşman spawner sistemi.
/// Belirli aralıklarla düşman spawn eder.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }
    

    [Header("Spawn Ayarları")]
    [SerializeField] private EnemyData[] enemyTypes;
    
    [Header("Harita Sınırları (Random Map Spawn)")]
    // Spawn noktaları yerine tüm haritayı kullan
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
    [SerializeField] private List<Enemy> activeEnemies = new List<Enemy>();
    [SerializeField] private float nextSpawnTime;
    [SerializeField] private int currentWave = 0;

    [System.Serializable]
    public struct RitualWaveConfig
    {
        public int waveNumber;
        public int enemyCount;
        public float preparationDuration;
        public bool returnToNormalSpawnModeOnComplete;
        public bool normalSpawnModeUsesWaves;
    }
    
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
        
        nextSpawnTime = Time.time + spawnInterval;
    }
    
    private bool _isSpawningWave = false;
    private float _waveTimer = 0f;
    private bool _isSpawnPaused = false;
    private Coroutine _currentWaveCoroutine;
    private Coroutine _ritualRoutine;

    private void Update()
    {
        if (_isSpawnPaused) return;

        // Ölü düşmanları listeden temizle
        activeEnemies.RemoveAll(e => e == null || e.IsDead);
        
        if (useWaves)
        {
            HandleWaveLogic();
        }
        else
        {
            // Standart sürekli spawn modu
            if (Time.time >= nextSpawnTime)
            {
                if (activeEnemies.Count < maxEnemiesAtOnce)
                {
                    SpawnEnemy();
                }
                
                nextSpawnTime = Time.time + spawnInterval;
            }
        }
    }

    private void HandleWaveLogic()
    {
        // Wave spawnlanıyor mu veya düşmanlar hala hayatta mı?
        if (_isSpawningWave || activeEnemies.Count > 0) return;

        _waveTimer += Time.deltaTime;

        if (_waveTimer >= waveInterval)
        {
            _waveTimer = 0f;
            currentWave++;
            
            // Seçilen formüle göre düşman sayısını hesapla
            int count = CalculateEnemyCount(currentWave);
            
            #if UNITY_EDITOR
            Debug.Log($"Wave {currentWave} Hesaplandı ({scalingType}): {count} düşman.");
            #endif

            StartWave(currentWave, count);
        }
    }

    /// <summary>
    /// Wave numarasına göre düşman sayısını hesaplar.
    /// </summary>
    private int CalculateEnemyCount(int wave)
    {
        // Wave 1 her zaman baseEnemies kadardır
        if (wave <= 1) return baseEnemies;

        // Formüllerde (wave - 1) kullanıyoruz ki artış 2. wave'den başlasın
        int waveIndex = wave - 1;
        float result = baseEnemies;

        switch (scalingType)
        {
            case WaveScalingType.Linear:
                // Formül: Base + (Wave-1 * Increase)
                // Örn Base 5, Inc 2: 5, 7, 9, 11...
                result = baseEnemies + (waveIndex * linearIncrease);
                break;

            case WaveScalingType.Polynomial:
                // Formül: Base + ((Wave-1)^Power * (Base / 5))
                // Açıklama: Artış miktarı, Base düşman sayısına oranlı olsun.
                // Örn Base 20, Power 2, Wave 5 (Index 4):
                // Eski: 20 + 16 = 36 (Zayıf)
                // Yeni: 20 + (16 * 4) = 84 (Güçlü)
                float multiplier = Mathf.Max(1f, baseEnemies / 5f);
                result = baseEnemies + (Mathf.Pow(waveIndex, polynomialPower) * multiplier);
                break;

            case WaveScalingType.Exponential:
                // Formül: Base * (Factor)^(Wave-1)
                // Örn Base 5, Factor 1.2: 5, 6, 7, 8, 10... (Hızlı artar!)
                result = baseEnemies * Mathf.Pow(exponentialFactor, waveIndex);
                break;
        }

        return Mathf.Max(1, Mathf.RoundToInt(result));
        }

    
    /// <summary>
    /// Düşman spawn et.
    /// </summary>
    public void SpawnEnemy()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        
        // Rastgele düşman türü seç
        EnemyData enemyData = enemyTypes[Random.Range(0, enemyTypes.Length)];
        
        // Harita sınırları içinde tamamen rastgele bir nokta seç
        float randomX = Random.Range(mapCenter.x - mapSize.x / 2f, mapCenter.x + mapSize.x / 2f);
        float randomZ = Random.Range(mapCenter.y - mapSize.y / 2f, mapCenter.y + mapSize.y / 2f);
        Vector3 spawnPos = new Vector3(randomX, 0f, randomZ);
        
        // Düşman oluştur
        if (enemyData.prefab != null && SimpleObjectPool.Instance != null)
        {
            GameObject enemyObj = SimpleObjectPool.Instance.SpawnFromPool(enemyData.prefab, spawnPos, Quaternion.identity);
            Enemy enemy = enemyObj.GetComponent<Enemy>();
            
            if (enemy == null)
            {
                enemy = enemyObj.AddComponent<Enemy>();
            }
            
            enemy.Initialize(enemyData);
            activeEnemies.Add(enemy);
        }
            
    }
    
    /// <summary>
    /// Wave başlat.
    /// </summary>
    public void StartWave(int waveNumber, int enemyCount)
    {
        StopCurrentWave();
        _currentWaveCoroutine = StartCoroutine(SpawnWave(waveNumber, enemyCount));
    }

    public void PauseSpawning(bool pause)
    {
        _isSpawnPaused = pause;

        if (pause)
        {
            StopCurrentWave();
        }
        else
        {
            nextSpawnTime = Time.time + spawnInterval;
            _waveTimer = 0f;
        }
    }

    public void StopCurrentWave()
    {
        if (_currentWaveCoroutine != null)
        {
            StopCoroutine(_currentWaveCoroutine);
            _currentWaveCoroutine = null;
        }

        _isSpawningWave = false;
    }

    public void StartConfiguredWave(RitualWaveConfig config)
    {
        if (_ritualRoutine != null)
        {
            StopCoroutine(_ritualRoutine);
        }

        _ritualRoutine = StartCoroutine(RunConfiguredWave(config));
    }

    private IEnumerator RunConfiguredWave(RitualWaveConfig config)
    {
        // 1) Spawn durdur
        PauseSpawning(true);

        // 2) Mevcut düşmanları temizle
        ClearAllEnemies();

        // 3) Preparation sonrası ritual wave başlat
        if (config.preparationDuration > 0f)
        {
            yield return new WaitForSeconds(config.preparationDuration);
        }

        PauseSpawning(false);
        StartWave(config.waveNumber, config.enemyCount);

        // Ritual wave'in bitmesini bekle
        while (_isSpawningWave || activeEnemies.Count > 0)
        {
            yield return null;
        }

        // Ritual sonrası normal oyun spawn moduna dönüş explicit
        if (config.returnToNormalSpawnModeOnComplete)
        {
            useWaves = config.normalSpawnModeUsesWaves;
            PauseSpawning(false);
        }
        else
        {
            PauseSpawning(true);
        }

        _ritualRoutine = null;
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
            // Max düşman sınırını wave modunda esnetebiliriz veya bekletebiliriz,
            // şimdilik sınıra takılmadan spawn etmesini veya beklemesini sağlayalım.
            // Eğer max sınıra ulaştıysa bekle
            while (activeEnemies.Count >= maxEnemiesAtOnce)
            {
                yield return new WaitForSeconds(1f);
            }

            SpawnEnemy();
            yield return new WaitForSeconds(spawnInterval);
        }
        
        _isSpawningWave = false;
        _currentWaveCoroutine = null;

        #if UNITY_EDITOR
        Debug.Log($"Wave {waveNumber} spawn işlemi tamamlandı.");
        #endif
    }
    
    /// <summary>
    /// Tüm düşmanları temizle.
    /// </summary>
    public void ClearAllEnemies()
    {
        PauseSpawning(true);

        foreach (Enemy enemy in activeEnemies)
        {
            if (enemy != null)
            {
                if (SimpleObjectPool.Instance != null)
                {
                    SimpleObjectPool.Instance.ReturnToPool(enemy.gameObject);
                }
                else
                {
                    Destroy(enemy.gameObject);
                }
            }
        }
        activeEnemies.Clear();

        StopCurrentWave();
        nextSpawnTime = Time.time + spawnInterval;
        _waveTimer = 0f;
    }
    
    public int ActiveEnemyCount => activeEnemies.Count;
    public int CurrentWave => currentWave;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 center = new Vector3(mapCenter.x, 0f, mapCenter.y);
        Vector3 size = new Vector3(mapSize.x, 1f, mapSize.y);
        Gizmos.DrawWireCube(center, size);
    }
}
