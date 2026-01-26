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
    public static event Action<Tower> OnTowerDestroyed;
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
    
    private float _lastAttackTime;
    private bool _isDead;
    private Enemy _currentTarget;
    private List<ScheduledHit> _scheduledHits = new List<ScheduledHit>();
    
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
        _passiveTimer = 0f;
        _isDead = false;
    }
    
    private void Update()
    {
        if (_isDead) return;
        
        // Scheduled hit'leri kontrol et
        ProcessScheduledHits();
        
        if (_isPassive)
        {
            HandlePassiveMode();
        }
        else
        {
            // Hedef bul ve saldır
            FindTarget();
            if (CanAttack() && _currentTarget != null)
            {
                Attack();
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
    /// Mana harca (ateş ederken).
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
    /// Saldırı yapabilir mi?
    /// </summary>
    public bool CanAttack()
    {
        if (_isPassive) return false;
        if (_currentMana < _data.manaCostPerShot) return false;
        
        float timeSinceLastAttack = Time.time - _lastAttackTime;
        float attackInterval = 1f / _data.attackSpeed;
        
        return timeSinceLastAttack >= attackInterval;
    }
    
    /// <summary>
    /// Hedef bul (menzildeki en yakın düşman).
    /// </summary>
    private void FindTarget()
    {
        if (_data == null) return;
        
        // Mevcut hedef hala geçerli mi?
        if (_currentTarget != null && !_currentTarget.IsDead)
        {
            float distance = Vector3.Distance(transform.position, _currentTarget.transform.position);
            if (distance <= _data.range)
            {
                // Hedefe doğru dön
                Vector3 direction = (_currentTarget.transform.position - transform.position).normalized;
                direction.y = 0f;
                if (direction != Vector3.zero)
                {
                    transform.rotation = Quaternion.LookRotation(direction);
                }
                return;
            }
        }
        
        // Yeni hedef bul
        _currentTarget = null;
        float closestDistance = _data.range;
        
        Enemy[] allEnemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        
        foreach (Enemy enemy in allEnemies)
        {
            if (enemy == null || enemy.IsDead) continue;
            
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            
            if (distance <= _data.range && distance < closestDistance)
            {
                closestDistance = distance;
                _currentTarget = enemy;
            }
        }
        
        // Hedefe doğru dön
        if (_currentTarget != null)
        {
            Vector3 direction = (_currentTarget.transform.position - transform.position).normalized;
            direction.y = 0f;
            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }
    }
    
    /// <summary>
    /// Saldırı yap.
    /// </summary>
    public void Attack()
    {
        if (!CanAttack()) return;
        if (_currentTarget == null || _currentTarget.IsDead) return;
        if (_data == null) return;
        
        if (TryUseMana(_data.manaCostPerShot))
        {
            _lastAttackTime = Time.time;
            
            // Mesafeyi hesapla
            float distance = Vector3.Distance(transform.position, _currentTarget.transform.position);
            
            // Travel time hesapla: mesafe / hız
            float travelTime = 0f;
            if (_data.projectileSpeed > 0f)
            {
                travelTime = distance / _data.projectileSpeed;
            }
            
            // Eğer travel time varsa schedule et
            if (travelTime > 0f)
            {
                float hitTime = Time.time + travelTime;
                Vector3 targetPos = _currentTarget.transform.position;
                Vector3 startPos = (firePoint != null) ? firePoint.position : transform.position;
                
                // Görsel büyü/mermi spawn et
                GameObject visualProjectile = null;
                if (_data.projectileVisualPrefab != null)
                {
                    visualProjectile = Instantiate(_data.projectileVisualPrefab, startPos, Quaternion.identity);
                    ProjectileVisual projVisual = visualProjectile.GetComponent<ProjectileVisual>();
                    if (projVisual == null)
                    {
                        projVisual = visualProjectile.AddComponent<ProjectileVisual>();
                    }
                    projVisual.Initialize(startPos, targetPos, travelTime);
                }
                
                _scheduledHits.Add(new ScheduledHit(_currentTarget, _data.damage, hitTime, targetPos, visualProjectile));
            }
            else
            {
                // Anında hasar (projectileSpeed = 0)
                if (_currentTarget != null && !_currentTarget.IsDead)
                {
                    _currentTarget.TakeDamage(_data.damage);
                }
            }
        }
    }
    
    /// <summary>
    /// Zamanlanmış hasarları işle.
    /// </summary>
    private void ProcessScheduledHits()
    {
        for (int i = _scheduledHits.Count - 1; i >= 0; i--)
        {
            ScheduledHit hit = _scheduledHits[i];
            
            // Zamanı geldi mi?
            if (Time.time >= hit.hitTime)
            {
                // Hedef hala geçerli mi?
                if (hit.target != null && !hit.target.IsDead)
                {
                    hit.target.TakeDamage(hit.damage);
                }
                
                // Görseli yok et
                if (hit.visualProjectile != null)
                {
                    Destroy(hit.visualProjectile);
                }
                
                // Listeden kaldır
                _scheduledHits.RemoveAt(i);
            }
            // Hedef öldüyse veya null ise iptal et
            else if (hit.target == null || hit.target.IsDead)
            {
                // Görseli yok et
                if (hit.visualProjectile != null)
                {
                    Destroy(hit.visualProjectile);
                }
                
                _scheduledHits.RemoveAt(i);
            }
        }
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
        
        // Saldırı menzili (yeşil daire)
        Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, _data.range);
        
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
        
        // Saldırı menzili (yeşil)
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, _data.range);
        
        // Mana transfer menzili (mavi)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, manaTransferRange);
        
        // Pasif modda kırmızı göster
        if (_isPassive)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.7f);
        }
        
        // Hedef çizgisi
        if (_currentTarget != null && !_currentTarget.IsDead)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, _currentTarget.transform.position);
            Gizmos.DrawWireSphere(_currentTarget.transform.position, 0.3f);
        }
    }
}
