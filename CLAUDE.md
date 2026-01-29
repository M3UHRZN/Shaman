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
└── OrbitingAttackData

AttackBehaviour (abstract MonoBehaviour)
├── ProjectileAttackBehaviour
└── OrbitingAttackBehaviour
```

Attack behaviors are dynamically attached to entities at runtime based on their data configuration.

### Building/Tower System (`Assets/meuthings/Scripts/Building/`)

**GridSystem.cs** - 2D grid for tower placement
- World-to-grid coordinate conversion
- Cell occupancy tracking

**BuildingManager.cs** - Tower placement UI and logic
- Ghost preview system
- Range-based placement (player must be within `buildRange`)
- Tower fusion system
- Mana cost validation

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

### New Attack Type
1. Extend `AttackData` (ScriptableObject) for data
2. Extend `AttackBehaviour` (MonoBehaviour) for logic
3. Register in `Tower.ConfigureAttackBehaviours()` for tower attacks
4. Register in `PlayerAttackManager` for player attacks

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
| Combat | `CombatManager.cs`, `AttackBehaviour.cs`, `AttackData.cs` |
| Building | `BuildingManager.cs`, `Tower.cs`, `TowerData.cs`, `GridSystem.cs` |
| Enemies | `Enemy.cs`, `EnemyData.cs`, `EnemySpawner.cs` |
| Input | `ShamanInput.inputactions`, `IsometricCharacterController.cs` |
| Utilities | `SpatialGrid.cs`, `SimpleObjectPool.cs` |
