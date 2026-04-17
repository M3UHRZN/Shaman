using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Kule hasar koordinatörü - Overkill önleme ve hedef claim sistemi.
/// Düşmanlara rezerve edilen hasarı takip eder, birden fazla kulenin aynı hedefe saldırmasını önler.
/// </summary>
public class TowerDamageCoordinator : MonoBehaviour
{
    public static TowerDamageCoordinator Instance { get; private set; }

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    // Her düşman için rezerve edilmiş hasar miktarı
    private Dictionary<Enemy, float> _reservedDamage = new Dictionary<Enemy, float>();
    
    // Her düşman için claim eden kule sayısı (soft claim - birden fazla kule saldırabilir ama sınırlı)
    private Dictionary<Enemy, int> _claimCount = new Dictionary<Enemy, int>();
    
    // Ayarlar
    [Header("Claim Settings")]
    [Tooltip("Bir düşmana aynı anda kaç kule saldırabilir?")]
    [SerializeField] private int maxClaimsPerEnemy = 2;
    
    [Tooltip("Rezerve edilen hasar ne kadar süre sonra expire olsun (saniye)?")]
    [SerializeField] private float reservationExpireTime = 3f;

    // Rezervasyon expire takibi
    private Dictionary<Enemy, float> _reservationTimestamps = new Dictionary<Enemy, float>();

    // Cleanup throttle + cached list (GC alloc önleme)
    private float _nextCleanupTime;
    private const float CLEANUP_INTERVAL = 0.5f;
    private readonly List<Enemy> _expiredEnemiesCache = new List<Enemy>(16);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        // Düşman öldüğünde temizle
        Enemy.OnEnemyDeath += OnEnemyDeath;
    }

    private void OnDisable()
    {
        Enemy.OnEnemyDeath -= OnEnemyDeath;
    }

    private void Update()
    {
        // Throttled cleanup — her 0.5 saniyede bir yeterli
        if (Time.time < _nextCleanupTime) return;
        _nextCleanupTime = Time.time + CLEANUP_INTERVAL;
        CleanupExpiredReservations();
    }

    #region Public API

    /// <summary>
    /// Düşmanın kalan etkili HP'sini döndürür (gerçek HP - rezerve edilen hasar).
    /// </summary>
    public float GetEffectiveHP(Enemy enemy)
    {
        if (enemy == null || enemy.IsDead) return 0f;
        
        float reserved = 0f;
        _reservedDamage.TryGetValue(enemy, out reserved);
        
        return Mathf.Max(0f, enemy.CurrentHP - reserved);
    }

    /// <summary>
    /// Düşmana saldırmaya değer mi? (Etkili HP > 0 ve claim limiti aşılmamış)
    /// </summary>
    public bool IsWorthAttacking(Enemy enemy)
    {
        if (enemy == null || enemy.IsDead) return false;
        
        // Etkili HP kontrolü
        if (GetEffectiveHP(enemy) <= 0f) return false;
        
        // Claim limit kontrolü
        int claims = 0;
        _claimCount.TryGetValue(enemy, out claims);
        if (claims >= maxClaimsPerEnemy) return false;
        
        return true;
    }

    /// <summary>
    /// Hasar rezerve et ve claim al. Döndürülen değer gerçekten rezerve edilen miktardır.
    /// Eğer düşmanın etkili HP'si yetersizse daha az rezerve edilir.
    /// </summary>
    public float ReserveDamage(Enemy enemy, float damage, out bool claimGranted)
    {
        claimGranted = false;
        if (enemy == null || enemy.IsDead) return 0f;

        float effectiveHP = GetEffectiveHP(enemy);
        
        // Etkili HP 0 veya altındaysa hiç rezerve etme
        if (effectiveHP <= 0f) return 0f;

        // Claim kontrolü
        int claims = 0;
        _claimCount.TryGetValue(enemy, out claims);
        
        if (claims >= maxClaimsPerEnemy)
        {
            // Claim limiti aşıldı, saldırma
            return 0f;
        }

        // Claim al
        _claimCount[enemy] = claims + 1;
        claimGranted = true;

        // Sadece gereken kadar rezerve et (overkill önleme)
        float actualReservation = Mathf.Min(damage, effectiveHP);
        
        if (_reservedDamage.ContainsKey(enemy))
        {
            _reservedDamage[enemy] += actualReservation;
        }
        else
        {
            _reservedDamage[enemy] = actualReservation;
        }

        // Timestamp güncelle
        _reservationTimestamps[enemy] = Time.time;

        if (showDebugLogs)
        {
            Debug.Log($"[DamageCoord] Reserved {actualReservation:F1} damage on {enemy.name}. " +
                      $"Total reserved: {_reservedDamage[enemy]:F1}, Claims: {_claimCount[enemy]}");
        }

        return actualReservation;
    }

    /// <summary>
    /// Claim'i serbest bırak (mermi hedefe ulaştığında veya hedef kaybedildiğinde).
    /// </summary>
    public void ReleaseClaim(Enemy enemy)
    {
        if (enemy == null) return;

        if (_claimCount.ContainsKey(enemy))
        {
            _claimCount[enemy] = Mathf.Max(0, _claimCount[enemy] - 1);
            
            if (showDebugLogs)
            {
                Debug.Log($"[DamageCoord] Released claim on {enemy.name}. Remaining claims: {_claimCount[enemy]}");
            }
        }
    }

    /// <summary>
    /// Hasar gerçekleşti - rezervasyonu düş.
    /// </summary>
    public void ConfirmDamage(Enemy enemy, float damage)
    {
        if (enemy == null) return;

        if (_reservedDamage.ContainsKey(enemy))
        {
            _reservedDamage[enemy] = Mathf.Max(0f, _reservedDamage[enemy] - damage);
            
            if (showDebugLogs)
            {
                Debug.Log($"[DamageCoord] Confirmed {damage:F1} damage on {enemy.name}. " +
                          $"Remaining reserved: {_reservedDamage[enemy]:F1}");
            }
        }
    }

    #endregion

    #region Private Methods

    private void OnEnemyDeath(Enemy enemy)
    {
        // Ölen düşmanı temizle
        CleanupEnemy(enemy);
    }

    private void CleanupEnemy(Enemy enemy)
    {
        _reservedDamage.Remove(enemy);
        _claimCount.Remove(enemy);
        _reservationTimestamps.Remove(enemy);
    }

    private void CleanupExpiredReservations()
    {
        if (_reservationTimestamps.Count == 0) return;

        float currentTime = Time.time;
        _expiredEnemiesCache.Clear();

        foreach (var kvp in _reservationTimestamps)
        {
            if (kvp.Key == null || kvp.Key.IsDead)
            {
                _expiredEnemiesCache.Add(kvp.Key);
                continue;
            }

            // Expire süresi geçti mi?
            if (currentTime - kvp.Value > reservationExpireTime)
            {
                _expiredEnemiesCache.Add(kvp.Key);
            }
        }

        for (int i = 0; i < _expiredEnemiesCache.Count; i++)
        {
            CleanupEnemy(_expiredEnemiesCache[i]);
        }
    }

    #endregion
}
