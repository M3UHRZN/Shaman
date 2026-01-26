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
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float spawnInterval = 3f;
    [SerializeField] private int maxEnemiesAtOnce = 10;
    
    [Header("Wave Ayarları")]
    [SerializeField] private bool useWaves = false;
    [SerializeField] private float waveInterval = 10f;
    [SerializeField] private int enemiesPerWave = 5;
    
    [Header("Runtime")]
    [SerializeField] private List<Enemy> activeEnemies = new List<Enemy>();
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
        
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            // Spawn point yoksa, spawner pozisyonunu kullan
            spawnPoints = new Transform[] { transform };
        }
        
        nextSpawnTime = Time.time + spawnInterval;
    }
    
    private void Update()
    {
        // Ölü düşmanları listeden temizle
        activeEnemies.RemoveAll(e => e == null || e.IsDead);
        
        // Spawn kontrolü
        if (Time.time >= nextSpawnTime)
        {
            if (activeEnemies.Count < maxEnemiesAtOnce)
            {
                SpawnEnemy();
            }
            
            nextSpawnTime = Time.time + spawnInterval;
        }
    }
    
    /// <summary>
    /// Düşman spawn et.
    /// </summary>
    public void SpawnEnemy()
    {
        if (enemyTypes == null || enemyTypes.Length == 0) return;
        if (spawnPoints == null || spawnPoints.Length == 0) return;
        
        // Rastgele düşman türü seç
        EnemyData enemyData = enemyTypes[Random.Range(0, enemyTypes.Length)];
        
        // Rastgele spawn point seç
        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        
        // Düşman oluştur
        if (enemyData.prefab != null)
        {
            GameObject enemyObj = Instantiate(enemyData.prefab, spawnPoint.position, spawnPoint.rotation);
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
        StartCoroutine(SpawnWave(waveNumber, enemyCount));
    }
    
    private IEnumerator SpawnWave(int waveNumber, int enemyCount)
    {
        currentWave = waveNumber;
        Debug.Log($"Wave {waveNumber} başladı! {enemyCount} düşman spawn edilecek.");
        
        for (int i = 0; i < enemyCount; i++)
        {
            if (activeEnemies.Count < maxEnemiesAtOnce)
            {
                SpawnEnemy();
            }
            
            yield return new WaitForSeconds(spawnInterval);
        }
    }
    
    /// <summary>
    /// Tüm düşmanları temizle.
    /// </summary>
    public void ClearAllEnemies()
    {
        foreach (Enemy enemy in activeEnemies)
        {
            if (enemy != null)
            {
                Destroy(enemy.gameObject);
            }
        }
        activeEnemies.Clear();
    }
    
    public int ActiveEnemyCount => activeEnemies.Count;
    public int CurrentWave => currentWave;
}
