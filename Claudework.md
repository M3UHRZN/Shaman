# Tower & Attack Upgrade System Implementation Plan

## Overview

Implement a comprehensive upgrade system for towers and player attacks that allows:
- **Per-tower instance upgrades** - Individual towers can be upgraded with stat bonuses and special abilities
- **Global player attack upgrades** - Enhance player attacks permanently (affects all instances)
- **Gold & Soul economy integration** - Use existing currency systems for upgrade costs
- **Persistent upgrades** - Save/load upgraded tower states and player attack levels
- **Visual feedback** - Clear indicators for upgraded towers and player attack UI

## Key Difference: Tower vs Player Upgrades

### Tower Upgrades (Per-Instance)
- **Scope**: Each placed tower upgraded individually
- **Persistence**: Lost when tower destroyed (50% refund on fusion)
- **Strategy**: Choose which towers to invest in based on position
- **UI**: Click tower → upgrade panel opens → purchase specific upgrades
- **Example**: "This Fire Tower at grid (5,3) has +30% damage, pierce, and splash"

### Player Attack Upgrades (Global)
- **Scope**: Affects ALL uses of that attack type forever
- **Persistence**: Never lost, permanent progression
- **Strategy**: Unlock better abilities as player levels up
- **UI**: Upgrade menu (hotkey U) → select attack type → purchase tier
- **Example**: "All Fireball attacks now deal +50% damage and have +2 range"

**Rationale**:
- Towers are positional/tactical → per-instance makes sense
- Player attacks are always with you → global upgrades feel more rewarding
- Prevents tedious "upgrade every single tower placed" gameplay

## Design Choice: Per-Tower Instance Upgrades

Each placed tower can be individually upgraded. Upgrades persist on that specific tower instance and are lost if destroyed (with partial refund on fusion). This creates meaningful strategic decisions about where to invest resources.

**Key Benefits:**
- Natural fit with existing Tower.cs component architecture
- Strategic placement decisions (invest in key positions)
- Works seamlessly with tower fusion system (refund mechanism)
- Clear visual feedback (upgrade individual towers on map)
- Simple save/load (per-tower serialized data)

## Upgrade Examples

### Tower Upgrades (Per-Instance)

#### Tier 1: Basic Stat Upgrades (50-100 gold)
1. **Reinforced Foundation** (50 gold)
   - +50 HP base
   - +20% max HP multiplier
   - Required Tower Level: 0
   - Stackable: No

2. **Mana Crystal** (75 gold)
   - +50 max mana base
   - +20% mana capacity multiplier
   - Required Tower Level: 0
   - Stackable: No

3. **Efficient Runes** (60 gold)
   - 0.75x mana cost multiplier (-25% cost)
   - Affects all attacks on this tower
   - Required Tower Level: 0
   - Stackable: Yes (up to 2x)

4. **Power Infusion** (80 gold)
   - 1.3x damage multiplier (+30%)
   - Affects all attacks on this tower
   - Required Tower Level: 0
   - Stackable: Yes (up to 3x)

5. **Rapid Casting** (70 gold)
   - 0.8x cooldown multiplier (-20% cooldown)
   - Affects all attacks on this tower
   - Required Tower Level: 0
   - Stackable: Yes (up to 3x)

#### Tier 2: Enhanced Stat Upgrades (100-200 gold, requires Tier 1)
6. **Fortified Core** (150 gold)
   - +100 HP base
   - +40% max HP multiplier
   - Required Tower Level: 2
   - Requires: Reinforced Foundation
   - Stackable: No

7. **Greater Mana Crystal** (175 gold)
   - +100 max mana base
   - +40% mana capacity multiplier
   - Required Tower Level: 2
   - Requires: Mana Crystal
   - Stackable: No

8. **Superior Power** (200 gold)
   - 1.5x damage multiplier (+50%)
   - Required Tower Level: 3
   - Requires: Power Infusion x2
   - Stackable: No

#### Tier 3: Special Ability Upgrades (100-250 gold + Soul)
9. **Piercing Rounds** (90 gold, 5 soul)
   - Projectiles pierce through 3 enemies
   - Each subsequent hit deals 80% damage
   - Required Tower Level: 2
   - Visual: Projectiles glow yellow

10. **Splash Enchantment** (120 gold, 15 soul)
    - 2.5m splash damage radius on impact
    - Splash deals 50% of base damage
    - Required Tower Level: 3
    - Visual: Orange explosion particle on hit

11. **Multi-Target Lens** (100 gold, 10 soul)
    - Primary projectile splits into 2 after 50% travel distance
    - Each split projectile deals 75% damage
    - Required Tower Level: 2
    - Visual: Blue split particle effect

12. **Frost Coating** (150 gold, 20 soul)
    - 30% slow effect for 2 seconds on hit
    - Visual: Blue frost particle trail
    - Required Tower Level: 3
    - Stacks with other slow effects (multiplicative)

13. **Mana Siphon** (200 gold, 30 soul)
    - Restore 2 mana per enemy killed by this tower
    - Works with all damage types
    - Required Tower Level: 4
    - Visual: Green particle flow from enemy to tower

