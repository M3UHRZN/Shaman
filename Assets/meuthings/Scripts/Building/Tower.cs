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
/// HP, Mana, Fusion ve Upgrade yönetimi.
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

    #region Upgrade System Fields
    
    [Header("Upgrade System")]
    [SerializeField] private int _upgradeLevel = 0;
    [SerializeField] private List<TowerUpgradeData> _appliedUpgrades = new List<TowerUpgradeData>();
    private Dictionary<TowerUpgradeData, int> _upgradeStackCounts = new Dictionary<TowerUpgradeData, int>();

    // Multiplier cache (performans için)
    private float _hpMultiplier = 1f;
    private float _manaMultiplier = 1f;
    private float _damageMultiplier = 1f;
    private float _cooldownMultiplier = 1f;
    private float _rangeBonus = 0f;
    private float _manaEfficiencyMultiplier = 1f;

    // Special effects flags
    private bool _hasPierce = false;
    private int _pierceCount = 0;
    private float _pierceDamageMultiplier = 1f;

    private bool _hasSplash = false;
    private float _splashRadius = 0f;
    private float _splashDamageMultiplier = 0.5f;

    private bool _hasMultiTarget = false;
    private int _additionalTargets = 0;
    private float _splitDamageMultiplier = 0.75f;

    private bool _hasCriticalStrike = false;
    private float _criticalChance = 0f;
    private float _criticalMultiplier = 2f;

    private bool _hasHealthRegen = false;
    private float _healthRegenPerSecond = 0f;

    private bool _hasManaRegen = false;
    private float _manaRegenPerSecond = 0f;
    private float _manaRegenAccumulator = 0f;

    private bool _hasManaSiphon = false;
    private float _manaPerKill = 0f;

    #endregion

    #region Totem Stack (FUSION_DESIGN — Faz 2)

    [Header("Totem Stack")]
    [SerializeField] private List<TowerData> _upperLayers = new List<TowerData>();

    /// <summary>Stack değiştiğinde tetiklenir (görsel/UI yeniden çizer). Instance event.</summary>
    public event System.Action<Tower> OnStackChanged;

    private Shaman.FusionCore.ResolvedModifiers _stackModifiers;

    public IReadOnlyList<TowerData> UpperLayers => _upperLayers;
    public int StackHeight => 1 + _upperLayers.Count;
    public Shaman.FusionCore.ResolvedModifiers StackModifiers => _stackModifiers;

    // Stack çarpanları — upgrade çarpanlarından AYRI (Omurga #5); GetEffective* ikisini de uygular
    public float StackDamageMultiplier { get; private set; } = 1f;
    public float StackCooldownMultiplier { get; private set; } = 1f;
    public float StackRangeMultiplier { get; private set; } = 1f;
    public float StackManaCostMultiplier { get; private set; } = 1f;

    /// <summary>Yeni kat eklenebilir mi? (Kat izni kontrolü BuildingManager'da — burada yalnız fiziksel sınır.)</summary>
    public bool CanAddLayer() => !_isDead && StackHeight < 3;

    /// <summary>
    /// Stack'e kat ekle. Maliyet/izin kontrolü ÇAĞIRANIN sorumluluğu (BuildingManager / SaveManager).
    /// </summary>
    public void AddLayer(TowerData cube)
    {
        if (cube == null || !CanAddLayer()) return;

        _upperLayers.Add(cube);
        RecalculateStack();
        OnStackChanged?.Invoke(this);
    }

    /// <summary>
    /// Stack çarpanlarını yeniden hesapla. Faz 2: efektif kimlik HEP taban (türetilmiş);
    /// Faz 4'te yıldız çözümlemesi bu metodun içine eklenecek.
    /// </summary>
    public void RecalculateStack(bool playFeedback = true)
    {
        var contributions = new List<Shaman.FusionCore.ModifierContribution>(_upperLayers.Count);
        foreach (var layer in _upperLayers)
        {
            if (layer != null) contributions.Add(layer.upperModifier);
        }

        _stackModifiers = Shaman.FusionCore.ModifierMath.Accumulate(contributions);
        float heightMult = FusionBalance.DamageHeightMultiplier(StackHeight);

        StackDamageMultiplier = Shaman.FusionCore.ModifierMath.DamageMultiplier(_stackModifiers, heightMult);
        StackCooldownMultiplier = Shaman.FusionCore.ModifierMath.CooldownMultiplier(_stackModifiers);
        StackRangeMultiplier = Shaman.FusionCore.ModifierMath.RangeMultiplier(_stackModifiers);
        StackManaCostMultiplier = Shaman.FusionCore.ModifierMath.ManaCostMultiplier(_stackModifiers);
    }

    private List<string> GetLayerNames()
    {
        var names = new List<string>();
        foreach (var layer in _upperLayers)
        {
            if (layer != null) names.Add(layer.name);
        }
        return names;
    }

    #endregion

    // Properties
    public TowerData Data => _data;
    public float CurrentHP => _currentHP;
    public float CurrentMana => _currentMana;
    public bool IsPassive => _isPassive;
    public bool IsDead => _isDead;
    public Vector2Int GridPosition => _gridPosition;
    public float HPPercent => MaxHP > 0 ? _currentHP / MaxHP : 0f;
    public float ManaPercent => MaxMana > 0 ? _currentMana / MaxMana : 0f;
    public float ManaTransferRange => manaTransferRange;

    #region Upgrade Properties

    public int UpgradeLevel => _upgradeLevel;
    public float HPMultiplier => _hpMultiplier;
    public float ManaMultiplier => _manaMultiplier;
    public float DamageMultiplier => _damageMultiplier;
    public float CooldownMultiplier => _cooldownMultiplier;
    public float RangeBonus => _rangeBonus;
    public float ManaEfficiencyMultiplier => _manaEfficiencyMultiplier;

    public float MaxHP => _data != null ? (_data.baseHP + GetHPBonus()) * _hpMultiplier : 0f;
    public float MaxMana => _data != null ? (_data.maxMana + GetManaBonus()) * _manaMultiplier : 0f;

    // Special effects getters
    public bool HasPierce => _hasPierce;
    public int PierceCount => _pierceCount;
    public float PierceDamageMultiplier => _pierceDamageMultiplier;
    public bool HasSplash => _hasSplash;
    public float SplashRadius => _splashRadius;
    public float SplashDamageMultiplier => _splashDamageMultiplier;
    public bool HasMultiTarget => _hasMultiTarget;
    public int AdditionalTargets => _additionalTargets;
    public float SplitDamageMultiplier => _splitDamageMultiplier;
    public bool HasCritical => _hasCriticalStrike;
    public float CriticalChance => _criticalChance;
    public float CriticalMultiplier => _criticalMultiplier;
    public bool HasManaSiphon => _hasManaSiphon;
    public float ManaPerKill => _manaPerKill;

    #endregion
    
    private bool _isDead;
    private List<TowerAttackBehaviour> _attackBehaviours = new List<TowerAttackBehaviour>();
    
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
            GridSystem.Instance.RemoveTowerIfMatches(_gridPosition, this);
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

        // Stack state sıfırla (yeniden init durumu)
        _upperLayers.Clear();
        RecalculateStack();

        // Reset upgrade state
        ResetUpgradeState();

        // Dynamic Attack Setup
        ConfigureAttackBehaviours();

        // Tür bazlı upgrade'leri uygula
        if (TowerTypeUpgradeManager.Instance != null)
            TowerTypeUpgradeManager.Instance.ApplyTypeUpgradesToTower(this);

        // Etkileşim desteği — yoksa ekle
        if (GetComponent<TowerInteractable>() == null)
            gameObject.AddComponent<TowerInteractable>();

        // Stack görseli — yoksa ekle
        if (GetComponent<TowerStackVisual>() == null)
            gameObject.AddComponent<TowerStackVisual>();

        // Mana aurasi (Umay) — yalniz aura tanimliysa aktif
        TowerManaAura aura = GetComponent<TowerManaAura>();
        if (data.manaAuraRegenPerSecond > 0f && data.manaAuraRadius > 0f)
        {
            if (aura == null) aura = gameObject.AddComponent<TowerManaAura>();
            aura.enabled = true;
        }
        else if (aura != null)
        {
            aura.enabled = false;
        }
    }

    private void ResetUpgradeState()
    {
        _upgradeLevel = 0;
        _appliedUpgrades.Clear();
        _upgradeStackCounts.Clear();
        
        _hpMultiplier = 1f;
        _manaMultiplier = 1f;
        _damageMultiplier = 1f;
        _cooldownMultiplier = 1f;
        _rangeBonus = 0f;
        _manaEfficiencyMultiplier = 1f;

        _hasPierce = false;
        _pierceCount = 0;
        _pierceDamageMultiplier = 1f;
        _hasSplash = false;
        _splashRadius = 0f;
        _splashDamageMultiplier = 0.5f;
        _hasMultiTarget = false;
        _additionalTargets = 0;
        _splitDamageMultiplier = 0.75f;
        _hasCriticalStrike = false;
        _criticalChance = 0f;
        _criticalMultiplier = 2f;
        _hasHealthRegen = false;
        _healthRegenPerSecond = 0f;
        _hasManaRegen = false;
        _manaRegenPerSecond = 0f;
        _manaRegenAccumulator = 0f;
        _hasManaSiphon = false;
        _manaPerKill = 0f;
    }

    private void ConfigureAttackBehaviours()
    {
        // Temizle (Eğer önceden varsa veya pooling kullanılıyorsa)
        var oldBehaviours = GetComponents<TowerAttackBehaviour>();
        foreach (var b in oldBehaviours) Destroy(b);
        _attackBehaviours.Clear();

        if (_data.attacks == null || _data.attacks.Count == 0)
        {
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

            // Health regen
            if (_hasHealthRegen && _currentHP < MaxHP)
            {
                _currentHP = Mathf.Min(_currentHP + _healthRegenPerSecond * Time.deltaTime, MaxHP);
            }

            // Mana regen (tam sayı birikimi)
            if (_hasManaRegen && _currentMana < MaxMana)
            {
                _manaRegenAccumulator += _manaRegenPerSecond * Time.deltaTime;
                if (_manaRegenAccumulator >= 1f)
                {
                    int regenAmount = Mathf.FloorToInt(_manaRegenAccumulator);
                    _manaRegenAccumulator -= regenAmount;
                    _currentMana = Mathf.Min(_currentMana + regenAmount, MaxMana);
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

    #region Upgrade Methods

    /// <summary>
    /// Upgrade uygula.
    /// </summary>
    public bool ApplyUpgrade(TowerUpgradeData upgrade)
    {
        if (upgrade == null) return false;

        // Stack limit kontrolü
        if (!upgrade.isStackable && HasUpgrade(upgrade))
        {
            Debug.LogWarning($"Upgrade '{upgrade.upgradeName}' is not stackable and already applied!");
            return false;
        }
        
        if (upgrade.isStackable && GetUpgradeStackCount(upgrade) >= upgrade.maxStacks)
        {
            Debug.LogWarning($"Upgrade '{upgrade.upgradeName}' has reached max stacks ({upgrade.maxStacks})!");
            return false;
        }

        // Upgrade'i listeye ekle
        _appliedUpgrades.Add(upgrade);
        _upgradeLevel++;

        // Stack count güncelle
        if (upgrade.isStackable)
        {
            if (!_upgradeStackCounts.ContainsKey(upgrade))
                _upgradeStackCounts[upgrade] = 0;
            _upgradeStackCounts[upgrade]++;
        }

        // Stat bonuslarını uygula
        _hpMultiplier *= upgrade.hpMultiplier;
        _manaMultiplier *= upgrade.manaCapacityMultiplier;
        _damageMultiplier *= upgrade.damageMultiplier;
        _cooldownMultiplier *= upgrade.cooldownMultiplier;
        _rangeBonus += upgrade.rangeBonus;
        _manaEfficiencyMultiplier *= upgrade.manaEfficiencyMultiplier;

        // HP ve mana bonuslarını ekle
        _currentHP = Mathf.Min(_currentHP + upgrade.hpBonus, MaxHP);
        _currentMana = Mathf.Min(_currentMana + upgrade.manaCapacityBonus, MaxMana);

        // Special effects'leri etkinleştir
        if (upgrade.enablePierce)
        {
            _hasPierce = true;
            _pierceCount = Mathf.Max(_pierceCount, upgrade.pierceCount);
            _pierceDamageMultiplier = upgrade.pierceDamageMultiplier;
        }

        if (upgrade.enableSplash)
        {
            _hasSplash = true;
            _splashRadius = Mathf.Max(_splashRadius, upgrade.splashRadius);
            _splashDamageMultiplier = upgrade.splashDamageMultiplier;
        }

        if (upgrade.enableMultiTarget)
        {
            _hasMultiTarget = true;
            _additionalTargets += upgrade.additionalTargets;
            _splitDamageMultiplier = upgrade.splitDamageMultiplier;
        }

        if (upgrade.enableCriticalStrike)
        {
            _hasCriticalStrike = true;
            _criticalChance = upgrade.criticalChance;
            _criticalMultiplier = upgrade.criticalMultiplier;
        }

        if (upgrade.enableHealthRegen)
        {
            _hasHealthRegen = true;
            _healthRegenPerSecond += upgrade.healthRegenPerSecond;
        }

        if (upgrade.enableManaRegen)
        {
            _hasManaRegen = true;
            _manaRegenPerSecond += upgrade.manaRegenPerSecond;
        }

        if (upgrade.enableManaSiphon)
        {
            _hasManaSiphon = true;
            _manaPerKill = Mathf.Max(_manaPerKill, upgrade.manaPerKill);
        }

        // Attack behaviour'lara bildir
        foreach (var attackBehaviour in _attackBehaviours)
        {
            attackBehaviour.OnTowerUpgraded(upgrade);
        }

        return true;
    }

    /// <summary>
    /// Upgrade uygulanmış mı kontrol et.
    /// </summary>
    public bool HasUpgrade(TowerUpgradeData upgrade)
    {
        return _appliedUpgrades.Contains(upgrade);
    }

    /// <summary>
    /// Upgrade kaç kez uygulanmış.
    /// </summary>
    public int GetUpgradeStackCount(TowerUpgradeData upgrade)
    {
        return _upgradeStackCounts.TryGetValue(upgrade, out int count) ? count : 0;
    }

    /// <summary>
    /// Uygulanan upgrade listesini döndür.
    /// </summary>
    public List<TowerUpgradeData> GetAppliedUpgrades()
    {
        return new List<TowerUpgradeData>(_appliedUpgrades);
    }

    private float GetHPBonus()
    {
        float bonus = 0f;
        foreach (var upgrade in _appliedUpgrades)
        {
            bonus += upgrade.hpBonus;
        }
        return bonus;
    }

    private float GetManaBonus()
    {
        float bonus = 0f;
        foreach (var upgrade in _appliedUpgrades)
        {
            bonus += upgrade.manaCapacityBonus;
        }
        return bonus;
    }

    #endregion

    #region Save/Load

    /// <summary>
    /// Kayıt için veri döndür.
    /// </summary>
    public TowerSaveData GetSaveData()
    {
        var upgradeNames = new List<string>();
        foreach (var upgrade in _appliedUpgrades)
        {
            if (upgrade != null)
                upgradeNames.Add(upgrade.name);
        }

        return new TowerSaveData
        {
            towerDataName = _data != null ? _data.name : "",
            gridPosition = _gridPosition,
            currentHP = _currentHP,
            currentMana = _currentMana,
            upgradeLevel = _upgradeLevel,
            appliedUpgradeNames = upgradeNames,
            isPassive = _isPassive,
            layerDataNames = GetLayerNames()
        };
    }

    /// <summary>
    /// Kayıttan veri yükle.
    /// </summary>
    public void LoadSaveData(TowerSaveData saveData)
    {
        _currentHP = saveData.currentHP;
        _currentMana = saveData.currentMana;
        _isPassive = saveData.isPassive;

        // Upgrade'leri geri yükle
        if (saveData.appliedUpgradeNames != null)
        {
            foreach (var upgradeName in saveData.appliedUpgradeNames)
            {
                TowerUpgradeData upgrade = Resources.Load<TowerUpgradeData>($"TowerUpgrades/{upgradeName}");
                if (upgrade != null)
                {
                    ApplyUpgrade(upgrade);
                }
                else
                {
                    Debug.LogWarning($"Upgrade bulunamadı: {upgradeName}");
                }
            }
        }
    }

    #endregion
    
    /// <summary>
    /// Mana harca (AttackBehaviour tarafından çağrılır).
    /// </summary>
    public bool TryUseMana(float amount)
    {
        if (_isPassive) return false;

        // Mana efficiency multiplier uygula (tam sayıya yuvarla)
        float actualCost = Mathf.Ceil(amount * _manaEfficiencyMultiplier);

        if (_currentMana < actualCost) return false;

        _currentMana -= actualCost;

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
        _currentMana = Mathf.Min(Mathf.Floor(_currentMana + amount), MaxMana);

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
        _currentMana = MaxMana;
        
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
        
        // Pasif modda kırmızı göster
        if (_isPassive)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, 0.7f);
        }

        // Upgrade level gösterimi (yeşil)
        if (_upgradeLevel > 0)
        {
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, 0.6f);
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

        // Upgrade gösterimi
        if (_upgradeLevel > 0)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.6f);
        }
    }
}
