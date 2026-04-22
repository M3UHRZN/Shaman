# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# Shaman - Unity Game Project

**Engine**: Unity 6000.3.9f1 (URP) | **Language**: C# | **Input**: New Input System (`ShamanInput.inputactions`)

Isometric action game with tower defense mechanics, mana economy, and Ritual world event system.

**Tooling notes:**
- UnityMCP server is integrated — prefer `manage_script`, `manage_scene`, `read_console`, `manage_scriptable_object` over raw file edits for Unity-aware operations.
- After `create_script` / `manage_script`, always poll `read_console` to confirm compile succeeded before using the new types.

---

## Claude Instructions

### Before writing code:
- Read the target file first — understand existing patterns before modifying
- Check `ARCHITECTURE_ISSUES.md` for known problems
- Follow naming: `_camelCase` private fields, `PascalCase` public, `UPPER_SNAKE_CASE` constants
- Turkish comments throughout codebase — maintain this style

### Mandatory patterns:
- AoE/proximity queries (GPU enemies) → `EnemyGPUManager.Instance.GetEnemiesInRadius()` returns `List<EnemyProxy>`
- AoE/proximity queries (CPU enemies / towers) → `SpatialGrid.Instance.GetEnemiesInRadius()` (never `Physics.OverlapSphere`)
- Damage to GPU enemy → `proxy.TakeDamage(amount)` (never direct HP manipulation)
- Knockback to GPU enemy → `proxy.ApplyKnockback(direction, force)`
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
- Do NOT access `Enemy` MonoBehaviour for GPU enemies — use `EnemyProxy` instead

---

## Directory Structure

```
Assets/meuthings/Scripts/
├── Animation/           # SpriteAnimationData, SpriteAnimationDataConfig (asset builder),
│                        # SpriteAnimationEntity, SpriteAnimationManager
├── Player/              # PlayerStats.cs, PlayerData.cs, PlayerInteractor.cs, IInteractable.cs
│                        # PlayerSkillTreeData, PlayerSkillTreeManager, PlayerPerkData
│                        # LevelRewardManager, LevelRewardData, LevelRewardPoolData, StatBuffRewardData
├── Combat/              # CombatManager, PlayerAttackManager, PlayerAttackUpgradeManager,
│                        # PlayerAttackUpgradeTester, ProjectileManager, IProjectileTick
│   └── Attacks/         # AttackBehaviour, AttackData, AttackFactory, AttackFactoryRegistry
│                        # ProjectileAttackBehaviour/Data, ArcProjectileController, DummyProjectile
│                        # OrbDamageDealer, OrbitingAttackBehaviour/Data, AreaDenialAttackBehaviour/Data
│                        # PlayerAttackUpgradeData, Nova/, Explosive/, Spread/, Chain/,
│                        # PassiveAoE/, BounceProjectile/
├── Building/            # BuildingManager, BuildingTestInput, Tower, TowerData, TowerInteractable
│                        # GridSystem, GridCell, ProjectileVisual
│                        # TowerUpgradeManager/Data/Button, TowerTypeUpgradeManager,
│                        # TowerSkillTreeData, TowerFusionData, FusionUnlockManager,
│                        # TowerDamageCoordinator
│                        # *SaveData.cs: TowerSaveData, TowerTypeUpgradeSaveData, FusionUnlockSaveData
│   └── Attacks/         # TowerAttackBehaviour/Data, TowerProjectileAttack, TowerProjectileData
├── Enemy/               # Enemy.cs (CPU), EnemyData.cs, EnemySpawner.cs, EnemyManager.cs
│                        # EnemyGPUManager, EnemyGPURenderer, EnemyProxy, EnemyObstacleProvider
│                        # EnemyProjectile (ranged enemy mermisi)
├── Items/               # ItemData, LootTableData, PlayerInventory, WorldPickup, EnemyLootDropper,
│                        # InventorySaveData
├── SafeZone/            # SafeZone.cs, SafeZoneEnemyRepeller.cs
├── WorldEvent/          # RitualManager, RitualNPC, RitualBoundary, RitualUI, RitualData,
│                        # SkillTreeInteractable, PlayerSkillTreeInteractable
├── UI/                  # SkillTreeUI, SkillTreeNodeUI, SkillTreeBezierLine
│                        # PlayerSkillTreeUI, PlayerSkillTreeNodeUI
│                        # LevelRewardUI, LevelRewardCardUI
│                        # DamageNumberManager, DamageNumber, RuntimePanelActivator
├── Editor/              # SkillTreeEditorWindow, PlayerSkillTreeEditorWindow
└── Utils/               # SpatialGrid, SimpleObjectPool, SaveManager, PerformanceStats,
                         # AdvancedBillboard, AutoSceneSetup (editor)
# Scripts/ kök dosyaları:
GameStateManager.cs          # Execution order: -200
IsometricCharacterController.cs
IsometricCameraFollow.cs
BillboardSprite.cs
CharacterPush.cs
```