14. **Chain Lightning** (180 gold, 25 soul)
    - Projectile chains to 2 additional enemies within 3m
    - Each chain deals 60% of previous damage
    - Required Tower Level: 3
    - Visual: Electric arc between targets

#### Tier 4: Ultimate Upgrades (250-400 gold + High Soul Cost)
15. **Divine Blessing** (350 gold, 50 soul)
    - Tower regenerates 5 HP per second
    - Tower regenerates 2 mana per second
    - +50% all stats multiplier
    - Required Tower Level: 5
    - Visual: Golden aura particles

16. **Critical Strike System** (300 gold, 40 soul)
    - 25% chance to deal 2x damage
    - Critical hits have special particle effect
    - Required Tower Level: 5
    - Visual: Red critical number + impact flash

17. **Overcharge Mode** (400 gold, 60 soul)
    - Attacks deal +100% damage
    - Attacks cost +50% mana
    - 0.5x cooldown (-50% cooldown)
    - Required Tower Level: 6
    - Visual: Crackling energy around tower

### Player Attack Upgrades (Global, Permanent)

#### Structure
Each player attack type has its own upgrade tree with 5 tiers.

#### Example: Fireball Attack Upgrade Tree

**Tier 1** (Level 1, 100 gold)
- +20% damage
- Unlocked from start

**Tier 2** (Level 3, 250 gold)
- +40% damage (total)
- +1 range
- Requires: Tier 1

**Tier 3** (Level 5, 500 gold, 10 soul)
- +60% damage (total)
- +2 range
- 0.9x cooldown (-10%)
- Requires: Tier 2

**Tier 4** (Level 7, 1000 gold, 25 soul)
- +100% damage (total)
- +3 range
- 0.8x cooldown (-20%)
- +1 projectile count
- Requires: Tier 3

**Tier 5 - Ultimate** (Level 10, 2000 gold, 50 soul)
- +150% damage (total)
- +5 range
- 0.6x cooldown (-40%)
- +2 projectile count
- Projectiles explode on impact (2m splash, 60% damage)
- Requires: Tier 4

#### Example: Ice Spear Attack Upgrade Tree

**Tier 1** (Level 1, 100 gold)
- +15% damage
- +10% slow effect (0.1s → 0.2s)

**Tier 2** (Level 3, 250 gold)
- +35% damage (total)
- +25% slow effect (0.3s)
- +0.5 range

**Tier 3** (Level 5, 500 gold, 10 soul)
- +60% damage (total)
- +50% slow effect (0.5s)
- +1 range
- 0.95x cooldown

**Tier 4** (Level 7, 1000 gold, 25 soul)
- +100% damage (total)
- +75% slow effect (0.75s)
- +2 range
- 0.85x cooldown
- Pierce through 1 enemy

**Tier 5 - Ultimate** (Level 10, 2000 gold, 50 soul)
- +150% damage (total)
- +100% slow effect (1.0s freeze)
- +3 range
- 0.7x cooldown
- Pierce through 3 enemies
- Leaves ice ground effect (2m radius, 3s duration, slow enemies 30%)

### Progressive Paths (Tower Branching Example)

#### Offensive Tower Build
1. **Power Infusion** (+30% dmg, 80g)
2. **Power Infusion** again (+60% total, 80g)
3. **Rapid Casting** (-20% cd, 70g)
4. **Piercing Rounds** (pierce 3, 90g + 5 soul)
5. **Critical Strike System** (25% crit, 300g + 40 soul)
**Total Cost**: 620 gold, 45 soul
**Result**: High DPS glass cannon tower

#### Defensive/Efficient Tower Build
1. **Reinforced Foundation** (+20% HP, 50g)
2. **Fortified Core** (+40% HP, 150g)
3. **Efficient Runes** (-25% mana, 60g)
4. **Efficient Runes** again (-44% total mana, 60g)
5. **Mana Siphon** (+2 mana/kill, 200g + 30 soul)
**Total Cost**: 520 gold, 30 soul
**Result**: Tanky, mana-efficient sustain tower

#### Crowd Control Tower Build
1. **Frost Coating** (30% slow, 150g + 20 soul)
2. **Multi-Target Lens** (split 2, 100g + 10 soul)
3. **Splash Enchantment** (2.5m splash, 120g + 15 soul)
4. **Chain Lightning** (chain 2, 180g + 25 soul)
**Total Cost**: 550 gold, 70 soul
**Result**: AoE crowd control specialist

## Critical Files to Modify

### New Files to Create

