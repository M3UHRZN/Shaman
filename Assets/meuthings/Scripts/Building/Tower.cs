using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Zamanlanmış hasar verisi.
/// </summary>
[System.Serializable]
public class ScheduledHit
{
    public Enemy target;
    public float damage;
    public float hitTime; // Time.time + travelTime
    public Vector3 targetPositionAtFire; // Büyü atıldığında hedefin pozisyonu
    public GameObject visualProjectile; // Görsel büyü/mermi objesi
    
    public ScheduledHit(Enemy target, float damage, float hitTime, Vector3 targetPos, GameObject visual = null)
    {
        this.target = target;
        this.damage = damage;
        this.hitTime = hitTime;
        this.targetPositionAtFire = targetPos;
        this.visualProjectile = visual;
    }
}

/// <summary>
/// Yerleştirilmiş kulenin bileşeni.
/// HP, Mana ve Fusion yönetimi.
/// </summary>
public class Tower : MonoBehaviour
{
    /// <summary>
    /// Kule yok edildiğinde tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// Örnek: Tower.OnTowerDestroyed -= HandleTowerDestroyed;
    /// </summary>
    public static event Action<Tower> OnTowerDestroyed;

    /// <summary>
    /// Kule pasif moda girdiğinde tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// Örnek: Tower.OnTowerPassive -= HandleTowerPassive;
    /// </summary>
    public static event Action<Tower> OnTowerPassive;
    
    [Header("Kule Verisi")]
    [SerializeField] private TowerData _data;
    
    [Header("Runtime İstatistikler")]
    [SerializeField] private float _currentHP;
    [SerializeField] private float _currentMana;
    [SerializeField] private bool _isPassive;
    [SerializeField] private float _passiveTimer;
    
    [Header("Grid")]
    [SerializeField] private Vector2Int _gridPosition;
    
    [Header("Ayarlar")]
    [SerializeField] private float passiveDeathTime = 30f;
    [SerializeField] private float manaTransferRange = 3f;

    [Header("Görsel")]
    [SerializeField] private Transform firePoint;
    
    // Properties
    public TowerData Data => _data;
    public float CurrentHP => _currentHP;
    public float CurrentMana => _currentMana;
    public bool IsPassive => _isPassive;
    public bool IsDead => _isDead;
    public Vector2Int GridPosition => _gridPosition;
    public float HPPercent => _data != null ? _currentHP / _data.baseHP : 0f;
    public float ManaPercent => _data != null ? _currentMana / _data.maxMana : 0f;
    
    private bool _isDead;
    private System.Collections.Generic.List<TowerAttackBehaviour> _attackBehaviours = new System.Collections.Generic.List<TowerAttackBehaviour>();
    
    private void Start()
    {
        // Spatial Grid kaydı
        if (SpatialGrid.Instance != null)
        {
            SpatialGrid.Instance.RegisterTower(this);
        }
    }

    private void OnDestroy()
    {
        // Her iki grid sistemini de güncelle
        if (SpatialGrid.Instance != null)
        {
            SpatialGrid.Instance.RemoveTower(this);
        }

        if (GridSystem.Instance != null)
        {
            GridSystem.Instance.RemoveTower(_gridPosition);
        }
    }
    
    /// <summary>
    /// Kuleyi başlat.
    /// </summary>
    public void Initialize(TowerData data, Vector2Int gridPos)
    {
        _data = data;
        _gridPosition = gridPos;
        _currentHP = data.baseHP;
        _currentMana = data.maxMana;
        _isPassive = false;
        _isDead = false;

        // Dynamic Attack Setup
        ConfigureAttackBehaviours();
    }

    private void ConfigureAttackBehaviours()
    {
        // Temizle (Eğer önceden varsa veya pooling kullanılıyorsa)
        var oldBehaviours = GetComponents<TowerAttackBehaviour>();
        foreach (var b in oldBehaviours) Destroy(b);
        _attackBehaviours.Clear();

        if (_data.attacks == null || _data.attacks.Count == 0)
        {
            // Debug.LogWarning($"Tower Data ({_data.towerName}) has no Attacks assigned!");
            return;
        }

        foreach (var attackData in _data.attacks)
        {
            if (attackData == null) continue;

            if (attackData is TowerProjectileData projectileData)
            {
                var component = gameObject.AddComponent<TowerProjectileAttack>();
                component.Initialize(projectileData);
                _attackBehaviours.Add(component);
            }
            else
            {
                Debug.LogError($"Unknown TowerAttackData type: {attackData.GetType().Name}");
            }
        }
    }
    
