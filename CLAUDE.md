# CLAUDE.md

Guidance for Claude Code when working in this repo.

# Shaman — Unity Game Project

**Engine**: Unity 6000.3.9f1 (URP) | **Language**: C# | **Input**: New Input System (`ShamanInput.inputactions`)

Isometric action game — tower defense mechanics, mana economy, Ritual world event.

**Tooling:**
- UnityMCP integrated — prefer `manage_script`, `manage_scene`, `read_console`, `manage_scriptable_object` over raw file edits for Unity-aware operations.
- After `create_script` / `manage_script`, poll `read_console` to confirm compile before using new types.

---

## Claude Instructions

### Before writing code:
- Read the target file first
- Naming: `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` constants
- Turkish comments — maintain style

### Mandatory patterns:
- AoE/proximity (GPU enemies) → `EnemyGPUManager.Instance.GetEnemiesInRadius()` returns `List<EnemyProxy>`
- AoE/proximity (CPU enemies / towers) → `SpatialGrid.Instance.GetEnemiesInRadius()` (never `Physics.OverlapSphere`)
- Damage to GPU enemy → `proxy.TakeDamage(amount)` (never touch `proxy.currentHP`)
- Knockback to GPU enemy → `proxy.ApplyKnockback(direction, force)`
- VFX/projectile spawning → `SimpleObjectPool.Instance.SpawnFromPool()` (never `Instantiate`)
- New **player** attacks → `AttackFactory.CreateAttack(data, gameObject)` + register in `AttackFactoryRegistry`
- New **tower** attacks → `TowerAttackData` alt sınıfı + `TowerAttackBehaviour` alt sınıfı + `Tower.ConfigureAttackBehaviours` tip eşlemesine dal ekle (kule tarafında fabrika YOK — oyuncu/kule sistemleri kasıtlı ayrı)
- GPU enemy'ye süreli hasar (DoT) → `EnemyDotSystem.ApplyDot(proxy, DotChannel.Bleed|Burn, dps, duration)` (kanal başına en güçlü DPS kazanır, süre yenilenir, yığılmaz — asla kendi coroutine'ini tutma)
- GPU enemy slow → yalnız `EnemySlowSystem.ApplySlow(proxy, SlowChannel.Tower|PlayerAura|AkAnaWall, pct, duration)` (kaynak-kanallı; sürekli aura kalıcı SET / elle `1f` reset YAPMAZ)
- Durumlu kule kimliği (frenzy/ritual buff vb.) → `Tower`'a yazma; `ITowerIdentityModifier` olarak salt-okunur katkı sun (`Tower` kayıtlı katkıları çarpar)
- Statik collider-tabanlı obstacle → GO'ya `Wall` tag + collider; `EnemyObstacleProvider` otomatik alır. Obstacle'ı düşürmek için collider component'ini disable ETME — tag'li GO'yu `SetActive(false)` yap (`FindGameObjectsWithTag` disable collider'ı yine bulur)
- Always unsubscribe static events in `OnDestroy`/`OnDisable`
- Throttle expensive Update logic with `_nextLogicUpdateTime` pattern
- Use `sqrMagnitude` for distance comparisons

### GameStateManager integration:
- Movement/Building/Attack systems use **reverse booleans**: `SetBuildingLocked(!enabled)`
- New state: 1) Add to `GameState` enum 2) Add profile in `InitializeProfiles()`

### Forbidden:
- New Singleton without checking execution order
- `Physics.OverlapSphere`, `FindObjectOfType`, `SendMessage`
- `Instantiate` on pooled objects (enemies, projectiles, VFX)
- Access `Enemy` MonoBehaviour for GPU enemies — use `EnemyProxy`

---

## Project Layout

All gameplay code lives under `Assets/meuthings/Scripts/` organized by system: `Animation/`, `Player/`, `Combat/` (+ `Attacks/`), `Building/` (+ `Attacks/`), `Enemy/`, `Items/`, `SafeZone/`, `WorldEvent/`, `UI/`, `Editor/`, `Utils/`. Root-level: `GameStateManager.cs`, `IsometricCharacterController.cs`, `IsometricCameraFollow.cs`, `BillboardSprite.cs`, `CharacterPush.cs`. Use `Glob` to locate specific files.

---

## GPU Enemy System

Main enemy system is GPU-driven. CPU `Enemy` MonoBehaviour still exists for legacy use; GPU is primary.

**Architecture:** `EnemyGPUManager` (Singleton, -80) runs compute dispatch / AsyncGPUReadback, manages up to 8192 enemies. `EnemyGPURenderer` does DrawMeshInstancedIndirect with a `Texture2DArray` (one slice per anim frame). `EnemyProxy` is a plain C# handle per GPU enemy (position, HP, anim state). `EnemyObstacleProvider` rebuilds obstacle buffer every 0.5s.

