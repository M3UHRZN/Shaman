# Shaman - Unity Game Project

**Engine**: Unity (URP) | **Language**: C# | **Input**: New Input System (`ShamanInput.inputactions`)

Isometric action game with tower defense mechanics, mana economy, and Ritual world event system.

---

## Claude Instructions

### Before writing code:
- Read the target file first — understand existing patterns before modifying
- Check `ARCHITECTURE_ISSUES.md` for known problems
- Follow naming: `_camelCase` private fields, `PascalCase` public, `UPPER_SNAKE_CASE` constants
- Turkish comments throughout codebase — maintain this style

### Mandatory patterns:
- AoE/proximity queries → `SpatialGrid.Instance.GetEnemiesInRadius()` (never `Physics.OverlapSphere`)
- VFX/projectile spawning → `SimpleObjectPool.Instance.SpawnFromPool()` (never `Instantiate`)
- New attacks → `AttackFactory.CreateAttack(data, gameObject)` + register in `AttackFactoryRegistry`
- Always unsubscribe static events in `OnDestroy`/`OnDisable`
- Throttle expensive Update logic with `_nextLogicUpdateTime` pattern
- Use `sqrMagnitude` for distance comparisons (not `Vector3.Distance`)

### GameStateManager integration:
- Movement/Building/Attack systems use **reverse booleans**: `SetBuildingLocked(!enabled)`
- New state: 1) Add to `GameState` enum 2) Add profile in `InitializeProfiles()`

### Forbidden:
- Do NOT add new Singleton without checking execution order (see table below)
- Do NOT use `Physics.OverlapSphere`, `FindObjectOfType`, or `SendMessage`
- Do NOT `Instantiate` pooled objects (enemies, projectiles, VFX)

---

## Directory Structure

```
Assets/meuthings/Scripts/
├── Player/              # PlayerStats.cs, PlayerData.cs, PlayerInteractor.cs, IInteractable.cs
├── Combat/              # CombatManager, AttackBehaviour, AttackData
│   └── Attacks/         # Nova/, Explosive/, Spread/, Chain/, PassiveAoE/, BounceProjectile/
├── Building/            # BuildingManager, Tower, GridSystem, TowerUpgradeManager, TowerInteractable.cs
│   └── Attacks/         # TowerProjectileAttack.cs, TowerAttackBehaviour.cs
├── Enemy/               # Enemy.cs, EnemyData.cs, EnemySpawner.cs
├── Items/               # ItemData.cs, LootTableData.cs, PlayerInventory.cs, WorldPickup.cs, EnemyLootDropper.cs
├── SafeZone/            # SafeZone.cs, SafeZoneEnemyRepeller.cs
├── WorldEvent/          # RitualManager, RitualNPC, RitualBoundary, RitualUI, RitualData, SkillTreeInteractable.cs
├── UI/                  # SkillTreeUI.cs, SkillTreeNodeUI.cs, SkillTreeBezierLine.cs
└── Utils/               # SpatialGrid, SimpleObjectPool, SaveManager, PerformanceStats
GameStateManager.cs      # Execution order: -200
IsometricCharacterController.cs
```

---

## Singletons & Execution Order

| Order | Singleton |
|-------|-----------|
| -200 | `GameStateManager` |
| -100 | `PlayerStats`, `CombatManager`, `GridSystem`, `SpatialGrid`, `SimpleObjectPool`, `PlayerInventory` |
| -50 | `BuildingManager`, `PlayerInteractor` |
| 0 | `EnemySpawner`, `TowerDamageCoordinator`, `TowerUpgradeManager`, `PlayerAttackUpgradeManager`, `RitualManager`, `TowerTypeUpgradeManager`, `FusionUnlockManager` |
| DDOL | `SaveManager` |

---

## Key Events

```csharp
PlayerStats:              OnHealthChanged, OnManaChanged, OnGoldChanged, OnSoulChanged, OnLevelUp, OnPlayerDeath
Tower:                    OnTowerDestroyed, OnTowerPassive
Enemy:                    OnEnemyDeath
GameStateManager:         OnGameStateChanged(oldState, newState)
RitualNPC:                OnNPCDeath (static)
PlayerAttackUpgradeManager: OnAttackUpgraded(attackName, newTier)
TowerTypeUpgradeManager:  OnTypeUpgradeUnlocked(TowerData, TowerUpgradeData)
SafeZone:                 OnPlayerInSafeZone(bool) (static)
PlayerInventory:          OnItemChanged(ItemData, int)
```

---

## Game States

| State | Movement | Building | Attacks | Spawner | TimeScale |
|-------|----------|----------|---------|---------|-----------|
| FreeRoam | ✅ | ✅ | ✅ | Active | 1.0 |
| Ritual_Preparation | ✅ | ✅ | ❌ | Paused | 1.0 |
| Ritual_Wave | ❌ | ❌ | ❌ | Paused | 1.0 |
| Ritual_Complete | ✅ | ❌ | ❌ | Paused | 1.0 |
| Paused | ❌ | ❌ | ❌ | Paused | 0.0 |

---

## Key Files