---

## GPU Enemy System

The main enemy system is GPU-driven. CPU-based `Enemy` MonoBehaviour still exists for legacy use but GPU enemies are the primary path.

**Architecture:**
- `EnemyGPUManager` — Singleton (-80). Compute shader dispatch, per-frame movement/AI, spawn/despawn free-list, AsyncGPUReadback. Manages up to 8192 enemies.
- `EnemyGPURenderer` — DrawMeshInstancedIndirect, single draw call for all enemies. Uses `Texture2DArray` (one slice per animation frame).
- `EnemyProxy` — Plain C# class (not MonoBehaviour). CPU-side lightweight handle per GPU enemy. Holds position (updated from readback), HP, animation state, and callbacks.
- `EnemyManager` — Singleton (-80). Central tick manager for CPU-based `Enemy` MonoBehaviours.
- `EnemyObstacleProvider` — Registers scene objects (towers, SafeZone, RitualNPC, walls) to `EnemyGPUManager`'s obstacle buffer every 0.5s.

**Spawn / despawn:**
```csharp
EnemyProxy proxy = EnemyGPUManager.Instance.SpawnEnemy(data, position);
EnemyGPUManager.Instance.DespawnEnemy(proxy.gpuIndex);
EnemyGPUManager.Instance.DespawnAll();
```

**Damage / effects:**
```csharp
proxy.TakeDamage(amount);            // reduces HP, triggers death if ≤ 0
proxy.ApplyKnockback(dir, force);    // adds to GPU knockbackVelocity
proxy.SetSpeedMultiplier(0.5f);      // slow effect
proxy.Stun();                        // state = 3
```

**AoE query:**
```csharp
var results = new List<EnemyProxy>();
EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, results);
// results contains all living proxies within radius + proxy.hitRadius
```

**Targeting (tower → nearest enemy):**
```csharp
EnemyProxy nearest = EnemyGPUManager.Instance.GetNearestEnemy(towerPos, range);
```

**`EnemyGPUData` struct** (CPU↔GPU mirror via ComputeBuffer):
- Fields: `position`, `velocity`, `separationForce`, `avoidanceForce`, `knockbackVelocity`, `speed`, `currentHP/maxHP`, `attackRange`, `attackSpeed`, `separationRadius`, `separationStrength`, `lastAttackTime`, `state` (0=dead, 1=moving, 2=attacking, 3=stunned), `targetType` (0=none, 1=player, 2=tower, 3=npc), `enemyTypeIndex`, `towerDetectionRange`, `speedMultiplier`, `behaviorType` (0=PlayerOnly, 1=Smart), `groundYOffset`

**`EnemyData` enums:**
- `EnemyBehaviorType`: `PlayerOnly` (sadece oyuncuya gider), `Smart` (kule varsa kuleye gider) — GPU'ya `behaviorType` uint olarak yazılır
- `EnemyAttackType`: `Melee`, `Ranged`, `Both` — **sadece CPU tarafında** (`proxy.data.attackType`), GPU struct'ında YOK. Ranged saldırı mantığı CPU'da EnemyGPUManager readback döngüsünde işlenir.

