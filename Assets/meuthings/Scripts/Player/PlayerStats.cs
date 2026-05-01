using UnityEngine;
using System;

/// <summary>
/// Oyuncu runtime değerleri.
/// Health, Mana, Gold, Soul, Level, XP yönetimi.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer sistemlerden önce başlat
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }
    
    [Header("Data")]
    [SerializeField] private PlayerData baseData;
    
    [Header("Current Stats - Runtime")]
    [SerializeField] private float currentHealth;
    [SerializeField] private float currentMana;
    [SerializeField] private int gold;
    [SerializeField] private int soul;
    [SerializeField] private int level;
    [SerializeField] private float currentXP;

    // Level'a göre türetilen runtime değerler — RecalculateDerivedStats() ile güncellenir
    private float _runtimeMaxHealth;
    private float _runtimeMaxMana;
    private float _runtimeDamageMultiplier;
    private float _runtimeAttackSpeedMultiplier;

    // Reward card'lar ve skill tree perk'lerinin yazdığı kalıcı bonus toplamları
    // (level'den türetilemez — save/load'da ayrı tutulur)
    private float _permanentBonusMaxHealth;
    private float _permanentBonusMaxMana;
    private float _permanentBonusDamageMultiplier;
    private float _permanentBonusAttackSpeedMultiplier;
    private float _permanentBonusMoveSpeed;

    // Events
    public event Action<float, float> OnHealthChanged; // current, max
    public event Action<float, float> OnManaChanged; // current, max
    public event Action<int> OnGoldChanged;
    public event Action<int> OnSoulChanged;
    public event Action<int> OnLevelUp;
    public event Action<float, float> OnXPChanged; // current, xpToNext
    public event Action OnPlayerDeath;
    
    // Properties
    public float CurrentHealth => currentHealth;
    public float MaxHealth => _runtimeMaxHealth;
    public float HealthPercent => currentHealth / MaxHealth;

    public float CurrentMana => currentMana;
    public float MaxMana => _runtimeMaxMana;
    public float ManaPercent => currentMana / MaxMana;

    public int Gold => gold;
    public int Soul => soul;

    public int Level => level;
    public float CurrentXP => currentXP;
    public float XPToNextLevel => baseData.GetXPForLevel(level);
    public float XPPercent => currentXP / XPToNextLevel;

    public float DamageMultiplier => _runtimeDamageMultiplier;
    public float AttackSpeedMultiplier => _runtimeAttackSpeedMultiplier;
    public float MoveSpeed => baseData.baseMoveSpeed + _permanentBonusMoveSpeed;
    
    public bool IsDead => currentHealth <= 0;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Property'ler (MaxHealth vb.) Awake aşamasında da geçerli olsun — level=0 iken levelsAboveStart=0, base değerler gelir
        if (baseData != null)
            RecalculateDerivedStats();
    }
    
    private void Start()
    {
        InitializeStats();
    }
    
    // Regen throttle — 10 FPS yeterli, her frame gereksiz
    private float _regenAccumulator;
    private const float REGEN_INTERVAL = 0.1f;

    private void Update()
    {
        _regenAccumulator += Time.deltaTime;
        if (_regenAccumulator >= REGEN_INTERVAL)
        {
            _regenAccumulator -= REGEN_INTERVAL;
            RegenerateHealth();
            RegenerateMana();
        }
    }
    
    /// <summary>
    /// Stat'ları başlangıç değerlerine ayarla.
    /// </summary>
    public void InitializeStats()
    {
        if (baseData == null)
        {
            Debug.LogError("PlayerData atanmamış!");
            return;
        }

        gold = baseData.startingGold;
        soul = baseData.startingSoul;
        level = baseData.startingLevel;
        currentXP = 0;

        // Yeni oyun başlangıcı — kalıcı bonusları sıfırla (ör. in-game "yeni oyun" menüsü)
        _permanentBonusMaxHealth = 0f;
        _permanentBonusMaxMana = 0f;
        _permanentBonusDamageMultiplier = 0f;
        _permanentBonusAttackSpeedMultiplier = 0f;
        _permanentBonusMoveSpeed = 0f;

        RecalculateDerivedStats();
        currentHealth = _runtimeMaxHealth;
        currentMana = _runtimeMaxMana;

        // Event'leri tetikle
        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        OnManaChanged?.Invoke(currentMana, MaxMana);
        OnGoldChanged?.Invoke(gold);
        OnSoulChanged?.Invoke(soul);
        OnXPChanged?.Invoke(currentXP, XPToNextLevel);
    }

    /// <summary>
    /// Level'a göre max HP/Mana ve çarpanları yeniden hesapla.
    /// Level 1 = base değerler; her level +healthPerLevel/+manaPerLevel/+damagePerLevel/+attackSpeedPerLevel.
    /// </summary>
    private void RecalculateDerivedStats()
    {
        int levelsAboveStart = Mathf.Max(0, level - 1);
        _runtimeMaxHealth = baseData.maxHealth + baseData.healthPerLevel * levelsAboveStart + _permanentBonusMaxHealth;
        _runtimeMaxMana = baseData.maxMana + baseData.manaPerLevel * levelsAboveStart + _permanentBonusMaxMana;
        _runtimeDamageMultiplier = baseData.baseDamageMultiplier + baseData.damagePerLevel * levelsAboveStart + _permanentBonusDamageMultiplier;
        _runtimeAttackSpeedMultiplier = baseData.baseAttackSpeedMultiplier + baseData.attackSpeedPerLevel * levelsAboveStart + _permanentBonusAttackSpeedMultiplier;
    }

    /// <summary>
    /// Reward card'lar ve skill tree perk'leri buradan kalıcı bonus yazar.
    /// Değerler flat olarak eklenir; çarpanlar için 0.10 = +%10.
    /// HP/Mana tavanı yükselirse current da aynı miktarda artar.
    /// </summary>
    public void AddPermanentBonus(float bonusHealth, float bonusMana, float bonusDamageMult, float bonusAtkSpdMult, float bonusMoveSpeed)
    {
        _permanentBonusMaxHealth += bonusHealth;
        _permanentBonusMaxMana += bonusMana;
        _permanentBonusDamageMultiplier += bonusDamageMult;
        _permanentBonusAttackSpeedMultiplier += bonusAtkSpdMult;
        _permanentBonusMoveSpeed += bonusMoveSpeed;

        float oldMaxHealth = _runtimeMaxHealth;
        float oldMaxMana = _runtimeMaxMana;

        RecalculateDerivedStats();

        // Tavan yükseldiyse current'a aynı diff'i ekle — "heal on upgrade" davranışı
        float healthDelta = _runtimeMaxHealth - oldMaxHealth;
        if (healthDelta > 0f)
            currentHealth = Mathf.Min(currentHealth + healthDelta, _runtimeMaxHealth);

        float manaDelta = _runtimeMaxMana - oldMaxMana;
        if (manaDelta > 0f)
            currentMana = Mathf.Min(currentMana + manaDelta, _runtimeMaxMana);

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        OnManaChanged?.Invoke(currentMana, MaxMana);
    }
    
    #region Health
    
    private void RegenerateHealth()
    {
        if (currentHealth < MaxHealth && !IsDead)
        {
            // REGEN_INTERVAL tick'i içinde doğru miktar — Time.deltaTime burada yanlış olurdu
            ModifyHealth(baseData.healthRegen * REGEN_INTERVAL);
        }
    }
    
    public void ModifyHealth(float amount)
    {
        float oldHealth = currentHealth;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, MaxHealth);
        
        if (currentHealth != oldHealth)
        {
            OnHealthChanged?.Invoke(currentHealth, MaxHealth);
            
            if (currentHealth <= 0)
            {
                OnPlayerDeath?.Invoke();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
    
    public void TakeDamage(float damage)
    {
        ModifyHealth(-damage);
    }
    
    public void Heal(float amount)
    {
        ModifyHealth(amount);
    }
    
    #endregion
    
    #region Mana
    
    private void RegenerateMana()
    {
        if (currentMana < MaxMana)
        {
            ModifyMana(baseData.manaRegen * REGEN_INTERVAL);
        }
    }
    
    public void ModifyMana(float amount)
    {
        float oldMana = currentMana;
        currentMana = Mathf.Clamp(currentMana + amount, 0, MaxMana);
        
        if (currentMana != oldMana)
        {
            OnManaChanged?.Invoke(currentMana, MaxMana);
        }
    }
    
    /// <summary>
    /// Mana harca. Yeterliyse true döner.
    /// </summary>
    public bool TrySpendMana(float amount)
    {
        if (currentMana >= amount)
        {
            ModifyMana(-amount);
            return true;
        }
        return false;
    }
    
    /// <summary>
    /// Kuleye mana transfer et.
    /// </summary>
    public float TransferMana(float amount)
    {
        float transferred = Mathf.Min(amount, currentMana);
        ModifyMana(-transferred);
        return transferred;
    }
    
    #endregion
    
    #region Currency
    
    public void AddGold(int amount)
    {
        gold += amount;
        OnGoldChanged?.Invoke(gold);
    }
    
    public bool TrySpendGold(int amount)
    {
        if (gold >= amount)
        {
            gold -= amount;
            OnGoldChanged?.Invoke(gold);
            return true;
        }
        return false;
    }
    
    public void AddSoul(int amount)
    {
        soul += amount;
        OnSoulChanged?.Invoke(soul);
    }
    
    public bool TrySpendSoul(int amount)
    {
        if (soul >= amount)
        {
            soul -= amount;
            OnSoulChanged?.Invoke(soul);
            return true;
        }
        return false;
    }
    
    #endregion
    
    #region Level & XP
    
    public void AddXP(float amount)
    {
        // Max level'deyken XP biriktirme — overflow olmasın
        if (level >= baseData.maxLevel)
        {
            currentXP = 0;
            OnXPChanged?.Invoke(currentXP, XPToNextLevel);
            return;
        }

        currentXP += amount;

        // Level up check
        while (currentXP >= XPToNextLevel && level < baseData.maxLevel)
        {
            currentXP -= XPToNextLevel;
            LevelUp();
        }

        // Max level'e ulaştıysak artan XP'yi sıfırla
        if (level >= baseData.maxLevel)
            currentXP = 0;

        OnXPChanged?.Invoke(currentXP, XPToNextLevel);
    }

    private void LevelUp()
    {
        level++;

        float oldMaxHealth = _runtimeMaxHealth;
        float oldMaxMana = _runtimeMaxMana;

        RecalculateDerivedStats();

        float healthDelta = _runtimeMaxHealth - oldMaxHealth;
        if (healthDelta > 0f)
            currentHealth = Mathf.Min(currentHealth + healthDelta, _runtimeMaxHealth);

        float manaDelta = _runtimeMaxMana - oldMaxMana;
        if (manaDelta > 0f)
            currentMana = Mathf.Min(currentMana + manaDelta, _runtimeMaxMana);

        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        OnManaChanged?.Invoke(currentMana, MaxMana);

        OnLevelUp?.Invoke(level);

        #if UNITY_EDITOR
        Debug.Log($"Level Up! Yeni level: {level}");
        #endif
    }
    
    #endregion
    
    #region Save/Load Data
    
    /// <summary>
    /// Kayıt için veri döndür.
    /// </summary>
    public PlayerSaveData GetSaveData()
    {
        return new PlayerSaveData
        {
            currentHealth = this.currentHealth,
            currentMana = this.currentMana,
            gold = this.gold,
            soul = this.soul,
            level = this.level,
            currentXP = this.currentXP,
            permanentBonusMaxHealth = _permanentBonusMaxHealth,
            permanentBonusMaxMana = _permanentBonusMaxMana,
            permanentBonusDamageMultiplier = _permanentBonusDamageMultiplier,
            permanentBonusAttackSpeedMultiplier = _permanentBonusAttackSpeedMultiplier,
            permanentBonusMoveSpeed = _permanentBonusMoveSpeed
        };
    }
    
    /// <summary>
    /// Kayıttan veri yükle.
    /// </summary>
    public void LoadSaveData(PlayerSaveData data)
    {
        gold = data.gold;
        soul = data.soul;
        level = data.level;
        currentXP = data.currentXP;

        // Permanent bonus'ları RecalculateDerivedStats'tan ÖNCE yükle — tavan hesabı bunları içeriyor
        _permanentBonusMaxHealth = data.permanentBonusMaxHealth;
        _permanentBonusMaxMana = data.permanentBonusMaxMana;
        _permanentBonusDamageMultiplier = data.permanentBonusDamageMultiplier;
        _permanentBonusAttackSpeedMultiplier = data.permanentBonusAttackSpeedMultiplier;
        _permanentBonusMoveSpeed = data.permanentBonusMoveSpeed;

        // Level + bonus türetmesi, sonra current'leri clamp ederek yükle
        RecalculateDerivedStats();
        currentHealth = Mathf.Min(data.currentHealth, _runtimeMaxHealth);
        currentMana = Mathf.Min(data.currentMana, _runtimeMaxMana);

        // Event'leri tetikle
        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        OnManaChanged?.Invoke(currentMana, MaxMana);
        OnGoldChanged?.Invoke(gold);
        OnSoulChanged?.Invoke(soul);
        OnXPChanged?.Invoke(currentXP, XPToNextLevel);
    }
    
    #endregion
}

/// <summary>
/// Kayıt edilecek oyuncu verileri.
/// </summary>
[System.Serializable]
public class PlayerSaveData
{
    public float currentHealth;
    public float currentMana;
    public int gold;
    public int soul;
    public int level;
    public float currentXP;

    // Reward card + skill tree perk'lerinden gelen kalıcı bonuslar
    // (level'den türetilemez; ayrı saklanmalı, yoksa yükleme tavan hesabını bozar)
    public float permanentBonusMaxHealth;
    public float permanentBonusMaxMana;
    public float permanentBonusDamageMultiplier;
    public float permanentBonusAttackSpeedMultiplier;
    public float permanentBonusMoveSpeed;
}