    private void Update()
    {
        if (_isDead) return;
        
        if (_isPassive)
        {
            HandlePassiveMode();
        }
        else
        {
            // Tüm saldırı davranışlarını güncelle
            for (int i = 0; i < _attackBehaviours.Count; i++)
            {
                if (_attackBehaviours[i] != null)
                {
                    _attackBehaviours[i].Tick();
                }
            }
        }
    }
    
    /// <summary>
    /// Pasif mod yönetimi - 30sn sonra kaybol.
    /// </summary>
    private void HandlePassiveMode()
    {
        _passiveTimer += Time.deltaTime;
        
        if (_passiveTimer >= passiveDeathTime)
        {
            Die();
        }
    }
    
    /// <summary>
    /// Mana harca (AttackBehaviour tarafından çağrılır).
    /// </summary>
    public bool TryUseMana(float amount)
    {
        if (_isPassive) return false;
        if (_currentMana < amount) return false;
        
        _currentMana -= amount;
        
        if (_currentMana <= 0)
        {
            _currentMana = 0;
            EnterPassiveMode();
        }
        
        return true;
    }
    
    /// <summary>
    /// Mana ekle (Shaman'dan transfer).
    /// </summary>
    public void AddMana(float amount)
    {
        _currentMana = Mathf.Min(_currentMana + amount, _data.maxMana);
        
        // Pasif moddan çık
        if (_isPassive && _currentMana > 0)
        {
            ExitPassiveMode();
        }
    }
    
    /// <summary>
    /// Mana doldur (Shaman etkileşimi).
    /// </summary>
    public void RefillMana()
    {
        _currentMana = _data.maxMana;
        
        if (_isPassive)
        {
            ExitPassiveMode();
        }
    }
    
    /// <summary>
    /// Hasar al.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (_isDead) return;
        
        _currentHP -= damage;
        
        if (_currentHP <= 0)
        {
            _currentHP = 0;
            Die();
        }
    }
    
    /// <summary>
    /// Pasif moda gir.
    /// </summary>
    private void EnterPassiveMode()
    {
        _isPassive = true;
        _passiveTimer = 0f;
        OnTowerPassive?.Invoke(this);
    }
    
    /// <summary>
    /// Pasif moddan çık.
    /// </summary>
    private void ExitPassiveMode()
    {
        _isPassive = false;
        _passiveTimer = 0f;
    }
    
    /// <summary>
    /// Kule öldü.
    /// </summary>
    private void Die()
    {
        _isDead = true;
        OnTowerDestroyed?.Invoke(this);
        
        // Grid'den kaldır
        if (GridSystem.Instance != null)
        {
            GridSystem.Instance.RemoveTower(_gridPosition);
        }
        
        Destroy(gameObject);
    }
    
    /// <summary>
    /// Shaman menzilde mi?
    /// </summary>
    public bool IsShamanInRange(Transform shaman)
    {
        if (shaman == null) return false;
        return Vector3.Distance(transform.position, shaman.position) <= manaTransferRange;
    }
    
    private void OnDrawGizmos()
    {
        if (_data == null) return;
        
        // Kule görselleştirme (mavi küre)
        Gizmos.color = new Color(0f, 0f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        // Saldırı menzili (AttackBehaviour'dan okumak ideal olurdu ama şuan data üzerinden devam)
        Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
        // Gizmos.DrawWireSphere(transform.position, _data.range); // Eski referans kaldırıldı
        
        // Pasif modda kırmızı göster
        if (_isPassive)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, 0.7f);
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;
        
        // Kule görselleştirme (daha belirgin)
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        // Mana transfer menzili (mavi)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, manaTransferRange);
        
        // Pasif modda kırmızı göster
        if (_isPassive)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.7f);
        }
    }
}