**CPU-side attack dispatch**: Compute shader `state=2` (attacking) yazar. `AsyncGPUReadback` tamamlandığında `EnemyGPUManager` her proxy'nin `state==2` ve `attackType`'ına bakarak hasar uygular ya da mermi fırlatır. Yeni saldırı tipi eklerken bu readback callback'ine ekle.

**Ranged → Melee mode switch** (EnemyData fields):
- `meleeSwitchHPPercent` (0–1): Can bu yüzdenin altına düşünce `attackType` → `Melee` ve GPU `attackRange` → `meleeAttackRange`. `0` = geçiş yok.
- `meleeAttackRange`: Geçiş sonrası menzil.
- `rangedProjectilePrefab` + `rangedProjectileSpeed`: SimpleObjectPool'da kayıtlı mermi. `EnemyProjectile` komponentine sahip olmalı; `PlayerStats`'a çarptığında hasar uygular ve havuza döner.
- `flipXInvert`: Sprite varsayılan olarak sola bakıyorsa true yap — flipX mantığı tersine çevrilir.
- `visualScale`: Instance başına görsel ölçek (prefab child scale yerine).

**Obstacle buffer** is rebuilt by `EnemyObstacleProvider` — add new obstacle sources there, not in `EnemyGPUManager` directly.

---

## Animation System

`SpriteAnimationData` (ScriptableObject, menuName: "Animation/Sprite Animation Data") holds `SpriteAnimClip[]` structs.

`SpriteAnimClip` fields: `clipName` (Idle/Walk/Attack/Death/Hit), `frames`, `frameRate`, `loop`, `directionCount` (1/2/4/8). `FramesPerDirection = frames.Length / directionCount`.

For GPU enemies, animation is ticked inside `EnemyGPUManager.TickProxyAnimation()` — no separate MonoBehaviour needed. Frame slice = `proxy.GetCurrentFrameSlice()` indexes into the flat `Texture2DArray`.

For MonoBehaviour entities (player, NPC), use `SpriteAnimationEntity.PlayAnimation(clipName)`.

---

## Singletons & Execution Order

| Order | Singleton |
|-------|-----------|
| -200 | `GameStateManager` |
| -100 | `PlayerStats`, `CombatManager`, `GridSystem`, `SpatialGrid`, `SimpleObjectPool`, `PlayerInventory` |
| -80  | `EnemyGPUManager`, `EnemyManager` |
| -50  | `BuildingManager`, `PlayerInteractor` |
| 0    | `EnemySpawner`, `TowerDamageCoordinator`, `TowerUpgradeManager`, `PlayerAttackUpgradeManager`, `RitualManager`, `TowerTypeUpgradeManager`, `FusionUnlockManager`, `DamageNumberManager`, `LevelRewardManager`, `PlayerSkillTreeManager` |
| DDOL | `SaveManager` |

---

## Key Events