**CPU → GPU mutasyonlari** (`ApplyKnockback`, `ApplyDamage`, `SetSpeedMultiplier`, `SetState`, melee-switch `attackRange`) tam-struct `SetData` yerine ayri `_CommandBuffer`'a yazilir; `ApplyCommands` kernel'i her frame pipeline basinda bu komutlari `_EnemyBuffer`'a isler ve slot'u sifirlar. Pozisyon GPU-authoritative — CPU'dan pozisyon yazilmaz (stale-readback teleport bug'i onlenir).

**Usage:**
```csharp
EnemyProxy proxy = EnemyGPUManager.Instance.SpawnEnemy(data, position);
EnemyGPUManager.Instance.DespawnEnemy(proxy.gpuIndex);
proxy.TakeDamage(amount);
proxy.ApplyKnockback(dir, force);
proxy.SetSpeedMultiplier(0.5f);
proxy.Stun();                                   // state = 3
EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, listBuffer);
EnemyProxy nearest = EnemyGPUManager.Instance.GetNearestEnemy(pos, range);
```

Full `EnemyGPUData` struct / enum details live in `EnemyGPUManager.cs` and `EnemyData.cs`.

**CPU-side attack dispatch:** Compute shader sets `state=2` (attacking). After `AsyncGPUReadback`, `EnemyGPUManager` dispatches melee damage or ranged projectile based on `proxy.data.attackType` (CPU-only field). New attack types → hook readback callback.

**Ranged→Melee switch** (EnemyData): `meleeSwitchHPPercent` (0 disables), `meleeAttackRange`, `rangedProjectilePrefab` (pooled, needs `EnemyProjectile`), `rangedProjectileSpeed`, `flipXInvert`, `visualScale`.

---

## Animation System

`SpriteAnimationData` SO (menuName: "Animation/Sprite Animation Data") holds `SpriteAnimClip[]`. Fields: `clipName` (Idle/Walk/Attack/Death/Hit), `frames`, `frameRate`, `loop`, `directionCount` (1/2/4/8).

GPU enemies → animation ticked inside `EnemyGPUManager.TickProxyAnimation()`. Frame slice = `proxy.GetCurrentFrameSlice()`.
MonoBehaviour entities (player, NPC) → `SpriteAnimationEntity.PlayAnimation(clipName)`.

Prefer `SpriteAnimationDataConfig` (menuName: `Animation/Sprite Anim Config`) + "SO Oluştur" over hand-editing `SpriteAnimationData`.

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
                            OnLevelUp, OnXPChanged, OnPlayerDeath          // instance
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

## Common Gotchas (surprises only)

