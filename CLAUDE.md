# Shaman - Unity Game Project

## Project Overview

**Shaman** is a Unity-based isometric action game with tower defense mechanics. Players control a Shaman character who can place and manage towers using mana, fight enemies, and survive waves of attacks. The game features a mana-based economy where towers require mana to operate and become passive when depleted.

**Engine**: Unity (Universal Render Pipeline)
**Language**: C#
**Input System**: Unity's New Input System (`ShamanInput.inputactions`)

---

## Directory Structure

```
Assets/
├── meuthings/Scripts/        # Main game scripts
│   ├── Player/               # Player stats and data
│   ├── Combat/               # Combat system and attacks
│   │   └── Attacks/          # Attack behaviors and data
│   ├── Building/             # Tower and grid system
│   │   └── Attacks/          # Tower-specific attack behaviors
│   ├── Enemy/                # Enemy AI and spawning
│   └── Utils/                # Utilities (pooling, spatial grid)
├── Plugins/Demigiant/        # DOTween animation library
├── Settings/                 # URP render pipeline settings
├── Scenes/                   # Game scenes
└── Thirdparty/               # Third-party assets
```

---

## Architecture Patterns

### Singleton Pattern
Most manager classes use the Singleton pattern with `Instance` property:
- `PlayerStats.Instance`
- `CombatManager.Instance`
- `BuildingManager.Instance`
- `GridSystem.Instance`
- `SpatialGrid.Instance`
- `SimpleObjectPool.Instance`
- `EnemySpawner.Instance`

### ScriptableObject Data Pattern
Game data is separated from behavior using ScriptableObjects:
- `PlayerData` - Player base stats (health, mana, XP scaling)
- `EnemyData` - Enemy configuration (behavior type, damage, rewards)
- `TowerData` - Tower configuration (HP, mana, attacks)
- `TowerFusionData` - Tower combination rules
- `AttackData` - Base attack configuration (abstract)
- `ProjectileAttackData` / `TowerProjectileData` - Projectile-specific data

### Event-Driven Communication
Uses C# events for loose coupling:
```csharp
// PlayerStats events
OnHealthChanged, OnManaChanged, OnGoldChanged, OnSoulChanged, OnLevelUp, OnXPChanged, OnPlayerDeath

// Entity events
Enemy.OnEnemyDeath
Tower.OnTowerDestroyed, Tower.OnTowerPassive
```

### Object Pooling
`SimpleObjectPool` manages reusable GameObjects (enemies, projectiles) to reduce GC pressure.

### Spatial Partitioning
`SpatialGrid` provides O(1) proximity queries for 1000+ enemies, replacing expensive `Physics.OverlapSphere` calls.

---

## Core Systems

### Player System (`Assets/meuthings/Scripts/Player/`)

**PlayerStats.cs** - Runtime player state (Singleton)
- Health/Mana with automatic regeneration
- Gold/Soul currencies
- XP and leveling system
- Save/Load support via `PlayerSaveData`

**PlayerData.cs** - ScriptableObject for base values
- Create via: `Assets > Create > Shaman > Player Data`

### Combat System (`Assets/meuthings/Scripts/Combat/`)

**CombatManager.cs** - Global combat settings
- Default enemy layer configuration
- Tag validation settings

**Attack System Architecture**:
```
AttackData (abstract ScriptableObject)
├── ProjectileAttackData
├── OrbitingAttackData
└── AreaDenialAttackData (NEW: Fire Patch, Poison Pool, Ice Spikes)

AttackBehaviour (abstract MonoBehaviour)
├── ProjectileAttackBehaviour
├── OrbitingAttackBehaviour
└── AreaDenialAttackBehaviour (NEW)
```

Attack behaviors are dynamically attached to entities at runtime based on their data configuration.

**Player Attack System** (`PlayerAttackManager.cs`):
- Global upgrade system with damage/cooldown/range multipliers
- Special effects: Pierce, Splash, Chain
- Global bonuses apply to ALL active attacks
- `GetEffectiveDamage()`, `GetEffectiveCooldown()`, `GetEffectiveRange()` methods for upgrade integration

**Area Denial Attack** (`AreaDenialAttackBehaviour.cs`):
- 3 spawn patterns: Random, Circle, Line
- SpatialGrid-optimized damage (2000+ enemies)
- Object pooling for VFX
- Throttled tick damage (0.2s intervals)

### Building/Tower System (`Assets/meuthings/Scripts/Building/`)