```csharp
PlayerStats:                OnHealthChanged, OnManaChanged, OnGoldChanged, OnSoulChanged,
                            OnLevelUp, OnXPChanged, OnPlayerDeath          // instance events
Tower:                      OnTowerDestroyed, OnTowerPassive               // static
Enemy (CPU):                OnEnemyDeath                                    // static
EnemyGPUManager (GPU):      OnEnemyGPUDeath(EnemyProxy)                    // static
GameStateManager:           OnGameStateChanged(oldState, newState)         // static
RitualNPC:                  OnNPCDeath(RitualNPC)                          // static
PlayerAttackUpgradeManager: OnAttackUpgraded(attackName, newTier)          // static
TowerUpgradeManager:        OnTowerUpgraded(Tower, TowerUpgradeData),
                            OnTowerSelected(Tower)                          // static
TowerTypeUpgradeManager:    OnTypeUpgradeUnlocked(TowerData, TowerUpgradeData) // static
FusionUnlockManager:        OnFusionUnlocked(TowerFusionData)              // static
SafeZone:                   OnPlayerInSafeZone(bool)                        // static
PlayerInventory:            OnItemChanged(ItemData, int)                    // static
PlayerSkillTreeManager:     OnPlayerNodeUnlocked(PlayerSkillNode)           // static
LevelRewardManager:         (none — fires via callback to LevelRewardUI)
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
| GPU Enemies | `EnemyGPUManager.cs`, `EnemyGPURenderer.cs`, `EnemyProxy.cs`, `EnemyObstacleProvider.cs`, `EnemyProjectile.cs` |
| CPU Enemies | `Enemy.cs`, `EnemyData.cs`, `EnemySpawner.cs`, `EnemyManager.cs` |
| Animation | `SpriteAnimationData.cs`, `SpriteAnimationDataConfig.cs`, `SpriteAnimationEntity.cs`, `SpriteAnimationManager.cs` |
| Items | `ItemData.cs`, `LootTableData.cs`, `PlayerInventory.cs`, `WorldPickup.cs`, `EnemyLootDropper.cs` |
| Safe Zone | `SafeZone.cs`, `SafeZoneEnemyRepeller.cs` |
| Tower Skill Tree UI | `SkillTreeUI.cs`, `SkillTreeNodeUI.cs`, `SkillTreeBezierLine.cs`, `SkillTreeInteractable.cs` |
| Player Skill Tree | `PlayerSkillTreeManager.cs`, `PlayerSkillTreeData.cs`, `PlayerPerkData.cs`, `PlayerSkillTreeUI.cs`, `PlayerSkillTreeNodeUI.cs`, `PlayerSkillTreeInteractable.cs` |
| Level-Up Rewards | `LevelRewardManager.cs`, `LevelRewardData.cs`, `LevelRewardPoolData.cs`, `StatBuffRewardData.cs`, `LevelRewardUI.cs`, `LevelRewardCardUI.cs` |
| World Events | `RitualManager.cs`, `RitualData.cs`, `RitualNPC.cs`, `RitualBoundary.cs`, `RitualUI.cs` |
| Input | `ShamanInput.inputactions`, `IsometricCharacterController.cs` |
| Save/Load | `SaveManager.cs`, `PlayerSaveData.cs`, `TowerSaveData.cs` |
| UI | `DamageNumberManager.cs`, `DamageNumber.cs` |
| Utilities | `SpatialGrid.cs`, `SimpleObjectPool.cs`, `AdvancedBillboard.cs`, `PerformanceStats.cs` |
| Billboard/Camera | `BillboardSprite.cs`, `AdvancedBillboard.cs`, `IsometricCameraFollow.cs` |

---

## Common Gotchas

1. **Singleton init order**: `GameStateManager` at -200, core systems at -100, GPU/CPU enemy managers at -80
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
15. **GPU enemy readback**: `EnemyProxy.position` is updated asynchronously from `AsyncGPUReadback` — do NOT read it the same frame as spawn (race condition guarded by `proxy.spawnFrame`)
16. **GPU enemy HP**: Never manipulate `proxy.currentHP` directly — always call `proxy.TakeDamage()` which syncs to GPU buffer via `EnemyGPUManager.ApplyDamage()`
17. **EnemyGPUManager dispatch**: Uses `_bufferHighWaterMark` (not `_activeCount`) to dispatch compute kernels — sparse index support after despawn
18. **Texture2DArray slices**: Each slice = one animation frame (not one sprite sheet). `proxy.GetCurrentFrameSlice()` computes: baseSlice + clipOffset + direction * fpd + frameIndex
19. **EnemyObstacleProvider**: Obstacle list rebuilt every 0.5s by polling — no event-driven update. Add new obstacle categories in `RebuildObstacleList()`, not in `EnemyGPUManager`
20. **behaviorType vs attackType**: `behaviorType` (GPU struct field) controls *movement targeting* in the compute shader. `attackType` (EnemyData field, CPU-only) controls *what kind of attack* the enemy performs — it is NOT sent to GPU. New enemy behavior variants that only differ in attack style (e.g. Melee vs Ranged) still share the same GPU movement kernels.
21. **New enemy type registration**: Add the `EnemyData` SO to `EnemyGPUManager._enemyTypes[]` inspector array — this triggers `BuildTextureArray()` to include its sprites in the `Texture2DArray`.
22. **EnemyProjectile pooling**: Ranged düşman mermileri `SimpleObjectPool` üzerinden spawn edilir — prefab pool listesine eklenmeli ve `IPoolable` implement etmeli. Havuz anahtarı `prefab.name`.
23. **SpriteAnimationDataConfig**: `SpriteAnimationData` SO'larını el ile düzenlemek yerine Config SO'sunu doldurup "SO Oluştur" ile üret (menuName: `Animation/Sprite Anim Config`).
24. **AutoSceneSetup**: Editor'de sahne açıldığında `ObjectPool` GO'sunu otomatik oluşturur (`#if UNITY_EDITOR`). Runtime'da çalışmaz — playmode öncesi sahnede manuel kontrol gerekebilir.
25. **SaveManager kayıt kapsamı**: `GameSaveData` şu alt blokları kapsar — `PlayerSaveData`, `BuildingSaveData` (`List<TowerSaveData>`), `PlayerAttackUpgradeSaveData`, `InventorySaveData`, `TowerTypeUpgradeSaveData`, `FusionUnlockSaveData`, `PlayerSkillTreeSaveData`. Yeni kalıcı sistem eklerken buraya yeni alan + serialize/deserialize eklenmeli.
26. **StatPerk load path**: `PlayerSkillTreeManager.UnlockNodeWithoutCost` kasıtlı olarak `StatPerk` tipini `ApplyNode`'dan atlar — `PlayerStats.LoadSaveData` perm bonus toplamlarını zaten geri yükler, tekrar uygulamak double-count yaratır. `AttackUnlock` ve `AttackTierUpgrade` hâlâ uygulanır (tier guard varsa).
27. **PlayerSkillTreeNodeUI prefab**: Tower'ın `SkillTreeNodeUI` prefabını KULLANMA — component tipi farklı (`PlayerSkillTreeNodeUI` gerekiyor). Ayrı prefab oluştur.
28. **Panel-on-same-GO Awake tuzağı**: `PlayerSkillTreeUI` (ve benzer "panel hem GO hem referans" kalıpları) `Awake`'de `_skillTreePanel.SetActive(false)` ÇAĞIRMAMALI — GO inactive başlarsa `OpenSkillTree` içindeki `SetActive(true)` Awake'i tetikler, Awake de tekrar `SetActive(false)` yapar → panel açılmaz. Paneli inspector'da kapalı bırak, Awake'de sadece event/listener kurulumu yap.
29. **PlayerAttackUpgradeData save/load**: Yeni upgrade SO'ları `PlayerAttackUpgradeManager._availableUpgrades` inspector listesine MUTLAKA eklenmeli. `LoadSaveData` kayıttan gelen tier'ları `GetUpgradeData(attackName, tier)` ile çözümler — listede yoksa upgrade yüklenmez. Skill tree'deki `AttackTierUpgrade` node'un referans verdiği SO da bu listede olmak zorunda.

---

## Related Docs

- `ARCHITECTURE_ISSUES.md` — Known issues and solutions
- `CLAUDE_ATTACK_TYPES.md` — Attack type details and implementation reference
- `SCENE_SETUP_GUIDE.md` — Scene setup (Türkçe)
- `DEVELOPER_GUIDE.md` — Comprehensive developer guide
- `Claudework.md` — Tower & player attack upgrade system design plan
- `animationplan.md` — Animation system extension notes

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
├── AnimationData/    ← SpriteAnimationData SO'ları
├── FusionData/       ← TowerFusionData SO'ları
├── Items/            ← ItemData + LootTableData SO'ları (asset adı = save key)
├── Player/           ← PlayerData SO'ları
├── PlayerAttacks/    ← Player AttackData SO'ları
├── PlayerUpgrades/   ← PlayerAttackUpgradeData SO'ları
├── PlayerSkillTree/  ← PlayerSkillTreeData SO + PlayerPerkData SO'ları
├── LevelRewards/     ← LevelRewardPoolData SO + StatBuffRewardData SO'ları
├── TowerData/        ← TowerData SO'ları
├── TowerUpgrades/    ← TowerUpgradeData SO'ları
├── DOTweenSettings.asset
└── MainSkillTree.asset
```
