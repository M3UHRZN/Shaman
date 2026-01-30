# Shaman - New Player Attack Types Implementation Session

## Session Context

This session continues the implementation of **5 new player attack types** for the Shaman tower defense game. The Area Denial attack system (FirePatch, PoisonPool, IceSpikes) has been completed with 3 spawn patterns (Random, Circle, Line).

**Current Status**: Plan updated with Phase 2.5 specifications. Ready to begin implementation.

---

## Attack Types to Implement (Phase 2.5)

### 1. **Nova Attack** (1 hour) - HIGH PRIORITY #3
Periodic AoE pulse around player that damages all nearby enemies instantly.

**Key Features:**
- Pulse radius: 5.0f (configurable)
- Pulse interval: cooldown-based (e.g., 3.0s)
- Damage falloff: 100% at center, 50% at edge (optional)
- Visual: Expanding ring particle effect

**Files to Create:**
- `Assets/meuthings/Scripts/Combat/Attacks/Nova/NovaAttackData.cs`
- `Assets/meuthings/Scripts/Combat/Attacks/Nova/NovaAttackBehaviour.cs`

**Example Code:**
```csharp
[CreateAssetMenu(fileName = "NovaAttack", menuName = "Shaman/Attacks/Nova Attack")]
public class NovaAttackData : AttackData
{
    [Header("Nova Settings")]
    public float pulseRadius = 5.0f;
    public bool damageFalloff = true;
    public GameObject pulseVFXPrefab;
}

public class NovaAttackBehaviour : AttackBehaviour
{
    private NovaAttackData _data;

    protected override void TryAttack()
    {
        // Use SpatialGrid.Instance.GetEnemiesInRadius()
        // Apply damage with optional falloff
        // Spawn VFX from pool
    }
}
```

**Integration:**
Add to `PlayerAttackManager.AddAttack()`:
```csharp
else if (data is NovaAttackData novaData)
{
    var comp = gameObject.AddComponent<NovaAttackBehaviour>();
    comp.SetData(novaData);
    newBehaviour = comp;
}
```

---

### 2. **Multi-Shot Spread** (1-2 hours) - HIGH PRIORITY #2
Extends existing ProjectileAttackData with fan/shotgun spread patterns.

**Key Features:**
- Fan pattern: Equal angle distribution (3 projectiles: -22°, 0°, +22°)
- Shotgun pattern: Random spread in narrow cone (5-8 projectiles)
- Spread angle: 45° (configurable)
- Randomize option for variation

**Files to Modify:**
- `Assets/meuthings/Scripts/Combat/Attacks/ProjectileAttackData.cs`
- `Assets/meuthings/Scripts/Combat/Attacks/ProjectileAttackBehaviour.cs`

**Code Addition to ProjectileAttackData.cs:**
```csharp
[Header("Spread Pattern")]
public SpreadType spreadType = SpreadType.None; // None, Fan, Shotgun
public float spreadAngle = 45f;
public int spreadCount = 3;
public bool randomizeSpread = false;

public enum SpreadType
{
    None,     // Single projectile
    Fan,      // Equal angle distribution
    Shotgun   // Random cone spread
}
```

**Code Addition to ProjectileAttackBehaviour.cs:**
```csharp
private void FireProjectile(Transform target)
{
    if (_data.spreadType == SpreadType.None)
    {
        // Existing single projectile code
    }
    else if (_data.spreadType == SpreadType.Fan)
    {
        FireFanSpread(target);
    }
    else if (_data.spreadType == SpreadType.Shotgun)
    {
        FireShotgunSpread(target);
    }
}

private void FireFanSpread(Transform target)
{
    Vector3 baseDirection = (target.position - transform.position).normalized;
    float angleStep = _data.spreadAngle / (_data.spreadCount - 1);
    float startAngle = -_data.spreadAngle / 2f;

    for (int i = 0; i < _data.spreadCount; i++)
    {
        float angle = startAngle + (angleStep * i);
        Vector3 direction = Quaternion.Euler(0, angle, 0) * baseDirection;
        SpawnProjectileInDirection(direction);
    }
}

private void FireShotgunSpread(Transform target)
{
    Vector3 baseDirection = (target.position - transform.position).normalized;

    for (int i = 0; i < _data.spreadCount; i++)
    {
        float randomAngle = Random.Range(-_data.spreadAngle/2f, _data.spreadAngle/2f);
        Vector3 direction = Quaternion.Euler(0, randomAngle, 0) * baseDirection;
        SpawnProjectileInDirection(direction);
    }
}
```

---

### 3. **Passive AoE** (2-3 hours) - MEDIUM PRIORITY #5
Continuous aura around player that deals tick damage to nearby enemies.