**GridSystem.cs** - 2D grid for tower placement
- World-to-grid coordinate conversion
- Cell occupancy tracking

**BuildingManager.cs** - Tower placement UI and logic
- Ghost preview system
- Range-based placement (player must be within `buildRange`)
- Tower fusion system with **upgrade transfer** (fused towers preserve upgrades)
- Mana cost validation
- `SpawnTowerWithUpgrades()` method for fusion upgrade transfer

**Tower.cs** - Individual tower runtime behavior
- HP and Mana management
- Passive mode (runs out of mana, disappears after 30s)
- Dynamic attack behavior configuration
- Shaman interaction for mana refill

**TowerFusionData.cs** - Defines tower combination rules
- Order-independent matching (Fire+Ice = Ice+Fire)

### Enemy System (`Assets/meuthings/Scripts/Enemy/`)

**Enemy.cs** - Enemy runtime behavior
- Two behavior types: `PlayerOnly`, `Smart`
- Three attack types: `Melee`, `Ranged`, `Both`
- Optimized movement with throttled logic updates
- Spatial grid integration for boid-like separation
- Object pool integration

**EnemySpawner.cs** - Wave-based or continuous spawning
- Three scaling types: `Linear`, `Polynomial`, `Exponential`
- Random spawn within map bounds

**EnemyData.cs** - ScriptableObject configuration
- Create via: `Assets > Create > Enemy > Enemy Data`

### Utilities (`Assets/meuthings/Scripts/Utils/`)

**SpatialGrid.cs** - Spatial partitioning for proximity queries
- Cell-based enemy/tower tracking
- `GetNearestEnemy()`, `GetNeighbors()`, `GetNearestTower()`

**SimpleObjectPool.cs** - Generic object pooling
- Prefab pre-warming support
- `SpawnFromPool()`, `ReturnToPool()`

---

## Input System

Uses Unity's New Input System with `ShamanInput.inputactions`.

### Action Maps

**Player Map**:
| Action | Keyboard/Mouse | Gamepad |
|--------|---------------|---------|
| Move | WASD / Arrows | Left Stick |
| Look | Mouse Delta | Right Stick |
| Attack | Left Click / Enter | X Button |
| Jump | Space | A Button |
| Sprint | Left Shift | L3 |
| Interact | E (Hold) | Y Button |
| Previous/Next | 1/2 | D-Pad Left/Right |

**Building Map**:
| Action | Keyboard/Mouse |
|--------|---------------|
| Build Toggle | B |
| Place | Left Click |
| Cancel | Right Click |
| Select Tower 1-9 | Number Keys |

**UI Map**: Standard navigation, submit, cancel, pointer actions

### Control Schemes
- Keyboard & Mouse
- Gamepad
- Touch
- Joystick
- XR

---

## Code Conventions

### Naming
- Private fields: `_camelCase` with underscore prefix
- Public properties: `PascalCase`
- Constants: `UPPER_SNAKE_CASE` (e.g., `LOGIC_UPDATE_INTERVAL`)
- ScriptableObjects menu paths: `"Category/Name"`

### Documentation
- Turkish comments throughout the codebase
- XML documentation on public methods
- `[Tooltip]` attributes on serialized fields

### Performance Patterns
```csharp
// Throttled updates (common pattern)
private float _nextLogicUpdateTime;
private const float LOGIC_UPDATE_INTERVAL = 0.1f;

private void Update() {
    if (Time.time >= _nextLogicUpdateTime) {
        _nextLogicUpdateTime = Time.time + LOGIC_UPDATE_INTERVAL;
        // Expensive logic here
    }
}

// Squared distance comparisons (avoid sqrt)
float distSqr = (a - b).sqrMagnitude;
if (distSqr < range * range) { ... }
```

### Component Architecture
- `[RequireComponent]` for mandatory dependencies
- Dynamic component addition: `gameObject.AddComponent<T>()`
- Behavior attachment from data: See `Tower.ConfigureAttackBehaviours()`

---

## Creating New Content

### New Enemy Type
1. Create EnemyData: `Assets > Create > Enemy > Enemy Data`
2. Configure stats, behavior type, rewards
3. Assign prefab with `Enemy` component
4. Add to `EnemySpawner.enemyTypes` array

### New Tower Type
1. Create TowerData: `Assets > Create > Building > Tower Data`
2. Configure HP, mana, placement cost
3. Add `TowerAttackData` assets to the `attacks` list
4. Create prefab with visual mesh
5. Add to `BuildingManager.availableTowers` list

