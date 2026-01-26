using UnityEngine;
using System;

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
    
    // Properties
    public TowerData Data => _data;
    public float CurrentHP => _currentHP;
    public float CurrentMana => _currentMana;
    public bool IsPassive => _isPassive;
    public Vector2Int GridPosition => _gridPosition;
    public float HPPercent => _data != null ? _currentHP / _data.baseHP : 0f;
    public float ManaPercent => _data != null ? _currentMana / _data.maxMana : 0f;
    
    private float _lastAttackTime;
    private bool _isDead;
    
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
        
        if (_isPassive)
        {
            HandlePassiveMode();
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
    /// Saldırı yap.
    /// </summary>
    public void Attack()
    {
        if (!CanAttack()) return;
        
        if (TryUseMana(_data.manaCostPerShot))
        {
            _lastAttackTime = Time.time;
            // TODO: Mermi fırlat veya hasar ver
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
}
