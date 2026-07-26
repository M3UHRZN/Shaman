using UnityEngine;
using System;
using System.Collections.Generic;
using Shaman.FusionCore;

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
    [SerializeField] private long _placementOrder;
    private static long _nextPlacementOrder;
    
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

    public static event Action<Tower, TowerData, TowerData, bool> OnAnyEffectiveIdentityChanged;
    public event Action<Tower, TowerData, TowerData, bool> OnEffectiveIdentityChanged;

    private Shaman.FusionCore.ResolvedModifiers _stackModifiers;
    private TowerData _effectiveData;
    private ResolveKind _identityKind;

    // Kimlik onizleme cache'i — bkz. GetCurrentIdentityPreview
    private TowerIdentityPreview _cachedPreview;
    private bool _previewDirty = true;

    public IReadOnlyList<TowerData> UpperLayers => _upperLayers;
    public int StackHeight => 1 + _upperLayers.Count;
    public Shaman.FusionCore.ResolvedModifiers StackModifiers => _stackModifiers;

    // Stack çarpanları — upgrade çarpanlarından AYRI (Omurga #5); GetEffective* ikisini de uygular
    public float StackDamageMultiplier { get; private set; } = 1f;
    public float StackCooldownMultiplier { get; private set; } = 1f;
    public float StackRangeMultiplier { get; private set; } = 1f;
    public float StackManaCostMultiplier { get; private set; } = 1f;

    // Kimlik katki kaydi — component'ler OnEnable'da kaydolur, OnDisable'da cikar
    private readonly List<ITowerIdentityModifier> _identityModifiers = new List<ITowerIdentityModifier>(2);

    /// <summary>
    /// Kimlik component'lerinin hasar katkılarının ÇARPIMI. Salt okunur —
    /// dışarıdan yazılamaz, her erişimde canlı hesaplanır (liste 0-2 elemanlı).
    /// </summary>
    public float IdentityDamageMultiplier
    {
        get
        {
            float result = 1f;
            for (int i = 0; i < _identityModifiers.Count; i++)
                result *= _identityModifiers[i].DamageMultiplier;
            return result;
        }
    }

    /// <summary>Kimlik component'lerinin cooldown katkılarının ÇARPIMI (küçük = hızlı).</summary>
    public float IdentityCooldownMultiplier
    {
        get
        {
            float result = 1f;
            for (int i = 0; i < _identityModifiers.Count; i++)
                result *= _identityModifiers[i].CooldownMultiplier;
            return result;
        }
    }

    public void RegisterIdentityModifier(ITowerIdentityModifier modifier)
    {
        if (modifier == null || _identityModifiers.Contains(modifier)) return;
        _identityModifiers.Add(modifier);
    }

    public void UnregisterIdentityModifier(ITowerIdentityModifier modifier)
    {
        if (modifier == null) return;
        _identityModifiers.Remove(modifier);
    }

    /// <summary>
    /// Bir saldırı hedefe HASAR UYGULADIĞINDA çağrılır (mermi ateşlendiğinde DEĞİL).
    /// Vuruş sayan kimlikler (Bozkurt frenzy) bu olaya bağlanır.
    /// Instance event — kule yok olunca abonelik de gider, sızıntı yok.
    /// </summary>
    public event Action OnAttackDamageDealt;

    public void NotifyAttackDamageDealt() => OnAttackDamageDealt?.Invoke();

    /// <summary>Yeni kat eklenebilir mi? (Kat izni kontrolü BuildingManager'da — burada yalnız fiziksel sınır.)</summary>
    public bool CanAddLayer() => !_isDead && StackHeight < 3;

    /// <summary>
    /// Stack'e kat ekle. Maliyet/izin kontrolü ÇAĞIRANIN sorumluluğu (BuildingManager / SaveManager).
    /// </summary>
    public bool AddLayer(TowerData cube, bool playFeedback = true)
    {
        if (cube == null || !CanAddLayer()) return false;

        _upperLayers.Add(cube);
        RecalculateStack(playFeedback);
        OnStackChanged?.Invoke(this);
        return true;
    }

    /// <summary>
    /// Stack çarpanlarını yeniden hesapla. Faz 2: efektif kimlik HEP taban (türetilmiş);
    /// Faz 4'te yıldız çözümlemesi bu metodun içine eklenecek.
    /// </summary>
    public void RecalculateStack(bool playFeedback = true)
    {
        TowerData previousEffective = EffectiveData;
        bool firstResolution = _effectiveData == null;
        _previewDirty = true;   // onizleme girdileri degisti

        ResolveResult result = FusionUnlockManager.Instance != null
            ? FusionUnlockManager.Instance.ResolveStack(_data, _upperLayers, false)
            : CreateDerivedResult();

        TowerData nextEffective = _data;
        ResolveKind nextKind = result.kind;
        if (result.kind != ResolveKind.Derived && FusionUnlockManager.Instance != null)
        {
            nextEffective = FusionUnlockManager.Instance.GetResultTower(result.effectiveKey);
            if (nextEffective == null)
            {
                Debug.LogWarning($"Yıldız TowerData bulunamadı: {result.effectiveKey}", this);
                nextEffective = _data;
                nextKind = ResolveKind.Derived;
            }
        }

        var contributions = CollectLeftoverContributions(result.leftoverUpperKeys);
        _stackModifiers = ModifierMath.Accumulate(contributions);
        float heightMult = FusionBalance.DamageHeightMultiplier(StackHeight);

        StackDamageMultiplier = ModifierMath.DamageMultiplier(_stackModifiers, heightMult);
        StackCooldownMultiplier = ModifierMath.CooldownMultiplier(_stackModifiers);
        StackRangeMultiplier = ModifierMath.RangeMultiplier(_stackModifiers);
        StackManaCostMultiplier = ModifierMath.ManaCostMultiplier(_stackModifiers);

        bool identityChanged = previousEffective != nextEffective;
        _effectiveData = nextEffective;
        _identityKind = nextKind;

        if (firstResolution || identityChanged)
        {
            ConfigureAttackBehaviours();
            ConfigureIdentityComponents();
            _currentHP = Mathf.Min(_currentHP, MaxHP);
            _currentMana = Mathf.Min(_currentMana, MaxMana);
        }

        if (identityChanged)
        {
            OnEffectiveIdentityChanged?.Invoke(this, previousEffective, nextEffective, playFeedback);
            OnAnyEffectiveIdentityChanged?.Invoke(this, previousEffective, nextEffective, playFeedback);
        }
    }

    private ResolveResult CreateDerivedResult()
    {
        var leftovers = new List<string>(_upperLayers.Count);
        for (int i = 0; i < _upperLayers.Count; i++)
            if (_upperLayers[i] != null) leftovers.Add(_upperLayers[i].name);

        return new ResolveResult
        {
            effectiveKey = _data != null ? _data.name : null,
            matchedRecipeKey = null,
            leftoverUpperKeys = leftovers,
            kind = ResolveKind.Derived
        };
    }

    private List<ModifierContribution> CollectLeftoverContributions(IReadOnlyList<string> leftoverKeys)
    {
        var contributions = new List<ModifierContribution>();
        if (leftoverKeys == null || leftoverKeys.Count == 0) return contributions;

        var used = new bool[_upperLayers.Count];
        for (int keyIndex = 0; keyIndex < leftoverKeys.Count; keyIndex++)
        {
            string key = leftoverKeys[keyIndex];
            for (int layerIndex = 0; layerIndex < _upperLayers.Count; layerIndex++)
            {
                TowerData layer = _upperLayers[layerIndex];
                if (used[layerIndex] || layer == null ||
                    !string.Equals(layer.name, key, StringComparison.Ordinal)) continue;

                used[layerIndex] = true;
                contributions.Add(layer.upperModifier);
                break;
            }
        }

        return contributions;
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
    public TowerData EffectiveData => _effectiveData != null ? _effectiveData : _data;
    public ResolveKind IdentityKind => _identityKind;
    public bool IsStar => EffectiveData != null && EffectiveData != _data;
    public bool HasDormantStarPotential => GetCurrentIdentityPreview().HasDormantStar;
    public float CurrentHP => _currentHP;
    public float CurrentMana => _currentMana;
    public bool IsPassive => _isPassive;
    public bool IsDead => _isDead;
    public Vector2Int GridPosition => _gridPosition;
    public long PlacementOrder => _placementOrder;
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

    public float MaxHP => EffectiveData != null ? (EffectiveData.baseHP + GetHPBonus()) * _hpMultiplier : 0f;
    public float MaxMana => EffectiveData != null ? (EffectiveData.maxMana + GetManaBonus()) * _manaMultiplier : 0f;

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
    public void Initialize(TowerData data, Vector2Int gridPos, long restoredPlacementOrder = 0)
    {
        _data = data;
        _gridPosition = gridPos;
        if (restoredPlacementOrder > 0)
        {
            _placementOrder = restoredPlacementOrder;
            if (_nextPlacementOrder < restoredPlacementOrder)
                _nextPlacementOrder = restoredPlacementOrder;
        }
        else
        {
            _placementOrder = ++_nextPlacementOrder;
        }
        _isPassive = false;
        _isDead = false;
        _upperLayers.Clear();
        ResetUpgradeState();
        _effectiveData = null;
        _identityKind = ResolveKind.Derived;
        RecalculateStack(false);
        _currentHP = MaxHP;
        _currentMana = MaxMana;

        // Tür bazlı upgrade'leri uygula
        if (TowerTypeUpgradeManager.Instance != null)
            TowerTypeUpgradeManager.Instance.ApplyTypeUpgradesToTower(this);

        // Etkileşim desteği — yoksa ekle
        if (GetComponent<TowerInteractable>() == null)
            gameObject.AddComponent<TowerInteractable>();

        // Stack görseli — yoksa ekle
        if (GetComponent<TowerStackVisual>() == null)
            gameObject.AddComponent<TowerStackVisual>();

        // Yıldız crown/uyanış feedback'i
        if (GetComponent<TowerStarVisual>() == null)
            gameObject.AddComponent<TowerStarVisual>();

    }

    private void ConfigureIdentityComponents()
    {
        TowerData effective = EffectiveData;

        // NOT: Kimlik carpanlari BURADA SIFIRLANMAZ. Carpanlar kayitli katkilardan
        // canli hesaplanir; bir component enabled kaldigi surece katkisi da gecerlidir.
        // (Onceki taslakta sifirlama + enabled=true vardi; zaten enabled olan bir
        // component'te enabled=true OnEnable'i tetiklemedigi icin buff kalici siliniyordu.)

        // Umay aurasi
        TowerManaAura aura = GetComponent<TowerManaAura>();
        bool shouldEnableAura = effective != null &&
                                effective.manaAuraRegenPerSecond > 0f &&
                                effective.manaAuraRadius > 0f;
        if (shouldEnableAura)
        {
            if (aura == null) aura = gameObject.AddComponent<TowerManaAura>();
            aura.enabled = true;
        }
        else if (aura != null)
        {
            aura.enabled = false;
        }

        // Bozkurt cilginligi
        TowerFrenzy frenzy = GetComponent<TowerFrenzy>();
        bool shouldEnableFrenzy = effective != null && effective.frenzyAttackSpeedPerHit > 0f;
        if (shouldEnableFrenzy)
        {
            if (frenzy == null) frenzy = gameObject.AddComponent<TowerFrenzy>();
            frenzy.enabled = true;
        }
        else if (frenzy != null)
        {
            frenzy.enabled = false;
        }

        // Kam ritual buff'i
        TowerRitualBuff ritual = GetComponent<TowerRitualBuff>();
        bool shouldEnableRitual = effective != null &&
                                  (effective.ritualDamageBonus > 0f ||
                                   effective.ritualAttackSpeedBonus > 0f);
        if (shouldEnableRitual)
        {
            if (ritual == null) ritual = gameObject.AddComponent<TowerRitualBuff>();
            ritual.enabled = true;
        }
        else if (ritual != null)
        {
            ritual.enabled = false;
        }

        // Ak Ana güç duvarı anchor'ı
        AkAnaWallAnchor wallAnchor = GetComponent<AkAnaWallAnchor>();
        bool shouldEnableWall = effective != null && effective.akAnaLinkRange > 0f;
        if (shouldEnableWall)
        {
            if (wallAnchor == null)
            {
                wallAnchor = gameObject.AddComponent<AkAnaWallAnchor>();
                wallAnchor.enabled = false;
            }

            wallAnchor.Configure(this, effective);
            wallAnchor.enabled = true;
        }
        else if (wallAnchor != null)
        {
            // Identity kaybı gameplay olayıdır: OnDisable teardown'da yeni wall
            // üretmesin diye eşleşmeyi burada açıkça yeniden hesapla.
            AkAnaWallRegistry.Unregister(wallAnchor);
            wallAnchor.enabled = false;
        }

        // Ötüken Ana kubbesi
        OtukenDome dome = GetComponent<OtukenDome>();
        bool shouldEnableDome = effective != null && effective.otukenDomeMaxHP > 0f;
        if (shouldEnableDome)
        {
            if (dome == null)
            {
                dome = gameObject.AddComponent<OtukenDome>();
                dome.enabled = false;
            }

            dome.Configure(this, effective);
            dome.enabled = true;
        }
        else if (dome != null)
        {
            // Kimlik kaybı: kubbe component'i disable → OnDisable kubbeyi gizler ve
            // collider child inactive olur → obstacle düşer. Registry yok, unregister yok.
            dome.enabled = false;
        }
    }

    /// <summary>
    /// Mevcut stack'in kimlik onizlemesi. PromptText her frame okundugu icin sonuc
    /// cache'lenir; girdiler (taban, katlar, acik recete kumesi) yalniz
    /// RecalculateStack uzerinden degistigi icin invalidation orada yapilir.
    /// </summary>
    public TowerIdentityPreview GetCurrentIdentityPreview()
    {
        if (!_previewDirty) return _cachedPreview;

        _cachedPreview = FusionUnlockManager.Instance != null
            ? FusionUnlockManager.Instance.PreviewStack(_data, _upperLayers)
            : new TowerIdentityPreview(_data, false, false);
        _previewDirty = false;
        return _cachedPreview;
    }

    public TowerIdentityPreview PreviewAddLayer(TowerData pendingLayer)
        => FusionUnlockManager.Instance != null
            ? FusionUnlockManager.Instance.PreviewStack(_data, _upperLayers, pendingLayer)
            : new TowerIdentityPreview(_data, false, false);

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

        TowerData effective = EffectiveData;
        if (effective == null || effective.attacks == null || effective.attacks.Count == 0)
        {
            return;
        }

        foreach (var attackData in effective.attacks)
        {
            if (attackData == null) continue;

            // Kule attack tipi eslemesi (CLAUDE.md: kule tarafinda fabrika YOK —
            // oyuncu AttackFactoryRegistry'si TowerAttackData kabul etmez).
            // Yeni tip eklenirse buraya bir dal eklenir.
            if (attackData is TowerProjectileData projectileData)
            {
                var component = gameObject.AddComponent<TowerProjectileAttack>();
                component.Initialize(projectileData);
                _attackBehaviours.Add(component);
            }
            else if (attackData is TowerChainLightningData chainData)
            {
                var component = gameObject.AddComponent<TowerChainLightningAttack>();
                component.Initialize(chainData);
                _attackBehaviours.Add(component);
            }
            else
            {
                Debug.LogError($"Unknown TowerAttackData type: {attackData.GetType().Name}");
            }
        }

        for (int i = 0; i < _attackBehaviours.Count; i++)
        {
            for (int j = 0; j < _appliedUpgrades.Count; j++)
            {
                if (_appliedUpgrades[j] != null)
                    _attackBehaviours[i].OnTowerUpgraded(_appliedUpgrades[j]);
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
            placementOrder = _placementOrder,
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