### New Tower Fusion
1. Create TowerFusionData: `Assets > Create > Building > Tower Fusion`
2. Set `tower1`, `tower2`, and `resultTower`
3. Add to `BuildingManager.fusionRules` list

### New Player Attack Type
1. Extend `AttackData` (ScriptableObject) for data
2. Extend `AttackBehaviour` (MonoBehaviour) for logic
3. Add case to `PlayerAttackManager.AddAttack()`:
   ```csharp
   else if (data is YourAttackData yourData)
   {
       var comp = gameObject.AddComponent<YourAttackBehaviour>();
       comp.SetData(yourData);
       newBehaviour = comp;
   }
   ```
4. Use `GetEffectiveDamage()`, `GetEffectiveCooldown()`, `GetEffectiveRange()` for upgrade support
5. Use `SpatialGrid.Instance.GetEnemiesInRadius()` instead of `Physics.OverlapSphere`
6. Use `SimpleObjectPool` for all VFX spawning

**Example: Area Denial Attack**
- Data: `AreaDenialAttackData.cs` with spawn patterns (Random/Circle/Line)
- Behaviour: `AreaDenialAttackBehaviour.cs` with pattern burst logic
- Registration: Added to `PlayerAttackManager.AddAttack()` case statement
- Performance: SpatialGrid for damage, throttled ticks, pooled VFX

---

## Build Configuration

### Render Pipeline
- Mobile: `Mobile_RPAsset.asset` + `Mobile_Renderer.asset`
- PC: `PC_RPAsset.asset` + `PC_Renderer.asset`

### Layer Setup
- Ensure "Enemy" layer exists (checked by `CombatManager`)
- Ground layer for building placement raycasts
- Obstacle layer for enemy pathfinding

---

## Testing Workflow

1. **Play Mode**: Enter Play mode in Unity Editor
2. **Tower Placement**: Press B to enter build mode, click to place
3. **Enemy Testing**: Configure `EnemySpawner` wave settings
4. **Performance Profiling**: Use Unity Profiler, check `SpatialGrid` cell visualization

---

## Common Gotchas

1. **Singleton Initialization Order**: Managers use `FindFirstObjectByType()` as fallback; ensure single instances in scene
2. **Object Pool Key**: Pool uses `prefab.name` as key; cloned prefabs must maintain name
3. **Grid Position**: World Y is ignored; towers place at grid Y=0
4. **Passive Towers**: Smart enemies ignore passive towers; ensure mana management
5. **Input Map Conflicts**: Building and Player maps share some inputs; maps must be managed correctly
6. **Turkish Encoding**: Some comments use Turkish; ensure UTF-8 encoding

---

## Dependencies

- **DOTween** (`Assets/Plugins/Demigiant/DOTween/`) - Animation tweening library
- **Unity Input System** - New input system package
- **Unity AI Navigation** - NavMesh for potential pathfinding
- **Gridbox Prototype Materials** - Placeholder visuals

---

## Key File References

| System | Primary Files |
|--------|--------------|
| Player | `PlayerStats.cs`, `PlayerData.cs` |
| Combat | `CombatManager.cs`, `AttackBehaviour.cs`, `AttackData.cs`, `PlayerAttackManager.cs` |
| Player Attacks | `ProjectileAttackBehaviour.cs`, `OrbitingAttackBehaviour.cs`, `AreaDenialAttackBehaviour.cs` |
| Building | `BuildingManager.cs`, `Tower.cs`, `TowerData.cs`, `GridSystem.cs` |
| Enemies | `Enemy.cs`, `EnemyData.cs`, `EnemySpawner.cs` |
| Input | `ShamanInput.inputactions`, `IsometricCharacterController.cs` |
| Utilities | `SpatialGrid.cs`, `SimpleObjectPool.cs` |

---

## Recent Implementations (2024)

### ✅ Area Denial Attack System
**Status**: Completed and tested

**Files**:
- `Assets/meuthings/Scripts/Combat/Attacks/AreaDenialAttackData.cs` - ScriptableObject config
- `Assets/meuthings/Scripts/Combat/Attacks/AreaDenialAttackBehaviour.cs` - Behaviour implementation

**Features**:
- 3 spawn patterns:
  - **Random**: Continuous random patches around player
  - **Circle**: Ring formation around player (instant spawn)
  - **Line**: Forward line (0.2s delayed spawn for visual effect)