| System | Files |
|--------|-------|
| Game State | `GameStateManager.cs` |
| Player | `PlayerStats.cs`, `PlayerData.cs` |
| Interaction | `PlayerInteractor.cs`, `IInteractable.cs` |
| Combat | `CombatManager.cs`, `AttackBehaviour.cs`, `AttackData.cs`, `PlayerAttackManager.cs` |
| Attack Factory | `AttackFactory.cs`, `AttackFactoryRegistry.cs` |
| Attack Upgrades | `PlayerAttackUpgradeManager.cs`, `PlayerAttackUpgradeData.cs` |
| Building | `BuildingManager.cs`, `Tower.cs`, `TowerData.cs`, `GridSystem.cs`, `TowerInteractable.cs` |
| Tower Upgrades | `TowerUpgradeManager.cs`, `TowerUpgradeData.cs`, `TowerUpgradeButton.cs` |
| Tower Type Upgrades | `TowerTypeUpgradeManager.cs`, `TowerSkillTreeData.cs`, `FusionUnlockManager.cs` |
| Tower Targeting | `TowerDamageCoordinator.cs` |
| Enemies | `Enemy.cs`, `EnemyData.cs`, `EnemySpawner.cs` |
| Items | `ItemData.cs`, `LootTableData.cs`, `PlayerInventory.cs`, `WorldPickup.cs`, `EnemyLootDropper.cs` |
| Safe Zone | `SafeZone.cs`, `SafeZoneEnemyRepeller.cs` |
| Skill Tree UI | `SkillTreeUI.cs`, `SkillTreeNodeUI.cs`, `SkillTreeBezierLine.cs`, `SkillTreeInteractable.cs` |
| World Events | `RitualManager.cs`, `RitualData.cs`, `RitualNPC.cs`, `RitualBoundary.cs`, `RitualUI.cs` |
| Input | `ShamanInput.inputactions`, `IsometricCharacterController.cs` |
| Save/Load | `SaveManager.cs`, `PlayerSaveData.cs`, `TowerSaveData.cs` |
| Utilities | `SpatialGrid.cs`, `SimpleObjectPool.cs` |

---

## Common Gotchas

1. **Singleton init order**: `GameStateManager` at -200, core systems at -100
2. **Object pool key**: Uses `prefab.name` — cloned prefabs must keep original name
3. **Grid Y**: World Y is ignored; towers place at grid Y=0
4. **RitualNPC.ActiveInstance**: Call `SetTargetable(false)` when ritual ends or NPC destroyed
5. **Static events**: Always unsubscribe in `OnDisable`/`OnDestroy` (see `ARCHITECTURE_ISSUES.md`)
6. **GameStateManager booleans**: `SetBuildingLocked(!enabled)` — reversed logic
7. **Input map conflicts**: Building and Player maps share inputs; manage map activation carefully
8. **Tower mana**: Tüm mana değerleri tam sayı — `AddMana()` Mathf.Floor, `TryUseMana()` Mathf.Ceil kullanır
9. **TowerInteractable**: `Tower.Initialize()` içinde otomatik eklenir — prefab'a manuel ekleme gerekmez
10. **IInteractable.SupportsHold**: Default `false` — Hold desteği için `true` override et
11. **PlayerInteractor actions**: `Awake`'de `FindAction()` çağır — `OnEnable` Start'tan önce gelir
12. **DontDestroyOnLoad**: `transform.SetParent(null)` çağır, sonra `DontDestroyOnLoad(gameObject)`
13. **ItemData save key**: `Resources.Load<ItemData>("Items/{asset_adı}")` — asset adı = save key
14. **TowerUpgradeData boşa gidenler**: `enableSlowEffect`, `enableChainLightning`, `visualEffects` henüz implement edilmedi

---

## Related Docs

- `ARCHITECTURE_ISSUES.md` — Known issues and solutions
- `CLAUDE_ATTACK_TYPES.md` — Attack type details and implementation reference
- `SCENE_SETUP_GUIDE.md` — Scene setup (Türkçe)
- `DEVELOPER_GUIDE.md` — Comprehensive developer guide

---

## Input Actions (Player Map)

| Action | Interaction | Tuş | Kullanım |
|--------|-------------|-----|---------|
| `InteractPress` | Press | E | Anlık etkileşim (kule aktifleştirme, skill tree) |
| `InteractHold` | Hold | E | Sürekli basılı tutma (mana transfer, ayin başlatma) |
| `InteractTap` | Tap | E | (Rezerve — şu an kullanılmıyor) |

## Interaction Sistemi

- **`IInteractable`**: `InteractRange`, `PromptText`, `CanInteract()`, `Interact()`, `SupportsHold`, `InteractHold()`
- **`PlayerInteractor`**: Tüm interact objeleri `Register`/`Unregister` ile kaydolur. Tek prompt, tek dispatch noktası.
- **Hold flow**: `performed` → `_isHolding = true` → her frame `InteractHold()` → `canceled` → `StopHold()`
- **`TowerInteractable`**: Hold = mana transfer (4/tick, 0.2s), Press = pasif kuleyi aktifleştir

## Resources Klasör Yapısı

```
Assets/Resources/
├── Items/         ← ItemData SO'ları (asset adı = save key)
├── TowerData/     ← TowerData SO'ları
├── TowerUpgrades/ ← TowerUpgradeData SO'ları
├── FusionData/    ← TowerFusionData SO'ları
├── Player/        ← PlayerData SO'ları
└── MainSkillTree.asset
```

## Current Focus

<!-- Bu bölümü aktif geliştirme sırasında güncel tutun -->
- Branch: `meu`
- Recent: Interaction system (Hold/Press/Tap), Tower mana (tam sayı), TowerUpgrade pipeline fix