**3 Variants:**
1. **Burning Aura** - Fire DoT, 3.5m radius
2. **Frost Field** - Ice damage + 30% slow, 5m radius
3. **Electric Field** - Lightning damage + 10% stun chance, 4m radius

**Key Features:**
- Always active (no manual trigger)
- Tick-based damage (0.3-0.5s intervals)
- Special effects: slow, stun
- Persistent VFX (fire ring, frost mist, lightning sparks)

**Files to Create:**
- `Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackData.cs`
- `Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs`

**Example Code:**
```csharp
[CreateAssetMenu(fileName = "PassiveAoEAttack", menuName = "Shaman/Attacks/Passive AoE")]
public class PassiveAoEAttackData : AttackData
{
    [Header("Passive AoE Settings")]
    public AuraType auraType; // Burn, Frost, Electric
    public float auraRadius = 4f;
    public float damageTickRate = 0.5f;
    public float damagePerTick = 2f;

    [Header("Special Effects")]
    public float slowPercentage = 0f; // Frost: 0.3 (30%)
    public float stunChance = 0f;     // Electric: 0.1 (10%)

    [Header("Visual")]
    public GameObject auraVFXPrefab; // Persistent effect

    public enum AuraType { Burn, Frost, Electric }
}

public class PassiveAoEAttackBehaviour : AttackBehaviour
{
    private PassiveAoEAttackData _data;
    private GameObject _activeVFX;

    public override void Tick()
    {
        base.Tick(); // Handles cooldown/tick timing

        if (Time.time >= nextTickTime)
        {
            ApplyAuraEffect();
            nextTickTime = Time.time + _data.damageTickRate;
        }
    }

    private void ApplyAuraEffect()
    {
        // CRITICAL: Use SpatialGrid, NOT Physics.OverlapSphere!
        List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(
            transform.position, _data.auraRadius);

        foreach (Enemy enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(GetEffectiveDamage());

                // Apply special effects
                if (_data.auraType == PassiveAoEAttackData.AuraType.Frost)
                {
                    enemy.ApplySlow(_data.slowPercentage, 1f); // 1s duration
                }
                else if (_data.auraType == PassiveAoEAttackData.AuraType.Electric)
                {
                    if (Random.value < _data.stunChance)
                    {
                        enemy.ApplyStun(0.5f); // 0.5s stun
                    }
                }
            }
        }
    }
}
```

**3 Asset Configurations:**
```csharp
// Burning Aura
auraRadius: 3.5f
damagePerTick: 3f
damageTickRate: 0.3f
visual: Fire ring particle (persistent)

// Frost Field
auraRadius: 5f
damagePerTick: 1.5f
damageTickRate: 0.5f
slowPercentage: 0.3 (30% slow)
visual: Frost mist ground effect

// Electric Field
auraRadius: 4f
damagePerTick: 2.5f
damageTickRate: 0.4f
stunChance: 0.1 (10% per tick)
visual: Random lightning bolts
```

---

### 4. **Chain/Bounce Attack** (2-3 hours) - MEDIUM PRIORITY #4
Projectile that bounces between enemies or spreads plague-like damage.

**3 Variants:**
1. **Chain Lightning** - Arcs between enemies with LineRenderer
2. **Bouncing Fireball** - Physical projectile that bounces
3. **Plague Spread** - Radial spread from hit enemy

**Key Features:**
- Chain count: 2-3 bounces
- Chain range: 3-4m per bounce
- Damage decay: 70% per chain (0.7x multiplier)
- Chain delay: 0.1s visual delay
- HashSet to prevent hitting same enemy twice

**Files to Create:**
- `Assets/meuthings/Scripts/Combat/Attacks/Chain/ChainAttackData.cs`
- `Assets/meuthings/Scripts/Combat/Attacks/Chain/ChainAttackBehaviour.cs`

