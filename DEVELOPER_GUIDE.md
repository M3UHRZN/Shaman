# Shaman - Kapsamlı Geliştirici Rehberi

> Bu doküman, projeye yeni katılan bir yazılımcının tüm kod tabanını anlaması ve yeni kod yazabilmesi için hazırlanmıştır.

---

## İçindekiler

1. [Proje Genel Bakış](#1-proje-genel-bakış)
2. [Dizin Yapısı](#2-dizin-yapısı)
3. [Mimari Kalıplar](#3-mimari-kalıplar)
4. [Player Sistemi](#4-player-sistemi)
5. [Combat Sistemi (Oyuncu Saldırıları)](#5-combat-sistemi-oyuncu-saldırıları)
6. [Attack Tipleri Detaylı](#6-attack-tipleri-detaylı)
7. [Building / Tower Sistemi](#7-building--tower-sistemi)
8. [Tower Saldırı Sistemi](#8-tower-saldırı-sistemi)
9. [Tower Upgrade Sistemi](#9-tower-upgrade-sistemi)
10. [Tower Damage Coordinator](#10-tower-damage-coordinator)
11. [Enemy Sistemi](#11-enemy-sistemi)
12. [Spatial Grid (Uzamsal Bölümleme)](#12-spatial-grid-uzamsal-bölümleme)
13. [Object Pooling Sistemi](#13-object-pooling-sistemi)
14. [Input ve Karakter Kontrol](#14-input-ve-karakter-kontrol)
15. [Save/Load Sistemi](#15-saveload-sistemi)
16. [Yardımcı Scriptler](#16-yardımcı-scriptler)
17. [Yeni İçerik Ekleme Rehberi](#17-yeni-i̇çerik-ekleme-rehberi)
18. [Performans Kuralları](#18-performans-kuralları)
19. [Sık Yapılan Hatalar](#19-sık-yapılan-hatalar)
20. [Sonradan Eklenen Sistemler](#20-sonradan-eklenen-sistemler)
    - 20.1 GPU Düşman Sistemi
    - 20.2 GameStateManager (Oyun Durumu)
    - 20.3 Interaction Sistemi
    - 20.4 Ritual / WorldEvent (Ayin)
    - 20.5 Skill Tree (Player + Tower)
    - 20.6 Tower Type Upgrade & Fusion Unlock
    - 20.7 Items / Inventory
    - 20.8 Level Reward Sistemi
    - 20.9 SafeZone
    - 20.10 Animasyon Sistemi (Sprite Sheet)
    - 20.11 HUD / UI
    - 20.12 Diğer Yardımcılar (DamageNumber, ProjectileManager)

---

## 1. Proje Genel Bakış

**Shaman** izometrik bir aksiyon oyunudur ve tower defense mekanikleri içerir. Oyuncu bir Shaman karakterini kontrol eder; mana kullanarak kule yerleştirir, düşmanlarla savaşır ve dalga saldırılarından hayatta kalmaya çalışır.

**Motor**: Unity (Universal Render Pipeline - URP)
**Dil**: C#
**Input Sistemi**: Unity New Input System (`ShamanInput.inputactions`)
**Animasyon Kütüphanesi**: DOTween (`Assets/Plugins/Demigiant/DOTween/`)

### Temel Mekanikler
- **Mana Ekonomisi**: Oyuncunun manası var. Kuleler mana ile çalışır. Mana bitince kuleler pasif moda geçer.
- **Kule Yerleştirme**: Grid tabanlı yerleştirme sistemi. Oyuncu build mode'a girip kule koyar.
- **Kule Fusion**: İki kule birleştirilip yeni bir kule oluşturulabilir. Upgrade'ler korunur.
- **GPU Düşman Sistemi**: Ana düşman sistemi GPU-driven'dır (`EnemyGPUManager`, compute shader + `DrawMeshInstancedIndirect`). 8192'ye kadar düşman. CPU `Enemy` MonoBehaviour legacy olarak durur.
- **Dalga Saldırıları**: `EnemySpawner` sürekli düşman spawn eder; **Ritual** (Ayin) dünya olayı ise ayrı dalga tabanlı bir savaş moduna sokar.
- **Oyun Durumu (State)**: `GameStateManager` merkezi profil sistemiyle hareket/build/saldırı/spawner'ı state'e göre açar-kapar (FreeRoam, Ritual_*, Paused).
- **Çoklu Saldırı Tipleri**: Oyuncu ve kuleler farklı saldırı davranışlarına sahiptir (mermi, orbit, nova, chain, spread, bounce, patlayıcı, area denial, passive aura).
- **İlerleme Sistemleri**: Oyuncu skill tree'si, kule tipi upgrade'leri, fusion unlock, level ödülleri, item/envanter, safe zone.

> **NOT**: Bu rehberin ilk 19 bölümü çekirdek combat/building mimarisini anlatır. GPU düşman sistemi (bölüm 11), state, ritual, skill tree, items, animasyon, HUD ve diğer sonradan eklenen sistemler **bölüm 20**'de toplanmıştır. Üst seviye özet + zorunlu pattern'ler için `CLAUDE.md`/`AGENTS.md` ana kaynaktır.

---

## 2. Dizin Yapısı

```
Assets/meuthings/Scripts/
├── GameStateManager.cs             # Merkezi oyun durumu (Singleton, -200)  [bkz. 20.2]
├── IsometricCharacterController.cs # Karakter hareket kontrolü
├── IsometricCameraFollow.cs        # Kamera takip
├── BillboardSprite.cs              # Basit billboard
├── CharacterPush.cs                # Fizik itme
│
├── Animation/                      # [bkz. 20.10] Sprite sheet animasyon sistemi
│   ├── SpriteAnimationData.cs       # Klip tanımları (SO)
│   ├── SpriteAnimationDataConfig.cs # SO üretici config (SO)
│   ├── SpriteAnimationEntity.cs     # Per-entity bileşen (player/NPC)
│   └── SpriteAnimationManager.cs    # Merkezi tick/LOD/billboard (Singleton)
│
├── Player/
│   ├── PlayerStats.cs              # Oyuncu runtime durumu (Singleton)
│   ├── PlayerData.cs               # Oyuncu temel değerleri (SO)
│   ├── PlayerInteractor.cs         # IInteractable dispatch (Singleton)  [bkz. 20.3]
│   ├── IInteractable.cs            # Etkileşim interface'i
│   ├── PlayerSkillTreeManager.cs   # Oyuncu skill tree (Singleton)  [bkz. 20.5]
│   ├── PlayerSkillTreeData.cs      # Skill tree grafiği (SO)
│   ├── PlayerPerkData.cs           # Perk verisi (SO)
│   ├── LevelRewardManager.cs       # Level ödül sistemi (Singleton)  [bkz. 20.8]
│   ├── LevelRewardData.cs / LevelRewardPoolData.cs / StatBuffRewardData.cs
│
├── Combat/
│   ├── CombatManager.cs            # Global savaş ayarları (Singleton)
│   ├── PlayerAttackManager.cs      # Oyuncu saldırı yöneticisi (Singleton)
│   ├── PlayerAttackUpgradeManager.cs # Saldırı tier upgrade yönetimi (Singleton)
│   ├── PlayerAttackUpgradeTester.cs  # Test aracı
│   ├── ProjectileManager.cs        # Merkezi projectile tick  [bkz. 20.12]
│   ├── IProjectileTick.cs          # Projectile tick interface'i
│   └── Attacks/
│       ├── AttackData.cs / AttackBehaviour.cs        # Abstract base'ler
│       ├── AttackFactory.cs / AttackFactoryRegistry.cs
│       ├── ProjectileAttackData/Behaviour.cs, ArcProjectileController.cs
│       ├── OrbitingAttack*, OrbDamageDealer.cs, AreaDenialAttack*
│       ├── DummyProjectile.cs, PlayerAttackUpgradeData.cs
│       ├── Explosive/  Nova/  Chain/  PassiveAoE/  Spread/  BounceProjectile/
│
├── Building/
│   ├── BuildingManager.cs          # Kule yerleştirme (Singleton)
│   ├── Tower.cs                    # Kule runtime davranışı
│   ├── TowerInteractable.cs        # Kule etkileşimi (mana transfer/aktifleştir)
│   ├── GridSystem.cs / GridCell.cs
│   ├── TowerData.cs / TowerFusionData.cs / TowerUpgradeData.cs / TowerSaveData.cs
│   ├── TowerUpgradeManager.cs / TowerUpgradeButton.cs   # Per-instance upgrade UI
│   ├── TowerTypeUpgradeManager.cs / TowerTypeUpgradeSaveData.cs  # [bkz. 20.6]
│   ├── FusionUnlockManager.cs / FusionUnlockSaveData.cs         # [bkz. 20.6]
│   ├── TowerSkillTreeData.cs       # Kule tip-upgrade grafiği (SO)
│   ├── TowerDamageCoordinator.cs   # Overkill önleme (Singleton)
│   ├── ShamanManaTransfer.cs / ProjectileVisual.cs / BuildingTestInput.cs
│   └── Attacks/  (TowerAttackBehaviour/Data, TowerProjectile*)
│
├── Enemy/                          # [bkz. 20.1] GPU-driven ana sistem
│   ├── EnemyGPUManager.cs          # Compute dispatch + readback (Singleton, -80)
│   ├── EnemyGPURenderer.cs         # DrawMeshInstancedIndirect
│   ├── EnemyProxy.cs               # GPU düşmanının CPU handle'ı (plain C#)
│   ├── EnemyObstacleProvider.cs    # Engel buffer'ı 0.5s'de bir yeniler
│   ├── EnemyProjectile.cs          # Ranged düşman mermisi (pooled)
│   ├── EnemyManager.cs             # CPU Enemy merkezi tick (Singleton, -80)
│   ├── Enemy.cs                    # LEGACY CPU düşman
│   ├── EnemySpawner.cs             # Spawn sistemi (Singleton)
│   └── EnemyData.cs                # Düşman verisi (SO)
│
├── Items/                         # [bkz. 20.7]
│   ├── PlayerInventory.cs (Singleton) / InventorySaveData.cs
│   ├── ItemData.cs / LootTableData.cs
│   ├── EnemyLootDropper.cs / WorldPickup.cs
│
├── SafeZone/                      # [bkz. 20.9]
│   ├── SafeZone.cs / SafeZoneEnemyRepeller.cs
│
├── WorldEvent/                    # [bkz. 20.4 / 20.5]
│   ├── RitualManager.cs (Singleton) / RitualData.cs / RitualNPC.cs
│   ├── RitualBoundary.cs / RitualUI.cs
│   ├── SkillTreeInteractable.cs / PlayerSkillTreeInteractable.cs
│
├── UI/                            # [bkz. 20.11] Runtime HUD + paneller
│   ├── PlayerStatsHUD.cs / ManaFlaskUI.cs
│   ├── InventoryUI.cs / InventorySlotUI.cs
│   ├── TowerHotbarUI.cs / TowerHotbarSlotUI.cs
│   ├── DamageNumber.cs / DamageNumberManager.cs
│   ├── LevelRewardUI.cs / LevelRewardCardUI.cs
│   ├── SkillTreeUI.cs / SkillTreeNodeUI.cs (kule tipi)
│   ├── PlayerSkillTreeUI.cs / PlayerSkillTreeNodeUI.cs (oyuncu)
│   ├── SkillTreeBezierLine.cs / RuntimePanelActivator.cs / UISpriteAnimator.cs
│
├── Editor/
│   ├── SkillTreeEditorWindow.cs / PlayerSkillTreeEditorWindow.cs
│
└── Utils/
    ├── SpatialGrid.cs (Singleton) / SimpleObjectPool.cs (Singleton)
    ├── SaveManager.cs (Singleton, DDOL)
    ├── AdvancedBillboard.cs / AutoSceneSetup.cs / PerformanceStats.cs
```

---

## 3. Mimari Kalıplar

### 3.1 Singleton Pattern
Neredeyse tüm manager sınıfları Singleton kullanır. Standart implementasyon:

```csharp
public class ManagerX : MonoBehaviour
{
    public static ManagerX Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
}
```

**Singleton'lar ve Execution Order** (`[DefaultExecutionOrder]`):

| Order | Singleton'lar |
|-------|---------------|
| -200 | `GameStateManager` |
| -100 | `PlayerStats`, `CombatManager`, `GridSystem`, `SpatialGrid`, `SimpleObjectPool`, `PlayerInventory` |
| -80  | `EnemyGPUManager`, `EnemyManager` |
| -50  | `BuildingManager`, `PlayerInteractor` |
| 0    | `EnemySpawner`, `TowerDamageCoordinator`, `TowerUpgradeManager`, `PlayerAttackUpgradeManager`, `RitualManager`, `TowerTypeUpgradeManager`, `FusionUnlockManager`, `DamageNumberManager`, `LevelRewardManager`, `PlayerSkillTreeManager` |
| DDOL | `SaveManager` (DontDestroyOnLoad) |

> Bu tablo `CLAUDE.md`/`AGENTS.md` ile senkron tutulmalı — yeni singleton eklerken exec-order çakışması kontrol et.

> **DİKKAT**: `CombatManager` lazy init kullanır - Instance null ise sahnede arar, yoksa yeni GameObject oluşturur.

### 3.2 ScriptableObject Veri Kalıbı
Oyun verileri davranıştan ayrılmıştır. Veriler ScriptableObject'lerde, davranışlar MonoBehaviour'larda tanımlıdır.

```
ScriptableObject (Veri)          MonoBehaviour (Davranış)
─────────────────────           ─────────────────────────
AttackData (abstract)     →     AttackBehaviour (abstract)
ProjectileAttackData      →     ProjectileAttackBehaviour
OrbitingAttackData        →     OrbitingAttackBehaviour
AreaDenialAttackData      →     AreaDenialAttackBehaviour
NovaAttackData            →     NovaAttackBehaviour
ChainAttackData           →     ChainAttackBehaviour
PassiveAoEAttackData      →     PassiveAoEAttackBehaviour
SpreadAttackData          →     SpreadAttackBehaviour
BounceProjectileData      →     BounceProjectileBehaviour
ExplosiveProjectileData   →     ExplosiveProjectileBehaviour

TowerAttackData (abstract) →    TowerAttackBehaviour (abstract)
TowerProjectileData       →     TowerProjectileAttack

PlayerData               →     PlayerStats
EnemyData                →     Enemy
TowerData                →     Tower
TowerUpgradeData         →     Tower.ApplyUpgrade()
TowerFusionData          →     BuildingManager (fusion logic)
```

### 3.3 Factory Pattern (Saldırı Oluşturma)
Oyuncu saldırıları bir **factory registry** kullanılarak dinamik olarak oluşturulur.

**Akış:**
1. `PlayerAttackManager.AddAttack(AttackData)` çağrılır
2. `AttackFactoryRegistry.GetFactory(data)` uygun factory'yi bulur
3. Factory, owner GameObject'e doğru `AttackBehaviour` component'ı ekler
4. `AttackBehaviour.SetData()` ile veri atanır

**AttackFactoryRegistry.cs** - Statik sınıf, lazy init:
```csharp
// Derived tipler ÖNCEki, base tipler SONRA eklenmeli!
Register<ExplosiveProjectileData>(new ExplosiveProjectileFactory());  // Önce
Register<ProjectileAttackData>(new ProjectileAttackFactory());         // Sonra
```

> **NEDEN?** `IsAssignableFrom` ile sıralı arama yapılır. `ExplosiveProjectileData`, `ProjectileAttackData`'dan türediği için önce kontrol edilmeli, yoksa yanlış factory döner.

### 3.4 Event-Driven İletişim
C# event'leri loose coupling sağlar:

```csharp
// PlayerStats event'leri
public event Action<float, float> OnHealthChanged;   // (current, max)
public event Action<float, float> OnManaChanged;      // (current, max)
public event Action<int> OnGoldChanged;
public event Action<int> OnSoulChanged;
public event Action<int> OnLevelUp;                   // (newLevel)
public event Action<float, float> OnXPChanged;        // (current, required)
public event Action OnPlayerDeath;

// Enemy event'leri
public static event Action<Enemy> OnEnemyDeath;                    // CPU (legacy), static
public static event Action<EnemyProxy> OnEnemyGPUDeath;            // GPU (birincil), static

// Tower event'leri
public static event Action<Tower> OnTowerDestroyed;               // static
public static event Action<Tower> OnTowerPassive;                 // static

// TowerUpgradeManager event'leri
public static event Action<Tower, TowerUpgradeData> OnTowerUpgraded;
public static event Action<Tower> OnTowerSelected;
```

**Tüm önemli event'ler** (tek liste — `CLAUDE.md` ile senkron):

```csharp
PlayerStats:                OnHealthChanged, OnManaChanged, OnGoldChanged, OnSoulChanged,
                            OnLevelUp, OnXPChanged, OnPlayerDeath          // instance
Tower:                      OnTowerDestroyed, OnTowerPassive               // static
Enemy (CPU legacy):         OnEnemyDeath                                    // static
EnemyGPUManager (GPU):      OnEnemyGPUDeath(EnemyProxy)                     // static
GameStateManager:           OnGameStateChanged(oldState, newState)         // static
RitualNPC:                  OnNPCDeath(RitualNPC)                           // static
PlayerAttackUpgradeManager: OnAttackUpgraded(attackName, newTier)          // static
TowerUpgradeManager:        OnTowerUpgraded(Tower, TowerUpgradeData),
                            OnTowerSelected(Tower)                          // static
TowerTypeUpgradeManager:    OnTypeUpgradeUnlocked(TowerData, TowerUpgradeData) // static
FusionUnlockManager:        OnFusionUnlocked(TowerFusionData)              // static
SafeZone:                   OnPlayerInSafeZone(bool)                        // static
PlayerInventory:            OnItemChanged(ItemData, int)                   // static
PlayerSkillTreeManager:     OnPlayerNodeUnlocked(PlayerSkillNode)          // static
```

> Static event'lere abone olan her subscriber, `OnDisable`/`OnDestroy`'da **mutlaka unsubscribe** etmeli (memory leak).

### 3.5 Throttled Update Kalıbı
Pahalı işlemler her frame yerine belirli aralıklarla çalıştırılır:

```csharp
private float _nextLogicUpdateTime;
private const float LOGIC_UPDATE_INTERVAL = 0.1f; // 100ms

private void Update()
{
    if (Time.time >= _nextLogicUpdateTime)
    {
        _nextLogicUpdateTime = Time.time + LOGIC_UPDATE_INTERVAL;
        ExpensiveLogicHere();
    }
}
```

Bu kalıp şu sınıflarda kullanılır: `Enemy`, `PassiveAoEAttackBehaviour`, `AreaDenialAttackBehaviour`, `Tower`

---

## 4. Player Sistemi

### 4.1 PlayerData.cs (ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Player/PlayerData.cs`
**Oluşturma**: `Assets > Create > Shaman > Player Data`

Oyuncunun temel değerlerini tutar. Inspector'dan düzenlenir.

**Alanlar:**
| Alan | Tip | Açıklama |
|------|-----|----------|
| `maxHealth` | float | Maksimum can |
| `maxMana` | float | Maksimum mana |
| `healthRegenRate` | float | Saniyede can yenilenme |
| `manaRegenRate` | float | Saniyede mana yenilenme |
| `moveSpeed` | float | Hareket hızı |
| `baseXPToNextLevel` | float | İlk level için gereken XP |
| `xpMultiplierPerLevel` | float | Her level XP çarpanı |
| `startingGold` | int | Başlangıç altını |
| `startingSoul` | int | Başlangıç ruh parası |

**XP Formülü:**
```
Gereken XP = baseXPToNextLevel × Pow(xpMultiplierPerLevel, level - 1)
```

### 4.2 PlayerStats.cs (Singleton MonoBehaviour)
**Dosya**: `Assets/meuthings/Scripts/Player/PlayerStats.cs`

Oyuncunun runtime durumunu yönetir. Tüm oyuncu verilerine buradan erişilir.

**Temel Propertyler:**
```csharp
public float CurrentHealth { get; }
public float MaxHealth { get; }
public float HealthPercent { get; }        // 0-1 arası
public float CurrentMana { get; }
public float MaxMana { get; }
public float ManaPercent { get; }          // 0-1 arası
public int Gold { get; }
public int Soul { get; }
public int Level { get; }
public float CurrentXP { get; }
public float XPToNextLevel { get; }
public bool IsDead { get; }
```

**Temel Metodlar:**

| Metod | İmza | Açıklama |
|-------|------|----------|
| `TakeDamage` | `void TakeDamage(float amount)` | Oyuncuya hasar verir. 0'a düşerse `OnPlayerDeath` fırlatır |
| `Heal` | `void Heal(float amount)` | Can yeniler (maxHealth'i aşmaz) |
| `ModifyMana` | `void ModifyMana(float amount)` | Mana ekler/çıkarır |
| `TryUseMana` | `bool TryUseMana(float amount)` | Mana yeterliyse harcar, `true`/`false` döner |
| `AddGold` | `void AddGold(int amount)` | Altın ekler |
| `TrySpendGold` | `bool TrySpendGold(int amount)` | Altın yeterliyse harcar |
| `AddSoul` | `void AddSoul(int amount)` | Ruh parası ekler |
| `TrySpendSoul` | `bool TrySpendSoul(int amount)` | Ruh parası yeterliyse harcar |
| `AddXP` | `void AddXP(float amount)` | XP ekler, level atlamayı kontrol eder |
| `GetSaveData` | `PlayerSaveData GetSaveData()` | Kayıt verisi oluşturur |
| `LoadSaveData` | `void LoadSaveData(PlayerSaveData data)` | Kayıttan yükler |

**Otomatik Yenilenme**: `Update()` içinde, `IsDead` değilse her frame `healthRegenRate * deltaTime` ve `manaRegenRate * deltaTime` kadar yenilenir.

**PlayerSaveData** (iç sınıf):
```csharp
[System.Serializable]
public class PlayerSaveData
{
    public float health, mana;
    public int gold, soul, level;
    public float xp;
}
```

---

## 5. Combat Sistemi (Oyuncu Saldırıları)

### 5.1 CombatManager.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Combat/CombatManager.cs`

Global savaş ayarlarını tutar. Lazy initialization kullanır.

**Inspector Alanları:**
| Alan | Tip | Açıklama |
|------|-----|----------|
| `defaultEnemyLayer` | LayerMask | Varsayılan düşman layer'ı |
| `validateEnemyTag` | bool | Tag doğrulaması aktif mi? |
| `enemyTag` | string | Düşman tag'i (ör: "Enemy") |

**Lazy Init:**
```csharp
public static CombatManager Instance
{
    get
    {
        if (_instance == null)
        {
            _instance = FindFirstObjectByType<CombatManager>();
            if (_instance == null)
            {
                var go = new GameObject("CombatManager");
                _instance = go.AddComponent<CombatManager>();
            }
        }
        return _instance;
    }
}
```

### 5.2 PlayerAttackManager.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Combat/PlayerAttackManager.cs`

Oyuncunun tüm aktif saldırılarını yönetir. Saldırı ekleme, global upgrade uygulama ve tick yönetimi yapar.

**Global Upgrade Propertyler:**
```csharp
public float GlobalDamageMultiplier;     // Tüm saldırılara uygulanır
public float GlobalCooldownMultiplier;   // Tüm cooldown'lara uygulanır
public float GlobalRangeBonus;           // Tüm menzillere eklenir
public int GlobalProjectileBonus;        // Tüm mermi sayılarına eklenir

// Özel efektler
public bool HasPierce;    public int PierceCount;
public bool HasSplash;    public float SplashRadius;
public bool HasChain;     public int ChainCount;
```

**Temel Metodlar:**

| Metod | Açıklama |
|-------|----------|
| `AddAttack(AttackData data)` | Yeni saldırı ekler. Factory Registry kullanarak uygun behaviour oluşturur |
| `RemoveAttack(AttackData data)` | Saldırıyı kaldırır |
| `ApplyGlobalUpgrade(PlayerAttackUpgradeData upgrade)` | Global upgrade uygular (damage/cooldown/range/özel efekt) |

**AddAttack Akışı:**
```
AddAttack(data) çağrılır
  → AttackFactoryRegistry.GetFactory(data) çağrılır
    → Registry lazy init (ilk çağrıda RegisterDefaultFactories())
    → data.GetType() ile en spesifik factory bulunur
  → factory.CreateBehaviour(owner, data) çağrılır
    → GameObject'e uygun AttackBehaviour component eklenir
    → SetData() ile veri atanır
  → _activeAttacks listesine eklenir
```

**Update Döngüsü:**
```csharp
private void Update()
{
    foreach (var attack in _activeAttacks)
    {
        attack.Tick(); // Her saldırı kendi cooldown ve mantığını çalıştırır
    }
}
```

### 5.3 AttackData.cs (Abstract ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/AttackData.cs`

Tüm saldırı verilerinin base class'ı.

**Alanlar:**
| Alan | Tip | Açıklama |
|------|-----|----------|
| `attackName` | string | Saldırı adı |
| `icon` | Sprite | UI ikonu |
| `visualPrefab` | GameObject | Görsel prefab |
| `baseDamage` | float | Temel hasar |
| `baseCooldown` | float | Temel cooldown (saniye) |
| `baseRange` | float | Temel menzil |

### 5.4 AttackBehaviour.cs (Abstract MonoBehaviour)
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/AttackBehaviour.cs`

Tüm oyuncu saldırı davranışlarının base class'ı. Cooldown yönetimi, hedef bulma ve upgrade entegrasyonu sağlar.

**Yaşam Döngüsü:**
```
Tick() çağrılır (PlayerAttackManager.Update'den)
  → cooldown > 0 ise azalt
  → cooldown <= 0 ise TryAttack() çağır (abstract - subclass implement eder)
```

**Effective Stat Metodları** (upgrade çarpanları dahil):
```csharp
float GetEffectiveDamage()           // baseDamage × GlobalDamageMultiplier
float GetEffectiveCooldown()         // baseCooldown × GlobalCooldownMultiplier
float GetEffectiveRange()            // baseRange + GlobalRangeBonus
int   GetEffectiveProjectileCount()  // baseCount + GlobalProjectileBonus
```

**Hedef Bulma:**
```csharp
Transform FindNearestEnemy(float range)
```
Bu metod şu öncelik sırasıyla çalışır:
1. `SpatialGrid.Instance` varsa → `GetNearestEnemy()` ile bulur (hızlı)
2. SpatialGrid yoksa → `Physics.OverlapSphere()` ile bulur (yavaş, fallback)
3. `CombatManager` tag doğrulaması aktifse tag kontrolü yapar
4. Bulunan düşman `_currentTarget`'a cache'lenir, hâlâ geçerliyse yeniden aranmaz

### 5.5 AttackFactory.cs ve AttackFactoryRegistry.cs
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/AttackFactory.cs`
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/AttackFactoryRegistry.cs`

**IAttackFactory Interface:**
```csharp
public interface IAttackFactory
{
    AttackBehaviour CreateBehaviour(GameObject owner, AttackData data);
}
```

Her saldırı tipi için bir concrete factory vardır. Tüm factory'ler aynı kalıbı takip eder:
```csharp
public class ProjectileAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<ProjectileAttackBehaviour>();
        comp.SetData((ProjectileAttackData)data);
        return comp;
    }
}
```

**Kayıtlı Factory'ler** (AttackFactoryRegistry sırası):
1. `ExplosiveProjectileData` → `ExplosiveProjectileFactory` (DERIVED - önce!)
2. `ProjectileAttackData` → `ProjectileAttackFactory`
3. `OrbitingAttackData` → `OrbitingAttackFactory`
4. `AreaDenialAttackData` → `AreaDenialAttackFactory`
5. `NovaAttackData` → `NovaAttackFactory`
6. `ChainAttackData` → `ChainAttackFactory`
7. `PassiveAoEAttackData` → `PassiveAoEAttackFactory`
8. `SpreadAttackData` → `SpreadAttackFactory`
9. `BounceProjectileData` → `BounceProjectileFactory`

### 5.6 PlayerAttackUpgradeData.cs (ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/PlayerAttackUpgradeData.cs`

Saldırı upgrade verisi. Tier sistemi ile çalışır.

**Alanlar:**
| Alan | Tip | Açıklama |
|------|-----|----------|
| `upgradeName` | string | Upgrade adı |
| `maxTier` | int | Maksimum tier seviyesi |
| `goldCostPerTier` | int | Tier başına altın maliyeti |
| `soulCostPerTier` | int | Tier başına ruh maliyeti |
| `damageMultiplierPerTier` | float | Tier başına hasar çarpanı artışı |
| `cooldownMultiplierPerTier` | float | Tier başına cooldown çarpanı |
| `rangeBonusPerTier` | float | Tier başına menzil bonusu |
| `projectileBonusAtTier` | int | Belirli tier'da ek mermi |
| `unlockPierceAtTier` | int | Pierce açılma tier'ı (0=açılmaz) |
| `pierceCount` | int | Pierce düşman sayısı |
| `unlockSplashAtTier` | int | Splash açılma tier'ı |
| `splashRadius` | float | Splash yarıçapı |
| `unlockChainAtTier` | int | Chain açılma tier'ı |
| `chainCount` | int | Chain düşman sayısı |

### 5.7 PlayerAttackUpgradeManager.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Combat/PlayerAttackUpgradeManager.cs`

Tier bazlı upgrade'leri yönetir. Her saldırı için hangi tier'da olduğunu takip eder.

**Temel Metodlar:**
| Metod | Açıklama |
|-------|----------|
| `GetCurrentTier(string attackName)` | Saldırının mevcut tier'ını döner |
| `CanUpgrade(PlayerAttackUpgradeData data)` | Upgrade uygulanabilir mi? (tier, para kontrolü) |
| `TryUpgrade(PlayerAttackUpgradeData data)` | Para harcar, tier artırır, `PlayerAttackManager`'a uygular |
| `GetSaveData()` | `Dictionary<string, int>` döner (attackName → tier) |
| `LoadSaveData(Dictionary<string, int>)` | Kayıttan yükler |

---

## 6. Attack Tipleri Detaylı

### 6.1 Projectile Attack (Mermi Saldırısı)
**Veri**: `ProjectileAttackData.cs` → **Davranış**: `ProjectileAttackBehaviour.cs`

Eğri yolda mermi fırlatır. Hedefe ulaşınca hasar verir.

**Ek Veri Alanları (ProjectileAttackData):**
| Alan | Açıklama |
|------|----------|
| `projectileCount` | Aynı anda atılan mermi sayısı |
| `delayBetweenShots` | Mermiler arası gecikme (saniye) |
| `baseSpeed` | Mermi hızı |
| `speedCurve` | Hız eğrisi (AnimationCurve) |
| `trajectoryCurve` | Yörünge eğrisi |
| `arcHeight` | Eğri yüksekliği |
| `scaleArcWithDistance` | Mesafeye göre eğri ölçekleme |
| `impactEffectPrefab` | Çarpışma efekti |

**TryAttack() Akışı:**
1. `GetEffectiveRange()` ile menzil hesapla
2. `FindNearestEnemy()` ile hedef bul
3. `projectileCount` kadar mermi fırlat (coroutine ile gecikme)
4. Her mermi `ArcProjectileController` kullanarak eğri yolda hareket eder
5. Çarpışmada `HandleImpact()` → hasar + özel efektler (Pierce/Splash/Chain)

**Özel Efekt Entegrasyonu:**
```csharp
// HandleImpact() içinde:
if (HasPierce)  → Yakındaki düşmanlara da vurur
if (HasSplash)  → Çarpışma noktasında AoE hasar
if (HasChain)   → Başka düşmanlara zincir hasar
```

### 6.2 ArcProjectileController.cs
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/ArcProjectileController.cs`

Deterministik eğri tabanlı mermi hareket kontrolü. Hem oyuncu hem kule mermileri kullanır.

**İki kullanım modu:**
1. `Fire(startPos, targetPos, ProjectileAttackData, onImpact)` — Oyuncu mermileri
2. `Fire(startPos, targetPos, ArcConfig, onImpact)` — Kule mermileri (generic)

**ArcConfig yapısı:**
```csharp
public struct ArcConfig
{
    public float baseSpeed;
    public AnimationCurve speedCurve;
    public AnimationCurve trajectoryCurve;
    public float arcHeight;
    public bool scaleArcWithDistance;
}
```

**Hareket Mantığı:**
- Her frame `progress` (0→1) güncellenir
- `speedCurve.Evaluate(progress)` ile hız dinamik ayarlanır
- `trajectoryCurve.Evaluate(progress) * arcHeight` ile Y ekseni eğrisi oluşturulur
- Progress 1'e ulaşınca `onImpact` callback çağrılır
- Homing desteği: Hedef hareket ediyorsa `_targetPos` güncellenir
- Shadow sistemi: Alt noktada bir gölge projeksiyonu gösterir

### 6.3 Explosive Projectile (Patlayıcı Mermi)
**Veri**: `ExplosiveProjectileData.cs` (extends `ProjectileAttackData`)
**Davranış**: `ExplosiveProjectileBehaviour.cs` (extends `ProjectileAttackBehaviour`)

Hedefe ulaşınca patlama yaratır. AoE hasar + knockback.

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `explosionRadius` | Patlama yarıçapı |
| `explosionDamageMultiplier` | Patlama hasar çarpanı |
| `explosionPrefab` | Patlama VFX |
| `knockbackForce` | İtme kuvveti |
| `damageDecayWithDistance` | Mesafeye göre hasar azalması |

**Override'lar:**
- `HandleImpact()` override edilir → Normal hasar + `ApplyExplosion()`
- `ApplyExplosion()`: `SpatialGrid.GetEnemiesInRadius()` kullanarak AoE hasar verir
- Her düşmana mesafeye göre hasar azalması uygulanır
- Knockback: `enemy.ApplyKnockback(direction, force)` çağrılır

### 6.4 Orbiting Attack (Yörünge Saldırısı)
**Veri**: `OrbitingAttackData.cs` → **Davranış**: `OrbitingAttackBehaviour.cs`

Oyuncunun etrafında dönen orblar ile hasar verir.

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `orbCount` | Orb sayısı |
| `orbitRadius` | Yörünge yarıçapı |
| `rotationSpeed` | Dönüş hızı (derece/saniye) |
| `orbPrefab` | Orb görseli |
| `hitCooldownPerEnemy` | Aynı düşmana tekrar vurma süresi |

**Çalışma Mantığı:**
1. `SpawnOrbs()`: `orbCount` kadar orb spawn eder, eşit aralıklı yerleştirir
2. `Update()` içinde orblar `rotationSpeed` ile döner
3. Her orb'da `OrbDamageDealer` component'ı var → Trigger collision ile hasar verir
4. `OrbDamageDealer` her düşman için ayrı cooldown tutar (`Dictionary<Enemy, float>`)

**OrbDamageDealer.cs:**
```csharp
// OnTriggerStay() kullanır
// Her düşman için son vuruş zamanını takip eder
// hitCooldown süresi dolmamışsa tekrar vurmaz
```

**Orb Setup (otomatik):**
```csharp
// Her orb'a otomatik eklenir:
- SphereCollider (isTrigger = true, radius = 0.5f)
- Rigidbody (isKinematic = true, useGravity = false)
- OrbDamageDealer component
```

### 6.5 Area Denial Attack (Alan Kontrol Saldırısı)
**Veri**: `AreaDenialAttackData.cs` → **Davranış**: `AreaDenialAttackBehaviour.cs`

Yerde kalan tehlikeli alan yaratır (ateş, buz, zehir).

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `patchPrefab` | Alan efekti prefab |
| `spawnEffectPrefab` | Spawn efekti |
| `patchCount` | Aynı anda kaç alan |
| `patchRadius` | Her alanın yarıçapı |
| `patchDuration` | Alan süresi (saniye) |
| `tickDamage` | Tick başına hasar |
| `tickInterval` | Tick aralığı (saniye) |
| `spawnPattern` | `Random` / `Circle` / `Line` |

**3 Spawn Kalıbı:**

**Random:** Her cooldown'da rastgele pozisyona patch spawn eder
```
Player ✦
   ☁ ☁
  ☁  ☁ ☁    (rastgele dağılım)
```

**Circle:** Oyuncunun etrafında halka oluşturur (anında tüm patch'ler)
```
    ☁
  ☁ ✦ ☁    (eşit açılarla daire)
    ☁
```

**Line:** Oyuncunun baktığı yöne doğru sıralı alanlar (0.2s gecikmeli)
```
Player ✦ → ☁ → ☁ → ☁ → ☁    (ileri doğru sıra)
```

**DangerPatch İç Sınıfı:**
Bir patch'in runtime verilerini tutar (pozisyon, kalan süre, tick zamanlayıcı).

**Hasar Mantığı:**
- Her tick'te `SpatialGrid.GetEnemiesInRadius()` kullanır
- Patch radius içindeki tüm düşmanlara tickDamage uygular
- Süre dolunca patch devre dışı kalır, görsel pool'a döner

### 6.6 Nova Attack (Nova Dalgası)
**Veri**: `NovaAttackData.cs` → **Davranış**: `NovaAttackBehaviour.cs`

Oyuncudan genişleyen sonar benzeri dalga. Genişlerken karşılaştığı düşmanlara hasar verir.

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `novaPrefab` | Nova görseli |
| `expansionSpeed` | Genişleme hızı |
| `maxRadius` | Maksimum yarıçap |
| `pulseCount` | Aynı anda kaç dalga |
| `knockbackForce` | İtme kuvveti |
| `damageDecay` | Mesafeye göre hasar azalması (0-1) |

**Akış:**
1. `TryAttack()` → `pulseCount` kadar `NovaPulseController` spawn eder
2. Her pulse bağımsız olarak genişler
3. `NovaPulseController.Update()`: Her frame yarıçap büyür
4. `SpatialGrid.GetEnemiesInRadius()` ile düşmanları bulur
5. Her pulse'ın kendi `HashSet<Enemy>` hit listesi var → Aynı düşmana iki kez vurmaz
6. Mesafeye göre hasar azalması: `damage * (1 - (dist/maxRadius) * damageDecay)`
7. Knockback: Merkezden dışa doğru itme
8. `maxRadius`'a ulaşınca pool'a döner

**NovaPulseController.cs:**
```csharp
// Update() içinde:
_currentRadius += expansionSpeed * Time.deltaTime;
transform.localScale = Vector3.one * _currentRadius * 2f; // Görsel ölçekleme
// Shader property (_Radius) da güncellenir
```

### 6.7 Chain Attack (Zincir Saldırı)
**Veri**: `ChainAttackData.cs` → **Davranış**: `ChainAttackBehaviour.cs`

Birincil hedefe vurur, oradan yakındaki başka düşmanlara zincir oluşturur.

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `chainCount` | Zincir atlama sayısı |
| `chainRange` | Zincir menzili |
| `damageDecayPerChain` | Her zincirde hasar azalması çarpanı |
| `chainVisualPrefab` | Zincir VFX |
| `chainDelay` | Zincirler arası gecikme |

**Akış:**
1. Birincil hedefe vur
2. Coroutine ile `chainCount` kadar zincir at
3. Her zincirde `FindNearestUnhitEnemy()` → Zaten vurulmuş düşmanları atla
4. Hasar her zincirde azalır: `damage *= damageDecayPerChain`
5. Zincir VFX'i son hedefin child'ı olarak spawn edilir

### 6.8 Passive AoE Attack (Pasif AoE Aura)
**Veri**: `PassiveAoEAttackData.cs` → **Davranış**: `PassiveAoEAttackBehaviour.cs`

Oyuncunun etrafında sürekli aktif olan aura. Cooldown yok, sürekli tick hasar verir.

**AoE Tipleri:**
```csharp
public enum AoEType { Burn, Frost, Electric }
```

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `aoEType` | Aura tipi (Burn/Frost/Electric) |
| `auraRadius` | Aura yarıçapı |
| `tickDamage` | Tick başına hasar |
| `tickInterval` | Tick aralığı |
| `auraPrefab` | Aura görseli |
| `slowPercentage` | Frost: Yavaşlama oranı (0-1) |
| `slowDuration` | Frost: Yavaşlama süresi |
| `stunChance` | Electric: Sersemletme şansı (0-1) |
| `stunDuration` | Electric: Sersemletme süresi |

**Özel Davranışlar:**
- **Burn**: Sadece hasar verir
- **Frost**: Hasar + `enemy.ApplySlow(slowPercentage, slowDuration)`
- **Electric**: Hasar + şansa bağlı `enemy.ApplyStun(stunDuration)`

**Çalışma:**
- `Tick()` override → Cooldown kullanmaz, `_nextTickTime` ile çalışır
- `SpatialGrid.GetEnemiesInRadius()` ile düşman bulur
- Aura görseli sürekli oyuncuyu takip eder

### 6.9 Spread Attack (Shotgun/Fan Saldırı)
**Veri**: `SpreadAttackData.cs` → **Davranış**: `SpreadAttackBehaviour.cs`

Fan şeklinde birden fazla mermi fırlatır.

**Spread Kalıpları:**
```csharp
public enum SpreadPattern { Fan, Shotgun, Burst }
```

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `spreadPattern` | Kalıp tipi |
| `projectileCount` | Mermi sayısı |
| `spreadAngle` | Toplam yayılma açısı (derece) |
| `projectileSpeed` | Mermi hızı |
| `projectileLifetime` | Mermi ömrü (saniye) |
| `projectileRadius` | Mermi collision yarıçapı |
| `projectilePrefab` | Mermi görseli |

**Fan:** Eşit açılarla yayılır
```
     / | \
    /  |  \      ✦ Player
```

**Shotgun:** Rastgele sapma ile yayılır
```
    // |\ \
   / / | \\     ✦ Player (rastgele)
```

**Burst:** Tüm yönlere 360° dağılır
```
    \ | /
    --✦--       (tam daire)
    / | \
```

**Mermi Yönetimi:**
- Mermiler `SpreadProjectile` iç listede tutulur (Transform, yön, kalan süre)
- `Update()` içinde her mermi `projectileSpeed * deltaTime` kadar ilerler
- `SpatialGrid.GetEnemiesInRadius()` ile collision kontrolü yapılır
- Çarpınca veya ömrü dolunca pool'a döner

### 6.10 Bounce Projectile (Seken Mermi)
**Veri**: `BounceProjectileData.cs` → **Davranış**: `BounceProjectileBehaviour.cs`

Düşmanlar arasında seken mermi fırlatır.

**Ek Veri Alanları:**
| Alan | Açıklama |
|------|----------|
| `bounceCount` | Maksimum sekme sayısı |
| `bounceRange` | Sekme menzili |
| `damageDecayPerBounce` | Her sekmede hasar azalması |
| `projectileSpeed` | Mermi hızı |
| `homingStrength` | Homing gücü (0=yok, 1=tam) |
| `arcHeight` | Eğri yüksekliği |

**Akış:**
1. Birincil hedefe ArcProjectile fırlat
2. Çarpışmada hasar ver
3. Yakındaki başka düşman bul (`FindNearestUnhitEnemy`)
4. O düşmana yeni ArcProjectile fırlat (hasar azalmış)
5. `bounceCount` kadar tekrarla

---

## 7. Building / Tower Sistemi

### 7.1 GridSystem.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Building/GridSystem.cs`

2D grid sistemi. Kule yerleştirme ve pozisyon yönetimi sağlar.

**Inspector Alanları:**
| Alan | Açıklama |
|------|----------|
| `gridWidth` | Grid genişliği (hücre sayısı) |
| `gridHeight` | Grid yüksekliği |
| `cellSize` | Hücre boyutu (world unit) |
| `gridOrigin` | Grid başlangıç noktası |

**Temel Metodlar:**
| Metod | İmza | Açıklama |
|-------|------|----------|
| `WorldToGrid` | `Vector2Int WorldToGrid(Vector3 worldPos)` | Dünya pozisyonunu grid koordinatına çevirir |
| `GridToWorld` | `Vector3 GridToWorld(Vector2Int gridPos)` | Grid koordinatını dünya pozisyonuna çevirir (Y=0) |
| `IsValidPosition` | `bool IsValidPosition(Vector2Int pos)` | Pozisyon grid sınırları içinde mi? |
| `IsOccupied` | `bool IsOccupied(Vector2Int pos)` | Hücrede kule var mı? |
| `PlaceTower` | `void PlaceTower(Vector2Int pos, Tower tower)` | Hücreye kule yerleştir |
| `RemoveTower` | `void RemoveTower(Vector2Int pos)` | Hücreden kuleyi kaldır |
| `GetTower` | `Tower GetTower(Vector2Int pos)` | Hücredeki kuleyi döndür |
| `GetAllTowers` | `List<Tower> GetAllTowers()` | Tüm kuleleri listele |

**GridCell.cs:**
```csharp
[System.Serializable]
public class GridCell
{
    public Vector2Int position;
    public Vector3 worldPosition;
    public Tower tower;
    public bool IsOccupied => tower != null;
}
```

### 7.2 BuildingManager.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Building/BuildingManager.cs`

Kule yerleştirme, fusion ve ghost preview yönetimi.

**Inspector Alanları:**
| Alan | Açıklama |
|------|----------|
| `availableTowers` | Yerleştirilebilir kule listesi (TowerData[]) |
| `fusionRules` | Kule birleştirme kuralları (TowerFusionData[]) |
| `buildRange` | Oyuncudan maksimum yerleştirme mesafesi |
| `groundLayer` | Zemin layer'ı (raycast için) |
| `ghostMaterial` | Hayalet (preview) material |

**Propertyler:**
```csharp
public bool IsBuilding { get; }              // Build mode aktif mi?
public bool IsBuildingModeActive { get; }    // Alias
```

**Temel Metodlar:**
| Metod | Açıklama |
|-------|----------|
| `StartBuilding(TowerData data)` | Build mode'u başlatır, ghost oluşturur |
| `CancelBuilding()` | Build mode'u iptal eder |
| `PlaceTower()` | Seçilen pozisyona kule yerleştirir |

**Kule Yerleştirme Akışı:**
```
StartBuilding(towerData)
  → Ghost preview oluştur
  → Input: Building action map aktive et
  → Update: Mouse pozisyonunu grid'e snap et, ghost'u güncelle

PlaceTower() çağrılır (sol tık):
  → Pozisyon geçerli mi? (grid sınırları, boş hücre)
  → Oyuncu menzilde mi? (buildRange kontrolü)
    → Değilse: Auto-walk başlat (MoveToTarget)
  → Mana yeterli mi? (PlayerStats.TryUseMana)
  → Grid'de zaten kule var mı?
    → Evet: Fusion kontrolü yap
      → Fusion varsa: Eski kuleyi yık, yeni kuleyi spawn et
      → Upgrade'leri transfer et (SpawnTowerWithUpgrades)
    → Hayır: Normal yerleştir
  → tower.Initialize(towerData, gridPos)
  → GridSystem.PlaceTower()
  → SpatialGrid.RegisterTower()
```

**Fusion Sistemi:**
```csharp
// TowerFusionData.cs
[CreateAssetMenu(menuName = "Building/Tower Fusion")]
public class TowerFusionData : ScriptableObject
{
    public TowerData tower1;       // Birinci kule
    public TowerData tower2;       // İkinci kule
    public TowerData resultTower;  // Sonuç kule
    // Sıra önemli değil: tower1+tower2 = tower2+tower1
}
```

**Upgrade Transfer (Fusion):**
```csharp
private Tower SpawnTowerWithUpgrades(TowerData data, Vector2Int gridPos,
                                      List<TowerUpgradeData> upgradesToTransfer)
{
    // 1. Kuleyi spawn et
    // 2. Initialize et
    // 3. Her upgrade'i sırayla uygula
    // 4. Kuleyi döndür
}
```

### 7.3 TowerData.cs (ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Building/TowerData.cs`
**Oluşturma**: `Assets > Create > Building > Tower Data`

| Alan | Tip | Açıklama |
|------|-----|----------|
| `towerName` | string | Kule adı |
| `prefab` | GameObject | Kule prefab'ı |
| `icon` | Sprite | UI ikonu |
| `baseHP` | float | Temel can |
| `maxMana` | float | Maksimum mana |
| `startingMana` | float | Başlangıç manası |
| `placementManaCost` | float | Yerleştirme mana maliyeti |
| `attacks` | List\<TowerAttackData\> | Saldırı listesi |

### 7.4 Tower.cs (MonoBehaviour)
**Dosya**: `Assets/meuthings/Scripts/Building/Tower.cs`

Kule runtime davranışı. HP, mana, upgrade yönetimi ve pasif mod.

**Propertyler:**
```csharp
public TowerData Data { get; }
public float CurrentHP { get; }
public float MaxHP { get; }
public float CurrentMana { get; }
public float MaxMana { get; }
public float ManaPercent { get; }           // 0-1
public bool IsPassive { get; }              // Mana bitti mi?
public int UpgradeLevel { get; }
public Vector2Int GridPosition { get; }

// Upgrade Stat Multipliers
public float DamageMultiplier { get; }
public float CooldownMultiplier { get; }
public float RangeBonus { get; }
public float ManaEfficiencyMultiplier { get; }

// Özel Efektler (upgrade'lerden)
public bool HasPierce { get; }       public int PierceCount { get; }
public bool HasSplash { get; }       public float SplashRadius { get; }
public bool HasMultiTarget { get; }  public int AdditionalTargets { get; }
public bool HasManaSiphon { get; }   public float ManaPerKill { get; }
public bool HasCritical { get; }     public float CriticalChance { get; }
                                      public float CriticalMultiplier { get; }
```

**Temel Metodlar:**
| Metod | Açıklama |
|-------|----------|
| `Initialize(TowerData, Vector2Int)` | Kuleyi başlatır, saldırı davranışlarını yapılandırır |
| `TakeDamage(float)` | Hasarı uygular, HP 0'a düşerse yıkılır |
| `AddMana(float)` | Mana ekler. Pasif moddan çıkabilir |
| `TryUseMana(float)` | Mana harcar. Bittiyse pasif moda geçer |
| `ApplyUpgrade(TowerUpgradeData)` | Upgrade uygular. Çarpanları günceller |
| `HasUpgrade(TowerUpgradeData)` | Upgrade uygulanmış mı? |
| `GetUpgradeStackCount(TowerUpgradeData)` | Stack sayısı |
| `GetAppliedUpgrades()` | Uygulanan upgrade listesi |
| `GetSaveData()` / `LoadSaveData()` | Kayıt/yükleme |

**Pasif Mod Mekanizması:**
```
Mana 0'a düşer
  → IsPassive = true
  → OnTowerPassive event fırlatılır
  → 30 saniye geri sayım başlar
  → Süre dolmadan mana eklenmezse → Kule yıkılır
  → Mana eklenirse → Pasif moddan çıkar, zamanlayıcı sıfırlanır
```

**Saldırı Yapılandırması:**
```csharp
private void ConfigureAttackBehaviours()
{
    foreach (TowerAttackData attackData in Data.attacks)
    {
        // TowerAttackBehaviour subclass'ları dinamik eklenir
        if (attackData is TowerProjectileData projData)
        {
            var attack = gameObject.AddComponent<TowerProjectileAttack>();
            attack.Initialize(projData);
            _attackBehaviours.Add(attack);
        }
    }
}
```

**Update Döngüsü:**
```csharp
private void Update()
{
    if (IsPassive)
    {
        // Pasif zamanlayıcı
        _passiveTimer -= Time.deltaTime;
        if (_passiveTimer <= 0f) DestroySelf();
        return;
    }

    // Her saldırı davranışını tick et
    foreach (var attack in _attackBehaviours)
    {
        attack.Tick();
    }

    // HP/Mana regen (upgrade'lerden)
    if (HasHealthRegen) CurrentHP += healthRegenPerSecond * deltaTime;
    if (HasManaRegen) CurrentMana += manaRegenPerSecond * deltaTime;
}
```

---

## 8. Tower Saldırı Sistemi

### 8.1 TowerAttackData.cs (Abstract ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs`

Kule saldırılarının base veri sınıfı. Oyuncu `AttackData`'dan AYRIDIR.

| Alan | Tip | Açıklama |
|------|-----|----------|
| `baseDamage` | float | Temel hasar |
| `baseCooldown` | float | Temel cooldown |
| `baseRange` | float | Temel menzil |
| `manaCost` | float | Saldırı başına mana maliyeti |
| `targetLayer` | LayerMask | Hedef layer (boşsa CombatManager'dan alır) |

### 8.2 TowerProjectileData.cs (ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileData.cs`
**Oluşturma**: `Assets > Create > Building > Tower Projectile Attack`

| Alan | Açıklama |
|------|----------|
| `visualPrefab` | Mermi görseli (ArcProjectileController olmalı) |
| `projectileCount` | Mermi sayısı |
| `delayBetweenShots` | Mermiler arası gecikme |
| `baseSpeed` | Mermi hızı |
| `speedCurve` | Hız eğrisi |
| `trajectoryCurve` | Yörünge eğrisi |
| `arcHeight` | Eğri yüksekliği |
| `scaleArcWithDistance` | Mesafe ölçeklemesi |

### 8.3 TowerAttackBehaviour.cs (Abstract MonoBehaviour)
**Dosya**: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs`

Kule saldırılarının base davranış sınıfı. `[RequireComponent(typeof(Tower))]` gerektirir.

**Oyuncu AttackBehaviour'dan farkları:**
1. Tower referansını tutar (`ownerTower`)
2. **Mana kontrolü** yapar (`CanAttack()` → mana yeterli mi?)
3. **TowerDamageCoordinator** entegrasyonu var
4. **Predictive targeting** yapar (düşmanın gelecek pozisyonunu hesaplar)
5. Layer/Tag validasyonu CombatManager'dan alınır

**CanAttack() Mantığı:**
```csharp
protected virtual bool CanAttack()
{
    if (ownerTower == null) return false;
    if (ownerTower.IsPassive) return false;           // Pasif mod
    if (ownerTower.CurrentMana < GetEffectiveManaCost()) return false; // Mana
    return true;
}
```

**Effective Stat Metodları:**
```csharp
GetEffectiveDamage()   → baseDamage × ownerTower.DamageMultiplier (× CriticalMultiplier şansla)
GetEffectiveCooldown() → baseCooldown × ownerTower.CooldownMultiplier
GetEffectiveManaCost() → manaCost × ownerTower.ManaEfficiencyMultiplier
GetEffectiveRange()    → baseRange + ownerTower.RangeBonus
```

**Hedef Bulma (FindNearestEnemy):**
```
1. TowerDamageCoordinator var mı?
   → Evet: FindBestEnemyWithCoordinator()
     - SpatialGrid'den range içindeki düşmanları al
     - IsWorthAttacking() kontrolü (effective HP > 0, claim limiti)
     - En yakın "saldırmaya değer" düşmanı döndür
     - Yoksa en yakın "claim limiti aşılmış" düşmanı döndür (fallback)
   → Hayır: Eski davranış
     - Mevcut hedef geçerliyse değiştirme
     - SpatialGrid.GetNearestEnemy() kullan
```

**Predictive Targeting:**
```csharp
protected Vector3 GetPredictedPosition(Transform target, float projectileSpeed)
{
    // Düşmanın hızını (Velocity) ve mevcut pozisyonunu al
    // Mermi uçuş süresini hesapla: distance / speed
    // Tahmin: pos + velocity × flightTime
}
```

### 8.4 TowerProjectileAttack.cs
**Dosya**: `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs`

Kule mermi saldırısı. Multi-target, splash, pierce desteği.

**TryAttack() Akışı:**
```
1. GetEffectiveRange() ile menzil hesapla
2. FindNearestEnemy() ile hedef bul
3. Multi-target aktifse:
   → PerformMultiTargetAttack() (birincil + ek hedefler)
   → Ek hedefler 0.75× hasar alır
4. Değilse:
   → PerformAttackRoutine() (tek hedef, projectileCount kadar mermi)
5. Cooldown'u ayarla
```

**FireProjectile() Detayı:**
```
1. Kuleyi hedefe döndür
2. GetEffectiveDamage() ile hasar hesapla (split damage varsa 0.75×)
3. TowerDamageCoordinator.ReserveDamage() → Overkill önleme
   → reservedDamage 0 ise ateş etme (hedef zaten ölecek)
4. GetPredictedPosition() ile tahmin edilen hedef pozisyonu al
5. SimpleObjectPool'dan mermi spawn et
6. ArcProjectileController.Fire() ile fırlat
7. onImpact callback: HandleImpact()
```

**HandleImpact() Detayı:**
```
1. TowerDamageCoordinator.ReleaseClaim()
2. Birincil hedefe hasar ver
3. TowerDamageCoordinator.ConfirmDamage()
4. Mana Siphon: Düşman öldüyse kuleye mana ekle
5. Splash: AoE hasar (yarıçap içindeki düşmanlara)
6. Pierce: Yakındaki ek düşmanlara hasar
```

---

## 9. Tower Upgrade Sistemi

### 9.1 TowerUpgradeData.cs (ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Building/TowerUpgradeData.cs`
**Oluşturma**: `Assets > Create > Building > Tower Upgrade`

**Tüm Alanlar:**
```csharp
// Identity
string upgradeName;
Sprite icon;
string description;

// Requirements
int requiredTowerLevel;           // Gerekli kule seviyesi
TowerUpgradeData prerequisiteUpgrade; // Önkoşul upgrade (null = yok)
int goldCost;
int soulCost;
bool isStackable;                 // Birden fazla uygulanabilir mi?
int maxStacks;

// Tower Stat Bonuses
float hpBonus;                    // HP ekleme
float hpMultiplier;               // HP çarpanı (1.0 = değişiklik yok)
float manaCapacityBonus;
float manaCapacityMultiplier;
float manaEfficiencyMultiplier;   // 0.75 = -25% mana maliyeti

// Attack Stat Bonuses
float damageMultiplier;           // 1.3 = +30% hasar
float cooldownMultiplier;         // 0.8 = -20% cooldown
float rangeBonus;

// Special Effects
bool enablePierce;     int pierceCount;           float pierceDamageMultiplier;
bool enableSplash;     float splashRadius;        float splashDamageMultiplier;
bool enableMultiTarget; int additionalTargets;    float splitDamageMultiplier;
bool enableSlowEffect; float slowPercentage;      float slowDuration;
bool enableManaSiphon; float manaPerKill;
bool enableChainLightning; int chainCount;        float chainRange;
bool enableCriticalStrike; float criticalChance;  float criticalMultiplier;
bool enableHealthRegen; float healthRegenPerSecond;
bool enableManaRegen;  float manaRegenPerSecond;

// Visual
GameObject upgradeParticleEffect;
Color towerGlowColor;
float glowIntensity;
```

### 9.2 TowerUpgradeManager.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Building/TowerUpgradeManager.cs`

Upgrade UI paneli yönetimi. Kule seçimi ve upgrade satın alma.

**Akış:**
```
1. Oyuncu sol tıkla kuleye tıklar
2. TrySelectTower() → Physics.Raycast ile Tower bulur
3. SelectTower(tower) → ShowUpgradePanel(tower)
4. PopulateUpgradeButtons() → CanShowUpgrade() + CanAffordUpgrade() kontrolü
5. Oyuncu butona tıklar → TryPurchaseUpgrade()
6. Para kes → tower.ApplyUpgrade() → UI yenile
```

**Kontroller:**
- `CanShowUpgrade()`: Tower level, prerequisite, stack limiti kontrolleri
- `CanAffordUpgrade()`: Gold ve Soul yeterliliği

### 9.3 TowerUpgradeButton.cs
**Dosya**: `Assets/meuthings/Scripts/Building/TowerUpgradeButton.cs`

UI buton bileşeni. `[RequireComponent(typeof(Button))]`

**Initialize():**
```csharp
public void Initialize(TowerUpgradeData data, bool canAfford, Action onClick)
{
    // İkon, isim, açıklama, maliyet metinlerini güncelle
    // Button.interactable = canAfford
    // onClick listener ekle
    // canvasGroup.alpha = canAfford ? 1 : 0.5
}
```

---

## 10. Tower Damage Coordinator

### TowerDamageCoordinator.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Building/TowerDamageCoordinator.cs`

**Amaç**: Birden fazla kulenin aynı düşmana gereğinden fazla saldırmasını önler (overkill prevention).

**Inspector Ayarları:**
| Alan | Varsayılan | Açıklama |
|------|-----------|----------|
| `maxClaimsPerEnemy` | 2 | Bir düşmana aynı anda kaç kule saldırabilir |
| `reservationExpireTime` | 3s | Rezervasyon ne kadar süre geçerli |

**Veri Yapıları:**
```csharp
Dictionary<Enemy, float> _reservedDamage;        // Düşmana rezerve edilen toplam hasar
Dictionary<Enemy, int>   _claimCount;             // Düşmana claim eden kule sayısı
Dictionary<Enemy, float> _reservationTimestamps;  // Son rezervasyon zamanı
```

**Public API:**

| Metod | İmza | Açıklama |
|-------|------|----------|
| `GetEffectiveHP` | `float GetEffectiveHP(Enemy)` | Gerçek HP - rezerve hasar |
| `IsWorthAttacking` | `bool IsWorthAttacking(Enemy)` | Effective HP > 0 VE claim limiti aşılmamış |
| `ReserveDamage` | `float ReserveDamage(Enemy, float damage, out bool claimGranted)` | Hasar rezerve et, gerçek rezerve miktarını döndür |
| `ReleaseClaim` | `void ReleaseClaim(Enemy)` | Claim sayısını 1 azalt |
| `ConfirmDamage` | `void ConfirmDamage(Enemy, float damage)` | Hasar gerçekleşti, rezervasyonu düş |

**Akış (Kule açısından):**
```
1. Kule hedef arıyor
   → TowerDamageCoordinator.IsWorthAttacking(enemy)
   → true ise: Bu düşmana saldır

2. Mermi ateşlenmeden önce
   → ReserveDamage(enemy, damage, out claim)
   → reservedDamage 0 dönerse → Ateş etme (overkill olacak)

3. Mermi hedefe ulaştığında
   → ReleaseClaim(enemy) → Claim'i serbest bırak
   → enemy.TakeDamage(damage) → Hasar ver
   → ConfirmDamage(enemy, damage) → Rezervasyonu düş

4. Düşman ölürse
   → Enemy.OnEnemyDeath event → CleanupEnemy() → Tüm verileri temizle

5. Reservation expire (3s)
   → Update() → CleanupExpiredReservations()
```

---

## 11. Enemy Sistemi

> ⚠️ **BİRİNCİL SİSTEM GPU-DRIVEN'DIR.** Bu bölümdeki `Enemy.cs` MonoBehaviour **legacy**'dir. Runtime'da düşmanlar `EnemyGPUManager` + `EnemyProxy` üzerinden yönetilir (compute shader, `DrawMeshInstancedIndirect`, 8192'ye kadar). Yeni düşman mantığı yazarken **bölüm 20.1**'e bak. `EnemyData` SO her iki sistem tarafından da paylaşılır.

### 11.1 EnemyData.cs (ScriptableObject)
**Dosya**: `Assets/meuthings/Scripts/Enemy/EnemyData.cs`
**Oluşturma**: `Assets > Create > Enemy > Enemy Data`

Hem GPU hem CPU düşman sistemi tarafından kullanılır. Güncel alanlar:

| Alan | Tip | Açıklama |
|------|-----|----------|
| `enemyName` / `prefab` / `icon` | string / GO / Sprite | Kimlik + görsel |
| `maxHP` / `moveSpeed` | float | Can, hareket hızı |
| `behaviorType` | `EnemyBehaviorType` | `PlayerOnly` / `Smart` (GPU struct'ına gider) |
| `attackType` | `EnemyAttackType` | `Melee` / `Ranged` / `Both` (**CPU-only**, GPU'ya gitmez) |
| `separationRadius` / `separationForce` | float | Boid ayrılma |
| `towerDetectionRange` | float | Smart düşman kule algılama menzili |
| `attackRange` | float | Saldırı menzili |
| `towerDamage` / `playerDamage` | float | Hedefe göre hasar (ayrı) |
| `attackSpeed` | float | Saldırı hızı |
| `goldReward` / `soulReward` / `xpReward` | int/int/float | Ölüm ödülleri |
| `lootTable` | LootTableData | Item drop tablosu [bkz. 20.7] |
| `enemyColor` / `visualScale` / `hitRadius` / `groundYOffset` | | Görsel + hasar algılama + zemin ofseti |
| `animationData` | SpriteAnimationData | Animasyon klipleri [bkz. 20.10] |
| `flipXInvert` | bool | directionCount==1 sprite'ta flip yönü |
| `meleeSwitchHPPercent` | float | Ranged→Melee geçiş HP eşiği (0=kapalı) |
| `meleeAttackRange` | float | Melee moddaki menzil |
| `rangedProjectilePrefab` / `rangedProjectileSpeed` | GO / float | Ranged mermi (pooled, `EnemyProjectile`) |
| `aggroRange` | float | Aggro tetik menzili (0=her zaman aggrolu) |
| `aggroContagionRadius` | float | Bulaşıcı aggro yarıçapı |
| `wanderRadius` / `wanderInterval` / `wanderSpeedMultiplier` | | Idle wander davranışı |

> **behaviorType vs attackType**: `behaviorType` GPU struct'ında hareket hedeflemesini kontrol eder. `attackType` sadece CPU-side (readback sonrası melee/ranged dispatch) — GPU'ya **gönderilmez**.

### 11.2 Enemy.cs (MonoBehaviour — LEGACY)
**Dosya**: `Assets/meuthings/Scripts/Enemy/Enemy.cs`

> ⚠️ **LEGACY.** Aşağısı CPU düşman davranışıdır; GPU sistemine geçilmiştir (bölüm 20.1). Yeni işlerde `EnemyProxy` kullan. CPU `Enemy`'ler `EnemyManager` (Singleton, -80) tarafından tek merkezi `Update()` döngüsünde tick edilir.

**Davranış Tipleri:**
```csharp
public enum BehaviorType
{
    PlayerOnly, // Sadece oyuncuya saldırır
    Smart       // Yakındaki kulelere de saldırır (pasif kuleleri yok sayar)
}

public enum AttackType
{
    Melee,   // Yakın dövüş
    Ranged,  // Uzaktan (mermi)
    Both     // İkisi de (mesafeye göre)
}
```

**Temel Propertyler:**
```csharp
public float CurrentHP { get; }
public bool IsDead { get; }
public Vector3 Velocity { get; }        // Predictive targeting için
public EnemyData Data { get; }

// Static Event
public static event Action<Enemy> OnEnemyDeath;
```

**Temel Metodlar:**
| Metod | Açıklama |
|-------|----------|
| `Initialize(EnemyData data)` | Düşmanı başlatır (spawn sonrası) |
| `TakeDamage(float amount)` | Hasar verir, 0'a düşerse öldürür |
| `ApplyKnockback(Vector3 dir, float force)` | İtme kuvveti uygular |
| `ApplySlow(float percentage, float duration)` | Yavaşlatma efekti |
| `ApplyStun(float duration)` | Sersemletme efekti |

**Hareket Mantığı (Throttled - 0.1s):**
```
LogicUpdate() her 0.1s'de bir çalışır:

1. Hedef Seçimi:
   - PlayerOnly: Daima oyuncuya git
   - Smart:
     → Yakında pasif olmayan kule var mı? (SpatialGrid.GetNearestTower)
     → Varsa kuleye git
     → Yoksa oyuncuya git

2. Hareket:
   - Hedefe doğru yönelim hesapla
   - Separation (ayrılma): Yakın düşmanlardan uzaklaş (boid davranışı)
     → SpatialGrid.GetNeighbors() ile yakındaki düşmanları bul
     → Her yakın düşmandan uzaklaşma vektörü hesapla
   - Obstacle Avoidance: SphereCast ile engel kontrolü
     → Engel varsa yönü sağa/sola kaydır
   - Stun aktifse hareket etme
   - Slow aktifse moveSpeed × (1 - slowPercentage)

3. Saldırı:
   - Hedefe yeterince yakınsa:
     - Melee: Direkt hasar ver
     - Ranged: Mermi fırlat (DummyProjectile pool'dan)
     - Both: Mesafeye göre seç
   - Cooldown yönetimi
```

**Update() (Her frame):**
```csharp
// Sadece pozisyon interpolasyonu ve knockback uygulama
// Ağır mantık LogicUpdate()'de
```

**Ölüm:**
```csharp
void Die()
{
    // Ödülleri dağıt
    PlayerStats.Instance.AddGold(data.goldReward);
    PlayerStats.Instance.AddSoul(data.soulReward);
    PlayerStats.Instance.AddXP(data.xpReward);

    // Event fırlat
    OnEnemyDeath?.Invoke(this);

    // SpatialGrid'den kaldır
    SpatialGrid.Instance.Remove(this);

    // Pool'a geri dön
    SimpleObjectPool.Instance.ReturnToPool(gameObject);
}
```

**IPoolable Implementasyonu:**
```csharp
// OnSpawnFromPool() → State'i sıfırla (HP, slow, stun, hedef)
// OnReturnToPool() → Temizlik
```

### 11.3 EnemySpawner.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Enemy/EnemySpawner.cs`

Dalga bazlı veya sürekli düşman spawn sistemi.

**Inspector Alanları:**
| Alan | Açıklama |
|------|----------|
| `enemyTypes` | EnemyData dizisi (spawn edilebilir düşmanlar) |
| `spawnInterval` | Spawn aralığı (saniye) |
| `maxActiveEnemies` | Aynı anda maksimum düşman sayısı |
| `scalingType` | `Linear`, `Polynomial`, `Exponential` |
| `scalingFactor` | Ölçekleme katsayısı |
| `mapBounds` | Spawn alanı sınırları |

**Ölçekleme Tipleri:**
```csharp
public enum ScalingType { Linear, Polynomial, Exponential }

// Dalga sayısına göre düşman sayısı/gücü artar:
// Linear:      base + wave × factor
// Polynomial:  base × Pow(wave, factor)
// Exponential: base × Pow(factor, wave)
```

**Spawn Mantığı:**
```
1. spawnInterval süre dolunca
2. Aktif düşman sayısı < maxActiveEnemies ise
3. Rastgele EnemyData seç
4. Harita sınırları içinde rastgele pozisyon belirle
5. SimpleObjectPool'dan enemy spawn et
6. enemy.Initialize(data) çağır
7. SpatialGrid'e kaydet
```

---

## 12. Spatial Grid (Uzamsal Bölümleme)

### SpatialGrid.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Utils/SpatialGrid.cs`

2000+ düşman ile performanslı çalışmak için hücre bazlı uzamsal bölümleme sistemi.

**Çalışma Prensibi:**
```
Dünya, cellSize × cellSize hücrelere bölünür.
Her düşman/kule bir hücreye kaydedilir.
Proximity sorguları sadece hedef hücre + komşu hücrelerde arar.
→ Physics.OverlapSphere'ın O(n) yerine O(k) (k = yakındaki objeler)
```

**Inspector:**
| Alan | Varsayılan | Açıklama |
|------|-----------|----------|
| `cellSize` | 5f | Hücre boyutu |

**Veri Yapıları:**
```csharp
Dictionary<Vector2Int, List<Enemy>> _grid;    // Hücre → Düşman listesi
Dictionary<Vector2Int, List<Tower>> _towerGrid; // Hücre → Kule listesi
Dictionary<Enemy, Vector2Int> _enemyCells;     // Düşman → Hangi hücrede
Dictionary<Tower, Vector2Int> _towerCells;     // Kule → Hangi hücrede
```

**Public API - Düşman:**
| Metod | Açıklama |
|-------|----------|
| `Register(Enemy)` | Düşmanı grid'e kaydet |
| `Remove(Enemy)` | Düşmanı grid'den kaldır |
| `Move(Enemy)` | Düşmanın hücresini güncelle (hareket ettiyse) |
| `GetNearestEnemy(Vector3 pos, float range, int layerMask, bool validateTag, string tag)` | En yakın düşmanı bul |
| `GetNeighbors(Vector3 pos, float range, List<Enemy> results, int maxCount = -1)` | Menzil içindeki düşmanları listele |
| `GetEnemiesInRadius(Vector3 center, float radius, List<Enemy> results)` | Yarıçap içindeki düşmanları listele (static cached list ile GC-friendly) |

**Public API - Kule:**
| Metod | Açıklama |
|-------|----------|
| `RegisterTower(Tower)` | Kuleyi grid'e kaydet |
| `RemoveTower(Tower)` | Kuleyi grid'den kaldır |
| `GetNearestTower(Vector3 pos, float range, bool excludePassive)` | En yakın kuleyi bul |

**Önemli Detay - GC Optimizasyonu:**
```csharp
// GetEnemiesInRadius static bir List kullanır:
private static List<Enemy> _sharedResults = new List<Enemy>(256);

public void GetEnemiesInRadius(Vector3 center, float radius, List<Enemy> results)
{
    results.Clear();
    // _sharedResults'ı kullanmaz, parametre olarak gelen list'e yazar
    // Her çağrıda new List oluşturmaz
}
```

**Hücre Hesaplama:**
```csharp
Vector2Int GetCell(Vector3 worldPos)
{
    return new Vector2Int(
        Mathf.FloorToInt(worldPos.x / cellSize),
        Mathf.FloorToInt(worldPos.z / cellSize) // Y ekseni yok sayılır
    );
}
```

---

## 13. Object Pooling Sistemi

### SimpleObjectPool.cs (Singleton)
**Dosya**: `Assets/meuthings/Scripts/Utils/SimpleObjectPool.cs`

**Amaç**: Sık oluşturulan/yok edilen GameObjectleri yeniden kullanarak GC yükünü azaltır.

**IPoolable Interface:**
```csharp
public interface IPoolable
{
    void OnSpawnFromPool();  // Pool'dan çıkarıldığında → State'i sıfırla
    void OnReturnToPool();   // Pool'a geri döndürüldüğünde → Temizlik
}
```

**Execution Order**: `[DefaultExecutionOrder(-100)]` → Diğer sistemlerden önce başlar

**Veri Yapıları:**
```csharp
Dictionary<string, Queue<GameObject>> poolDictionary;  // Key → Objeler kuyruğu
Dictionary<GameObject, IPoolable[]> poolableCache;     // IPoolable cache (perf)
List<PoolItem> prewarmItems;                            // Inspector'dan ön-ısıtma
```

**PoolItem:**
```csharp
[System.Serializable]
public struct PoolItem
{
    public GameObject prefab;
    public int amount;     // Ön-oluşturma sayısı
}
```

**Public API:**

| Metod | İmza | Açıklama |
|-------|------|----------|
| `SpawnFromPool` | `GameObject SpawnFromPool(GameObject prefab, Vector3 pos, Quaternion rot)` | Pool'dan obje çeker (yoksa yenisini oluşturur) |
| `ReturnToPool` | `void ReturnToPool(GameObject obj)` | Objeyi pool'a geri gönderir |

**SpawnFromPool Akışı:**
```
1. Key = GetPoolKey(prefab.name) → "(Clone)" suffix'lerini temizle
2. Pool'da obje var mı?
   → Hayır: CreateNewObject() ile yeni oluştur
3. Dequeue ile obje al
4. Obje destroy edilmiş mi? (null kontrol)
   → Evet: Yeni instantiate et
5. SetActive(true)
6. Pozisyon ve rotasyon ayarla
7. NotifySpawn() → IPoolable.OnSpawnFromPool() çağır
8. Objeyi döndür
```

**ReturnToPool Akışı:**
```
1. NotifyReturn() → IPoolable.OnReturnToPool() çağır
2. SetActive(false)
3. Key = GetPoolKey(name) → "(Clone)" temizle
4. İsmi de temizle (obj.name = key)
5. Queue'ya geri ekle
```

**Pool Key:**
```csharp
private string GetPoolKey(string name)
{
    // "Bullet(Clone)(Clone)" → "Bullet"
    while (name.EndsWith("(Clone)"))
    {
        name = name.Substring(0, name.Length - "(Clone)".Length).TrimEnd();
    }
    return name;
}
```

> **ÖNEMLİ**: Pool `prefab.name` kullanır. Klonlanan prefab'ların adı değiştirilmemeli.

---

## 14. Input ve Karakter Kontrol

### 14.1 IsometricCharacterController.cs
**Dosya**: `Assets/meuthings/Scripts/IsometricCharacterController.cs`

Unity CharacterController + New Input System tabanlı izometrik karakter hareketi.

**Inspector Alanları:**
| Alan | Açıklama |
|------|----------|
| `moveSpeed` | Hareket hızı |
| `rotationSpeed` | Dönüş hızı |
| `gravity` | Yerçekimi kuvveti |
| `isometricAngle` | İzometrik açı ofseti (45°) |

**Input Binding:**
- **Move**: WASD / Sol Analog → `OnMove(InputValue)`
- **Sprint**: Left Shift / L3 → Hız çarpanı

**Hareket Mantığı:**
```csharp
void Update()
{
    // 1. Input vektörünü al
    Vector3 moveDir = new Vector3(moveInput.x, 0, moveInput.y);

    // 2. İzometrik rotasyon uygula (45°)
    moveDir = Quaternion.Euler(0, isometricAngle, 0) * moveDir;

    // 3. Yerçekimi
    _verticalVelocity += gravity * deltaTime;

    // 4. CharacterController.Move()
    Vector3 move = moveDir * moveSpeed + Vector3.up * _verticalVelocity;
    controller.Move(move * deltaTime);

    // 5. Karakter yönelimi (hareket yönüne dön)
    if (moveDir != Vector3.zero)
        transform.rotation = Quaternion.Slerp(current, target, rotationSpeed * dt);
}
```

**Auto-Move Sistemi (BuildingManager tarafından kullanılır):**
```csharp
public void MoveToTarget(Vector3 target, System.Action onComplete)
// → Hedefe otomatik yürür, hedefe varınca onComplete callback çağırır

public void CancelAutoMove()
// → Otomatik yürümeyi iptal eder

public void CompleteAutoMove()
// → Hedefe ulaştığında çağrılır
```

### 14.2 IsometricCameraFollow.cs
**Dosya**: `Assets/meuthings/Scripts/IsometricCameraFollow.cs`

Basit smooth takip kamerası.

```csharp
public Transform target;        // Takip edilecek obje
public Vector3 offset;          // Kamera ofseti
public float smoothSpeed = 0.125f;

void LateUpdate()
{
    Vector3 desired = target.position + offset;
    Vector3 smoothed = Vector3.Lerp(transform.position, desired, smoothSpeed);
    transform.position = smoothed;
}
```

### 14.3 ShamanManaTransfer.cs
**Dosya**: `Assets/meuthings/Scripts/Building/ShamanManaTransfer.cs`

Oyuncudan kulelere otomatik/manuel mana transferi.

**Mekanikler:**
1. **Otomatik Transfer**: `transferRange` içindeki kulelere saniyede `manaPerSecond` mana aktarır
2. **E Tuşu**: En yakın mana-ihtiyaçlı kuleye `interactFillAmount` kadar mana doldurur
3. Mana PlayerStats'tan okunur/harcanır

**Transfer Dağılımı:**
```csharp
float manaPerTower = manaPerSecond * Time.deltaTime / _towersInRange.Count;
// Mana eşit olarak dağıtılır
// Zaten dolu kuleleri atlar
// Oyuncunun manası bitince durur
```

### 14.4 Input Action Map Yapısı

**Player Map:**
| Action | Keyboard | Gamepad |
|--------|----------|---------|
| Move | WASD / Arrows | Left Stick |
| Look | Mouse Delta | Right Stick |
| Attack | Left Click / Enter | X Button |
| Jump | Space | A Button |
| Sprint | Left Shift | L3 |
| Interact | E (Hold) | Y Button |
| Previous/Next | 1/2 | D-Pad Left/Right |

**Building Map:**
| Action | Keyboard |
|--------|----------|
| Build Toggle | B |
| Place | Left Click |
| Cancel | Right Click |
| Select Tower 1-9 | Numara tuşları |
| ToggleUpgradeMenu | (Tanımlanmış) |

**UI Map:** Standart navigasyon, submit, cancel, pointer

---

## 15. Save/Load Sistemi

### SaveManager.cs (Singleton - DontDestroyOnLoad)
**Dosya**: `Assets/meuthings/Scripts/Utils/SaveManager.cs`

PlayerPrefs kullanarak JSON serileştirme ile kayıt/yükleme.

**Kayıt Yapısı** (güncel — tüm kalıcı sistemler):
```csharp
GameSaveData
├── PlayerSaveData              (health, mana, gold, soul, level, xp + permanentBonus* alanları)
├── BuildingSaveData            (List<TowerSaveData>: towerDataName, gridPos, HP, mana, upgradeLevel, upgrades, isPassive)
├── PlayerAttackUpgradeSaveData (List<AttackTierEntry>: attackName → tier)
├── InventorySaveData           (List<ItemEntry>: itemName → count)          [bkz. 20.7]
├── TowerTypeUpgradeSaveData    (kule tipi başına unlock edilmiş upgrade'ler) [bkz. 20.6]
├── FusionUnlockSaveData        (unlock edilmiş fusion'lar)                   [bkz. 20.6]
├── PlayerSkillTreeSaveData     (unlock edilmiş node id'leri)                [bkz. 20.5]
└── timestamp
```

> **Yeni kalıcı sistem eklerken**: `GameSaveData`'ya alan + `SaveManager`'da serialize/deserialize ekle. `PlayerSaveData` artık `permanentBonusMaxHealth/Mana/DamageMultiplier/AttackSpeedMultiplier/MoveSpeed` alanlarını da tutar (skill tree `StatPerk` bonusları buradan geri yüklenir).

> **StatPerk load tuzağı**: `PlayerSkillTreeManager.UnlockNodeWithoutCost` yükleme sırasında `StatPerk` tipini **kasıtlı atlar** — `PlayerStats.LoadSaveData` zaten perm bonus'u geri yükler; tekrar uygulamak double-count yaratır. `AttackUnlock`/`AttackTierUpgrade` node'ları yine uygulanır.

**Public API:**
| Metod | Açıklama |
|-------|----------|
| `SaveGame()` | Tüm oyun durumunu kaydeder |
| `LoadGame()` | Kaydı yükler |
| `DeleteSave()` | Kaydı siler |
| `HasSaveData()` | Kayıt var mı? |

**SaveGame Akışı:**
```
1. PlayerStats.GetSaveData() → PlayerSaveData
2. FindObjectsByType<Tower>() → Her tower.GetSaveData() → TowerSaveData listesi
3. PlayerAttackUpgradeManager.GetSaveData() → attackName/tier listesi
4. JsonUtility.ToJson() → JSON string
5. PlayerPrefs.SetString(SAVE_KEY, json)
```

**LoadGame Akışı:**
```
1. PlayerPrefs.GetString(SAVE_KEY) → JSON
2. JsonUtility.FromJson<GameSaveData>() → Deserialize
3. PlayerStats.LoadSaveData() → Oyuncu durumunu yükle
4. Mevcut kuleleri Destroy et
5. Her TowerSaveData için:
   → Resources.Load<TowerData>(name) ile TowerData bul
   → Instantiate + Initialize + LoadSaveData
   → GridSystem.PlaceTower + SpatialGrid.RegisterTower
6. PlayerAttackUpgradeManager.LoadSaveData() → Tier'ları yükle
```

**TowerSaveData.cs:**
```csharp
[System.Serializable]
public class TowerSaveData
{
    public string towerDataName;
    public Vector2Int gridPosition;
    public float currentHP;
    public float currentMana;
    public int upgradeLevel;
    public List<string> appliedUpgradeNames;
    public bool isPassive;
}
```

> **DİKKAT**: Kule yüklemesi `Resources.Load<TowerData>()` kullanır. TowerData asset'leri `Resources/TowerData/` klasöründe olmalı.

---

## 16. Yardımcı Scriptler

### 16.1 BillboardSprite.cs
**Dosya**: `Assets/meuthings/Scripts/BillboardSprite.cs`

Sprite'ı her zaman kameraya döndürür. `LateUpdate()` içinde `transform.rotation = camera.rotation`.

### 16.2 AdvancedBillboard.cs
**Dosya**: `Assets/meuthings/Scripts/Utils/AdvancedBillboard.cs`

İki mod destekler:
- **CameraForward**: Kameranın baktığı yöne paralel döner (düz)
- **LookAtCamera**: Kameranın pozisyonuna bakar (perspektif)

Eksen kilitleme desteği: lockX, lockY, lockZ

### 16.3 CharacterPush.cs
**Dosya**: `Assets/meuthings/Scripts/CharacterPush.cs`

`[RequireComponent(typeof(CharacterController))]`

CharacterController ile Rigidbody objelerini itmek için. `OnControllerColliderHit` callback'ini kullanır.

### 16.4 ProjectileVisual.cs
**Dosya**: `Assets/meuthings/Scripts/Building/ProjectileVisual.cs`

Basit Lerp tabanlı mermi hareketi. `Initialize(start, target, travelTime)` ile başlatılır. Smoothstep opsiyonel. Hedefe ulaşınca `Destroy(gameObject)`.

### 16.5 DummyProjectile.cs
**Dosya**: `Assets/meuthings/Scripts/Combat/Attacks/DummyProjectile.cs`

Basit `MoveTowards` mermi. Hedefe ulaşınca pool'a döner. Enemy ranged saldırıları için kullanılır.

### 16.6 AutoSceneSetup.cs (Editor Only)
**Dosya**: `Assets/meuthings/Scripts/Utils/AutoSceneSetup.cs`

`[InitializeOnLoad]` ile editör yüklendiğinde çalışır. Sahnede `ObjectPool` objesi yoksa otomatik oluşturur.

### 16.7 PerformanceStats.cs
**Dosya**: `Assets/meuthings/Scripts/Utils/PerformanceStats.cs`

FPS, bellek kullanımı ve donanım bilgilerini ekranda gösterir. `OnGUI()` kullanır.

### 16.8 BuildingTestInput.cs
**Dosya**: `Assets/meuthings/Scripts/Building/BuildingTestInput.cs`

Test scripti. B ile build mode, 1-9 ile kule seçimi.

### 16.9 PlayerAttackUpgradeTester.cs
**Dosya**: `Assets/meuthings/Scripts/Combat/PlayerAttackUpgradeTester.cs`

Test scripti. T/Y/U/I tuşları ile upgrade test eder. P tuşu ile mevcut stats'ı loglar.

---

## 17. Yeni İçerik Ekleme Rehberi

### 17.1 Yeni Oyuncu Saldırı Tipi Ekleme

**Adım 1**: AttackData subclass oluştur (ScriptableObject)
```csharp
[CreateAssetMenu(menuName = "Attacks/My New Attack")]
public class MyAttackData : AttackData
{
    [Header("My Attack Settings")]
    public float mySpecialValue;
    public GameObject myEffectPrefab;
}
```

**Adım 2**: AttackBehaviour subclass oluştur (MonoBehaviour)
```csharp
public class MyAttackBehaviour : AttackBehaviour
{
    private MyAttackData _data;

    public void SetData(MyAttackData data)
    {
        _data = data;
        _attackData = data; // Base class reference
    }

    protected override void TryAttack()
    {
        float range = GetEffectiveRange();      // Upgrade dahil
        Transform target = FindNearestEnemy(range);
        if (target == null) return;

        float damage = GetEffectiveDamage();     // Upgrade dahil

        // Saldırı mantığını uygula
        // ...

        currentCooldown = GetEffectiveCooldown(); // Upgrade dahil
    }
}
```

**Adım 3**: Factory oluştur
```csharp
public class MyAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<MyAttackBehaviour>();
        comp.SetData((MyAttackData)data);
        return comp;
    }
}
```

**Adım 4**: Factory'yi registry'e kaydet (`AttackFactoryRegistry.cs`)
```csharp
private static void RegisterDefaultFactories()
{
    // ... mevcut factory'ler ...
    Register<MyAttackData>(new MyAttackFactory());
}
```

> **UYARI**: Eğer yeni tip başka bir tipten türüyorsa (ör: MyAttackData : ProjectileAttackData), derived tipi ÖNCEki satıra ekle!

**Adım 5**: ScriptableObject asset oluştur
- Unity'de `Assets > Create > Attacks > My New Attack`
- Değerleri doldur, visualPrefab ata

**Adım 6**: Test et
- PlayerAttackManager'a runtime'da `AddAttack(myAttackData)` ile ekle

### 17.2 Yeni Düşman Tipi Ekleme

1. `Assets > Create > Enemy > Enemy Data` ile EnemyData oluştur
2. Stats, behavior type, attack type, ödülleri ayarla
3. Enemy component'lı prefab oluştur
4. EnemySpawner'ın `enemyTypes` dizisine ekle

### 17.3 Yeni Kule Tipi Ekleme

1. `Assets > Create > Building > Tower Data` ile TowerData oluştur
2. HP, mana, yerleştirme maliyeti ayarla
3. `Assets > Create > Building > Tower Projectile Attack` ile saldırı verisi oluştur
4. TowerData'nın `attacks` listesine ekle
5. Visual mesh ile prefab oluştur (Tower component'lı)
6. BuildingManager'ın `availableTowers` listesine ekle

### 17.4 Yeni Kule Upgrade Ekleme

1. `Assets > Create > Building > Tower Upgrade` ile TowerUpgradeData oluştur
2. Gereksinim, maliyet ve bonusları ayarla
3. TowerUpgradeManager'ın `_availableUpgrades` listesine ekle

### 17.5 Yeni Kule Fusion Kuralı Ekleme

1. `Assets > Create > Building > Tower Fusion` ile TowerFusionData oluştur
2. `tower1`, `tower2`, `resultTower` ata
3. BuildingManager'ın `fusionRules` listesine ekle

### 17.6 Yeni Kule Saldırı Tipi Ekleme

Eğer mevcut `TowerProjectileAttack` yetmiyorsa:

1. `TowerAttackData` subclass oluştur
2. `TowerAttackBehaviour` subclass oluştur
3. `Tower.ConfigureAttackBehaviours()` içinde yeni case ekle

---

## 18. Performans Kuralları

Projede 2000+ düşman ile çalışma hedefi var. Bu kuralları HER ZAMAN uygula:

### Kural 1: SpatialGrid Kullan
```csharp
// YANLIŞ ❌
Collider[] cols = Physics.OverlapSphere(pos, range, layerMask);

// DOĞRU ✅
List<Enemy> enemies = new List<Enemy>();
SpatialGrid.Instance.GetEnemiesInRadius(pos, range, enemies);
```

### Kural 2: Object Pool Kullan
```csharp
// YANLIŞ ❌
Instantiate(prefab, pos, rot);
Destroy(obj);

// DOĞRU ✅
SimpleObjectPool.Instance.SpawnFromPool(prefab, pos, rot);
SimpleObjectPool.Instance.ReturnToPool(obj);
```

### Kural 3: Kare Mesafe Karşılaştır
```csharp
// YANLIŞ ❌
float dist = Vector3.Distance(a, b);
if (dist < range) { }

// DOĞRU ✅
float distSqr = (a - b).sqrMagnitude;
if (distSqr < range * range) { }
```

### Kural 4: Throttled Update
```csharp
// YANLIŞ ❌ (Her frame pahalı işlem)
void Update() { CheckAllEnemies(); }

// DOĞRU ✅
private float _nextUpdate;
void Update()
{
    if (Time.time >= _nextUpdate)
    {
        _nextUpdate = Time.time + 0.1f; // 100ms
        CheckAllEnemies();
    }
}
```

### Kural 5: GC Allocation Kaçın
```csharp
// YANLIŞ ❌ (Her çağrıda new list)
List<Enemy> result = new List<Enemy>();

// DOĞRU ✅ (Reuse list)
private List<Enemy> _reusableList = new List<Enemy>();
void Query()
{
    _reusableList.Clear();
    SpatialGrid.Instance.GetEnemiesInRadius(pos, range, _reusableList);
}
```

### Kural 6: Debug.Log Sadece Editor'da
```csharp
#if UNITY_EDITOR
Debug.Log("Geliştirici mesajı");
#endif
```

---

## 19. Sık Yapılan Hatalar

### 1. Singleton Sırası
Manager'lar `Awake()` içinde init olur. Bir manager'ın `Awake()`'i diğerine bağımlıysa sıralama sorunu çıkar.
- **Çözüm**: `FindFirstObjectByType()` fallback kullan (CombatManager gibi)
- **Çözüm**: `[DefaultExecutionOrder]` attribute kullan

### 2. Pool Key Uyumsuzluğu
Pool `prefab.name` kullanır. Klonlanan objelere "(Clone)" eklenir.
- **Çözüm**: `GetPoolKey()` otomatik temizler ama obje adını değiştirmeyin

### 3. Grid Y Ekseni
Grid 2D'dir. `WorldToGrid()` Y eksenini yok sayar, `GridToWorld()` Y=0 döner.
- **Dikkat**: Kuleler her zaman Y=0'da yerleşir

### 4. Pasif Kule ve Smart Düşmanlar
Smart düşmanlar pasif kuleleri YOK SAYAR. Bu beklenen davranıştır.
- Pasif kulenin mana dolduğunda tekrar hedef olur

### 5. Input Map Çakışmaları
Building ve Player map'leri aynı anda aktif olmamalı.
- `StartBuilding()` Building map'i aktive eder
- `CancelBuilding()` Player map'e döner
- UI açıkken sol tık yanlış yere kule koyabilir → `EventSystem.IsPointerOverGameObject()` kontrolü var

### 6. Factory Registry Sırası
Derived tipler base tiplerden ÖNCE kayıt edilmeli.
- **YANLIŞ**: `Register<ProjectileAttackData>()` sonra `Register<ExplosiveProjectileData>()`
- **DOĞRU**: `Register<ExplosiveProjectileData>()` sonra `Register<ProjectileAttackData>()`

### 7. Türkçe Encoding
Bazı dosya/klasör adları Türkçe karakterler içerir (ör: ö, ü, ç, ı). UTF-8 encoding kullanın.

### 8. Enemy.OnEnemyDeath Static Event
Bu event STATIC'tir. Subscribe olurken `OnDisable`'da mutlaka unsubscribe et, yoksa memory leak olur.
```csharp
void OnEnable()  { Enemy.OnEnemyDeath += HandleEnemyDeath; }
void OnDisable() { Enemy.OnEnemyDeath -= HandleEnemyDeath; }
```

### 9. TowerDamageCoordinator Null Kontrolü
Tüm kule saldırıları `TowerDamageCoordinator.Instance != null` kontrolü yapar. Coordinator yoksa eski davranışa (coordinator'süz) fallback eder. Sahnede olması önerilir.

### 10. Resources.Load Kule Yükleme
SaveManager kule yüklerken `Resources.Load<TowerData>("TowerData/" + name)` kullanır. TowerData asset'leri `Assets/Resources/TowerData/` klasöründe olmalı.

---

## 20. Sonradan Eklenen Sistemler

> Bu bölüm, rehberin ilk 19 bölümü yazıldıktan sonra eklenen sistemleri kapsar. API imzaları koddan doğrulanmıştır; ince ayrıntı için ilgili dosyayı oku. Zorunlu pattern'ler `CLAUDE.md`/`AGENTS.md`'de.

### 20.1 GPU Düşman Sistemi

Ana düşman sistemi GPU-driven'dır. CPU `Enemy` MonoBehaviour legacy olarak durur (bölüm 11).

**Mimari:**
| Bileşen | Rol |
|---------|-----|
| `EnemyGPUManager` (Singleton, -80) | Compute dispatch + `AsyncGPUReadback`. 8192'ye kadar düşman. |
| `EnemyGPURenderer` | `DrawMeshInstancedIndirect` + `Texture2DArray` (her anim frame'i = 1 slice). |
| `EnemyProxy` (plain C#) | GPU düşmanının CPU handle'ı — pozisyon, HP, anim state. MonoBehaviour DEĞİL. |
| `EnemyObstacleProvider` | Engel buffer'ını her 0.5s'de yeniden kurar. |

**Kullanım:**
```csharp
EnemyProxy proxy = EnemyGPUManager.Instance.SpawnEnemy(data, position);
EnemyGPUManager.Instance.DespawnEnemy(proxy.gpuIndex);
proxy.TakeDamage(amount);                  // GPU buffer'a senkronize eder
proxy.ApplyKnockback(dir, force);          // NaN-guard'lı
proxy.SetSpeedMultiplier(0.5f);
proxy.Stun();                              // state = 3
EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, listBuffer); // List<EnemyProxy>
EnemyProxy nearest = EnemyGPUManager.Instance.GetNearestEnemy(pos, range);
EnemyGPUManager.Instance.ForceAggro(index);
```

**Kritik kurallar:**
- **Pozisyon GPU-authoritative** — CPU'dan pozisyon YAZILMAZ (stale-readback teleport bug'ı). `proxy.position` readback'ten async güncellenir; spawn frame'inde okuma (`proxy.spawnFrame` guard'ı).
- **HP**: `proxy.currentHP`'ye asla dokunma — `proxy.TakeDamage()` kullan (GPU'ya `ApplyDamage()` ile senkronize olur).
- **CPU→GPU mutasyonları** (`ApplyKnockback`, `ApplyDamage`, `SetSpeedMultiplier`, `SetState`, melee-switch `attackRange`) full-struct `SetData` yerine ayrı `_CommandBuffer`'a (`EnemyCommand`) yazılır; `ApplyCommands` kernel'i her frame başında işleyip slot'u sıfırlar. Yeni bir CPU→GPU alanı eklerken `_enemyDataCPU[idx]`+`SetData` KULLANMA → `EnemyCommand`'a alan ekle, `ApplyCommands`'te sentinel-gated SET/ADD yap.
- **Yeni düşman tipi**: `EnemyData` SO'yu `EnemyGPUManager._enemyTypes[]` inspector dizisine ekle → `BuildTextureArray()` tetiklenir.

**CPU-side attack dispatch**: Compute shader `state=2` (attacking) set eder. `AsyncGPUReadback` sonrası `EnemyGPUManager`, `proxy.data.attackType`'a (CPU-only) göre melee hasar veya ranged mermi (`EnemyProjectile`, pooled) dispatch eder. Aggro GPU-authoritative (`isAggroed` bayrağı); bulaşıcı aggro readback'te tespit edilir.

**Ölüm event'i**: `EnemyGPUManager.OnEnemyGPUDeath(EnemyProxy)` — static. `EnemyProxy.onDeath` callback'i de var (ödül dağıtımı için).

---

### 20.2 GameStateManager (Oyun Durumu)

**Dosya**: `GameStateManager.cs` (Singleton, -200). Profil tabanlı merkezi state yönetimi.

```csharp
public enum GameState { FreeRoam, Ritual_Preparation, Ritual_Wave, Ritual_Complete, Paused }
GameStateManager.Instance.ChangeState(GameState.Ritual_Wave);
GameStateManager.Instance.ReturnToPreviousState();  // Pause/Unpause için
bool active = GameStateManager.Instance.IsRitualActive;
public static event Action<GameState, GameState> OnGameStateChanged; // (old, new), profil UYGULANDIKTAN sonra
```

Her state bir `GameStateProfile` tutar (movement/building/attacks/spawnerPaused/timeScale). `ApplyProfile` ilgili sistemlere yansıtır:

| State | Movement | Building | Attacks | Spawner | TimeScale |
|-------|----------|----------|---------|---------|-----------|
| FreeRoam | ✅ | ✅ | ✅ | Aktif | 1.0 |
| Ritual_Preparation | ✅ | ✅ | ❌ | Duraklı | 1.0 |
| Ritual_Wave | ❌ | ❌ | ❌ | Duraklı | 1.0 |
| Ritual_Complete | ✅ | ❌ | ❌ | Duraklı | 1.0 |
| Paused | ❌ | ❌ | ❌ | Duraklı | 0.0 |

> **Ters boolean**: Build sistemi `SetBuildingLocked(!buildingEnabled)` ile kilitlenir. Yeni state = 1) `GameState` enum'una ekle 2) `InitializeProfiles()`'a profil ekle.

---

### 20.3 Interaction Sistemi

Oyuncunun E tuşuyla etkileşebildiği objeler `IInteractable` implemente eder; `PlayerInteractor` (Singleton, -50) tek noktadan dispatch eder.

```csharp
public interface IInteractable {
    float InteractRange { get; }
    string PromptText { get; }
    bool CanInteract();
    void Interact();                       // Tap / Press
    bool SupportsHold => false;            // default
    void InteractHold() { }                // Hold — her frame
}
PlayerInteractor.Register(interactable);   // static
PlayerInteractor.Unregister(interactable); // static
```

**Input (Player Map)**: `InteractPress` (Press, E — anlık), `InteractHold` (Hold, E — sürekli), `InteractTap` (Tap, E — rezerve). `PlayerInteractor` action'ları `Awake`'de `FindAction()` ile bağlar (OnEnable Start'tan önce gelir). Hold akışı: `performed` → her frame `InteractHold()` → `canceled` → `StopHold()`.

**Örnek uygulayıcılar**: `TowerInteractable` (Hold = mana transfer 4/tick@0.2s, Press = pasif kuleyi aktifleştir; `Tower.Initialize()`'de otomatik eklenir), `RitualNPC` (Hold = ayini başlat), `SkillTreeInteractable` / `PlayerSkillTreeInteractable` (Press = panel aç).

---

### 20.4 Ritual / WorldEvent (Ayin)

**Dosya**: `WorldEvent/RitualManager.cs` (Singleton). Dünya olayı: NPC spawn → oyuncu ayini başlatır → dalga tabanlı savaş.

```csharp
public enum RitualState {
    INACTIVE, NPC_SPAWNED, RITUAL_STARTING, PREPARATION,
    PLAYER_LOCKED, WAVE_ACTIVE, WAVE_COMPLETE, RITUAL_COMPLETE
}
RitualManager.Instance.StartRitual(npcPosition);
bool active = RitualManager.Instance.IsRitualActive;
```

- Sistem kontrolü (hareket/build/saldırı/spawner) `GameStateManager` profilleri üzerinden yapılır; `RitualManager` sadece ritual-spesifik mantığı (`ChangeState` state machine, dalga spawn, boundary) yönetir.
- **`RitualData`** (SO): `totalWaves`, `baseEnemiesPerWave`, ölçekleme (linear/polynomial/exponential), `preparationTime`, `npcMaxHP`, `boundaryRadius`, `CalculateEnemyCount(wave, gameTime)`, ödüller.
- **`RitualNPC`**: `static ActiveInstance`, `static event OnNPCDeath(RitualNPC)`, `IInteractable` (Hold). Ritual biterken/NPC destroy olurken `SetTargetable(false)` çağır.
- **`RitualBoundary`**: `Initialize(center, radius)` ile duvar prefab'larından sınır kurar, `Cleanup()`.
- **`RitualUI`**: announcement, hazırlık timer'ı, dalga bilgisi, tamamlanma paneli.

---

### 20.5 Skill Tree (Player + Tower)

**İki ayrı skill tree var** — component tipleri farklı, prefab'ları karıştırma.

**Oyuncu**: `PlayerSkillTreeManager` (Singleton). `PlayerSkillTreeData` SO (graf) + `PlayerPerkData` SO'ları.
```csharp
public static event Action<PlayerSkillNode> OnPlayerNodeUnlocked;
bool ok = mgr.UnlockNode(node);            // maliyet keser
mgr.UnlockNodeWithoutCost(node);           // load path (StatPerk atlanır — bkz. 15)
bool met = mgr.ArePrerequisitesMet(node);
bool aff = mgr.CanAffordNode(node);
```
Node tipleri: `StatPerk` (kalıcı stat bonusu — `PlayerStats.AddPermanentBonus`), `AttackUnlock`, `AttackTierUpgrade`. UI: `PlayerSkillTreeUI` + `PlayerSkillTreeNodeUI` (Tower'ın `SkillTreeNodeUI`'ından FARKLI prefab).

**Kule tipi**: `TowerSkillTreeData` SO + `SkillTreeUI`/`SkillTreeNodeUI` → tip bazlı upgrade unlock (20.6).

> Editör pencereleri: `Editor/PlayerSkillTreeEditorWindow.cs`, `Editor/SkillTreeEditorWindow.cs`.

---

### 20.6 Tower Type Upgrade & Fusion Unlock

Per-instance upgrade (bölüm 9) dışında iki **global unlock** sistemi:

**`TowerTypeUpgradeManager`** (Singleton) — bir kule TİPİ için upgrade'i açar (o tipteki tüm kulelere uygulanır):
```csharp
public static event Action<TowerData, TowerUpgradeData> OnTypeUpgradeUnlocked;
bool ok = mgr.UnlockUpgrade(towerType, upgrade);
mgr.ApplyTypeUpgradesToTower(tower);       // yeni kule spawn olunca çağrılır
bool unlocked = mgr.IsUpgradeUnlocked(type, upgrade);
```

**`FusionUnlockManager`** (Singleton) — fusion tarifini kullanılabilir yapar:
```csharp
public static event Action<TowerFusionData> OnFusionUnlocked;
mgr.UnlockFusion(fusion);
bool ok = mgr.IsFusionUnlocked(fusion);
```

Her ikisi de `LoadSaveData()` ile kaydfrom geri yüklenir (bkz. 15).

---

### 20.7 Items / Inventory

**`PlayerInventory`** (Singleton, -100):
```csharp
public static event Action<ItemData, int> OnItemChanged;  // (item, yeni count)
inv.AddItem(item, amount);
bool ok = inv.RemoveItem(item, amount);
bool has = inv.HasItem(item, amount);
int n = inv.GetItemCount(item);
Dictionary<ItemData,int> all = inv.GetAllItems();
```
- **`ItemData`** (SO): `itemName`, `icon`, `description`, `isStackable`, `maxStack`. **Save key = asset adı** (`Resources.Load<ItemData>("Items/{assetName}")`).
- **`LootTableData`** (SO): `LootEntry[]` (item, dropChance 0-1, min/maxAmount).
- **`EnemyLootDropper`**: düşman ölünce loot tablosunu roll eder → `WorldPickup` spawn.
- **`WorldPickup`**: `Setup(item, amount)` — yerdeki toplanabilir item.

---

### 20.8 Level Reward Sistemi

**`LevelRewardManager`** (Singleton). Level atlayınca ödül kartları sunar (roguelike seçim).
- `LevelRewardPoolData` (SO): ödül havuzu. `LevelRewardData` / `StatBuffRewardData` (SO): tekil ödüller.
- UI: `LevelRewardUI` (panel) + `LevelRewardCardUI` (kart; `Setup` metodu HUD slot pattern'i için referans örnektir).

---

### 20.9 SafeZone

**`SafeZone`**: trigger bölge; oyuncu içindeyken düşman spawn/aggro davranışını etkiler.
```csharp
public static event Action<bool> OnPlayerInSafeZone;
bool inside = zone.IsPlayerInside;
bool test = zone.IsInsideZone(worldPos);
```
**`SafeZoneEnemyRepeller`**: bölge içine giren düşmanları iter.

---

### 20.10 Animasyon Sistemi (Sprite Sheet)

Unity Animator YOK. 1000+ düşman için merkezi sprite sheet sistemi.

- **`SpriteAnimationData`** (SO, menuName `Animation/Sprite Animation Data`): `SpriteAnimClip[]` — `clipName` (Idle/Walk/Attack/Death/Hit + MeleeWalk/MeleeAttack), `frames`, `frameRate`, `loop`, `directionCount` (1/2/4/8). `SpriteAnimationDataConfig` + "SO Oluştur" tercih et (elle düzenleme yerine).
- **GPU düşmanları**: animasyon `EnemyProxy` içinde tutulur (MonoBehaviour overhead yok), `EnemyGPUManager.TickProxyAnimation()` tick eder. Frame slice = `proxy.GetCurrentFrameSlice()` (`Texture2DArray` index'i).
- **MonoBehaviour entity'ler** (player, NPC): `SpriteAnimationEntity.PlayAnimation(clipName)`. `SpriteAnimationManager` (Singleton) `Register`/`Unregister` ile merkezi tick + LOD + frustum cull + billboard yapar.

**LOD tier'ları**: Near <625sqr (1.0x), Mid <2500 (0.5x), Far <5625 (0.25x), Frozen >5625 (0x), Culled (ekran dışı → atla).

---

### 20.11 HUD / UI

Runtime HUD event-driven; çoğu sahnede kurulu. Tüm UI `Assets/meuthings/Scripts/UI/` altında.

| Script | Dinlediği | Görev |
|--------|-----------|-------|
| `PlayerStatsHUD` | `OnHealthChanged/OnGoldChanged/OnSoulChanged/OnXPChanged` | Health bar, gold/soul/xp label |
| `ManaFlaskUI` | `OnManaChanged` | Mana matarası (sıvı `anchoredPosition.y` SmoothDamp) |
| `InventoryUI` / `InventorySlotUI` | `PlayerInventory.OnItemChanged` | Envanter grid'i |
| `TowerHotbarUI` / `TowerHotbarSlotUI` | `BuildingManager` index + mana | Kule hotbar'ı, affordability |
| `DamageNumber` / `DamageNumberManager` | `DamageNumberManager.Spawn(dmg,pos)` | Floating hasar yazıları (Singleton) |
| `LevelRewardUI` / `LevelRewardCardUI` | `LevelRewardManager` | Level ödül kartları |
| `SkillTreeUI`/`Node`, `PlayerSkillTreeUI`/`Node` | ilgili manager | İki ayrı skill tree paneli |
| `SkillTreeBezierLine` / `RuntimePanelActivator` / `UISpriteAnimator` | — | Yardımcı UI |

> **Panel-on-same-GO Awake tuzağı**: `Awake`'de `panel.SetActive(false)` ÇAĞIRMA — GO inactive başlarsa `SetActive(true)` Awake'i tetikler, tekrar false yapar → panel açılmaz. Paneli inspector'da kapalı bırak, Awake'de sadece listener kur.

---

### 20.12 Diğer Yardımcılar

- **`ProjectileManager` / `IProjectileTick`**: Mermileri merkezi tek `Update` döngüsünde tick eder (per-projectile MonoBehaviour.Update yerine — GC/overhead azaltır).
- **`DamageNumberManager`** (Singleton): `DamageNumberManager.Spawn(damage, worldPos)` — `EnemyProxy.TakeDamage` içinden çağrılır.

---

### 20.13 Totem Füzyon Sistemi (Faz 1-9)

Totem stack füzyonu: 3 taban totem (Kartal/Kurt/Umay) üst üste yığılır (max 3 kat); taban kimliği belirler, üst küpler modifier katar, belirli diziler "yıldız kule" olur (10 yıldız). Tasarım gerçeği: `FUSION_DESIGN.md`. Faz zinciri ve mimari kararlar (Omurga #1-#27): `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`.

**Saf çekirdek — `Shaman.FusionCore` asmdef** (Unity'siz, NUnit EditMode testli — 140+ test):
- `StackResolver` — taban + üst küpler → kimlik (data-driven tablo).
- `ModifierMath` / `ModifierContribution` / `ResolvedModifiers` — üst küp katkıları + cap'ler (`ATTACK_SPEED_CAP`, `SLOW_CAP`, `MANA_REDUCTION_CAP`).
- `ProgressionState` — kilit durumunun TEK kaynağı (totem/kat izni/reçete; string anahtar).
- `SlowTable` / `DotTable` — kanal-anahtarlı süreli efektler (en güçlü kazanır, süre yenilenir, yığılmaz).
- `AkAnaPairing` / `AkAnaShieldState` / `SegmentMath` — Ak Ana duvarı (Faz 7).
- `OtukenDomeState` — Ötüken kubbesi HP/yıkım/respawn (Faz 8).
- `FusionTooltip` — stack okunurluk metni (Faz 9; uyanmamış yıldız `?`).

**Kule tarafı (MonoBehaviour):**
- `Tower.EffectiveData` çözülmüş kimliğin `TowerData`'sıdır; `Tower.Data` taban totem. HP/mana/attack/aura hep `EffectiveData`'dan.
- `Tower.ConfigureIdentityComponents` kimliğe göre component enable/disable eder: `TowerManaAura` (Umay), `AkAnaWallAnchor` (Ak Ana), `OtukenDome` (Ötüken) — hepsi `EffectiveData` veri alanıyla gate'li.
- Durumlu kimlikler `ITowerIdentityModifier` katkısı sunar (`TowerFrenzy` = Bozkurt, `TowerRitualBuff` = Kam) — `Tower`'a YAZMAZ, `Tower` kayıtlı katkıları çarpar.
- Kule attack tipleri oyuncu `AttackFactoryRegistry`'sini KULLANMAZ — `Tower.ConfigureAttackBehaviours` açık tip eşlemesiyle bağlar (tower/player sistemleri kasıtlı ayrı).

**Süreli efekt yazımı:** GPU düşmana slow yalnız `EnemySlowSystem.ApplySlow(proxy, SlowChannel, pct, dur)`, DoT yalnız `EnemyDotSystem.ApplyDot(proxy, DotChannel, dps, dur)`. İkisi de kanal-anahtarlı ve GPU-only.

**Progression/kilit köprüsü:** `FusionUnlockManager` (Singleton) — `ProgressionState`'i sarar, `ResolveStack`/`PreviewStack` tek doğruluk kaynağı, save/load + event yayar.

---

## Ek: Tüm Script Dosyaları Listesi

> **NOT**: Aşağıdaki tablo çekirdek combat/building/enemy(legacy) dosyalarını listeler. Sonradan eklenen sistem dosyaları (GPU enemy, state, ritual, skill tree, items, safezone, animasyon, HUD) tablonun **altındaki ek listede** ve **bölüm 20**'de.

| # | Dosya | Satır | Açıklama |
|---|-------|-------|----------|
| 1 | Player/PlayerStats.cs | Singleton | Oyuncu runtime durumu |
| 2 | Player/PlayerData.cs | SO | Oyuncu base değerleri |
| 3 | Combat/CombatManager.cs | Singleton | Global savaş ayarları |
| 4 | Combat/PlayerAttackManager.cs | Singleton | Saldırı yöneticisi |
| 5 | Combat/PlayerAttackUpgradeManager.cs | Singleton | Tier upgrade yöneticisi |
| 6 | Combat/PlayerAttackUpgradeTester.cs | Test | Upgrade test aracı |
| 7 | Combat/Attacks/AttackData.cs | Abstract SO | Saldırı base verisi |
| 8 | Combat/Attacks/AttackBehaviour.cs | Abstract MB | Saldırı base davranışı |
| 9 | Combat/Attacks/AttackFactory.cs | Interface+9 class | Factory implementasyonları |
| 10 | Combat/Attacks/AttackFactoryRegistry.cs | Static | Factory registry |
| 11 | Combat/Attacks/ProjectileAttackData.cs | SO | Mermi verisi |
| 12 | Combat/Attacks/ProjectileAttackBehaviour.cs | MB | Mermi davranışı |
| 13 | Combat/Attacks/ArcProjectileController.cs | MB | Eğri mermi hareketi |
| 14 | Combat/Attacks/OrbitingAttackBehaviour.cs | MB | Orbit davranışı |
| 15 | Combat/Attacks/OrbitingAttackData.cs | SO | Orbit verisi |
| 16 | Combat/Attacks/OrbDamageDealer.cs | MB | Orb hasar verici |
| 17 | Combat/Attacks/AreaDenialAttackBehaviour.cs | MB | Alan kontrol davranışı |
| 18 | Combat/Attacks/AreaDenialAttackData.cs | SO | Alan kontrol verisi |
| 19 | Combat/Attacks/Explosive/ExplosiveProjectileBehaviour.cs | MB | Patlayıcı mermi |
| 20 | Combat/Attacks/Explosive/ExplosiveProjectileData.cs | SO | Patlayıcı verisi |
| 21 | Combat/Attacks/Nova/NovaAttackBehaviour.cs | MB | Nova davranışı |
| 22 | Combat/Attacks/Nova/NovaAttackData.cs | SO | Nova verisi |
| 23 | Combat/Attacks/Nova/NovaPulseController.cs | MB | Pulse kontrolü |
| 24 | Combat/Attacks/Chain/ChainAttackBehaviour.cs | MB | Zincir davranışı |
| 25 | Combat/Attacks/Chain/ChainAttackData.cs | SO | Zincir verisi |
| 26 | Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs | MB | Pasif AoE davranışı |
| 27 | Combat/Attacks/PassiveAoE/PassiveAoEAttackData.cs | SO | Pasif AoE verisi |
| 28 | Combat/Attacks/Spread/SpreadAttackBehaviour.cs | MB | Spread davranışı |
| 29 | Combat/Attacks/Spread/SpreadAttackData.cs | SO | Spread verisi |
| 30 | Combat/Attacks/BounceProjectile/BounceProjectileBehaviour.cs | MB | Seken mermi davranışı |
| 31 | Combat/Attacks/BounceProjectile/BounceProjectileData.cs | SO | Seken mermi verisi |
| 32 | Combat/Attacks/PlayerAttackUpgradeData.cs | SO | Saldırı upgrade verisi |
| 33 | Combat/Attacks/DummyProjectile.cs | MB | Basit mermi |
| 34 | Building/BuildingManager.cs | Singleton | Kule yerleştirme |
| 35 | Building/Tower.cs | MB | Kule runtime |
| 36 | Building/GridSystem.cs | Singleton | Grid yönetimi |
| 37 | Building/GridCell.cs | Data | Grid hücresi |
| 38 | Building/TowerData.cs | SO | Kule verisi |
| 39 | Building/TowerFusionData.cs | SO | Fusion kuralları |
| 40 | Building/TowerUpgradeData.cs | SO | Kule upgrade verisi |
| 41 | Building/TowerUpgradeManager.cs | Singleton | Upgrade UI yönetimi |
| 42 | Building/TowerUpgradeButton.cs | UI | Upgrade butonu |
| 43 | Building/TowerSaveData.cs | Data | Kule kayıt verisi |
| 44 | Building/TowerDamageCoordinator.cs | Singleton | Hasar koordinatörü |
| 45 | Building/ShamanManaTransfer.cs | MB | Mana transfer |
| 46 | Building/ProjectileVisual.cs | MB | Lerp mermi görseli |
| 47 | Building/BuildingTestInput.cs | Test | Yapı test inputu |
| 48 | Building/Attacks/TowerAttackBehaviour.cs | Abstract MB | Kule saldırı base |
| 49 | Building/Attacks/TowerAttackData.cs | Abstract SO | Kule saldırı base verisi |
| 50 | Building/Attacks/TowerProjectileData.cs | SO | Kule mermi verisi |
| 51 | Building/Attacks/TowerProjectileAttack.cs | MB | Kule mermi saldırısı |
| 52 | Enemy/Enemy.cs | MB | Düşman runtime |
| 53 | Enemy/EnemySpawner.cs | Singleton | Düşman spawn |
| 54 | Enemy/EnemyData.cs | SO | Düşman verisi |
| 55 | Utils/SpatialGrid.cs | Singleton | Uzamsal grid |
| 56 | Utils/SimpleObjectPool.cs | Singleton | Obje havuzu |
| 57 | Utils/SaveManager.cs | Singleton | Kayıt sistemi |
| 58 | Utils/AdvancedBillboard.cs | MB | Gelişmiş billboard |
| 59 | Utils/AutoSceneSetup.cs | Editor | Otomatik sahne kurulum |
| 60 | Utils/PerformanceStats.cs | MB | FPS gösterici |
| 61 | IsometricCharacterController.cs | MB | Karakter hareket |
| 62 | IsometricCameraFollow.cs | MB | Kamera takip |
| 63 | BillboardSprite.cs | MB | Basit billboard |
| 64 | CharacterPush.cs | MB | Fizik itme |

### Sonradan Eklenen Dosyalar (bölüm 20)

| Dosya | Tip | Açıklama |
|-------|-----|----------|
| GameStateManager.cs | Singleton | Merkezi oyun durumu (-200) |
| Enemy/EnemyGPUManager.cs | Singleton | GPU compute dispatch + readback (-80) |
| Enemy/EnemyGPURenderer.cs | MB | DrawMeshInstancedIndirect |
| Enemy/EnemyProxy.cs | Plain C# | GPU düşman CPU handle |
| Enemy/EnemyObstacleProvider.cs | MB | Engel buffer yenileme |
| Enemy/EnemyProjectile.cs | MB | Ranged düşman mermisi (pooled) |
| Enemy/EnemyManager.cs | Singleton | CPU Enemy merkezi tick (-80) |
| Animation/SpriteAnimationData.cs | SO | Anim klip tanımları |
| Animation/SpriteAnimationDataConfig.cs | SO | Anim SO üretici config |
| Animation/SpriteAnimationEntity.cs | MB | Per-entity anim (player/NPC) |
| Animation/SpriteAnimationManager.cs | Singleton | Merkezi anim tick/LOD/billboard |
| Player/PlayerInteractor.cs | Singleton | IInteractable dispatch (-50) |
| Player/IInteractable.cs | Interface | Etkileşim sözleşmesi |
| Player/PlayerSkillTreeManager.cs | Singleton | Oyuncu skill tree |
| Player/PlayerSkillTreeData.cs / PlayerPerkData.cs | SO | Skill tree grafiği + perk |
| Player/LevelRewardManager.cs | Singleton | Level ödül sistemi |
| Player/LevelRewardData.cs / LevelRewardPoolData.cs / StatBuffRewardData.cs | SO | Ödül verileri |
| Building/TowerInteractable.cs | MB | Kule etkileşimi |
| Building/TowerTypeUpgradeManager.cs | Singleton | Kule tipi upgrade unlock |
| Building/FusionUnlockManager.cs | Singleton | Fusion unlock |
| Building/TowerSkillTreeData.cs | SO | Kule tip-upgrade grafiği |
| Building/TowerTypeUpgradeSaveData.cs / FusionUnlockSaveData.cs | Data | Kayıt verileri |
| Combat/ProjectileManager.cs | Singleton | Merkezi projectile tick |
| Combat/IProjectileTick.cs | Interface | Projectile tick sözleşmesi |
| Items/PlayerInventory.cs | Singleton | Envanter (-100) |
| Items/ItemData.cs / LootTableData.cs | SO | Item + loot tablosu |
| Items/InventorySaveData.cs | Data | Envanter kaydı |
| Items/EnemyLootDropper.cs / WorldPickup.cs | MB | Loot drop + yer item'ı |
| SafeZone/SafeZone.cs / SafeZoneEnemyRepeller.cs | MB | Güvenli bölge |
| WorldEvent/RitualManager.cs | Singleton | Ayin yöneticisi |
| WorldEvent/RitualData.cs | SO | Ayin ayarları |
| WorldEvent/RitualNPC.cs / RitualBoundary.cs / RitualUI.cs | MB | Ayin NPC/sınır/UI |
| WorldEvent/SkillTreeInteractable.cs / PlayerSkillTreeInteractable.cs | MB | Skill tree etkileşimleri |
| UI/PlayerStatsHUD.cs / ManaFlaskUI.cs | MB | HUD stats + mana matarası |
| UI/InventoryUI.cs / InventorySlotUI.cs | MB | Envanter UI |
| UI/TowerHotbarUI.cs / TowerHotbarSlotUI.cs | MB | Kule hotbar UI |
| UI/DamageNumber.cs / DamageNumberManager.cs | MB/Singleton | Floating hasar yazıları |
| UI/LevelRewardUI.cs / LevelRewardCardUI.cs | MB | Level ödül UI |
| UI/SkillTreeUI.cs / SkillTreeNodeUI.cs | MB | Kule tipi skill tree UI |
| UI/PlayerSkillTreeUI.cs / PlayerSkillTreeNodeUI.cs | MB | Oyuncu skill tree UI |
| UI/SkillTreeBezierLine.cs / RuntimePanelActivator.cs / UISpriteAnimator.cs | MB | Yardımcı UI |
| Editor/SkillTreeEditorWindow.cs / PlayerSkillTreeEditorWindow.cs | Editor | Skill tree editörleri |

**Kısaltmalar**: SO = ScriptableObject, MB = MonoBehaviour
