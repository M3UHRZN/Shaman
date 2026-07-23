# Faz 6 — Yıldız Özel Mekanikleri — Implementation Plan

> **Durum: READY** (2026-07-23). Taslaktan detaylandırıldı; güncel koda karşı doğrulandı.
>
> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans`. Adımlar checkbox (`- [ ]`) ile takip edilir.

**Goal:** Faz 4'te v0 statlarla gelen 8 yıldıza (Semrük, Tulpar, Bozkurt, Asena, Hüma, Tengri, Kök Böri, Kam) FUSION_DESIGN §7-§8'de yazan gerçek kimlik mekaniklerini kazandır; bunu yaparken oyuncu slow-aurasının SlowTable'ı baypas ettiği canlı bug'ı kapat.

**Architecture:** Üç katman. (1) `Shaman.FusionCore` içinde saf `DotTable` — süreli hasar defteri, EditMode ile test edilir. (2) `EnemyDotSystem` — `EnemySlowSystem`'in birebir ikizi olan Unity sarmalayıcısı; `EnemyGPUManager.Update` başında tick'lenir, `DespawnEnemy` içinde temizlenir. (3) Kimlik mekanikleri iki yoldan bağlanır: **veri-güdümlü on-hit efektleri** `TowerAttackData` üzerindeki yeni alanlardan (Semrük AoE, Asena kanama, Hüma mana, Kök Böri çoklu hedef), **durumlu kimlikler** ise `TowerData` alanlarıyla açılan kimlik component'lerinden (`TowerFrenzy` = Bozkurt, `TowerRitualBuff` = Kam) — emsali Faz 4'te eklenen `TowerManaAura`. Yalnız Tengri gerçekten yeni bir attack tipi gerektirir (kendi periyodik zamanlayıcısı + sıçrama).

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode (`Shaman.FusionCore.Tests`), UnityMCP (`refresh_unity`, `read_console`, `run_tests`, `execute_code`).

## Global Constraints

Bu bölüm HER görevin gereksinimlerine dahildir.

- `Shaman.FusionCore` asmdef'in `"references": []` — **UnityEngine'e referans veremez**. `DotTable` saf C# olmalı; `Time.time` yerine `now` parametresi alır.
- GPU düşmana hasar YALNIZ `proxy.TakeDamage(amount)` ile yazılır. `proxy.currentHP`'ye asla dokunulmaz (CLAUDE.md).
- GPU düşmana hız YALNIZ `EnemySlowSystem.ApplySlow` üzerinden yazılır. Bu fazdan sonra `proxy.SetSpeedMultiplier` / `EnemyGPUManager.SetSpeedMultiplier` çağıran tek yer `EnemySlowSystem` olacaktır.
- Proximity sorguları: GPU düşman → `EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, listBuffer)`; CPU düşman → `SpatialGrid.Instance.GetEnemiesInRadius`. `Physics.OverlapSphere` YASAK.
- VFX/mermi → `SimpleObjectPool.Instance.SpawnFromPool`. `Instantiate` YASAK.
- Static event aboneliği → `OnDestroy`/`OnDisable`'da mutlaka unsubscribe.
- Mesafe karşılaştırmalarında `sqrMagnitude`.
- Yorumlar Türkçe; `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` sabit.
- `gpuIndex` free-list'ten geri dönüşür → düşman despawn'ında ilgili tüm tablo kayıtları SİLİNMEK ZORUNDA.
- Balans sayıları **placeholder**'dır (FUSION_DESIGN girişi); Faz 9'da ayarlanır.
- Her görev sonunda: `refresh_unity` → `read_console` (0 error) → `run_tests` (EditMode) → commit.
- Faz 5 sonu taban: EditMode **67/67 PASS**. Bu sayı yalnız yeni testler eklendiğinde artmalı; düşerse görev başarısızdır.

## Kapsam

- **IN:** SlowTable birleştirme düzeltmesi, `DotTable` + `EnemyDotSystem`, Semrük AoE, Tulpar stat seti, Bozkurt frenzy, Asena kanama+slow, Hüma öldürmede mana, Tengri zincir yıldırım, Kök Böri çok hedefli parçalama, Kam karma set + Ritual buff, 8 yıldızın attack SO'larının doldurulması.
- **OUT:** Ak Ana duvarı (Faz 7), Ötüken Ana kubbesi (Faz 8), balans ince ayarı (Faz 9), yeni VFX asset üretimi (mevcut prefab'lar kullanılır).

## Faz Bölünme Noktası

Taslak "gerekirse 6a/6b'ye bölünür" diyordu. Bölünme **Task 6'nın sonundadır**: Task 1-6 = *6a* (altyapı + veri-güdümlü ve durumlu yıldızlar), Task 7-9 = *6b* (Tengri yeni attack tipi + asset doldurma + kapanış). 6a tek başına derlenir, testleri geçer ve sahada oynanır. Yürütme tek seferde de yapılabilir; 6a sonunda ara kontrol noktası vardır.

## Dosya Haritası

| Dosya | Sorumluluk |
|---|---|
| `Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs` | **Modify** — Frost aurası GPU slow yolunu `EnemySlowSystem`'e devreder; elle tutulan `_previouslySlowedGPU`/`_currentlySlowedGPU` set'leri silinir |
| `Assets/meuthings/Scripts/FusionCore/DotTable.cs` | **Create** — saf süreli-hasar defteri (kanal başına dps + bitiş zamanı), Unity bağımsız |
| `Assets/meuthings/Tests/EditMode/DotTableTests.cs` | **Create** — `DotTable` için 15 EditMode testi |
| `Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs` | **Create** — `DotTable`'ın Unity sarmalayıcısı; `Time.time` sağlar, hasarı `proxy.TakeDamage` ile yazar |
| `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs` | **Modify** — `Update` başında `EnemyDotSystem.Tick()`, `DespawnEnemy` içinde `EnemyDotSystem.OnEnemyDespawned`, teardown'da `Clear` |
| `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs` | **Modify** — yıldız on-hit efekt bloğu (AoE / kanama / öldürmede mana / bonus hedef) |
| `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs` | **Modify** — `HandleImpact` / `HandleProxyImpact` yeni efektleri tüketir; bonus hedef sayısı attack data'dan da gelir |
| `Assets/meuthings/Scripts/Building/Tower.cs` | **Modify** — `IdentityDamageMultiplier` / `IdentityCooldownMultiplier` (kimlik component'lerinin yazdığı tek kanal) + `ConfigureIdentityComponents` içinde frenzy/ritual kancaları + attack tipi kayıt tablosu |
| `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs` | **Modify** — `GetEffectiveDamage` / `GetEffectiveCooldown` kimlik çarpanlarını uygular |
| `Assets/meuthings/Scripts/Building/TowerFrenzy.cs` | **Create** — Bozkurt çılgınlık yığması (vuruş başına saldırı hızı, kendi cap'i, süreyle sönümlenir) |
| `Assets/meuthings/Scripts/Building/TowerRitualBuff.cs` | **Create** — Kam'ın `Ritual_Wave` sırasında hasar/hız buff'ı; `GameStateManager.OnGameStateChanged` dinler |
| `Assets/meuthings/Scripts/Building/TowerData.cs` | **Modify** — frenzy ve ritual buff alanları |
| `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs` | **Create** — Tengri: periyot, sıçrama sayısı, sıçrama menzili, sıçrama başına hasar sönümü |
| `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs` | **Create** — Tengri davranışı: kendi zamanlayıcısı, zincir yürüyüşü |
| `Assets/meuthings/Data/TowerAttacks/Stars/*.asset` (8 adet) | **Modify** — yıldız mekanik alanlarının doldurulması |
| `Assets/Resources/TowerData/{Bozkurt,Kam}.asset` | **Modify** — frenzy / ritual buff alanları |
| `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | **Modify** — Faz 6 → DONE, log, omurga kararları |

---

## Task 1: Oyuncu slow-aurasını SlowTable'a birleştir (ZORUNLU ÖNKOŞUL)

> Faz 3 final review'inde tespit edilen **canlı bug**. `Aura.asset` `slowPercentage: 0.25` ile dağıtılmış durumda. `PassiveAoEAttackBehaviour` GPU'ya doğrudan `SetSpeedMultiplier` yazıyor; `EnemyGPUManager.SetSpeedMultiplier` SET semantiğinde olduğu için oyuncu aurası ile totem slow'u aynı düşmanda birbirini eziyor. Aura menzilinden çıkışta yazılan `1f` aktif totem slow'unu tamamen siliyor. Faz 6 slow yolunu ciddi biçimde yükleyen ilk faz (Asena hem slow hem DoT) → bu düzeltme fazın İLK görevi olmak zorundadır (Omurga #14, kullanıcı onaylı).

**Files:**
- Modify: `Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs`

**Interfaces:**
- Consumes: `EnemySlowSystem.ApplySlow(EnemyProxy proxy, float slowPercent, float duration)` (mevcut), `Shaman.FusionCore.ModifierMath.SLOW_CAP` (mevcut, `0.60f`)
- Produces: Bu fazdan sonra `EnemySlowSystem` GPU hız yazımının **tek** sahibidir. Sonraki görevler `EnemySlowSystem.ApplySlow` dışında hız yazmaz.

**Yaklaşım:** Sürekli aurayı "kalıcı SET + elle reset" modelinden "**her tick'te kısa süreli apply**" modeline çevir. Süre tick aralığından biraz uzun tutulur; düşman auradan çıktığında kayıt kendiliğinden süresi dolar ve `EnemySlowSystem.Tick()` hızı normale döndürür. Elle reset defterine gerek kalmaz.

- [ ] **Step 1: Slow uygulama yolunu değiştir**

`ApplySpecialEffectsGPU` içindeki Frost dalını değiştir. Mevcut hâli:

```csharp
            case AuraType.Frost:
                if (_data.slowPercentage > 0)
                {
                    proxy.SetSpeedMultiplier(1f - _data.slowPercentage);
                    _currentlySlowedGPU.Add(proxy.gpuIndex);
                }
                break;
```

Yeni hâli:

```csharp
            case AuraType.Frost:
                if (_data.slowPercentage > 0)
                {
                    // Surekli aura, tick basina KISA SURELI apply olarak yazilir.
                    // Dusman auradan cikinca kayit kendiliginden suresi doler ve
                    // EnemySlowSystem.Tick() hizi normale dondurur — elle reset yok.
                    // ApplySlow cap'lenmis NIHAI deger bekler (bkz. EnemySlowSystem dokumani).
                    float capped = Mathf.Min(_data.slowPercentage, Shaman.FusionCore.ModifierMath.SLOW_CAP);
                    EnemySlowSystem.ApplySlow(proxy, capped, SLOW_REAPPLY_DURATION);
                }
                break;
```

- [ ] **Step 2: Süre sabitini ekle ve elle reset defterini sil**

Sınıfın alan bloğunda şu iki satırı **sil**:

```csharp
    // Frost slow reset icin: onceki tick'te slow uygulanan GPU proxy index'leri
    private HashSet<int> _previouslySlowedGPU = new HashSet<int>();
    private HashSet<int> _currentlySlowedGPU = new HashSet<int>();
```

Yerine şunu **ekle** (aynı bloğa):

```csharp
    /// <summary>
    /// Tick basina yeniden uygulanan slow'un suresi. tickRate'ten UZUN olmali —
    /// aksi halde tick'ler arasinda slow bir an icin duser ve dusman hizlanip yavaslar.
    /// Dusman auradan ciktiginda bu sure kadar gecikmeyle normale doner (kabul edilen tolerans).
    /// </summary>
    private const float SLOW_REAPPLY_DURATION = 0.75f;
```

`_currentlySlowedGPU.Clear();` satırını `ApplyAuraEffect` içinden **sil** (GPU bloğunun hemen üstündeki satır).

`ApplyAuraEffect` sonundaki Frost reset bloğunu tamamen **sil**:

```csharp
        // Frost slow reset: onceki tick'te slow olup bu tick'te aura disinda kalan GPU dusmanlar
        if (_data.auraType == AuraType.Frost && _data.slowPercentage > 0)
        {
            foreach (int gpuIndex in _previouslySlowedGPU)
            {
                if (!_currentlySlowedGPU.Contains(gpuIndex))
                {
                    // Aura disina cikti — hizi normale dondur
                    if (EnemyGPUManager.Instance != null)
                        EnemyGPUManager.Instance.SetSpeedMultiplier(gpuIndex, 1f);
                }
            }

            // Swap: mevcut set → onceki set
            var temp = _previouslySlowedGPU;
            _previouslySlowedGPU = _currentlySlowedGPU;
            _currentlySlowedGPU = temp;
        }
```

`using System.Collections.Generic;` **kalır** — `_gpuProxyBuffer` hâlâ `List<EnemyProxy>` kullanıyor.

- [ ] **Step 3: SLOW_REAPPLY_DURATION > tickRate olduğunu doğrula**

`Aura.asset`'in `tickRate` değerini oku:

```bash
grep -n "tickRate\|slowPercentage\|slowDuration\|auraType" Assets/Resources/PlayerAttacks/Aura.asset
```

Beklenen: `tickRate` < `0.75`. Değilse `SLOW_REAPPLY_DURATION`'ı `tickRate * 1.5f`'e karşılık gelen bir sabite yükselt ve yorumda gerekçesini yaz.

- [ ] **Step 4: Başka GPU hız yazıcısı kalmadığını kanıtla**

```bash
grep -rn "SetSpeedMultiplier" Assets/meuthings/Scripts/
```

Beklenen çıktı **tam olarak** şu dört satır (başka hiçbir çağrı olmamalı):
- `Enemy/EnemyProxy.cs` — `SetSpeedMultiplier` metod tanımı ve içindeki `EnemyGPUManager.Instance.SetSpeedMultiplier` çağrısı
- `Enemy/EnemyGPUManager.cs` — `SetSpeedMultiplier` metod tanımı
- `Enemy/EnemySlowSystem.cs` — `proxy.SetSpeedMultiplier(1f - pct)` ve `proxy.SetSpeedMultiplier(1f)`

Başka bir dosyada çağrı çıkarsa o da bu görevin kapsamındadır — `EnemySlowSystem.ApplySlow`'a çevir.

- [ ] **Step 5: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests` (EditMode).
Beklenen: 0 error, **67/67 PASS** (bu görev test eklemez).

- [ ] **Step 6: Playmode duman testi**

`execute_code` ile playmode'da: bir GPU düşman spawn et, `EnemySlowSystem.ApplySlow(proxy, 0.5f, 5f)` uygula, sonra aura tick'ini simüle etmek için `EnemySlowSystem.ApplySlow(proxy, 0.25f, 0.75f)` uygula, `EnemySlowSystem.ActiveSlowCount` ve tablodaki etkin yüzdeyi oku.
Beklenen: kayıt sayısı **1** (iki kayıt değil), etkin yüzde **0.5** (zayıf aura güçlü totem slow'unu EZMEZ — `SlowTable` max alır).
Bu, düzeltmenin asıl amacının kanıtıdır.

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs
git commit -F - <<'EOF'
faz6: unify player slow aura into EnemySlowSystem

Frost aurasi GPU'ya dogrudan SetSpeedMultiplier yaziyordu; SET semantigi
oldugu icin totem slow'u ile birbirini eziyordu (canli bug, Aura.asset
slowPercentage 0.25 dagitilmis). Surekli aura artik tick basina kisa
sureli EnemySlowSystem.ApplySlow olarak yaziliyor; elle tutulan reset
defteri silindi. SlowTable artik GPU hizinin tek yazicisi.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 2: DotTable — saf süreli-hasar defteri + testler

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/DotTable.cs`
- Test: `Assets/meuthings/Tests/EditMode/DotTableTests.cs`

**Interfaces:**
- Consumes: yok (saf C#, `System.Collections.Generic` dışında bağımlılık yok)
- Produces:
  - `Shaman.FusionCore.DotChannel` — `enum { Bleed = 0, Burn = 1 }`
  - `Shaman.FusionCore.DotHit` — `struct { public int key; public float damage; }`
  - `Shaman.FusionCore.DotTable` — `int Count { get; }`, `bool Apply(int key, DotChannel channel, float dps, float duration, float now)`, `void Tick(float now, float deltaTime, List<DotHit> hitsOut)`, `void RemoveEnemy(int key)`, `void Clear()`

**Semantik kararlar (SlowTable ile bilinçli olarak aynı):**
- Kanal başına tek kayıt: `dps = max(mevcut, yeni)`, `bitiş = max(mevcut bitiş, now + süre)`. Yeni vuruş **yığmaz, yeniler** (§5 slow kuralının DoT'a taşınması).
- Kanallar **bağımsızdır**: Bleed ve Burn aynı düşmanda ayrı ayrı işler; hasarları `Tick` çıktısında düşman başına **tek** `DotHit`'te toplanır (tek `TakeDamage` çağrısı → tek hasar yazısı).
- `Tick` önce süresi dolanları atar, sonra kalanları `deltaTime` kadar işletir. Süresi tick aralığı içinde dolan bir kaydın son kısmi tick'i kaybolur; sapma `deltaTime × dps` ile sınırlıdır ve kabul edilmiştir.
- Anahtar (`key`) çağıranın alanıdır; Unity tarafında `gpuIndex` verilir.

- [ ] **Step 1: Başarısız testi yaz**

`Assets/meuthings/Tests/EditMode/DotTableTests.cs`:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

namespace Shaman.FusionCore.Tests
{
    /// <summary>
    /// DotTable saf mantık testleri (FUSION_DESIGN §7 — Asena kanaması, Faz 7-8 yanma).
    /// Semantik SlowTable ile bilinçli olarak aynı: en güçlü kazanır, süre yenilenir.
    /// </summary>
    public class DotTableTests
    {
        private DotTable _table;
        private List<DotHit> _hits;

        [SetUp]
        public void SetUp()
        {
            _table = new DotTable();
            _hits = new List<DotHit>();
        }

        [Test]
        public void Tick_EmptyTable_ProducesNoHits()
        {
            _table.Tick(1f, 0.5f, _hits);
            Assert.AreEqual(0, _hits.Count);
        }

        [Test]
        public void Apply_ThenTick_DamageEqualsDpsTimesDelta()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Tick(0.5f, 0.5f, _hits);

            Assert.AreEqual(1, _hits.Count);
            Assert.AreEqual(7, _hits[0].key);
            Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
        }

        [Test]
        public void Apply_WeakerDpsOnSameChannel_KeepsStrongerDps()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Apply(7, DotChannel.Bleed, 4f, 3f, 0f);
            _table.Tick(0.5f, 0.5f, _hits);

            Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
        }

        [Test]
        public void Apply_StrongerDpsOnSameChannel_ReplacesDps()
        {
            _table.Apply(7, DotChannel.Bleed, 4f, 3f, 0f);
            _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Tick(0.5f, 0.5f, _hits);

            Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
        }

        [Test]
        public void Apply_ShorterDurationOnSameChannel_KeepsLongerEnd()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
            _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
            _table.Tick(3f, 0.5f, _hits);

            Assert.AreEqual(1, _hits.Count, "Uzun süre korunmalıydı");
        }

        [Test]
        public void Apply_LongerDurationOnSameChannel_ExtendsEnd()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
            _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
            _table.Tick(3f, 0.5f, _hits);

            Assert.AreEqual(1, _hits.Count, "Süre uzatılmalıydı");
        }

        [Test]
        public void Apply_TwoChannelsSameEnemy_AggregatedIntoSingleHit()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Apply(7, DotChannel.Burn, 6f, 3f, 0f);
            _table.Tick(0.5f, 0.5f, _hits);

            Assert.AreEqual(1, _hits.Count, "Düşman başına tek DotHit olmalı");
            Assert.AreEqual(8f, _hits[0].damage, 0.0001f);
        }

        [Test]
        public void Apply_TwoChannelsSameEnemy_CountsAsTwoEntries()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Apply(7, DotChannel.Burn, 6f, 3f, 0f);

            Assert.AreEqual(2, _table.Count);
        }

        [Test]
        public void Apply_TwoEnemies_ProducesSeparateHits()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Apply(9, DotChannel.Bleed, 10f, 3f, 0f);
            _table.Tick(0.5f, 0.5f, _hits);

            Assert.AreEqual(2, _hits.Count);
        }

        [Test]
        public void Tick_AfterExpiry_ProducesNoHit()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
            _table.Tick(2f, 0.5f, _hits);

            Assert.AreEqual(0, _hits.Count);
        }

        [Test]
        public void Tick_AfterExpiry_RemovesEntry()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
            _table.Tick(2f, 0.5f, _hits);

            Assert.AreEqual(0, _table.Count);
        }

        [Test]
        public void RemoveEnemy_ClearsAllChannelsForThatEnemy()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
            _table.Apply(7, DotChannel.Burn, 10f, 5f, 0f);
            _table.RemoveEnemy(7);

            Assert.AreEqual(0, _table.Count);
        }

        [Test]
        public void RemoveEnemy_DoesNotAffectOtherEnemies()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
            _table.Apply(9, DotChannel.Bleed, 10f, 5f, 0f);
            _table.RemoveEnemy(7);

            Assert.AreEqual(1, _table.Count);
        }

        [Test]
        public void Apply_NonPositiveDpsOrDuration_Ignored()
        {
            _table.Apply(7, DotChannel.Bleed, 0f, 5f, 0f);
            _table.Apply(8, DotChannel.Bleed, -3f, 5f, 0f);
            _table.Apply(9, DotChannel.Bleed, 10f, 0f, 0f);
            _table.Apply(10, DotChannel.Bleed, 10f, -1f, 0f);

            Assert.AreEqual(0, _table.Count);
        }

        [Test]
        public void Clear_EmptiesTable()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
            _table.Apply(9, DotChannel.Burn, 10f, 5f, 0f);
            _table.Clear();

            Assert.AreEqual(0, _table.Count);
        }
    }
}
```

- [ ] **Step 2: Testin başarısız olduğunu doğrula**

`refresh_unity` → `read_console`.
Beklenen: **CS0246** — `DotTable` / `DotChannel` / `DotHit` tipleri bulunamadı. Bu RED kanıtıdır; üretim sınıfı yazılmadan önce görülmesi zorunludur.

- [ ] **Step 3: Minimal implementasyonu yaz**

`Assets/meuthings/Scripts/FusionCore/DotTable.cs`:

```csharp
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Süreli hasar kanalları. Bleed = Asena (Faz 6); Burn = Ak Ana / Ötüken Ana (Faz 7-8).
    /// Değerler anahtar hesabında kullanılır — sıra DEĞİŞTİRİLMEMELİ.
    /// </summary>
    public enum DotChannel
    {
        Bleed = 0,
        Burn = 1
    }

    /// <summary>Bir tick'te tek bir düşmana yazılacak toplam DoT hasarı.</summary>
    public struct DotHit
    {
        public int key;
        public float damage;
    }

    /// <summary>
    /// Süreli hasar defteri. Saf mantık — Unity bağımlılığı yok (asmdef references boş).
    ///
    /// Semantik SlowTable ile bilinçli olarak AYNI (§5):
    /// kanal başına dps = max(mevcut, yeni), bitiş = max(mevcut, now + süre).
    /// Yeni vuruş yığmaz, YENİLER.
    ///
    /// Kanallar bağımsız işler ama Tick çıktısında düşman başına TEK DotHit'te
    /// toplanır — böylece Unity tarafında tek TakeDamage çağrısı olur.
    ///
    /// Anahtar çağıranın alanıdır; Unity tarafında gpuIndex verilir. gpuIndex
    /// free-list'ten geri dönüştüğü için despawn'da RemoveEnemy ÇAĞRILMAK ZORUNDA.
    /// </summary>
    public class DotTable
    {
        private const int CHANNEL_COUNT = 2;

        private struct Entry
        {
            public float dps;
            public float endTime;
        }

        // Anahtar: key * CHANNEL_COUNT + (int)channel
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _expiredScratch = new List<int>(32);
        private readonly Dictionary<int, float> _aggregateScratch = new Dictionary<int, float>();

        /// <summary>Aktif kayıt sayısı (kanal başına ayrı sayılır).</summary>
        public int Count => _entries.Count;

        private static int ComposeKey(int key, DotChannel channel)
            => key * CHANNEL_COUNT + (int)channel;

        private static int DecomposeKey(int composed)
            => composed / CHANNEL_COUNT;

        /// <summary>
        /// DoT uygula. Dönüş: etkin DPS arttıysa true (yalnız süre yenilendiyse false).
        /// </summary>
        public bool Apply(int key, DotChannel channel, float dps, float duration, float now)
        {
            if (dps <= 0f || duration <= 0f) return false;

            int composed = ComposeKey(key, channel);
            float end = now + duration;

            if (_entries.TryGetValue(composed, out Entry e))
            {
                float newDps = dps > e.dps ? dps : e.dps;
                float newEnd = end > e.endTime ? end : e.endTime;
                bool dpsChanged = newDps > e.dps;
                _entries[composed] = new Entry { dps = newDps, endTime = newEnd };
                return dpsChanged;
            }

            _entries[composed] = new Entry { dps = dps, endTime = end };
            return true;
        }

        /// <summary>
        /// Süresi dolanları atar, kalanları deltaTime kadar işletir ve düşman başına
        /// toplanmış hasarı hitsOut'a yazar. hitsOut TEMİZLENMEZ — çağıran Clear() eder.
        ///
        /// Süresi tick aralığı içinde dolan kaydın son kısmi tick'i kaybolur;
        /// sapma deltaTime × dps ile sınırlıdır ve kabul edilmiştir.
        /// </summary>
        public void Tick(float now, float deltaTime, List<DotHit> hitsOut)
        {
            if (_entries.Count == 0) return;

            _expiredScratch.Clear();
            foreach (var kv in _entries)
            {
                if (kv.Value.endTime <= now) _expiredScratch.Add(kv.Key);
            }
            for (int i = 0; i < _expiredScratch.Count; i++)
                _entries.Remove(_expiredScratch[i]);

            if (_entries.Count == 0 || deltaTime <= 0f || hitsOut == null) return;

            _aggregateScratch.Clear();
            foreach (var kv in _entries)
            {
                int enemyKey = DecomposeKey(kv.Key);
                float dmg = kv.Value.dps * deltaTime;
                _aggregateScratch.TryGetValue(enemyKey, out float acc);
                _aggregateScratch[enemyKey] = acc + dmg;
            }

            foreach (var kv in _aggregateScratch)
                hitsOut.Add(new DotHit { key = kv.Key, damage = kv.Value });
        }

        /// <summary>Bir düşmanın TÜM kanallarını sil (despawn / slot geri dönüşümü).</summary>
        public void RemoveEnemy(int key)
        {
            for (int c = 0; c < CHANNEL_COUNT; c++)
                _entries.Remove(key * CHANNEL_COUNT + c);
        }

        public void Clear()
        {
            _entries.Clear();
            _expiredScratch.Clear();
            _aggregateScratch.Clear();
        }
    }
}
```

- [ ] **Step 4: Testlerin geçtiğini doğrula**

`refresh_unity` → `read_console` (0 error) → `run_tests` (EditMode).
Beklenen: **82/82 PASS** (67 mevcut + 15 yeni).

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/DotTable.cs \
        Assets/meuthings/Scripts/FusionCore/DotTable.cs.meta \
        Assets/meuthings/Tests/EditMode/DotTableTests.cs \
        Assets/meuthings/Tests/EditMode/DotTableTests.cs.meta
git commit -F - <<'EOF'
faz6: add pure DotTable with 15 EditMode tests

Kanal basina (Bleed/Burn) dps + bitis zamani tutan saf sureli-hasar defteri.
Semantik SlowTable ile ayni: en guclu kazanir, sure yenilenir, yigmaz.
Kanallar bagimsiz isler; Tick ciktisinda dusman basina tek DotHit'e toplanir.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 3: EnemyDotSystem — Unity sarmalayıcısı + GPU manager kancaları

**Files:**
- Create: `Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs`
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs` (3 nokta: `Update`, `DespawnEnemy`, teardown)

**Interfaces:**
- Consumes: `Shaman.FusionCore.DotTable`, `DotChannel`, `DotHit` (Task 2); `EnemyProxy.TakeDamage`, `EnemyProxy.isDead`, `EnemyProxy.gpuIndex`; `EnemyGPUManager.Instance.GetProxy(int)`
- Produces:
  - `EnemyDotSystem.ApplyDot(EnemyProxy proxy, DotChannel channel, float dps, float duration)` — Task 4 (Asena) ve Faz 7-8 (yanma) bunu çağırır
  - `EnemyDotSystem.ActiveDotCount { get; }` — doğrulama/soak testi için
  - `EnemyDotSystem.Tick()`, `EnemyDotSystem.OnEnemyDespawned(int gpuIndex)`, `EnemyDotSystem.Clear()` — yalnız `EnemyGPUManager` çağırır

- [ ] **Step 1: EnemyDotSystem'i yaz**

`Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs`:

```csharp
using System.Collections.Generic;
using UnityEngine;
using Shaman.FusionCore;

/// <summary>
/// GPU düşmanları için merkezi süreli hasar (DoT) yönetimi.
///
/// EnemySlowSystem'in birebir ikizi — aynı yaşam döngüsü kancalarına bağlanır.
/// Neden merkezi: her kule kendi coroutine'ini tutarsa düşman despawn'ında
/// sızıntı ve slot geri dönüşümünde yanlış hedef hasarı oluşur.
///
/// gpuIndex free-list'ten geri dönüştüğü için despawn'da kayıt SİLİNMEK ZORUNDA.
/// </summary>
public static class EnemyDotSystem
{
    /// <summary>DoT hasarının uygulanma aralığı (saniye). Hasar yazısı sıklığını da belirler.</summary>
    private const float TICK_INTERVAL = 0.5f;

    private static readonly DotTable _table = new DotTable();
    private static readonly List<DotHit> _hitBuffer = new List<DotHit>(64);
    private static float _nextTickTime;

    /// <summary>Şu an DoT altındaki kanal sayısı (doğrulama/soak testi).</summary>
    public static int ActiveDotCount => _table.Count;

    /// <summary>
    /// Süreli hasar uygula. dps ve duration çağıranın hesapladığı NİHAİ değerlerdir.
    /// Aynı kanala gelen yeni vuruş yığmaz, süreyi yeniler (en güçlü dps kazanır).
    /// </summary>
    public static void ApplyDot(EnemyProxy proxy, DotChannel channel, float dps, float duration)
    {
        if (proxy == null || proxy.isDead) return;
        if (dps <= 0f || duration <= 0f) return;

        _table.Apply(proxy.gpuIndex, channel, dps, duration, Time.time);
    }

    /// <summary>
    /// Sabit aralıklı hasar uygulaması. EnemyGPUManager.Update başında çağrılır.
    /// </summary>
    public static void Tick()
    {
        if (_table.Count == 0) return;
        if (Time.time < _nextTickTime) return;
        _nextTickTime = Time.time + TICK_INTERVAL;

        _hitBuffer.Clear();
        _table.Tick(Time.time, TICK_INTERVAL, _hitBuffer);
        if (_hitBuffer.Count == 0) return;

        var mgr = EnemyGPUManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < _hitBuffer.Count; i++)
        {
            var proxy = mgr.GetProxy(_hitBuffer[i].key);
            if (proxy == null || proxy.isDead) continue;
            // CLAUDE.md: HP'ye asla dokunma — daima TakeDamage
            proxy.TakeDamage(_hitBuffer[i].damage);
        }
    }

    /// <summary>
    /// Slot geri dönüşümü koruması — DespawnEnemy içinden çağrılır.
    /// Ölüm de despawn'dan geçtiği için tek kanca yeterli.
    /// </summary>
    public static void OnEnemyDespawned(int gpuIndex)
    {
        _table.RemoveEnemy(gpuIndex);
    }

    /// <summary>Sahne/manager teardown'ında tabloyu boşalt (static state sızıntısı yok).</summary>
    public static void Clear()
    {
        _table.Clear();
        _hitBuffer.Clear();
        _nextTickTime = 0f;
    }
}
```

- [ ] **Step 2: EnemyGPUManager'a üç kancayı ekle**

`EnemyGPUManager.cs` içinde `EnemySlowSystem`'in geçtiği üç yerin **hemen altına** ikizini ekle.

`Update` (~satır 866):

```csharp
        EnemySlowSystem.Tick();
        EnemyDotSystem.Tick();
```

`DespawnEnemy` (~satır 543):

```csharp
        EnemySlowSystem.OnEnemyDespawned(index);
        EnemyDotSystem.OnEnemyDespawned(index);
```

Teardown (~satır 1380):

```csharp
        EnemySlowSystem.Clear();
        EnemyDotSystem.Clear();
```

Bu üç noktayı doğrulamak için:

```bash
grep -n "EnemySlowSystem\.\|EnemyDotSystem\." Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs
```

Beklenen: her `EnemySlowSystem.X` satırının hemen ardından karşılık gelen `EnemyDotSystem.X` satırı — toplam 6 satır.

- [ ] **Step 3: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **82/82 PASS**.

- [ ] **Step 4: Playmode sızıntı testi**

`execute_code` ile: bir GPU düşman spawn et → `EnemyDotSystem.ApplyDot(proxy, DotChannel.Bleed, 5f, 10f)` → `ActiveDotCount` oku → `EnemyGPUManager.Instance.DespawnEnemy(proxy.gpuIndex)` → `ActiveDotCount` tekrar oku.
Beklenen: sırasıyla **1** ve **0**. Kabul kriteri 2'nin (sızıntı yok) doğrudan kanıtıdır.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs \
        Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs.meta \
        Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs
git commit -F - <<'EOF'
faz6: add EnemyDotSystem and wire GPU manager hooks

DotTable'in Unity sarmalayicisi; EnemySlowSystem'in birebir ikizi.
Update basinda tick, DespawnEnemy'de temizlik, teardown'da Clear.
Hasar yalniz proxy.TakeDamage ile yaziliyor.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 4: Veri-güdümlü yıldız on-hit efektleri (Semrük, Asena, Hüma, Kök Böri)

> **Neden yeni attack tipleri değil:** Bu dört yıldızın mekaniği "vuruş anında ekstra bir şey yap"tır — hedefleme, mermi uçuşu ve mana akışı aynıdır. Ayrı `TowerAttackData` alt sınıfı + ayrı davranış açmak dört kez `TowerProjectileAttack`'ı kopyalamak demektir (DRY ihlali). Bunun yerine `TowerAttackData`'ya opsiyonel bir efekt bloğu eklenir; sıfır değerler mevcut kuleleri hiç etkilemez. Emsal: `Tower.HasSplash` / `HasManaSiphon` zaten upgrade tarafından açılan aynı şekilli efektlerdir ve `ApplySplashDamage` yeniden kullanılır.

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs`

**Interfaces:**
- Consumes: `EnemyDotSystem.ApplyDot` (Task 3), `Shaman.FusionCore.DotChannel` (Task 2), mevcut `ApplySplashDamage(Vector3, float, float)`, mevcut `ownerTower.AddMana(float)`
- Produces: `TowerAttackData` üzerinde `starAoeRadius`, `starAoeDamageMultiplier`, `starBleedDps`, `starBleedDuration`, `starManaOnKill`, `starBonusTargets`, `starBonusTargetDamageMultiplier` alanları — Task 8 bu alanları asset'lerde doldurur.

- [ ] **Step 1: TowerAttackData'ya yıldız efekt bloğunu ekle**

`TowerAttackData.cs` içinde `[Header("Upgrade Stats (Optional)")]` bloğunun **üstüne** ekle:

```csharp
    [Header("Yıldız Kimlik Efektleri (FUSION_DESIGN §7-§8)")]
    [Tooltip("Semrük: vuruş noktasında AoE patlama yarıçapı. 0 = patlama yok.")]
    public float starAoeRadius = 0f;

    [Tooltip("AoE patlamanın ana hasara oranı (0.5 = yarısı).")]
    [Range(0f, 2f)]
    public float starAoeDamageMultiplier = 0.5f;

    [Tooltip("Asena: vuruşta uygulanan kanama hasarı (saniye başına). 0 = kanama yok.")]
    public float starBleedDps = 0f;

    [Tooltip("Kanama süresi (saniye). Yeni vuruş süreyi yeniler, yığmaz.")]
    public float starBleedDuration = 0f;

    [Tooltip("Hüma: bu saldırının ÖLDÜRDÜĞÜ düşman başına kuleye dönen mana. 0 = yok.")]
    public float starManaOnKill = 0f;

    [Tooltip("Kök Böri: her atışta ek olarak vurulan hedef sayısı. 0 = tek hedef.")]
    public int starBonusTargets = 0;

    [Tooltip("Ek hedeflere giden hasarın ana hasara oranı.")]
    [Range(0f, 1f)]
    public float starBonusTargetDamageMultiplier = 0.6f;
```

- [ ] **Step 2: GPU vuruş yolunu genişlet**

`TowerProjectileAttack.HandleProxyImpact` metodunu tamamen aşağıdakiyle değiştir:

```csharp
    /// <summary>
    /// GPU proxy impact: hasar + slow/kanama/mana + yıldız AoE + splash/pierce.
    /// isBonusTarget: Kök Böri ek hedefi — mana iadesi ve AoE yalnız ana hedefte işler.
    /// </summary>
    private void HandleProxyImpact(EnemyProxy proxy, float damage, bool isBonusTarget = false)
    {
        if (proxy == null || proxy.isDead) return;

        Vector3 impactPos = proxy.position;
        proxy.TakeDamage(damage);

        // TakeDamage senkron: isDead hemen guncellenir — oldurme atfi burada kesin.
        bool killedByThisHit = proxy.isDead;

        // Slow (Umay tabanı / Umay küpü) — hasar sonrası, ölmediyse
        float slowPct = GetEffectiveSlowOnHit();
        if (slowPct > 0f && !killedByThisHit)
        {
            EnemySlowSystem.ApplySlow(proxy, slowPct, GetEffectiveSlowDuration());
        }

        // Asena: kanama (DoT). SlowTable kaynak-agnostiktir, DoT kendi defterini tutar.
        if (_data.starBleedDps > 0f && _data.starBleedDuration > 0f && !killedByThisHit)
        {
            EnemyDotSystem.ApplyDot(proxy, Shaman.FusionCore.DotChannel.Bleed,
                _data.starBleedDps, _data.starBleedDuration);
        }

        // Hüma: yalnız SON VURUŞU bu saldırının yaptığı ölümde mana iadesi.
        // Ek hedeflerde uygulanmaz — mermi başına tek iade.
        if (!isBonusTarget && _data.starManaOnKill > 0f && killedByThisHit)
        {
            ownerTower.AddMana(_data.starManaOnKill);
        }

        // Mana Siphon (upgrade kaynaklı — yıldız mekaniğinden bağımsız)
        if (ownerTower.HasManaSiphon && killedByThisHit)
        {
            ownerTower.AddMana(ownerTower.ManaPerKill);
        }

        // Semrük: vuruş noktasında AoE patlama. Ek hedeflerde tetiklenmez.
        if (!isBonusTarget && _data.starAoeRadius > 0f)
        {
            ApplySplashDamage(impactPos, damage * _data.starAoeDamageMultiplier, _data.starAoeRadius);
        }

        // Splash (upgrade kaynaklı)
        if (ownerTower.HasSplash && ownerTower.SplashRadius > 0)
        {
            ApplySplashDamage(impactPos, damage * ownerTower.SplashDamageMultiplier, ownerTower.SplashRadius);
        }

        // Pierce
        if (ownerTower.HasPierce && ownerTower.PierceCount > 0)
        {
            ApplyPierceDamage(impactPos, damage * ownerTower.PierceDamageMultiplier, ownerTower.PierceCount);
        }
    }
```

- [ ] **Step 3: CPU vuruş yolunu aynı efektlerle hizala**

`HandleImpact` içinde, `primaryEnemy.TakeDamage(damage);` satırından hemen sonra `bool killedByThisHit` türet ve mevcut mana-siphon dalını onunla değiştir. `HandleImpact` metodunun `primaryEnemy.TakeDamage(damage);` satırından sonraki gövdesini şununla değiştir:

```csharp
        // Enemy.TakeDamage de senkron: IsDead hemen guncellenir.
        bool killedByThisHit = primaryEnemy.IsDead;

        // Slow (CPU dusman) — Enemy.ApplySlow zaten en-guclu-kazanir + sure yenileme yapiyor
        float slowPctCpu = GetEffectiveSlowOnHit();
        if (slowPctCpu > 0f && !killedByThisHit)
        {
            primaryEnemy.ApplySlow(slowPctCpu, GetEffectiveSlowDuration());
        }

        // Coordinator: Hasarı onayla (rezervasyondan düş)
        if (TowerDamageCoordinator.Instance != null)
        {
            TowerDamageCoordinator.Instance.ConfirmDamage(primaryEnemy, damage);
        }

        // Hüma: öldüren vuruşta mana iadesi
        if (_data.starManaOnKill > 0f && killedByThisHit)
        {
            ownerTower.AddMana(_data.starManaOnKill);
        }

        // Mana Siphon kontrolü
        if (ownerTower.HasManaSiphon && killedByThisHit)
        {
            ownerTower.AddMana(ownerTower.ManaPerKill);
        }

        // Semrük: AoE patlama
        if (_data.starAoeRadius > 0f)
        {
            ApplySplashDamage(target.position, damage * _data.starAoeDamageMultiplier, _data.starAoeRadius);
        }

        // Splash damage kontrolü
        if (ownerTower.HasSplash && ownerTower.SplashRadius > 0)
        {
            ApplySplashDamage(target.position, damage * ownerTower.SplashDamageMultiplier, ownerTower.SplashRadius);
        }

        // Pierce kontrolü
        if (ownerTower.HasPierce && ownerTower.PierceCount > 0)
        {
            ApplyPierceDamage(target.position, damage * ownerTower.PierceDamageMultiplier, ownerTower.PierceCount);
        }
```

> **Not:** CPU düşmanda kanama uygulanmaz — `EnemyDotSystem` GPU-only'dir ve CPU `Enemy` yol dışıdır (CLAUDE.md: GPU birincil sistemdir). Asena CPU düşmanla karşılaşırsa yalnız slow uygular. Bu bilinçli bir kapsam sınırıdır; Faz 9'da CPU `Enemy` emekli edilirse konu kapanır.

- [ ] **Step 4: Kök Böri ek hedeflerini attack data'dan besle**

`TryAttack` içinde multi-target koşulunu attack data'yı da kapsayacak biçimde genelleştir. Metodun başına bir yardımcı ekle ve iki koşulu onunla değiştir.

`TowerProjectileAttack` sınıfına ekle:

```csharp
    /// <summary>
    /// Toplam ek hedef sayısı: upgrade kaynaklı multi-target + yıldız kimliği (Kök Böri).
    /// </summary>
    private int TotalBonusTargets
    {
        get
        {
            int fromUpgrade = (ownerTower != null && ownerTower.HasMultiTarget)
                ? ownerTower.AdditionalTargets : 0;
            int fromStar = _data != null ? _data.starBonusTargets : 0;
            return fromUpgrade + fromStar;
        }
    }

    /// <summary>Ek hedeflere giden hasar oranı — yıldız değeri upgrade değerini ezmez, küçüğü alınır.</summary>
    private float BonusTargetDamageMultiplier
    {
        get
        {
            float fromStar = _data != null ? _data.starBonusTargetDamageMultiplier : 1f;
            if (ownerTower == null || !ownerTower.HasMultiTarget) return fromStar;
            return Mathf.Min(fromStar, ownerTower.SplitDamageMultiplier);
        }
    }
```

`TryAttack` içindeki iki koşulu değiştir:

```csharp
            if (ownerTower.HasMultiTarget && ownerTower.AdditionalTargets > 0)
```
→
```csharp
            if (TotalBonusTargets > 0)
```

(İki yerde geçer: CPU dalı ve GPU dalı.)

`PerformMultiTargetAttack` ve `PerformMultiTargetAttackGPU` içindeki `ownerTower.AdditionalTargets` argümanını `TotalBonusTargets` ile değiştir; `StartCoroutine(PerformMultiTargetAttack(target, effectiveRange))` çağrıları değişmez çünkü sayı `FindAdditionalTargets`'a metod içinden geçiriliyor:

```csharp
        FindAdditionalTargets(null, range, TotalBonusTargets, additionalTargets, additionalProxies);
```
ve
```csharp
        FindAdditionalTargets(primaryTarget, range, TotalBonusTargets, additionalTargets, additionalProxies);
```

GPU ek hedef çağrılarına bonus bayrağını ve hasar oranını geçir. Her iki coroutine'deki GPU döngüsünde:

```csharp
            FireProjectileAtProxy(proxy);
```
→
```csharp
            FireProjectileAtProxy(proxy, true);
```

`FireProjectileAtProxy` imzasını ve hasar/impact hattını güncelle:

```csharp
    private void FireProjectileAtProxy(EnemyProxy proxy, bool isBonusTarget = false)
    {
        if (proxy == null || proxy.isDead) return;

        // Kuleye donme
        Vector3 dir = (proxy.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        float damage = GetEffectiveDamage();
        if (isBonusTarget) damage *= BonusTargetDamageMultiplier;
```

(gövdenin geri kalanı aynı) ve callback:

```csharp
            System.Action onImpact = () =>
            {
                HandleProxyImpact(capturedProxy, finalDamage, isBonusTarget);
            };
```

CPU ek hedeflerinde `FireProjectile(target, true)` zaten `ownerTower.SplitDamageMultiplier` uyguluyor; `isSplitDamage` dalını yıldız oranını da kapsayacak biçimde güncelle:

```csharp
        float damage = GetEffectiveDamage();
        if (isSplitDamage)
        {
            damage *= BonusTargetDamageMultiplier;
        }
```

- [ ] **Step 5: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **82/82 PASS** (bu görev test eklemez — davranış Unity'ye bağımlı, playmode'da doğrulanır).

- [ ] **Step 6: Regresyon kontrolü — mevcut kuleler etkilenmedi**

`grep` ile hiçbir mevcut attack asset'inin yeni alanları taşımadığını doğrula (varsayılan 0 → davranış değişmez):

```bash
grep -l "starAoeRadius" Assets/meuthings/Data/TowerAttacks/*.asset
```

Beklenen: **boş çıktı** (Unity serileştirmesi yeni alanları asset'lere yazana kadar; yazsa bile değerler 0'dır). `read_console`'da yeni uyarı olmamalı.

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs
git commit -F - <<'EOF'
faz6: add data-driven star on-hit effects to tower projectile attack

TowerAttackData'ya yildiz efekt blogu: AoE patlama (Semruk), kanama
(Asena), oldurmede mana (Huma), ek hedef (Kok Bori). Varsayilanlar 0 —
mevcut kuleler etkilenmez. Oldurme atfi TakeDamage senkron oldugu icin
vurus noktasinda kesin.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 5: Kimlik çarpanı kanalı + Bozkurt frenzy

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Create: `Assets/meuthings/Scripts/Building/TowerFrenzy.cs`

**Interfaces:**
- Consumes: `Tower.EffectiveData`, `Tower.IsPassive`, `Tower.IsDead`, mevcut `ConfigureIdentityComponents` deseni (`TowerManaAura` emsali)
- Produces:
  - `Tower.IdentityDamageMultiplier { get; set; }` — varsayılan `1f`; kimlik component'lerinin yazdığı **tek** hasar kanalı
  - `Tower.IdentityCooldownMultiplier { get; set; }` — varsayılan `1f`; kimlik component'lerinin yazdığı **tek** hız kanalı
  - `Tower.NotifyAttackLanded()` — attack davranışları vuruş bildirir; `TowerFrenzy` bunu dinler
  - `TowerData.frenzyAttackSpeedPerHit`, `frenzyMaxBonus`, `frenzyDuration` — Task 8 `Bozkurt.asset`'te doldurur
  - Task 6 (`TowerRitualBuff`) aynı iki çarpanı kullanır

> **Neden tek kanal:** Bozkurt (hız) ve Kam (hasar + hız) aynı türden bir şey yapıyor. İki ayrı çarpan çifti yerine tek çift açmak `GetEffectiveDamage`/`GetEffectiveCooldown`'a tek kanca ekler ve gelecekteki kimliklerin de aynı yoldan geçmesini zorlar. Çarpanlar **çarpımsaldır** (`StackDamageMultiplier` ile aynı model), toplamsal değil.

- [ ] **Step 1: Tower'a kimlik çarpanlarını ve vuruş bildirimini ekle**

`Tower.cs` içinde `StackDamageMultiplier` özelliğinin (~satır 135) hemen altına ekle:

```csharp
    /// <summary>
    /// Kimlik component'lerinin (TowerFrenzy, TowerRitualBuff) yazdığı hasar çarpanı.
    /// Çarpımsaldır — StackDamageMultiplier ile birlikte uygulanır.
    /// Kimlik değiştiğinde 1f'e sıfırlanır (ConfigureIdentityComponents).
    /// </summary>
    public float IdentityDamageMultiplier { get; set; } = 1f;

    /// <summary>
    /// Kimlik component'lerinin yazdığı cooldown çarpanı (küçük = hızlı).
    /// Çarpımsaldır — StackCooldownMultiplier ile birlikte uygulanır.
    /// </summary>
    public float IdentityCooldownMultiplier { get; set; } = 1f;

    /// <summary>
    /// Bir saldırı hedefe ateşlendiğinde attack davranışı tarafından çağrılır.
    /// Vuruş sayan kimlikler (Bozkurt frenzy) bu olaya bağlanır.
    /// Instance event — kule yok olunca abonelik de gider, sızıntı yok.
    /// </summary>
    public event Action OnAttackLanded;

    public void NotifyAttackLanded() => OnAttackLanded?.Invoke();
```

- [ ] **Step 2: Attack davranışlarını çarpanlara ve bildirime bağla**

`TowerAttackBehaviour.GetEffectiveDamage` içinde `baseDmg *= ownerTower.StackDamageMultiplier;` satırının **altına** ekle:

```csharp
            baseDmg *= ownerTower.IdentityDamageMultiplier;  // Bozkurt/Kam kimlik buff'ı
```

`GetEffectiveCooldown` içinde `cd *= ownerTower.StackCooldownMultiplier;` satırının **altına** ekle:

```csharp
            cd *= ownerTower.IdentityCooldownMultiplier;     // Bozkurt frenzy / Kam ritual
```

`TowerProjectileAttack.FireProjectile` ve `FireProjectileAtProxy` içinde, mermi başarıyla ateşlendikten sonra (`arcController.Fire(...)` çağrısının hemen ardından) ekle:

```csharp
            ownerTower.NotifyAttackLanded();
```

> Ek hedeflerde de sayılır — Kök Böri + Bozkurt birlikte gelmez (farklı tabanlar) ama kural tutarlı kalsın.

- [ ] **Step 3: TowerData'ya frenzy alanlarını ekle**

`TowerData.cs` içinde `manaAuraRadius` alanının (~satır 52) altına ekle:

```csharp
    [Header("Bozkurt — Çılgınlık (FUSION_DESIGN §7)")]
    [Tooltip("Her vuruşta eklenen saldırı hızı bonusu (0.08 = +%8). 0 = frenzy yok.")]
    public float frenzyAttackSpeedPerHit = 0f;

    [Tooltip("Frenzy'nin toplam saldırı hızı bonusu tavanı (0.5 = +%50).")]
    public float frenzyMaxBonus = 0.5f;

    [Tooltip("Son vuruştan sonra frenzy'nin tamamen söndüğü süre (saniye).")]
    public float frenzyDuration = 3f;
```

- [ ] **Step 4: TowerFrenzy'yi yaz**

`Assets/meuthings/Scripts/Building/TowerFrenzy.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Bozkurt çılgınlığı (FUSION_DESIGN §7, satır 5): her vuruş saldırı hızını
/// kısa süre yığar. Yığın son vuruştan frenzyDuration sonra tamamen söner.
///
/// KENDİ tavanı vardır (TowerData.frenzyMaxBonus) — ModifierMath.ATTACK_SPEED_CAP
/// ile PAYLAŞMAZ. Gerekçe: stack cap'i üst küplerin katkısını sınırlar; frenzy
/// kulenin kendi kimlik mekaniğidir ve oyuncunun sürdürdüğü bir kaynaktır.
/// İkisi çarpımsal birleşir (IdentityCooldownMultiplier × StackCooldownMultiplier).
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerFrenzy : MonoBehaviour
{
    private Tower _tower;
    private float _currentBonus;
    private float _lastHitTime;

    /// <summary>Mevcut saldırı hızı bonusu (doğrulama/UI için).</summary>
    public float CurrentBonus => _currentBonus;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        if (_tower != null) _tower.OnAttackLanded += HandleAttackLanded;
        _currentBonus = 0f;
        ApplyToTower();
    }

    private void OnDisable()
    {
        if (_tower != null) _tower.OnAttackLanded -= HandleAttackLanded;
        // Devre disi kalirken kanali temiz birak — yoksa kimlik degisince buff kalir
        _currentBonus = 0f;
        ApplyToTower();
    }

    private void HandleAttackLanded()
    {
        if (_tower == null || _tower.EffectiveData == null) return;

        float perHit = _tower.EffectiveData.frenzyAttackSpeedPerHit;
        if (perHit <= 0f) return;

        _currentBonus = Mathf.Min(_currentBonus + perHit, _tower.EffectiveData.frenzyMaxBonus);
        _lastHitTime = Time.time;
        ApplyToTower();
    }

    private void Update()
    {
        if (_currentBonus <= 0f) return;
        if (_tower == null || _tower.EffectiveData == null) return;

        float duration = _tower.EffectiveData.frenzyDuration;
        if (duration <= 0f) return;

        // Son vurustan itibaren dogrusal sonumleme
        float elapsed = Time.time - _lastHitTime;
        if (elapsed < duration) return;

        _currentBonus = 0f;
        ApplyToTower();
    }

    /// <summary>Cooldown çarpanı = 1 / (1 + bonus) — ModifierMath.CooldownMultiplier ile aynı biçim.</summary>
    private void ApplyToTower()
    {
        if (_tower == null) return;
        _tower.IdentityCooldownMultiplier = 1f / (1f + _currentBonus);
    }
}
```

- [ ] **Step 5: ConfigureIdentityComponents'e frenzy'yi bağla**

`Tower.ConfigureIdentityComponents` metodunu şununla değiştir:

```csharp
    private void ConfigureIdentityComponents()
    {
        TowerData effective = EffectiveData;

        // Kimlik degisiminde carpan kanallarini sifirla — eski kimligin buff'i tasinmasin
        IdentityDamageMultiplier = 1f;
        IdentityCooldownMultiplier = 1f;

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
    }
```

> `AddComponent` sonrası `enabled = true` ataması `OnEnable`'ı tetikler ve component kanalı `1f`'e yazar; bu ilk atamadan sonra geldiği için sıra doğrudur.

- [ ] **Step 6: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **82/82 PASS**.

- [ ] **Step 7: Playmode doğrulama**

`execute_code` ile: `Bozkurt.asset`'e geçici `frenzyAttackSpeedPerHit = 0.1f` yazmak yerine, sahnede bir Bozkurt kimliği kurup `tower.NotifyAttackLanded()`'i 3 kez çağır ve `tower.IdentityCooldownMultiplier` oku.
Beklenen: alanlar Task 8'de doldurulacağı için bu adımda `frenzyAttackSpeedPerHit == 0` → çarpan `1f` kalır. **Bu doğrulama Task 8'e ertelenir**; burada yalnız `GetComponent<TowerFrenzy>()`'nin Bozkurt'ta `null` döndüğünü (alan 0 olduğu için component eklenmediğini) ve konsolun temiz olduğunu doğrula.

- [ ] **Step 8: Commit**

```bash
git add Assets/meuthings/Scripts/Building/Tower.cs \
        Assets/meuthings/Scripts/Building/TowerData.cs \
        Assets/meuthings/Scripts/Building/TowerFrenzy.cs \
        Assets/meuthings/Scripts/Building/TowerFrenzy.cs.meta \
        Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs
git commit -F - <<'EOF'
faz6: add identity multiplier channel and Bozkurt frenzy

Tower'a IdentityDamageMultiplier/IdentityCooldownMultiplier tek kanali
ve OnAttackLanded bildirimi eklendi; kimlik degisiminde 1f'e sifirlaniyor.
TowerFrenzy vurus basina saldiri hizi yigiyor, kendi tavani var, son
vurustan frenzyDuration sonra soner.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 6: Kam — Ritual sırasında güçlenme

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`ConfigureIdentityComponents`)
- Create: `Assets/meuthings/Scripts/Building/TowerRitualBuff.cs`

**Interfaces:**
- Consumes: `Tower.IdentityDamageMultiplier`, `Tower.IdentityCooldownMultiplier` (Task 5); `GameStateManager.OnGameStateChanged` (static, `Action<GameState, GameState>`); `GameStateManager.Instance.CurrentState`
- Produces: `TowerData.ritualDamageBonus`, `ritualAttackSpeedBonus` — Task 8 `Kam.asset`'te doldurur

> **Çakışma kuralı:** Kam'ın tabanı Umay'dır ve `frenzyAttackSpeedPerHit == 0` olacaktır, yani `TowerFrenzy` ile `TowerRitualBuff` aynı kulede aynı anda etkin olmaz. Yine de ikisi `IdentityCooldownMultiplier`'a yazdığı için kural netleştirilir: **her ikisi de mutlak atama yapar, birikimli değil**; ikisi birden etkinleşirse son yazan kazanır. Bu durum veri düzeyinde engellenmiştir (Task 8 asset değerleri) ve Task 6 Step 5'te doğrulanır.

- [ ] **Step 1: GameStateManager sözleşmesini doğrula**

```bash
grep -n "OnGameStateChanged\|public GameState CurrentState\|enum GameState" -A 8 Assets/meuthings/Scripts/GameStateManager.cs | head -40
```

Beklenen: `public static event Action<GameState, GameState> OnGameStateChanged;` ve `Ritual_Wave` enum üyesi. İmza farklıysa Step 3'teki handler imzasını ona göre düzelt.

- [ ] **Step 2: TowerData'ya ritual alanlarını ekle**

`TowerData.cs` içinde frenzy bloğunun (Task 5) altına ekle:

```csharp
    [Header("Kam — Ritual Buff (FUSION_DESIGN §8, satır 14)")]
    [Tooltip("Ritual_Wave sırasında hasar bonusu (0.4 = +%40). 0 = ritual buff yok.")]
    public float ritualDamageBonus = 0f;

    [Tooltip("Ritual_Wave sırasında saldırı hızı bonusu (0.3 = +%30).")]
    public float ritualAttackSpeedBonus = 0f;
```

- [ ] **Step 3: TowerRitualBuff'ı yaz**

`Assets/meuthings/Scripts/Building/TowerRitualBuff.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Kam'ın Ritual buff'ı (FUSION_DESIGN §8, satır 14): Şaman ayin sırasında güçlenir.
/// Ritual_Wave state'inde hasar ve saldırı hızı bonusu uygulanır, ayin bitince kalkar.
///
/// GameStateManager.OnGameStateChanged STATIC event — OnDisable'da unsubscribe
/// ZORUNLU (CLAUDE.md). Kule yok olduğunda da OnDisable çağrılır.
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerRitualBuff : MonoBehaviour
{
    private Tower _tower;
    private bool _buffActive;

    /// <summary>Buff şu an etkin mi (doğrulama/UI için).</summary>
    public bool IsBuffActive => _buffActive;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        GameStateManager.OnGameStateChanged += HandleStateChanged;

        // Kule ayin ORTASINDA insa edilmis/donusmus olabilir — mevcut state'e gore kur
        bool ritualNow = GameStateManager.Instance != null &&
                         GameStateManager.Instance.CurrentState == GameState.Ritual_Wave;
        SetBuff(ritualNow);
    }

    private void OnDisable()
    {
        GameStateManager.OnGameStateChanged -= HandleStateChanged;
        SetBuff(false);   // kanali temiz birak
    }

    private void HandleStateChanged(GameState oldState, GameState newState)
    {
        SetBuff(newState == GameState.Ritual_Wave);
    }

    private void SetBuff(bool active)
    {
        if (_tower == null) return;

        _buffActive = active;

        if (!active || _tower.EffectiveData == null)
        {
            _tower.IdentityDamageMultiplier = 1f;
            _tower.IdentityCooldownMultiplier = 1f;
            return;
        }

        _tower.IdentityDamageMultiplier = 1f + _tower.EffectiveData.ritualDamageBonus;
        _tower.IdentityCooldownMultiplier = 1f / (1f + _tower.EffectiveData.ritualAttackSpeedBonus);
    }
}
```

- [ ] **Step 4: ConfigureIdentityComponents'e ritual buff'ı bağla**

Task 5'te yazılan `ConfigureIdentityComponents` metodunun **sonuna**, frenzy bloğunun altına ekle:

```csharp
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
```

- [ ] **Step 5: Çakışma olmadığını veri düzeyinde doğrula**

Task 8 sonrası tekrarlanacak; şimdilik kural olarak yaz. `Bozkurt.asset` yalnız `frenzy*`, `Kam.asset` yalnız `ritual*` alanlarını taşımalıdır. Doğrulama komutu (Task 8'den sonra çalıştırılır):

```bash
grep -c "frenzyAttackSpeedPerHit: 0$" Assets/Resources/TowerData/Kam.asset
grep -c "ritualDamageBonus: 0$" Assets/Resources/TowerData/Bozkurt.asset
```

Beklenen: her ikisi de **1** (yani karşı tarafın alanı sıfır).

- [ ] **Step 6: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **82/82 PASS**.

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Scripts/Building/TowerData.cs \
        Assets/meuthings/Scripts/Building/Tower.cs \
        Assets/meuthings/Scripts/Building/TowerRitualBuff.cs \
        Assets/meuthings/Scripts/Building/TowerRitualBuff.cs.meta
git commit -F - <<'EOF'
faz6: add Kam ritual buff identity component

Ritual_Wave state'inde hasar/hiz bonusu; ayin bitince kalkiyor.
OnGameStateChanged static event OnDisable'da unsubscribe ediliyor;
OnEnable mevcut state'i okuyarak ayin ortasinda insa edilen kuleyi de kuruyor.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

> **6a kontrol noktası.** Burada durup ara değerlendirme yapılabilir: derleme temiz, 82/82 PASS, slow bug'ı kapalı, DoT altyapısı ayakta, 6 yıldızın (Semrük, Tulpar, Asena, Hüma, Kök Böri, Bozkurt, Kam) kod tarafı hazır. Kalan iş Tengri'nin yeni attack tipi + asset doldurma.

---

## Task 7: Tengri — periyodik zincir yıldırım

**Files:**
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs`
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`ConfigureAttackBehaviours` — tip eşleme)

**Interfaces:**
- Consumes: `TowerAttackBehaviour` (soyut taban), `EnemyGPUManager.Instance.GetEnemiesInRadius`, `EnemyGPUManager.Instance.GetNearestEnemy`, `SimpleObjectPool.Instance.SpawnFromPool`
- Produces: `TowerChainLightningData : TowerAttackData` ve `TowerChainLightningAttack : TowerAttackBehaviour` — Task 8 `Tengri_Yildirim.asset`'i bu tipe çevirir

> **Neden gerçekten yeni bir tip:** Tengri "periyodik"tir — normal saldırı cooldown döngüsünün dışında kendi zamanlayıcısı vardır ve mermi uçurmaz, hedeften hedefe sıçrar. `TowerProjectileAttack`'ın hedefleme + mermi + arc hattı bu davranışa uymaz.

- [ ] **Step 1: Veri sınıfını yaz**

`Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Tengri zincir yıldırımı (FUSION_DESIGN §8, satır 1).
/// Normal saldırı cooldown'ından BAĞIMSIZ, kendi periyoduyla tetiklenir.
/// baseCooldown alanı kullanılmaz — periyot chainPeriod'dur.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Tower/Attacks/Chain Lightning")]
public class TowerChainLightningData : TowerAttackData
{
    [Header("Chain Lightning")]
    [Tooltip("Yıldırımın tetiklenme periyodu (saniye).")]
    public float chainPeriod = 3f;

    [Tooltip("İlk hedeften sonraki sıçrama sayısı.")]
    [Min(0)]
    public int chainJumps = 3;

    [Tooltip("Bir hedeften sonrakine sıçrayabileceği azami mesafe.")]
    public float jumpRange = 6f;

    [Tooltip("Her sıçramada hasarın çarpıldığı oran (0.7 = her sıçramada %30 kayıp).")]
    [Range(0.1f, 1f)]
    public float damageFalloffPerJump = 0.7f;

    [Tooltip("Sıçrama başına spawn edilen VFX prefabı (havuzlanır). Boş bırakılabilir.")]
    public GameObject jumpVFXPrefab;
}
```

- [ ] **Step 2: Davranışı yaz**

`Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs`:

```csharp
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tengri zincir yıldırımı davranışı.
///
/// Kendi periyoduyla çalışır (TowerAttackBehaviour.Tick cooldown döngüsünü
/// TryAttack üzerinden kullanır ama cooldown chainPeriod'dan gelir).
/// Zincir yalnız GPU düşmanlarda yürür — CPU Enemy yolu birincil değildir (CLAUDE.md).
/// Ziyaret edilen hedefler tekrar vurulmaz.
/// </summary>
public class TowerChainLightningAttack : TowerAttackBehaviour
{
    private TowerChainLightningData _data;

    public override TowerAttackData BaseData => _data;

    // GC-friendly paylasilan tamponlar
    private static readonly List<EnemyProxy> _candidateBuffer = new List<EnemyProxy>(64);
    private readonly HashSet<int> _visited = new HashSet<int>();
    private readonly List<Vector3> _chainPoints = new List<Vector3>(8);

    public void Initialize(TowerChainLightningData data)
    {
        _data = data;
    }

    protected override void TryAttack()
    {
        if (_data == null) return;
        if (EnemyGPUManager.Instance == null || EnemyGPUManager.Instance.ActiveCount == 0) return;

        float range = GetEffectiveRange();
        EnemyProxy first = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
        if (first == null) return;

        if (!CanAttack()) return;
        ConsumeResource();

        RunChain(first);

        // Periyot: baseCooldown DEGIL, chainPeriod. Kimlik/upgrade hiz carpanlari yine uygulanir.
        currentCooldown = _data.chainPeriod * ownerTower.CooldownMultiplier
                          * ownerTower.StackCooldownMultiplier
                          * ownerTower.IdentityCooldownMultiplier;
    }

    private void RunChain(EnemyProxy first)
    {
        _visited.Clear();
        _chainPoints.Clear();

        float damage = GetEffectiveDamage();
        EnemyProxy current = first;
        Vector3 previousPoint = transform.position + Vector3.up * 1.5f;

        int totalHits = 1 + _data.chainJumps;
        for (int hit = 0; hit < totalHits; hit++)
        {
            if (current == null || current.isDead) break;

            _visited.Add(current.gpuIndex);
            Vector3 point = current.position;
            SpawnJumpVFX(previousPoint, point);
            previousPoint = point;

            current.TakeDamage(damage);
            damage *= _data.damageFalloffPerJump;

            current = FindNextLink(point);
        }
    }

    /// <summary>Ziyaret edilmemiş, jumpRange içindeki EN YAKIN GPU düşmanı bul.</summary>
    private EnemyProxy FindNextLink(Vector3 from)
    {
        _candidateBuffer.Clear();
        EnemyGPUManager.Instance.GetEnemiesInRadius(from, _data.jumpRange, _candidateBuffer);

        EnemyProxy best = null;
        float bestDistSqr = float.MaxValue;

        for (int i = 0; i < _candidateBuffer.Count; i++)
        {
            EnemyProxy candidate = _candidateBuffer[i];
            if (candidate == null || candidate.isDead) continue;
            if (_visited.Contains(candidate.gpuIndex)) continue;

            float distSqr = (candidate.position - from).sqrMagnitude;
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                best = candidate;
            }
        }

        return best;
    }

    private void SpawnJumpVFX(Vector3 from, Vector3 to)
    {
        if (_data.jumpVFXPrefab == null || SimpleObjectPool.Instance == null) return;

        Vector3 mid = (from + to) * 0.5f;
        Quaternion rot = (to - from).sqrMagnitude > 1e-6f
            ? Quaternion.LookRotation(to - from)
            : Quaternion.identity;

        // Havuzdan al — Instantiate YASAK (CLAUDE.md)
        SimpleObjectPool.Instance.SpawnFromPool(_data.jumpVFXPrefab, mid, rot);
    }
}
```

- [ ] **Step 3: ConfigureAttackBehaviours'ı tip eşleme tablosuna çevir**

`Tower.ConfigureAttackBehaviours` içindeki `foreach` gövdesini değiştir. Mevcut:

```csharp
            if (attackData is TowerProjectileData projectileData)
            {
                var component = gameObject.AddComponent<TowerProjectileAttack>();
                component.Initialize(projectileData);
                _attackBehaviours.Add(component);
            }
            else
            {
                Debug.LogError($"Unknown TowerAttackData type: {attackData.GetType().Name}");
            }
```

Yeni:

```csharp
            // Tip eslemesi: yeni attack tipi eklendiginde buraya bir dal eklenir.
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
```

> Kayıt tablosuna (`Dictionary<Type, Func<...>>`) çevirme taslakta seçenek olarak duruyordu; **iki dal için gereksiz** (YAGNI). Dal sayısı 4'e çıkarsa Faz 9'da yeniden değerlendirilir.

- [ ] **Step 4: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **82/82 PASS**.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs.meta \
        Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs.meta \
        Assets/meuthings/Scripts/Building/Tower.cs
git commit -F - <<'EOF'
faz6: add Tengri chain lightning attack type

Kendi periyoduyla tetiklenen, hedeften hedefe siçrayan yeni attack tipi.
Ziyaret edilen hedefler tekrar vurulmaz; her siçramada hasar sönümlenir.
ConfigureAttackBehaviours tip eslemesine ikinci dal eklendi.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 8: Yıldız asset'lerini doldur

**Files:**
- Modify: `Assets/meuthings/Data/TowerAttacks/Stars/Semruk_Ates.asset`, `Tulpar_Ruzgar.asset`, `Bozkurt_Pence.asset`, `Asena_Dis.asset`, `Huma_Kut.asset`, `Tengri_Yildirim.asset`, `KokBori_Parca.asset`, `Kam_Rituel.asset`
- Modify: `Assets/Resources/TowerData/Bozkurt.asset`, `Assets/Resources/TowerData/Kam.asset`

**Interfaces:**
- Consumes: Task 4 (`star*` alanları), Task 5 (`frenzy*`), Task 6 (`ritual*`), Task 7 (`TowerChainLightningData`)
- Produces: oynanabilir 8 yıldız

> **Yöntem:** Asset düzenlemeleri `manage_scriptable_object` veya `execute_code` + `SerializedObject` ile yapılır — YAML'a elle dokunma (GUID/format riski). `Tengri_Yildirim.asset` tip değiştirdiği için ayrı ele alınır.

**Placeholder değer tablosu (§7-§8 kimlik sütunu; Faz 9'da ayarlanacak):**

| Asset | Alan | Değer | Kaynak |
|---|---|---|---|
| `Semruk_Ates` | `starAoeRadius` | `3.0` | §7 #1 "küçük AoE patlama" |
| `Semruk_Ates` | `starAoeDamageMultiplier` | `0.5` | — |
| `Tulpar_Ruzgar` | `baseCooldown` | `0.55` | §7 #2 "yüksek hız VE menzil" |
| `Tulpar_Ruzgar` | `baseRange` | `22` | §7 #2 |
| `Asena_Dis` | `starBleedDps` | `8` | §7 #6 "kanatır (DoT)" |
| `Asena_Dis` | `starBleedDuration` | `4` | — |
| `Asena_Dis` | `baseSlowOnHit` | `0.25` | §7 #6 "+ yavaşlatır" |
| `Asena_Dis` | `baseSlowDuration` | `1.5` | §6 Umay küpü süresiyle hizalı |
| `Huma_Kut` | `starManaOnKill` | `6` | §7 #7 "öldüren vuruşta mana iadesi" |
| `KokBori_Parca` | `starBonusTargets` | `2` | §8 #10 "çok hedefli parçalama" |
| `KokBori_Parca` | `starBonusTargetDamageMultiplier` | `0.7` | §8 #10 "en yüksek DPS" |
| `Bozkurt.asset` | `frenzyAttackSpeedPerHit` | `0.08` | §7 #5 "her vuruş saldırı hızını kısa süre yığar" |
| `Bozkurt.asset` | `frenzyMaxBonus` | `0.5` | — |
| `Bozkurt.asset` | `frenzyDuration` | `3` | §7 #5 "kısa süre" |
| `Kam.asset` | `ritualDamageBonus` | `0.4` | §8 #14 "Ritual sırasında güçlenir" |
| `Kam.asset` | `ritualAttackSpeedBonus` | `0.3` | §8 #14 |
| `Tengri_Yildirim` | tip → `TowerChainLightningData` | — | §8 #1 "periyodik zincir yıldırım" |
| `Tengri_Yildirim` | `chainPeriod` | `2.5` | — |
| `Tengri_Yildirim` | `chainJumps` | `3` | — |
| `Tengri_Yildirim` | `jumpRange` | `6` | — |
| `Tengri_Yildirim` | `damageFalloffPerJump` | `0.7` | — |
| `Kam_Rituel` | değişmez | — | Kam'ın karması `Kam.asset` stat/modifier'larından gelir (§8 #14 "üç totemin karması"); attack SO'su sade kalır |

- [ ] **Step 1: Sekiz attack asset'ini güncelle (Tengri hariç)**

`execute_code` ile, yukarıdaki tabloya göre `Semruk_Ates`, `Tulpar_Ruzgar`, `Asena_Dis`, `Huma_Kut`, `KokBori_Parca` asset'lerini `SerializedObject` üzerinden yaz, `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets` ile kaydet.
`Bozkurt_Pence` ve `Kam_Rituel` attack SO'ları değişmez (mekanikleri `TowerData` üzerinden gelir).

- [ ] **Step 2: Bozkurt.asset ve Kam.asset'i güncelle**

Aynı yöntemle `frenzy*` ve `ritual*` alanlarını yaz.

- [ ] **Step 3: Tengri_Yildirim'i yeni tipe çevir**

`Tengri_Yildirim.asset` şu an `TowerProjectileData`. İki seçenek var; **B tercih edilir**:

- **A (elle YAML):** `m_Script` GUID'ini değiştirmek — GUID hatası riski yüksek, YASAK.
- **B (yeniden yarat):** `execute_code` ile:
  1. `TowerChainLightningData` örneği yarat (`ScriptableObject.CreateInstance`), tablodaki alanlarla + eski asset'ten `attackName`, `icon`, `visualPrefab`, `baseDamage`, `baseRange`, `manaCost`, `targetLayer` kopyalanarak doldur.
  2. `AssetDatabase.DeleteAsset("Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset")`.
  3. `AssetDatabase.CreateAsset(yeni, aynı yol)` — **aynı dosya adı** korunur.
  4. `Tengri.asset`'in `attacks` listesindeki referansı yeniye bağla (GUID değiştiği için eski referans kırılır — bu adım atlanamaz).
  5. `AssetDatabase.SaveAssets()`.

- [ ] **Step 4: Referans bütünlüğünü doğrula**

`execute_code` ile 10 yıldız `TowerData`'sını yükle ve her birinin `attacks` listesinde **null olmayan** en az 1 giriş olduğunu doğrula:

```
Semruk, Tulpar, Bozkurt, Asena, Huma, AkAna, Tengri, KokBori, OtukenAna, Kam
```

Beklenen: 10/10 geçerli. Özellikle `Tengri.attacks[0] is TowerChainLightningData` → **true**.

- [ ] **Step 5: Task 6 Step 5 çakışma kontrolünü koştur**

```bash
grep -n "frenzyAttackSpeedPerHit\|ritualDamageBonus" Assets/Resources/TowerData/Bozkurt.asset Assets/Resources/TowerData/Kam.asset
```

Beklenen: `Bozkurt.asset` → `frenzyAttackSpeedPerHit: 0.08`, `ritualDamageBonus: 0`; `Kam.asset` → tersi.

- [ ] **Step 6: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error, **0 missing-script/missing-reference uyarısı**) → `run_tests`.
Beklenen: 0 error, **82/82 PASS**.

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Data/TowerAttacks/Stars/ \
        Assets/Resources/TowerData/Bozkurt.asset \
        Assets/Resources/TowerData/Kam.asset \
        Assets/Resources/TowerData/Tengri.asset
git commit -F - <<'EOF'
faz6: fill star mechanic values into attack and tower assets

FUSION_DESIGN §7-§8 kimlik sutununa gore placeholder degerler.
Tengri_Yildirim TowerChainLightningData tipine cevrildi ve Tengri.asset
referansi yenilendi.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 9: Playmode doğrulama + soak testi + faz kapanışı

**Files:**
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`
- Modify: `.superpowers/sdd/progress.md`

- [ ] **Step 1: Yıldız başına playmode duman testi**

`execute_code` ile her yıldız için: stack'i kur (taban + katlar), reçeteyi `FusionUnlockManager.UnlockFusion` ile aç, GPU düşman spawn et, kuleye mana ver, bir saldırı döngüsü bekle ve beklenen etkiyi oku.

| Yıldız | Ölçülecek | Beklenen |
|---|---|---|
| Semrük | AoE menzilindeki 2. düşmanın HP'si | Ana hedefe ek olarak azalmış |
| Tulpar | `GetEffectiveCooldown` (reflection) | Kartal tabanından belirgin küçük, menzil belirgin büyük |
| Bozkurt | 3× `NotifyAttackLanded` sonrası `IdentityCooldownMultiplier` | `1/(1+0.24) ≈ 0.806` |
| Asena | `EnemyDotSystem.ActiveDotCount` + `EnemySlowSystem.ActiveSlowCount` | ikisi de ≥ 1 |
| Hüma | öldüren vuruş sonrası `tower.CurrentMana` | artmış (+6, `AddMana` floor sonrası) |
| Tengri | 5 düşmanla tek periyot sonrası hasar alan düşman sayısı | 1 + `chainJumps` (≤4) |
| Kök Böri | tek atışta hasar alan düşman sayısı | 3 (1 ana + 2 bonus) |
| Kam | `GameStateManager` `Ritual_Wave`'e alınınca `IdentityDamageMultiplier` | `1.4`; `FreeRoam`'a dönünce `1.0` |

> **UYARI:** MCP playmode `Time.time`'ı dondurur. Zaman kapılı davranışlar (frenzy sönümü, DoT tick'i, aura yeniden uygulama) programatik olarak doğrulanamaz — bunlar Step 3'teki insan turunda kontrol edilir. Yukarıdaki tabloda zaman gerektiren tek satır Bozkurt'un **sönümü** değil, **yığması**dır (anlık) — kasıtlı seçilmiştir.

- [ ] **Step 2: Sızıntı soak testi (Kabul kriteri 2)**

`execute_code` ile: 200 GPU düşman spawn et, hepsine `EnemyDotSystem.ApplyDot(..., Bleed, 5f, 2f)` ve `EnemySlowSystem.ApplySlow(..., 0.3f, 2f)` uygula, `ActiveDotCount`/`ActiveSlowCount` oku, sonra hepsini `DespawnEnemy` ile kaldır ve tekrar oku.
Beklenen: sırasıyla **200 / 200**, ardından **0 / 0**.

- [ ] **Step 3: İnsan turu (kullanıcı yapar — MCP ile yapılamaz)**

Aşağıdaki maddeler `Time.time` gerektirdiği veya görsel olduğu için elle oynanmalı:

1. Bozkurt: aralıksız ateş ederken atış hızının **arttığını**, hedef bitince ~3 sn içinde normale **döndüğünü** gör.
2. Asena: vurulan düşmanın hem yavaşladığını hem de saniyede bir kanama hasar yazısı aldığını gör.
3. Semrük: patlamanın çevredeki düşmanları da vurduğunu gör.
4. Tengri: yıldırımın düşmandan düşmana sıçradığını ve sıçramada hasarın azaldığını gör.
5. Kök Böri: tek atışta üç düşmana mermi gittiğini gör.
6. Hüma: öldürünce kule manasının sıçradığını gör.
7. Kam: ayin başlayınca gözle görülür hızlandığını, ayin bitince normale döndüğünü gör.
8. Tulpar: Kartal'a göre gözle görülür daha hızlı ve daha uzun menzilli olduğunu gör.
9. **Oyuncu aurası regresyonu:** slow-aurası olan oyuncu, Umay tabanlı bir kulenin menzilindeki düşmana yaklaşıp uzaklaştığında düşmanın hızının **sıçramadığını** gör (Task 1'in asıl amacı).

- [ ] **Step 4: Roadmap ve ledger'ı kapat**

`docs/superpowers/plans/2026-07-20-fusion-roadmap.md`:
- Faz 6 durumunu **DONE** yap.
- Log girdisi ekle: commit aralığı, test sayısı (82/82), açık kalan Minor'lar.
- Yeni omurga kararlarını **listenin sonuna** ekle (mevcut numaralandırmayı bozma — Faz 5'te #19'a kadar gelinmişti):
  - **#20** — Süreli hasar tek merkezden yönetilir (`EnemyDotSystem` + saf `DotTable`); kanal başına en güçlü dps kazanır, süre yenilenir, yığmaz. Kule kendi DoT coroutine'ini tutmaz.
  - **#21** — GPU düşman hızını yazan tek yer `EnemySlowSystem`'dir. Sürekli auralar "kalıcı SET" değil "tick başına kısa süreli apply" modelini kullanır.
  - **#22** — Durumlu kimlik mekanikleri (`TowerFrenzy`, `TowerRitualBuff`) `Tower.IdentityDamageMultiplier` / `IdentityCooldownMultiplier` tek kanalına **mutlak atama** yapar; kanal kimlik değişiminde `1f`'e sıfırlanır.

`.superpowers/sdd/progress.md`'yi Faz 6 ledger'ı olarak yeniden yaz: BASE commit, 9 görev, doğrulama kanıtı, bulgular.

- [ ] **Step 5: Commit**

```bash
git add docs/superpowers/plans/2026-07-20-fusion-roadmap.md \
        docs/superpowers/plans/2026-07-20-fusion-06-yildiz-mekanikleri.md \
        .superpowers/sdd/progress.md
git commit -F - <<'EOF'
faz6: verify star mechanics in playmode and close phase

8 yildizin her biri sahnede beklenen davranisi gosteriyor; DoT/slow
tablolari 200 dusmanlik despawn sonrasi sifira donuyor. Roadmap Faz 6
DONE; omurga kararlari #20-#22 eklendi.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Kabul Kriterleri

1. **§7-§8 kimlik sütunu sahnede görünüyor:** 8 yıldızın her biri Task 9 Step 1 tablosundaki ölçümü geçiyor ve Step 3 insan turunda hissediliyor.
2. **Sızıntı yok:** 200 düşman DoT + slow altındayken despawn edildiğinde `EnemyDotSystem.ActiveDotCount` ve `EnemySlowSystem.ActiveSlowCount` **0**'a dönüyor (Task 9 Step 2).
3. **Hüma yalnız kendi öldürdüğünde mana alıyor:** `killedByThisHit` senkron `isDead` üzerinden türetiliyor; ek hedeflerde (`isBonusTarget`) uygulanmıyor. Kam buff'ı `Ritual_Wave` dışına çıkınca `1f`'e dönüyor.
4. **Artık-modifier'lı formlar çalışıyor:** "Semrük + saldırı hızı" (§8 satır 2) hem AoE patlamayı hem `StackCooldownMultiplier` bonusunu taşıyor — yıldız efektleri attack data'dan, modifier'lar stack'ten geldiği için iki yol birbirine karışmıyor.
5. **Slow tek yazıcı:** `grep -rn "SetSpeedMultiplier" Assets/meuthings/Scripts/` çıktısında `EnemyProxy`, `EnemyGPUManager`, `EnemySlowSystem` dışında dosya yok.
6. **Regresyon yok:** derleme 0 error, EditMode **82/82 PASS**, mevcut (yıldız olmayan) kulelerin davranışı değişmemiş (yeni alanların hepsi varsayılan 0).

## Riskler ve Bilinen Sınırlar

- **CPU `Enemy` yolu DoT almaz.** `EnemyDotSystem` GPU-only. Asena bir CPU düşmana vurursa yalnız slow uygular. GPU birincil sistem olduğu için (CLAUDE.md) kabul edilen sınır; Faz 9'da CPU `Enemy` emekli edilirse kapanır.
- **`SLOW_REAPPLY_DURATION` gecikmesi.** Oyuncu aurasından çıkan düşman ~0.75 sn boyunca yavaş kalır. Eski davranış anındaydı ama SlowTable'ı eziyordu; gecikme bilinçli bir takas.
- **DoT son kısmi tick kaybı.** Süresi tick aralığı içinde dolan kayıt son parçasını uygulamaz; sapma ≤ `0.5 × dps`. Kabul edildi, `DotTable.Tick` dokümanında yazılı.
- **`TowerDamageCoordinator` GPU'yu kapsamıyor.** Kök Böri ve Tengri çok hedefli GPU hasarı uygular ama koordinatör yalnız CPU `Enemy` üzerinde claim tutar — aşırı-öldürme koordinasyonu GPU'da zaten yoktu, bu faz durumu değiştirmiyor. Mevcut bir eksik, yeni bir regresyon değil.
- **Tengri mana akışı.** Periyot başına bir kez `ConsumeResource` çağrılır; sıçrama sayısından bağımsızdır. Kasıtlı — sıçrama başına mana Tengri'yi kullanılamaz kılardı.
- **Frenzy sönümü kademesizdir.** `frenzyDuration` dolunca bonus 0'a düşer (doğrusal azalma değil). Basit ve okunur; playtest kademeli sönüm isterse Faz 9'da eklenir.