**Example Code:**
```csharp
[CreateAssetMenu(fileName = "ChainAttack", menuName = "Shaman/Attacks/Chain Attack")]
public class ChainAttackData : AttackData
{
    [Header("Chain/Bounce Settings")]
    public ChainType chainType; // Chain, Bounce, Spread
    public int chainCount = 3;
    public float chainRange = 4f;
    public float damageDecayPerChain = 0.7f;
    public float chainDelay = 0.1f;

    [Header("Visual")]
    public GameObject chainVFXPrefab; // Lightning arc, bounce trail, etc.

    public enum ChainType { Chain, Bounce, Spread }
}

public class ChainAttackBehaviour : AttackBehaviour
{
    private ChainAttackData _data;

    protected override void TryAttack()
    {
        Transform initialTarget = FindNearestEnemy(GetEffectiveRange());
        if (initialTarget == null) return;

        StartCoroutine(ExecuteChain(initialTarget));
        currentCooldown = GetEffectiveCooldown();
    }

    private IEnumerator ExecuteChain(Transform firstTarget)
    {
        HashSet<Enemy> hitEnemies = new HashSet<Enemy>();
        Transform currentTarget = firstTarget;
        float currentDamage = GetEffectiveDamage();

        for (int i = 0; i < _data.chainCount; i++)
        {
            Enemy enemy = currentTarget.GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) break;

            // Apply damage
            enemy.TakeDamage(currentDamage);
            hitEnemies.Add(enemy);

            // Spawn chain VFX
            SpawnChainVFX(transform.position, currentTarget.position);

            // Find next target
            Transform nextTarget = FindNearestUnhitEnemy(
                currentTarget.position, _data.chainRange, hitEnemies);

            if (nextTarget == null) break;

            // Decay damage for next chain
            currentDamage *= _data.damageDecayPerChain;

            // Visual delay
            yield return new WaitForSeconds(_data.chainDelay);

            currentTarget = nextTarget;
        }
    }

    private Transform FindNearestUnhitEnemy(Vector3 origin, float range, HashSet<Enemy> hitEnemies)
    {
        List<Enemy> candidates = SpatialGrid.Instance.GetEnemiesInRadius(origin, range);

        Transform nearest = null;
        float nearestDistSqr = float.MaxValue;

        foreach (Enemy enemy in candidates)
        {
            if (hitEnemies.Contains(enemy) || enemy.IsDead) continue;

            float distSqr = (enemy.transform.position - origin).sqrMagnitude;
            if (distSqr < nearestDistSqr)
            {
                nearestDistSqr = distSqr;
                nearest = enemy.transform;
            }
        }

        return nearest;
    }
}
```

---

### 5. **Explosive Projectile** (1-2 hours) - HIGH PRIORITY #1 ⭐
Projectile that explodes on impact, dealing splash damage and knockback.

**Key Features:**
- Base projectile damage + explosion damage
- Explosion radius: 3m
- Knockback force: 5 units
- Impact → delay 0.1s → explosion VFX + damage
- Radial knockback direction

**Files to Create:**
- `Assets/meuthings/Scripts/Combat/Attacks/Explosive/ExplosiveProjectileData.cs`
- `Assets/meuthings/Scripts/Combat/Attacks/Explosive/ExplosiveProjectileBehaviour.cs`

**Example Code:**
```csharp
[CreateAssetMenu(fileName = "ExplosiveProjectile", menuName = "Shaman/Attacks/Explosive Projectile")]
public class ExplosiveProjectileData : ProjectileAttackData
{
    [Header("Explosion Settings")]
    public float explosionRadius = 3f;
    public float explosionDamage = 20f;
    public float explosionKnockback = 5f;
    public GameObject explosionVFXPrefab;
    public float explosionDelay = 0.1f;
}

public class ExplosiveProjectileBehaviour : ProjectileAttackBehaviour
{
    private ExplosiveProjectileData _explosiveData;

    public void SetData(ExplosiveProjectileData data)
    {
        _explosiveData = data;
        base.SetData(data);
    }

    protected override void FireProjectile(Transform target)
    {
        // Spawn projectile (same as base)
        GameObject projectileObj = SimpleObjectPool.Instance.SpawnFromPool(
            _data.visualPrefab.name, transform.position, Quaternion.identity);

        ArcProjectileController projectile = projectileObj.GetComponent<ArcProjectileController>();

        // Modified callback with explosion
        System.Action onImpact = () => OnExplosiveImpact(target.position);

        projectile.Fire(transform.position, target.position, _data, onImpact, null, 0f);
    }

    private void OnExplosiveImpact(Vector3 impactPosition)
    {
        StartCoroutine(ExplodeAfterDelay(impactPosition));
    }

    private IEnumerator ExplodeAfterDelay(Vector3 position)
    {
        yield return new WaitForSeconds(_explosiveData.explosionDelay);

        // Spawn explosion VFX
        if (_explosiveData.explosionVFXPrefab != null)
        {
            GameObject vfx = SimpleObjectPool.Instance.SpawnFromPool(
                _explosiveData.explosionVFXPrefab.name, position, Quaternion.identity);

            StartCoroutine(ReturnToPoolAfterDelay(vfx, 2f));
        }

        // Get enemies in explosion radius (USE SPATIALGRID!)
        List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(
            position, _explosiveData.explosionRadius);

        foreach (Enemy enemy in enemies)
        {
            if (enemy != null && !enemy.IsDead)
            {
                // Apply explosion damage
                enemy.TakeDamage(_explosiveData.explosionDamage);

                // Apply knockback
                Vector3 knockbackDir = (enemy.transform.position - position).normalized;
                enemy.ApplyKnockback(knockbackDir, _explosiveData.explosionKnockback);
            }
        }
    }

    private IEnumerator ReturnToPoolAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null) SimpleObjectPool.Instance.ReturnToPool(obj);
    }
}
```