- DangerPatch system with duration, tick damage, radius
- SpatialGrid optimization for 2000+ enemies
- Object pooling for VFX (visual + spawn effects)
- Pattern burst logic with `ClearAllPatches()` / `SpawnPatternBurst()`

**Key Implementation Details**:
```csharp
// Line pattern spawning (fixed in latest version)
float startOffset = _data.patchRadius * 3f; // Start ahead of player
float distance = startOffset + (index * _data.patchRadius * 2.2f);
// Delayed spawn with coroutine (0.2s between patches)
yield return new WaitForSeconds(0.2f);
```

**Performance**:
- Throttled tick updates (0.2s minimum)
- SpatialGrid for damage queries (not Physics.OverlapSphere)
- Pooled visuals with auto-return (2s delay)

---

### ✅ Player Attack Global Upgrade System
**Status**: Implemented in `PlayerAttackManager.cs`

**Features**:
- Global damage multiplier (affects ALL attacks)
- Global cooldown multiplier (attack speed)
- Global range bonus
- Global projectile count bonus
- Special effects: Pierce, Splash, Chain

**Properties**:
```csharp
public float GlobalDamageMultiplier => _globalDamageMultiplier;
public float GlobalCooldownMultiplier => _globalCooldownMultiplier;
public float GlobalRangeBonus => _globalRangeBonus;
public int GlobalProjectileBonus => _globalProjectileBonus;

// Special effects
public bool HasPierce => _hasPierce;
public int PierceCount => _pierceCount;
public bool HasSplash => _hasSplash;
public float SplashRadius => _splashRadius;
public bool HasChain => _hasChain;
public int ChainCount => _chainCount;
```

**Integration**:
All `AttackBehaviour` subclasses use:
- `GetEffectiveDamage()` - Base damage × global multiplier
- `GetEffectiveCooldown()` - Base cooldown × global multiplier
- `GetEffectiveRange()` - Base range + global bonus
- `GetEffectiveProjectileCount()` - Base count + global bonus

**Example Usage**:
```csharp
// In ProjectileAttackBehaviour.cs
protected override void TryAttack()
{
    float effectiveRange = GetEffectiveRange(); // Upgrade bonus applied
    Transform target = FindNearestEnemy(effectiveRange);

    // ...

    currentCooldown = GetEffectiveCooldown(); // Upgrade multiplier applied
}
```

---

### ✅ Tower Fusion Upgrade Transfer
**Status**: Implemented in `BuildingManager.cs`

**Feature**: When towers are fused, upgrades from the consumed tower are preserved and transferred to the fusion result.

**Implementation**:
```csharp
// In PlaceTower() method
Tower existingTower = GridSystem.Instance.GetTower(gridPos);

if (existingTower != null)
{
    TowerData fusionResult = GetFusionResult(existingTower.Data, _selectedTower);
    if (fusionResult != null)
    {
        // Eski tower'ın upgrade'lerini sakla
        var upgradesToTransfer = existingTower.GetAppliedUpgrades();

        GridSystem.Instance.RemoveTower(gridPos);
        Destroy(existingTower.gameObject);

        // Yeni tower'ı spawn et ve upgrade'leri transfer et
        Tower newTower = SpawnTowerWithUpgrades(fusionResult, gridPos, upgradesToTransfer);
    }
}
```

**New Method**:
```csharp
private Tower SpawnTowerWithUpgrades(TowerData data, Vector2Int gridPos, List<TowerUpgradeData> upgradesToTransfer)
{
    // Spawn tower
    // Initialize
    // Apply each upgrade
    // Return tower
}
```

**Benefit**: Players don't lose upgrade investments when fusing towers.

---

### 🔜 Next: New Player Attack Types (Phase 2.5)

**Planned Attacks** (see `CLAUDE_ATTACK_TYPES.md` for details):
1. ⭐ **Explosive Projectile** - Projectile + splash explosion + knockback
2. ⭐ **Multi-Shot Spread** - Fan/Shotgun spread patterns
3. ⭐ **Nova Attack** - Periodic AoE pulse around player
4. **Chain/Bounce Attack** - Chain lightning, bouncing fireball, plague spread
5. **Passive AoE** - Burning aura, Frost field, Electric field

**Performance Requirements**:
- 2000+ enemies support
- SpatialGrid for all proximity queries
- Object pooling for all VFX
- Throttled updates (0.2s minimum tick rate)

**Reference File**: `C:\Users\metin\Documents\unity\Shaman\CLAUDE_ATTACK_TYPES.md`