1. **Assets/meuthings/Scripts/Building/TowerUpgradeData.cs** (ScriptableObject)
   `

2. **Assets/meuthings/Scripts/Building/TowerUpgradeManager.cs** (Singleton)
  
3. **Assets/meuthings/Scripts/Combat/Attacks/PlayerAttackUpgradeData.cs** (ScriptableObject)
  

4. **Assets/meuthings/Scripts/Combat/PlayerAttackUpgradeManager.cs** (Singleton)
   ```csharp
   public class PlayerAttackUpgradeManager : MonoBehaviour
   {
       public static PlayerAttackUpgradeManager Instance { get; private set; }

       [Header("Available Upgrades")]
       [SerializeField] private List<PlayerAttackUpgradeData> _availableUpgrades;

       [Header("UI")]
       [SerializeField] private GameObject _upgradeMenuPanel;

       // Her attack type için hangi tier'a kadar unlock edilmiş
       private Dictionary<string, int> _attackUpgradeTiers = new Dictionary<string, int>();

       public static event Action<string, int> OnAttackUpgraded; // attackName, newTier

       private void Awake()
       {
           if (Instance == null) Instance = this;
           else Destroy(gameObject);
       }

       private void Update()
       {
           // U tuşu ile upgrade menüsü aç/kapat
           if (Input.GetKeyDown(KeyCode.U))
           {
               ToggleUpgradeMenu();
           }
       }

       public void ToggleUpgradeMenu()
       {
           _upgradeMenuPanel.SetActive(!_upgradeMenuPanel.activeSelf);
           if (_upgradeMenuPanel.activeSelf)
           {
               RefreshUpgradeMenu();
           }
       }

       private void RefreshUpgradeMenu()
       {
           // UI'yi populate et - her attack type için mevcut tier ve satın alınabilir next tier
       }

       public bool TryUpgradeAttack(string attackName, int targetTier)
       {
           var upgrade = _availableUpgrades.Find(u =>
               u.targetAttackName == attackName && u.tier == targetTier);

           if (upgrade == null) return false;

           // Requirement kontrolleri
           if (PlayerStats.Instance.Level < upgrade.requiredPlayerLevel) return false;

           int currentTier = GetAttackTier(attackName);
           if (currentTier != upgrade.requiredPreviousTier) return false;

           // Para kontrolü
           if (!PlayerStats.Instance.TrySpendGold(upgrade.goldCost)) return false;
           if (!PlayerStats.Instance.TrySpendSoul(upgrade.soulCost))
           {
               PlayerStats.Instance.AddGold(upgrade.goldCost);
               return false;
           }

           // Upgrade uygula
           _attackUpgradeTiers[attackName] = targetTier;

           // PlayerAttackManager'a bildir - aktif attack instance'larını güncelle
           PlayerAttackManager.Instance.ApplyGlobalUpgrade(attackName, upgrade);

           OnAttackUpgraded?.Invoke(attackName, targetTier);

           Debug.Log($"{attackName} upgraded to tier {targetTier}");
           return true;
       }

       public int GetAttackTier(string attackName)
       {
           return _attackUpgradeTiers.TryGetValue(attackName, out int tier) ? tier : 0;
       }

       public PlayerAttackUpgradeData GetUpgradeData(string attackName, int tier)
       {
           return _availableUpgrades.Find(u => u.targetAttackName == attackName && u.tier == tier);
       }

       // Save/Load
       public Dictionary<string, int> GetSaveData()
       {
           return new Dictionary<string, int>(_attackUpgradeTiers);
       }

       public void LoadSaveData(Dictionary<string, int> data)
       {
           _attackUpgradeTiers = new Dictionary<string, int>(data);

           // Tüm upgrade'leri aktif attack'lara uygula
           foreach (var kvp in _attackUpgradeTiers)
           {
               for (int tier = 1; tier <= kvp.Value; tier++)
               {
                   var upgrade = GetUpgradeData(kvp.Key, tier);
                   if (upgrade != null)
                   {
                       PlayerAttackManager.Instance.ApplyGlobalUpgrade(kvp.Key, upgrade);
                   }
               }
           }
       }
   }
   ```

5. **Assets/meuthings/Scripts/Utils/SaveManager.cs** (Singleton)
   ```csharp
   public class SaveManager : MonoBehaviour
   {
       public static SaveManager Instance { get; private set; }

       private const string SAVE_KEY = "ShamanGameSave_v1";

       private void Awake()
       {
           if (Instance == null)
           {
               Instance = this;
               DontDestroyOnLoad(gameObject);
           }
           else
           {
               Destroy(gameObject);
           }
       }

       [System.Serializable]
       public class GameSaveData
       {
           public PlayerSaveData playerData;
           public BuildingSaveData buildingData;
           public PlayerAttackUpgradeSaveData attackUpgradeData;
           public string timestamp;
       }

       [System.Serializable]
       public class BuildingSaveData
       {
           public List<TowerSaveData> placedTowers;
       }

       [System.Serializable]
       public class PlayerAttackUpgradeSaveData
       {
           public List<AttackTierEntry> attackTiers;

           [System.Serializable]
           public class AttackTierEntry
           {
               public string attackName;
               public int tier;
           }
       }

       public void SaveGame()
       {
           GameSaveData saveData = new GameSaveData
           {
               playerData = PlayerStats.Instance.GetSaveData(),
               buildingData = GetBuildingData(),
               attackUpgradeData = GetAttackUpgradeData(),
               timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
           };

           string json = JsonUtility.ToJson(saveData, true);
           PlayerPrefs.SetString(SAVE_KEY, json);
           PlayerPrefs.Save();

           Debug.Log("Oyun kaydedildi!");
       }

       public void LoadGame()
       {
           if (!PlayerPrefs.HasKey(SAVE_KEY))
           {
               Debug.LogWarning("Kaydedilmiş oyun bulunamadı!");
               return;
           }

           string json = PlayerPrefs.GetString(SAVE_KEY);
           GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);

           // Player verilerini yükle
           PlayerStats.Instance.LoadSaveData(saveData.playerData);

           // Building verilerini yükle
           LoadBuildingData(saveData.buildingData);

           // Attack upgrade verilerini yükle
           LoadAttackUpgradeData(saveData.attackUpgradeData);

           Debug.Log($"Oyun yüklendi! (Kayıt: {saveData.timestamp})");
       }

       private BuildingSaveData GetBuildingData()
       {
           var towers = FindObjectsByType<Tower>(FindObjectsSortMode.None);
           var data = new BuildingSaveData { placedTowers = new List<TowerSaveData>() };

           foreach (var tower in towers)
           {
               data.placedTowers.Add(tower.GetSaveData());
           }

           return data;
       }

       private void LoadBuildingData(BuildingSaveData data)
       {
           if (data == null) return;

           // Mevcut kuleleri temizle
           var existingTowers = FindObjectsByType<Tower>(FindObjectsSortMode.None);
           foreach (var tower in existingTowers)
           {
               Destroy(tower.gameObject);
           }

           // Kaydedilmiş kuleleri spawn et
           foreach (var towerData in data.placedTowers)
           {
               // TowerData asset'ini bul
               TowerData towerType = Resources.Load<TowerData>($"TowerData/{towerData.towerDataName}");
               if (towerType == null)
               {
                   Debug.LogWarning($"TowerData bulunamadı: {towerData.towerDataName}");
                   continue;
               }

               // Kuleyi spawn et
               Vector3 worldPos = GridSystem.Instance.GridToWorld(towerData.gridPosition);
               GameObject towerObj = Instantiate(towerType.prefab, worldPos, Quaternion.identity);
               Tower tower = towerObj.GetComponent<Tower>();

               tower.Initialize(towerType, towerData.gridPosition);
               tower.LoadSaveData(towerData);

               GridSystem.Instance.PlaceTower(towerData.gridPosition, tower);
               SpatialGrid.Instance.RegisterTower(tower);
           }
       }

       private PlayerAttackUpgradeSaveData GetAttackUpgradeData()
       {
           var data = new PlayerAttackUpgradeSaveData { attackTiers = new List<PlayerAttackUpgradeSaveData.AttackTierEntry>() };
           var tiers = PlayerAttackUpgradeManager.Instance.GetSaveData();

           foreach (var kvp in tiers)
           {
               data.attackTiers.Add(new PlayerAttackUpgradeSaveData.AttackTierEntry
               {
                   attackName = kvp.Key,
                   tier = kvp.Value
               });
           }

           return data;
       }

       private void LoadAttackUpgradeData(PlayerAttackUpgradeSaveData data)
       {
           if (data == null) return;

           var dict = new Dictionary<string, int>();
           foreach (var entry in data.attackTiers)
           {
               dict[entry.attackName] = entry.tier;
           }

           PlayerAttackUpgradeManager.Instance.LoadSaveData(dict);
       }

       public void DeleteSave()
       {
           PlayerPrefs.DeleteKey(SAVE_KEY);
           PlayerPrefs.Save();
           Debug.Log("Kayıt silindi!");
       }

       public bool HasSaveData()
       {
           return PlayerPrefs.HasKey(SAVE_KEY);
       }
   }
   ```

### Existing Files to Modify

5. **Assets/meuthings/Scripts/Building/Tower.cs**

   **Eklenecek Alanlar:**
   ```csharp
   [Header("Upgrade System")]
   [SerializeField] private int _upgradeLevel = 0;
   [SerializeField] private List<TowerUpgradeData> _appliedUpgrades = new List<TowerUpgradeData>();
   [SerializeField] private Dictionary<TowerUpgradeData, int> _upgradeStackCounts = new Dictionary<TowerUpgradeData, int>();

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

   private bool _hasCriticalStrike = false;
   private float _criticalChance = 0f;
   private float _criticalMultiplier = 2f;

   private bool _hasHealthRegen = false;
   private float _healthRegenPerSecond = 0f;

   private bool _hasManaRegen = false;
   private float _manaRegenPerSecond = 0f;
   ```

   **Eklenecek Properties:**
   ```csharp
   public int UpgradeLevel => _upgradeLevel;
   public float HPMultiplier => _hpMultiplier;
   public float ManaMultiplier => _manaMultiplier;
   public float DamageMultiplier => _damageMultiplier;
   public float CooldownMultiplier => _cooldownMultiplier;
   public float RangeBonus => _rangeBonus;
   public float ManaEfficiencyMultiplier => _manaEfficiencyMultiplier;

   public float MaxHP => _data.baseHP * _hpMultiplier;
   public float MaxMana => _data.maxMana * _manaMultiplier;

   // Special effects getters
   public bool HasPierce => _hasPierce;
   public int PierceCount => _pierceCount;
   public bool HasSplash => _hasSplash;
   public float SplashRadius => _splashRadius;
   public bool HasCritical => _hasCriticalStrike;
   public float CriticalChance => _criticalChance;
   ```

   **Eklenecek Metodlar:**
   ```csharp
   public bool ApplyUpgrade(TowerUpgradeData upgrade)
   {
       if (upgrade == null) return false;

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
       float oldMaxHP = MaxHP;
       float oldMaxMana = MaxMana;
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

       // Attack behaviour'lara bildir
       foreach (var attackBehaviour in _attackBehaviours)
       {
           attackBehaviour.OnTowerUpgraded(upgrade);
       }

       return true;
   }

   public bool HasUpgrade(TowerUpgradeData upgrade)
   {
       return _appliedUpgrades.Contains(upgrade);
   }

   public int GetUpgradeStackCount(TowerUpgradeData upgrade)
   {
       return _upgradeStackCounts.TryGetValue(upgrade, out int count) ? count : 0;
   }

   public List<TowerUpgradeData> GetAppliedUpgrades()
   {
       return new List<TowerUpgradeData>(_appliedUpgrades);
   }

   public TowerSaveData GetSaveData()
   {
       return new TowerSaveData
       {
           towerDataName = _data.name,
           gridPosition = _gridPosition,
           currentHP = _currentHP,
           currentMana = _currentMana,
           upgradeLevel = _upgradeLevel,
           appliedUpgradeNames = _appliedUpgrades.ConvertAll(u => u.name),
           isPassive = _isPassive
       };
   }

   public void LoadSaveData(TowerSaveData saveData)
   {
       _currentHP = saveData.currentHP;
       _currentMana = saveData.currentMana;
       _isPassive = saveData.isPassive;

       // Upgrade'leri geri yükle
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
   ```

   **Update() içinde regen ekle:**
   ```csharp
   private void Update()
   {
       if (_isPassive) { /* ... existing passive logic ... */ }
       else
       {
           // Existing attack logic
           foreach (var attackBehaviour in _attackBehaviours)
           {
               attackBehaviour.Tick();
           }

           // Health regen
           if (_hasHealthRegen && _currentHP < MaxHP)
           {
               _currentHP = Mathf.Min(_currentHP + _healthRegenPerSecond * Time.deltaTime, MaxHP);
           }

           // Mana regen
           if (_hasManaRegen && _currentMana < MaxMana)
           {
               _currentMana = Mathf.Min(_currentMana + _manaRegenPerSecond * Time.deltaTime, MaxMana);
           }
       }
   }
   ```

6. **Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs**

   **Eklenecek Metodlar:**
   ```csharp
   protected float GetEffectiveDamage()
   {
       float baseDmg = BaseData.baseDamage;
       if (ownerTower != null)
       {
           baseDmg *= ownerTower.DamageMultiplier;

           // Critical strike kontrolü
           if (ownerTower.HasCritical && Random.value < ownerTower.CriticalChance)
           {
               baseDmg *= ownerTower.CriticalMultiplier;
               // Critical visual effect spawn edebiliriz
           }
       }
       return baseDmg;
   }

   protected float GetEffectiveCooldown()
   {
       float cd = BaseData.baseCooldown;
       if (ownerTower != null)
       {
           cd *= ownerTower.CooldownMultiplier;
       }
       return cd;
   }

   protected float GetEffectiveManaCost()
   {
       float cost = BaseData.manaCost;
       if (ownerTower != null)
       {
           cost *= ownerTower.ManaEfficiencyMultiplier;
       }
       return cost;
   }

   protected float GetEffectiveRange()
   {
       float range = BaseData.baseRange;
       if (ownerTower != null)
       {
           range += ownerTower.RangeBonus;
       }
       return range;
   }

   public virtual void OnTowerUpgraded(TowerUpgradeData upgrade)
   {
       // Subclass'lar override edebilir
       // Örneğin pierce, splash gibi special effect'leri etkinleştir
   }
   ```

7. **Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs**

   **OnTowerUpgraded Override:**
   ```csharp
   public override void OnTowerUpgraded(TowerUpgradeData upgrade)
   {
       base.OnTowerUpgraded(upgrade);

       // Pierce etkinleştirildi mi?
       if (upgrade.enablePierce)
       {
           Debug.Log($"Pierce aktif: {ownerTower.PierceCount} düşman");
       }

       // Splash etkinleştirildi mi?
       if (upgrade.enableSplash)
       {
           Debug.Log($"Splash aktif: {ownerTower.SplashRadius}m radius");
       }
   }
   ```

   **Projectile Spawn Değişikliği:**
   ```csharp
   private void SpawnProjectile(Enemy target)
   {
       GameObject projectileObj = SimpleObjectPool.Instance.SpawnFromPool(
           Data.visualPrefab.name, transform.position, Quaternion.identity);

       ArcProjectileController projectile = projectileObj.GetComponent<ArcProjectileController>();

       var config = new GenericProjectileConfig
       {
           target = target.transform,
           damage = GetEffectiveDamage(),
           speed = Data.baseSpeed,
           arcHeight = Data.arcHeight,
           scaleArcWithDistance = Data.scaleArcWithDistance,
           speedCurve = Data.speedCurve,
           trajectoryCurve = Data.trajectoryCurve,
           onImpact = (hitTarget) => OnProjectileImpact(hitTarget)
       };

       // Pierce varsa config'e ekle
       if (ownerTower != null && ownerTower.HasPierce)
       {
           config.pierceCount = ownerTower.PierceCount;
           config.pierceDamageMultiplier = 0.8f; // Her pierce %80 damage
       }

       // Splash varsa config'e ekle
       if (ownerTower != null && ownerTower.HasSplash)
       {
           config.splashRadius = ownerTower.SplashRadius;
           config.splashDamageMultiplier = 0.5f;
       }

       projectile.Initialize(config);
   }

   private void OnProjectileImpact(Transform hitTarget)
   {
       Enemy enemy = hitTarget.GetComponent<Enemy>();
       if (enemy != null && enemy.isAliveAndActive)
       {
           float damage = GetEffectiveDamage();
           enemy.TakeDamage(damage);

           // Mana siphon varsa
           if (ownerTower != null && ownerTower.HasManaSiphon && !enemy.isAliveAndActive)
           {
               ownerTower.AddMana(2f); // Öldüğünde mana geri ver
           }
       }
   }
   ```

8. **Assets/meuthings/Scripts/Building/BuildingManager.cs**

   **Fusion Refund Mantığı:**
   ```csharp
   // PlaceTower() metodunda, fusion logic'ten önce:
   if (existingTower != null && fusionResult != null)
   {
       // %50 upgrade maliyet iadesi
       foreach (var upgrade in existingTower.GetAppliedUpgrades())
       {
           int goldRefund = upgrade.goldCost / 2;
           int soulRefund = upgrade.soulCost / 2;

           PlayerStats.Instance.AddGold(goldRefund);
           PlayerStats.Instance.AddSoul(soulRefund);

           Debug.Log($"Upgrade iadesi: {goldRefund} gold, {soulRefund} soul");
       }

       // Sonra fusion devam eder
       GridSystem.Instance.RemoveTower(gridPos);
       SpatialGrid.Instance.UnregisterTower(existingTower);
       Destroy(existingTower.gameObject);

       // Fusion result spawn
       // ...
   }
   ```

   **Helper Method:**
   ```csharp
   public Tower GetTowerAtGridPosition(Vector2Int gridPos)
   {
       if (GridSystem.Instance.IsCellOccupied(gridPos))
       {
           // Grid'den tower referansını al
           // Bu aslında GridSystem'de olmalı, orada yoksa ekle
           return GridSystem.Instance.GetTowerAt(gridPos);
       }
       return null;
   }
   ```

9. **Assets/meuthings/Scripts/Combat/PlayerAttackManager.cs**

   **Global Upgrade System:**
   ```csharp
   // Attack başına global multiplier storage
   private Dictionary<string, float> _globalDamageMultipliers = new Dictionary<string, float>();
   private Dictionary<string, float> _globalCooldownMultipliers = new Dictionary<string, float>();
   private Dictionary<string, float> _globalRangeBonuses = new Dictionary<string, float>();
   private Dictionary<string, int> _globalProjectileCountBonuses = new Dictionary<string, int>();

   public void ApplyGlobalUpgrade(string attackName, PlayerAttackUpgradeData upgrade)
   {
       // Multiplikatif olarak biriktir
       if (!_globalDamageMultipliers.ContainsKey(attackName))
           _globalDamageMultipliers[attackName] = 1f;

       _globalDamageMultipliers[attackName] *= upgrade.damageMultiplier;

       if (!_globalCooldownMultipliers.ContainsKey(attackName))
           _globalCooldownMultipliers[attackName] = 1f;

       _globalCooldownMultipliers[attackName] *= upgrade.cooldownMultiplier;

       if (!_globalRangeBonuses.ContainsKey(attackName))
           _globalRangeBonuses[attackName] = 0f;

       _globalRangeBonuses[attackName] += upgrade.rangeBonus;

       if (!_globalProjectileCountBonuses.ContainsKey(attackName))
           _globalProjectileCountBonuses[attackName] = 0;

       _globalProjectileCountBonuses[attackName] += upgrade.projectileCountBonus;

       // Aktif attack instance'larını güncelle
       foreach (var attack in activeAttacks)
       {
           if (attack.BaseData.attackName == attackName)
           {
               attack.ApplyGlobalMultipliers(
                   _globalDamageMultipliers[attackName],
                   _globalCooldownMultipliers[attackName],
                   _globalRangeBonuses[attackName],
                   _globalProjectileCountBonuses[attackName]
               );
           }
       }

       Debug.Log($"Global upgrade uygulandı: {attackName} - Damage x{_globalDamageMultipliers[attackName]:F2}");
   }

   public float GetGlobalDamageMultiplier(string attackName)
   {
       return _globalDamageMultipliers.TryGetValue(attackName, out float mult) ? mult : 1f;
   }

   // Initialize attack behaviour'da global upgrade'leri uygula
   private AttackBehaviour CreateAttackBehaviour(AttackData attackData)
   {
       AttackBehaviour behaviour = null;

       if (attackData is ProjectileAttackData projData)
       {
           behaviour = gameObject.AddComponent<ProjectileAttackBehaviour>();
           behaviour.Initialize(attackData);
       }
       // ... diğer attack type'lar

       // Global upgrade'leri uygula
       if (behaviour != null)
       {
           string attackName = attackData.attackName;
           behaviour.ApplyGlobalMultipliers(
               GetGlobalDamageMultiplier(attackName),
               _globalCooldownMultipliers.GetValueOrDefault(attackName, 1f),
               _globalRangeBonuses.GetValueOrDefault(attackName, 0f),
               _globalProjectileCountBonuses.GetValueOrDefault(attackName, 0)
           );
       }

       return behaviour;
   }
   ```

10. **Assets/meuthings/Scripts/Combat/Attacks/AttackBehaviour.cs** (player attacks)

    **Eklenecek Alanlar:**
    ```csharp
    [Header("Global Upgrades (Applied by Manager)")]
    [SerializeField] protected float _globalDamageMultiplier = 1f;
    [SerializeField] protected float _globalCooldownMultiplier = 1f;
    [SerializeField] protected float _globalRangeBonus = 0f;
    [SerializeField] protected int _globalProjectileCountBonus = 0;
    ```

    **Eklenecek Metodlar:**
    ```csharp
    public void ApplyGlobalMultipliers(float damageMult, float cooldownMult, float rangeBonus, int projCountBonus)
    {
        _globalDamageMultiplier = damageMult;
        _globalCooldownMultiplier = cooldownMult;
        _globalRangeBonus = rangeBonus;
        _globalProjectileCountBonus = projCountBonus;
    }

    protected float GetEffectiveDamage()
    {
        return BaseData.baseDamage * _globalDamageMultiplier;
    }

    protected float GetEffectiveCooldown()
    {
        return BaseData.baseCooldown * _globalCooldownMultiplier;
    }

    protected float GetEffectiveRange()
    {
        return BaseData.baseRange + _globalRangeBonus;
    }

    protected int GetEffectiveProjectileCount()
    {
        int baseCount = (BaseData is ProjectileAttackData projData) ? projData.projectileCount : 1;
        return baseCount + _globalProjectileCountBonus;
    }
    ```

## Data Structures

### TowerSaveData (New Struct)
```csharp
[System.Serializable]
public class TowerSaveData
{
    public string towerDataName;           // TowerData asset name
    public Vector2Int gridPosition;        // Grid position
    public float currentHP;                // Current health
    public float currentMana;              // Current mana
    public int upgradeLevel;               // Total upgrades applied
    public List<string> appliedUpgradeNames; // Upgrade asset names
    public bool isPassive;                 // Passive mode state
}
```

### BuildingSaveData (New Struct)
```csharp
[system.Serializable]
public class BuildingSaveData
{
    public List<TowerSaveData> placedTowers;
}
```

### GameSaveData (New Struct)
```csharp
[System.Serializable]
public class GameSaveData
{
    public PlayerSaveData playerData;      // Existing
    public BuildingSaveData buildingData;  // New
    public string timestamp;               // Save timestamp
}
```

## Implementation Phases

### Phase 1: Core Infrastructure (2-3 hours)
- Create `TowerUpgradeData.cs` ScriptableObject
- Create `TowerUpgradeManager.cs` singleton manager
- Modify `Tower.cs` to add upgrade tracking fields
- Implement `Tower.ApplyUpgrade()` basic stat application
- Create 2-3 test upgrades (HP boost, damage boost)
- Test: Place tower, apply upgrade via code, verify stats change

### Phase 2: Attack System Integration (2-3 hours)
- Modify `TowerAttackBehaviour.cs` to add multiplier methods
- Update `TowerProjectileAttack.cs` to use effective damage/cooldown
- Implement resource consumption multiplier (mana efficiency)
- Add `OnTowerUpgraded()` hook to attack behaviors
- Test: Verify upgraded tower deals more damage, attacks faster

### Phase 3: UI System (3-4 hours)
- Create upgrade panel UI prefab (Canvas with buttons, cost display)
- Implement tower selection raycast (click tower to open panel)
- Wire `TowerUpgradeManager.ShowUpgradePanel()` to UI
- Display available upgrades with cost validation
- Implement purchase flow (click → validate → deduct → apply → feedback)
- Add visual feedback (floating text, glow effect, level indicator)
- Test: Click tower, see upgrades, purchase, verify cost deduction

### Phase 4: Special Abilities (3-5 hours)
- Implement **pierce mechanic**: Modify projectile to continue after first hit
- Implement **splash damage**: Area damage calculation on impact point
- Implement **multi-target**: Split projectile to 2+ targets
- Implement **status effects**: Slow effect applied to enemies
- Create 5-6 special ability upgrade ScriptableObjects
- Test: Each special ability works correctly

### Phase 5: Save/Load Integration (2 hours)
- Create `SaveManager.cs` singleton
- Implement `Tower.GetSaveData()` and `Tower.LoadSaveData()`
- Implement `SaveManager.SaveGame()` - serialize to JSON
- Implement `SaveManager.LoadGame()` - deserialize and restore towers
- Integrate with existing `PlayerStats` save system
- Test: Place towers, upgrade them, save, quit, load, verify state restored

### Phase 6: Balance & Polish (2-3 hours)
- Tune upgrade costs based on playtesting
- Implement cost scaling formulas (polynomial recommended)
- Add upgrade sound effects and particle effects
- Create 10-15 varied upgrade options across tiers
- Add tooltips and descriptions
- Test: Play full game session, verify economy balance

### Phase 7: Player Attack Upgrades (2 hours)
- Create `AttackUpgradeData.cs` ScriptableObject
- Modify `AttackBehaviour.cs` (player version) for upgrades
- Implement `PlayerAttackManager.UpgradeAttack()`
- Create UI for player attack upgrades (separate panel or integrated)
- Test: Upgrade player attacks, verify effectiveness

**Total Estimated Time: 14-20 hours**

## Tower Fusion + Upgrade Interaction

When a tower is consumed in fusion, refund 50% of upgrade costs:

```csharp
// In BuildingManager.PlaceTower() fusion logic
if (existingTower != null && fusionResult != null)
{
    // Refund 50% of upgrade costs before fusion
    foreach (var upgrade in existingTower.GetAppliedUpgrades())
    {
        PlayerStats.Instance.AddGold(upgrade.goldCost / 2);
        PlayerStats.Instance.AddSoul(upgrade.soulCost / 2);
    }

    // Proceed with fusion
    GridSystem.Instance.RemoveTower(gridPos);
    Destroy(existingTower.gameObject);
    // ... spawn fusion result
}
```

## Balance Considerations

### Cost Scaling
- **Tier 1 Upgrades**: 50-100 gold (basic stat boosts)
- **Tier 2 Upgrades**: 100-200 gold (stronger stat boosts, requires tier 1)
- **Tier 3 Upgrades**: 200-400 gold + 5-20 soul (powerful stat boosts)
- **Special Abilities**: 100-200 gold + 10-30 soul (game-changing effects)

### Progression Formula
```csharp
// Polynomial cost scaling (recommended)
int cost = baseCost * Mathf.Pow(1.5f, upgradeLevel);
// Example: 50 * (1.5^level) = 50, 75, 112, 169, 253...
```

### Diminishing Returns
```csharp
// First upgrade: +30% damage
// Second: +20% (50% total)
// Third: +15% (65% total)
float damageBonus = 0.3f * Mathf.Pow(0.75f, upgradeLevel - 1);
```

## Potential Issues & Solutions

### Issue 1: GridSystem-SpatialGrid Desync
**Problem**: Tower upgrades might break grid sync if not in-place modification.
**Solution**: Ensure `ApplyUpgrade()` modifies existing GameObject, NOT destroy+spawn pattern.

### Issue 2: Static Event Memory Leaks
**Problem**: Manager subscriptions to tower events can leak.
**Solution**: Proper OnEnable/OnDisable event registration in managers.

### Issue 3: Performance with Many Towers
**Problem**: Recalculating stats every frame for 50+ upgraded towers.
**Solution**: Cache calculated values, only recalculate on upgrade (dirty flag pattern).

```csharp
// In Tower.cs
private float _cachedMaxHP;
private bool _statsDirty = true;

public float GetMaxHP()
{
    if (_statsDirty) RecalculateStats();
    return _cachedMaxHP;
}
```

### Issue 4: Upgrade Loss on Tower Death
**Problem**: Players lose investment when tower destroyed.
**Solution**: This is intentional design for risk/reward. Consider partial refund option if too punishing.

## Verification Plan

### Unit Tests
1. **Stat Application**: Apply upgrade, verify tower stats increase correctly
2. **Cost Deduction**: Purchase upgrade, verify gold/soul deducted
3. **Multiplier Stacking**: Apply multiple upgrades, verify multiplicative stacking
4. **Fusion Refund**: Fuse upgraded tower, verify 50% cost refund

### Integration Tests
1. **Full Upgrade Flow**: Place tower → open UI → purchase upgrade → verify visual feedback
2. **Save/Load**: Upgrade towers → save game → quit → load → verify upgrades restored
3. **Combat Effectiveness**: Upgraded tower vs base tower damage comparison
4. **Special Abilities**: Test pierce, splash, multi-target in combat

### Playtest Validation
1. **Economy Balance**: Play 10-minute session, verify upgrade costs feel fair
2. **Strategic Depth**: Ensure upgrade choices feel meaningful
3. **Visual Clarity**: Can player easily identify upgraded towers?
4. **Performance**: No lag with 20+ upgraded towers in scene

## Success Criteria

- ✅ Player can click tower and see upgrade options
- ✅ Upgrades cost gold/soul and increase tower stats measurably
- ✅ At least 10 unique upgrades available (5 stat, 5 special)
- ✅ Upgraded towers visually distinct (glow, level indicator)
- ✅ Tower fusion refunds 50% of upgrade costs
- ✅ Upgrades persist through save/load
- ✅ Player attacks can also be upgraded
- ✅ No performance degradation with 30+ towers
- ✅ Clear UI feedback for costs, requirements, effects

## Notes

- All Turkish comments in code should be preserved (existing codebase convention)
- Use ScriptableObject pattern for all upgrade data (existing architecture)
- Follow existing singleton pattern for managers
- Use event-driven communication for upgrade notifications
- Ensure upgrade system is modular (easy to add new upgrade types)
- Cost balance will require iteration based on playtesting