**Enemy.cs Addition Required:**
```csharp
public void ApplyKnockback(Vector3 direction, float force)
{
    if (_agent != null)
    {
        _agent.velocity = direction * force;
        // Optional: Disable agent briefly, re-enable after knockback
    }
}
```

---

## Implementation Order (Recommended)

### HIGH PRIORITY (Implement First):
1. ⭐ **Explosive Projectile** - "En görsel etkili, direk kullanılabilir"
2. ⭐ **Multi-Shot Spread** - Mevcut sisteme kolay entegre
3. ⭐ **Nova Attack** - Basit, hızlı implement

### MEDIUM PRIORITY:
4. **Chain/Bounce** - Orta zorluk, görsel efekt gerekli
5. **Passive AoE** - Sürekli aktif, optimization kritik

---

## Critical Performance Requirements

**ALL attacks MUST:**
- Use `SpatialGrid.Instance.GetEnemiesInRadius()` for enemy queries
- **NEVER** use `Physics.OverlapSphere()` (too slow for 2000+ enemies)
- Use `SimpleObjectPool` for ALL VFX spawning
- Implement throttled updates (minimum 0.2s tick rate)
- Use coroutines for delayed effects (not Update() loops)
- Cache distance calculations with `sqrMagnitude` when possible

**Performance Target:**
- 60 FPS with 2000+ enemies active
- No GC allocations in hot paths
- VFX auto-return to pool after 2-3 seconds

---

## Integration Checklist (Per Attack Type)

**Before marking complete, verify:**
- [ ] Data ScriptableObject created (`[CreateAssetMenu]` attribute)
- [ ] Behaviour script written (extends `AttackBehaviour`)
- [ ] `PlayerAttackManager.AddAttack()` case added
- [ ] Test data asset created (`.asset` file in project)
- [ ] VFX prefab created or placeholder assigned
- [ ] VFX prefab added to `SimpleObjectPool` warmup list
- [ ] `GetEffectiveDamage()`, `GetEffectiveCooldown()`, `GetEffectiveRange()` used
- [ ] Tested with 2000+ enemies (performance check)
- [ ] Global upgrade bonuses apply correctly

---

## File Structure

```
Assets/meuthings/Scripts/Combat/Attacks/
├── Nova/
│   ├── NovaAttackData.cs
│   └── NovaAttackBehaviour.cs
├── Spread/
│   ├── (Modify existing ProjectileAttackData.cs)
│   └── (Modify existing ProjectileAttackBehaviour.cs)
├── PassiveAoE/
│   ├── PassiveAoEAttackData.cs
│   └── PassiveAoEAttackBehaviour.cs
├── Chain/
│   ├── ChainAttackData.cs
│   └── ChainAttackBehaviour.cs
└── Explosive/
    ├── ExplosiveProjectileData.cs
    └── ExplosiveProjectileBehaviour.cs
```

---

## Known Issues to Avoid

1. **DO NOT** use `Physics.OverlapSphere` - use SpatialGrid
2. **DO NOT** spawn VFX with `Instantiate` - use ObjectPool
3. **DO NOT** update every frame - use throttled updates or coroutines
4. **DO NOT** forget `GetEffective*()` methods for upgrade integration
5. **DO NOT** skip object pool warmup for VFX prefabs

---

## Next Steps

1. **Choose which attack to implement first** (recommend: Explosive Projectile)
2. Create the Data ScriptableObject file
3. Create the Behaviour script
4. Add integration to PlayerAttackManager
5. Create test asset and VFX prefab
6. Test with high enemy count
7. Move to next attack type

---

## Reference Files

**Existing attack systems to reference:**
- `Assets/meuthings/Scripts/Combat/Attacks/ProjectileAttackBehaviour.cs` - Projectile pattern
- `Assets/meuthings/Scripts/Combat/Attacks/AreaDenialAttackBehaviour.cs` - AoE pattern, SpatialGrid usage
- `Assets/meuthings/Scripts/Combat/PlayerAttackManager.cs` - Attack registration
- `Assets/meuthings/Scripts/Utils/SpatialGrid.cs` - Optimized enemy queries

**Full implementation plan:**
- `C:\Users\metin\.claude\plans\streamed-stargazing-puppy.md` (Phase 2.5)

---

## Questions for User (Start of Next Session)

1. Which attack type do you want to implement first?
   - Recommended: **Explosive Projectile** (highest visual impact, 1-2 hours)
2. Do you have VFX prefabs ready, or should we use placeholders?
3. Should I use Unity MCP tools to create VFX prefabs in Unity Editor?