1. **Object pool key** = `prefab.name`. Cloned prefabs must keep the original name.
2. **Tower mana**: all mana values are integer — `AddMana()` uses Mathf.Floor, `TryUseMana()` uses Mathf.Ceil.
3. **ItemData save key**: `Resources.Load<ItemData>("Items/{assetName}")` — asset name = save key.
4. **GPU enemy readback**: `EnemyProxy.position` updates async from `AsyncGPUReadback` — do NOT read it the same frame as spawn (race guarded by `proxy.spawnFrame`).
5. **GPU enemy HP**: never touch `proxy.currentHP` — always `proxy.TakeDamage()` (syncs to GPU via `EnemyGPUManager.ApplyDamage()`).
5a. **GPU mutation yazimi**: yeni bir CPU→GPU alani eklerken `_enemyDataCPU[idx]` + full-struct `SetData` KULLANMA (pozisyon stale → teleport). `EnemyCommand` struct'ina alan ekle, `ApplyCommands` kernel'inde sentinel-gated SET/ADD yap.
6. **behaviorType vs attackType**: `behaviorType` (GPU struct) controls movement targeting. `attackType` (EnemyData, CPU-only) controls attack style — NOT sent to GPU.
7. **New enemy type**: add `EnemyData` SO to `EnemyGPUManager._enemyTypes[]` inspector array → triggers `BuildTextureArray()`.
8. **EnemyProjectile pooling**: pool key = prefab.name, prefab must implement `IPoolable` and have `EnemyProjectile` component.
9. **AutoSceneSetup**: creates `ObjectPool` GO in editor (`#if UNITY_EDITOR`), NOT at runtime — verify scene manually before playmode.
10. **SaveManager kapsamı**: `GameSaveData` = `PlayerSaveData` + `BuildingSaveData` (`List<TowerSaveData>`) + `PlayerAttackUpgradeSaveData` + `InventorySaveData` + `TowerTypeUpgradeSaveData` + `FusionUnlockSaveData` + `PlayerSkillTreeSaveData`. Yeni kalıcı sistem → buraya alan + serialize/deserialize.
11. **StatPerk load path**: `PlayerSkillTreeManager.UnlockNodeWithoutCost` kasıtlı olarak `StatPerk` tipini atlar — `PlayerStats.LoadSaveData` zaten perm bonus'u geri yükler, tekrar uygulamak double-count yaratır. `AttackUnlock` ve `AttackTierUpgrade` hâlâ uygulanır.
12. **Panel-on-same-GO Awake tuzağı**: `Awake`'de `panel.SetActive(false)` ÇAĞIRMA — GO inactive başlarsa `SetActive(true)` Awake'i tetikler, Awake yine false yapar → panel açılmaz. Paneli inspector'da kapalı bırak, Awake'de sadece listener kur.
13. **PlayerAttackUpgradeData save/load**: yeni upgrade SO `PlayerAttackUpgradeManager._availableUpgrades` inspector listesine MUTLAKA eklenmeli. Skill tree'deki `AttackTierUpgrade` node'un referans verdiği SO da bu listede olmak zorunda.
14. **TowerUpgradeData placeholder'ları**: `enableSlowEffect`, `enableChainLightning`, `visualEffects` henüz implement edilmedi.
15. **RitualNPC.ActiveInstance**: `SetTargetable(false)` çağır ritual biterken veya NPC destroy olurken.
16. **DontDestroyOnLoad**: önce `transform.SetParent(null)`, sonra `DontDestroyOnLoad(gameObject)`.
17. **PlayerInteractor actions**: `Awake`'de `FindAction()` çağır — `OnEnable` Start'tan önce gelir.
18. **PlayerSkillTreeNodeUI prefab**: Tower'ın `SkillTreeNodeUI` prefabını KULLANMA — component tipi farklı. Ayrı prefab.
19. **`EffectiveData` vs `Data`**: füzyon kimliği çözülünce `Tower.EffectiveData` yıldız/türetilmiş kimliğin `TowerData`'sıdır; `Tower.Data` hep taban totemdir. HP/mana/attack/aura hep `EffectiveData`'dan okunur. Kimlik dalları (`Tower.ConfigureIdentityComponents`) `EffectiveData`'nın veri alanıyla gate'lenir — ör. Ötüken kubbesi `otukenDomeMaxHP > 0`, Ak Ana duvarı `akAnaLinkRange > 0`, Umay aurası `manaAuraRegenPerSecond > 0`.
20. **`Wall` tag'i Faz 8'de eklendi**: obstacle provider'ın tag yolu önceden ölüydü (tag tanımsızdı). Yalnız `Wall`-tag'li aktif GO'lar obstacle olur. Ak Ana duvarı KASITLI olarak Wall tag/collider kullanmaz (fiziksel engel değil); Ötüken kubbesi kullanır — collider **TRIGGER**'dır (oyuncu geçer, GPU düşman obstacle buffer'ıyla itilir).
21. **Slow/DoT tabloları kanal-anahtarlı**: `SlowTable`/`DotTable` composed key = `key * CHANNEL_COUNT + (int)channel`; kanal başına en güçlü kazanır, süre yenilenir, yığılmaz. Yeni kanal eklerken ilgili enum + `CHANNEL_COUNT`'u artır ve mevcut testleri koru.
22. **Kule tooltip okunurluğu**: stack kimlik metni saf `Shaman.FusionCore.FusionTooltip.BuildStackLine(...)` ile üretilir; uyanmamış (kilitli) yıldız reçete adını sızdırmaz (`?`). Yeni okunurluk metni buradan geçmeli.

---

## Input Actions (Player Map)

| Action | Interaction | Tuş | Kullanım |
|--------|-------------|-----|---------|
| `InteractPress` | Press | E | Anlık etkileşim (kule aktifleştirme, skill tree) |
| `InteractHold` | Hold | E | Sürekli basılı tutma (mana transfer, ayin başlatma) |
| `InteractTap` | Tap | E | (Rezerve) |

## Interaction Sistemi

- **`IInteractable`**: `InteractRange`, `PromptText`, `CanInteract()`, `Interact()`, `SupportsHold` (default `false`), `InteractHold()`
- **`PlayerInteractor`**: tüm interact objeleri `Register`/`Unregister`; tek prompt, tek dispatch.
- **Hold flow**: `performed` → `_isHolding = true` → her frame `InteractHold()` → `canceled` → `StopHold()`
- **`TowerInteractable`**: Hold = mana transfer (4/tick, 0.2s), Press = pasif kuleyi aktifleştir. Auto-eklenir `Tower.Initialize()`'de.

---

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

---

## Related Docs

- `FUSION_DESIGN.md` — totem stack fusion tasarımı (onaylı game design, kaynak gerçek)
- `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` — **fusion implementasyon zinciri (9 faz)**: oturum protokolü, faz durumları, omurga kararları. Fusion işi yapılacaksa ÖNCE burayı oku.
- `CLAUDE_ATTACK_TYPES.md` — attack type reference
- `SCENE_SETUP_GUIDE.md` — scene setup (TR)
- `DEVELOPER_GUIDE.md` — full dev guide (§20 covers systems added after the original guide)
- `Claudework.md` — upgrade system design plan
- `animationplan.md` — animation system notes
