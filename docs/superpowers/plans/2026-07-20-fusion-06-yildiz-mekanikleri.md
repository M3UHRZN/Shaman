# Faz 6 — Yıldız Özel Mekanikleri — Implementation Plan

> **Durum: READY** (2026-07-23). Taslaktan detaylandırıldı; güncel koda karşı doğrulandı.
>
> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans`. Adımlar checkbox (`- [ ]`) ile takip edilir.

**Goal:** Faz 4'te v0 statlarla gelen 8 yıldıza (Semrük, Tulpar, Bozkurt, Asena, Hüma, Tengri, Kök Böri, Kam) FUSION_DESIGN §7-§8'de yazan gerçek kimlik mekaniklerini kazandır; bunu yaparken oyuncu slow-aurasının SlowTable'ı baypas ettiği canlı bug'ı kapat.

**Architecture:** Üç katman.

1. **Saf mantık.** `Shaman.FusionCore` içinde `DotTable` — kanal başına süreli hasar defteri, semantiği `SlowTable` ile birebir aynı (en güçlü kazanır, süre yenilenir, yığmaz). EditMode ile test edilir.
2. **Unity sarmalayıcı.** `EnemyDotSystem` — `EnemySlowSystem`'in ikizi; `EnemyGPUManager.Update` başında tick'lenir, `DespawnEnemy` içinde temizlenir, hasarı yalnız `proxy.TakeDamage` ile yazar.
3. **Kimlik mekanikleri, üç bağlanma yolu:**
   - **Veri-güdümlü on-hit efektleri** — `TowerAttackData` üzerindeki opsiyonel alanlar (Semrük AoE, Asena kanama, Hüma öldürmede mana, Kök Böri çoklu hedef). Varsayılanları sıfır; mevcut kuleleri etkilemez. Dört ayrı davranış sınıfı açmak `TowerProjectileAttack`'ı dört kez kopyalamak olurdu.
   - **Durumlu kimlikler** — `TowerData` alanlarıyla açılan component'ler (`TowerFrenzy` = Bozkurt, `TowerRitualBuff` = Kam), emsali Faz 4'teki `TowerManaAura`. Bu component'ler `Tower`'a **yazmaz**; `ITowerIdentityModifier` olarak salt-okunur çarpan katkısı sunar ve `Tower` kayıtlı katkıları çarpar. Böylece iki kimlik aynı kulede birbirini ezemez.
   - **Yeni attack tipi** — yalnız Tengri gerektirir (kendi periyodik zamanlayıcısı + hedeften hedefe sıçrama; mermi hattı hiç kullanılmaz).

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode (`Shaman.FusionCore.Tests`), UnityMCP (`refresh_unity`, `read_console`, `run_tests`, `execute_code`).

## Global Constraints

Bu bölüm HER görevin gereksinimlerine dahildir.

- `Shaman.FusionCore` **saf mantık tutulur** — `DotTable` UnityEngine kullanmaz, `Time.time` yerine `now` parametresi alır. DİKKAT: asmdef'te `"references": []` olması bunu *mekanik olarak zorlamaz* (`noEngineReferences: false`); kural insan disiplinidir. Yeni dosyada `using UnityEngine;` görürsen bu bir hatadır.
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

Taslak "gerekirse 6a/6b'ye bölünür" diyordu. Bölünme **Task 6'nın sonundadır**: Task 1-6 = *6a* (altyapı + veri-güdümlü ve durumlu yıldızlar), Task 7-9 = *6b* (Tengri yeni attack tipi + kalan asset'ler + kapanış).

**6a sonunda sahada ne var, açıkça:** slow bug'ı kapalı (kanallı `SlowTable`), DoT altyapısı ayakta, kimlik katkı modeli kurulu ve **yedi yıldız oynanır** — Semrük, Tulpar, Asena, Hüma, Kök Böri (Task 4 Step 7), Bozkurt (Task 5 Step 6), Kam (Task 6 Step 5). Faz 6'nın sekiz yıldızından 6a'da eksik olan **yalnız Tengri**'dir; yeni bir attack tipi gerektirdiği için 6b'ye kalır.

Her mekaniğin asset'i kendi görevinde etkinleştirilir (Codex review #7); bu sayede her görev kendi doğrulamasını boş olmayan veriyle yapabilir. Yürütme tek seferde de yapılabilir.

## Dosya Haritası

| Dosya | Sorumluluk |
|---|---|
| `Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs` | **Modify** — Frost aurası GPU slow yolunu `EnemySlowSystem`'e devreder; elle tutulan `_previouslySlowedGPU`/`_currentlySlowedGPU` set'leri silinir |
| `Assets/meuthings/Scripts/FusionCore/DotTable.cs` | **Create** — saf süreli-hasar defteri (kanal başına dps + bitiş zamanı), Unity bağımsız |
| `Assets/meuthings/Tests/EditMode/DotTableTests.cs` | **Create** — `DotTable` için 19 EditMode testi |
| `Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs` | **Create** — `DotTable`'ın Unity sarmalayıcısı; `Time.time` sağlar, hasarı `proxy.TakeDamage` ile yazar |
| `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs` | **Modify** — `Update` başında `EnemyDotSystem.Tick()`, `DespawnEnemy` içinde `EnemyDotSystem.OnEnemyDespawned`, teardown'da `Clear` |
| `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs` | **Modify** — yıldız on-hit efekt bloğu (AoE / kanama / öldürmede mana / bonus hedef) |
| `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs` | **Modify** — `HandleImpact` / `HandleProxyImpact` yeni efektleri tüketir; bonus hedef sayısı attack data'dan da gelir |
| `Assets/meuthings/Scripts/Building/ITowerIdentityModifier.cs` | **Create** — kimlik component'lerinin sunduğu salt-okunur çarpan katkısı sözleşmesi |
| `Assets/meuthings/Scripts/Building/Tower.cs` | **Modify** — kimlik katkı kaydı (`RegisterIdentityModifier` + hesaplanan `Identity*Multiplier`), `OnAttackDamageDealt`, `ConfigureIdentityComponents` frenzy/ritual kancaları, `ConfigureAttackBehaviours` ikinci tip dalı |
| `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs` | **Modify** — `GetEffectiveDamage` / `GetEffectiveCooldown` kimlik çarpanlarını uygular |
| `Assets/meuthings/Scripts/Building/TowerFrenzy.cs` | **Create** — Bozkurt çılgınlık yığması (hasar uygulanan vuruş başına saldırı hızı, kendi cap'i, süreyle sönümlenir) |
| `Assets/meuthings/Scripts/Building/TowerRitualBuff.cs` | **Create** — Kam'ın `Ritual_Wave` sırasında hasar/hız buff'ı; `GameStateManager.OnGameStateChanged` dinler |
| `Assets/meuthings/Scripts/Building/TowerData.cs` | **Modify** — frenzy ve ritual buff alanları |
| `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs` | **Create** — Tengri: periyot, sıçrama sayısı, sıçrama menzili, sıçrama başına hasar sönümü |
| `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs` | **Create** — Tengri davranışı: kendi zamanlayıcısı, zincir yürüyüşü |
| `Assets/meuthings/Data/TowerAttacks/Stars/*.asset` (6 adet) | **Modify** — yıldız mekanik değerleri; `Tengri_Yildirim` ayrıca tip değiştirir |
| `Assets/Resources/TowerData/{Bozkurt,Kam,Tengri}.asset` | **Modify** — frenzy / ritual buff alanları, Tengri attack referansı |
| `CLAUDE.md` | **Modify** — satır 30: fabrika kuralı player/tower diye ayrılır |
| `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | **Modify** — Faz 6 → DONE, log, omurga kararları |

---

## Task 1: SlowTable kanallandırma + oyuncu aurasının birleştirilmesi (ZORUNLU ÖNKOŞUL)

> Faz 3 final review'inde tespit edilen **canlı bug**. `Aura.asset` `slowPercentage: 0.25` ile dağıtılmış durumda. `PassiveAoEAttackBehaviour` GPU'ya doğrudan `SetSpeedMultiplier` yazıyor; `EnemyGPUManager.SetSpeedMultiplier` SET semantiğinde olduğu için oyuncu aurası ile totem slow'u aynı düşmanda birbirini eziyor. Aura menzilinden çıkışta yazılan `1f` aktif totem slow'unu tamamen siliyor. Faz 6 slow yolunu ciddi biçimde yükleyen ilk faz (Asena hem slow hem DoT) → bu düzeltme fazın İLK görevi olmak zorundadır (Omurga #14, kullanıcı onaylı).

> **DİKKAT — aurayı olduğu gibi `SlowTable`'a bağlamak YETMEZ (Codex re-review):** `SlowTable.Apply` büyüklük ile süreyi **tek kayıtta** birleştirir; `percent = max(...)` ve `endTime = max(...)` bağımsız alınır. Zayıf ama sürekli yeniden uygulanan bir aura, güçlü bir totem slow'unun **süresini süresiz uzatır**:
>
> ```
> totem:  Apply(0.5, 5sn, now=0)     → {percent 0.5, end 5.00}
> aura:   Apply(0.25, 0.75sn, now=4.8)
>         newPercent = max(0.25, 0.5) = 0.5
>         newEnd     = max(5.00, 5.55) = 5.55   ← %50 slow uzadı
> ```
>
> Oyuncu düşmanın yanında durdukça %50 yavaşlama hiç bitmez. Bu yüzden `SlowTable` önce **kanallandırılır**: her kaynak kendi süresini tutar, etkin yüzde kanalların maksimumundan türetilir. Model `DotTable` (Task 2) ile aynıdır.

**Files:**
- Modify: `Assets/meuthings/Scripts/FusionCore/SlowTable.cs`
- Modify: `Assets/meuthings/Tests/EditMode/SlowTableTests.cs`
- Modify: `Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs`
- Modify: `Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs`

**Interfaces:**
- Consumes: mevcut `SlowTable` API'si, `Shaman.FusionCore.ModifierMath.SLOW_CAP` (`0.60f`)
- Produces:
  - `Shaman.FusionCore.SlowChannel` — `enum { Tower = 0, PlayerAura = 1 }`
  - `SlowTable.Apply(int key, float percent, float duration, float now)` — **imzası korunur**, `Tower` kanalına delege eder (mevcut 7 test değişmeden geçer)
  - `SlowTable.Apply(int key, SlowChannel channel, float percent, float duration, float now)`
  - `SlowTable.TryGetSlow(int key, out float percent)` — kanalların **maksimumu**
  - `SlowTable.Tick(float now, List<int> changedOut)` — **sözleşme değişti**: artık "silinen" değil, **etkin yüzdesi değişen** anahtarları bildirir
  - `EnemySlowSystem.ApplySlow(EnemyProxy, float, float)` (mevcut imza korunur) + `EnemySlowSystem.ApplySlow(EnemyProxy, SlowChannel, float, float)`

- [ ] **Step 1: Başarısız testleri yaz**

`Assets/meuthings/Tests/EditMode/SlowTableTests.cs` dosyasının **sonuna** (mevcut 7 test dokunulmadan) ekle:

```csharp
    // ==========================================================
    // Kanal testleri (Faz 6) — kaynak basina bagimsiz sure
    // ==========================================================

    [Test]
    public void Apply_VarsayilanAsiriYukleme_TowerKanalinaYazar()
    {
        var t = new SlowTable();
        t.Apply(5, 0.3f, 2f, 0f);

        Assert.AreEqual(1, t.Count);
        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.3f, pct, 1e-5f);

        // Ayni kanala yazmak yeni kayit ACMAZ
        t.Apply(5, SlowChannel.Tower, 0.4f, 2f, 0f);
        Assert.AreEqual(1, t.Count);
    }

    [Test]
    public void Apply_IkiKanal_EtkinYuzdeMaksimumdur()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 5f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 0.75f, 0f);

        Assert.AreEqual(2, t.Count, "Iki kanal ayri kayit tutmali");
        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.5f, pct, 1e-5f);
    }

    /// <summary>
    /// Codex re-review bulgusunun regresyon testi: zayif ama surekli yeniden
    /// uygulanan aura, guclu totem slow'unun suresini UZATMAMALI.
    /// </summary>
    [Test]
    public void Apply_ZayifAuraKanali_GucluTotemSlowununSuresiniUZATMAZ()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 5f, 0f);          // bitis 5.0

        // Aura t=4.8'de yeniden uygular (bitis 5.55) — AYRI kanal
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 0.75f, 4.8f);

        var changed = new List<int>();
        t.Tick(5.1f, changed);                                  // totem kanali doldu

        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.25f, pct, 1e-5f,
            "Totem slow'u zamaninda dusmeli, geriye yalniz aura kalmali");
    }

    [Test]
    public void Tick_GucluKanalDolunca_DegisenAnahtarBildirilir()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 1f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 10f, 0f);

        var changed = new List<int>();
        t.Tick(2f, changed);

        Assert.AreEqual(1, changed.Count);
        Assert.AreEqual(5, changed[0]);
        Assert.AreEqual(1, t.Count, "Aura kanali yasamaya devam etmeli");
    }

    [Test]
    public void Tick_TumKanallarDolunca_KayitKalmaz()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 1f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 1f, 0f);

        var changed = new List<int>();
        t.Tick(2f, changed);

        Assert.AreEqual(1, changed.Count);
        Assert.AreEqual(0, t.Count);
        Assert.IsFalse(t.TryGetSlow(5, out _));
    }

    [Test]
    public void Tick_DegismeyenAnahtar_Bildirilmez()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 10f, 0f);

        var changed = new List<int>();
        t.Tick(1f, changed);

        Assert.AreEqual(0, changed.Count, "Hicbir kanal dolmadi, degisim yok");
    }

    [Test]
    public void Remove_TumKanallariSiler()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 5f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 5f, 0f);
        t.Apply(6, SlowChannel.Tower, 0.5f, 5f, 0f);

        t.Remove(5);

        Assert.AreEqual(1, t.Count);
        Assert.IsFalse(t.TryGetSlow(5, out _));
        Assert.IsTrue(t.TryGetSlow(6, out _));
    }
```

Dosyanın başında `using System.Collections.Generic;` yoksa ekle.

- [ ] **Step 2: Testlerin başarısız olduğunu doğrula**

`refresh_unity` → `read_console`.
Beklenen: **CS0246** (`SlowChannel` bulunamadı) ve/veya `Tick` aşırı yükleme uyuşmazlığı. RED kanıtı; üretim kodu yazılmadan görülmesi zorunludur.

- [ ] **Step 3: SlowTable'ı kanallandır**

`Assets/meuthings/Scripts/FusionCore/SlowTable.cs` dosyasını tamamen şununla değiştir:

```csharp
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Slow kaynakları. Her kanal KENDİ süresini tutar.
    /// Değerler anahtar hesabında kullanılır — sıra DEĞİŞTİRİLMEMELİ.
    /// </summary>
    public enum SlowChannel
    {
        Tower = 0,       // kule vuruşları (Umay tabanı / Umay küpü / Asena)
        PlayerAura = 1   // oyuncunun sürekli Frost aurası
    }

    /// <summary>
    /// Slow defteri (FUSION_DESIGN §5). Saf mantık — Unity bağımlılığı yok.
    ///
    /// Kanal başına kural: yüzde = max(mevcut, yeni); bitiş = max(mevcut, now + süre).
    /// Yani aynı kaynaktan gelen en güçlü slow kazanır, yeni vuruş süreyi YENİLER.
    ///
    /// KANALLAR BAĞIMSIZDIR. Etkin yüzde = yaşayan kanalların maksimumu.
    /// Neden: sürekli yeniden uygulanan zayıf bir aura (PlayerAura), tek kayıtlı
    /// modelde güçlü bir kule slow'unun (Tower) süresini süresiz uzatıyordu —
    /// büyüklük ve ömür aynı kayıtta birleştiği için. Ayrı kanal bunu keser.
    /// </summary>
    public class SlowTable
    {
        private const int CHANNEL_COUNT = 2;

        private struct Entry
        {
            public float percent;
            public float endTime;
        }

        // Anahtar: key * CHANNEL_COUNT + (int)channel
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _expiredScratch = new List<int>(32);
        private readonly HashSet<int> _touchedScratch = new HashSet<int>();

        /// <summary>Aktif kayıt sayısı (kanal başına ayrı sayılır).</summary>
        public int Count => _entries.Count;

        private static int ComposeKey(int key, SlowChannel channel)
            => key * CHANNEL_COUNT + (int)channel;

        private static int DecomposeKey(int composed)
            => composed / CHANNEL_COUNT;

        /// <summary>Geriye dönük uyumlu aşırı yükleme — Tower kanalına yazar.</summary>
        public bool Apply(int key, float percent, float duration, float now)
            => Apply(key, SlowChannel.Tower, percent, duration, now);

        /// <summary>
        /// Slow uygula. Dönüş: anahtarın ETKİN yüzdesi değiştiyse true
        /// (çağıran GPU'ya yazmalı). Yalnız süre yenilendiyse false.
        /// </summary>
        public bool Apply(int key, SlowChannel channel, float percent, float duration, float now)
        {
            if (percent <= 0f || duration <= 0f) return false;

            TryGetSlow(key, out float before);

            int composed = ComposeKey(key, channel);
            float end = now + duration;

            if (_entries.TryGetValue(composed, out Entry e))
            {
                _entries[composed] = new Entry
                {
                    percent = percent > e.percent ? percent : e.percent,
                    endTime = end > e.endTime ? end : e.endTime
                };
            }
            else
            {
                _entries[composed] = new Entry { percent = percent, endTime = end };
            }

            TryGetSlow(key, out float after);
            return after > before;
        }

        /// <summary>Anahtarın etkin (en güçlü) slow yüzdesi.</summary>
        public bool TryGetSlow(int key, out float percent)
        {
            percent = 0f;
            bool found = false;

            for (int c = 0; c < CHANNEL_COUNT; c++)
            {
                if (!_entries.TryGetValue(key * CHANNEL_COUNT + c, out Entry e)) continue;
                found = true;
                if (e.percent > percent) percent = e.percent;
            }

            return found;
        }

        /// <summary>Bir düşmanın TÜM kanallarını sil (despawn / slot geri dönüşümü).</summary>
        public void Remove(int key)
        {
            for (int c = 0; c < CHANNEL_COUNT; c++)
                _entries.Remove(key * CHANNEL_COUNT + c);
        }

        public void Clear()
        {
            _entries.Clear();
            _expiredScratch.Clear();
            _touchedScratch.Clear();
        }

        /// <summary>
        /// Süresi dolan KANALLARI siler ve etkin yüzdesi DEĞİŞEN anahtarları
        /// changedOut'a ekler. changedOut temizlenmez — çağıran doldurmadan önce Clear() eder.
        ///
        /// DİKKAT: "silindi" ile "değişti" aynı şey değildir. Tower kanalı dolup
        /// PlayerAura kanalı yaşamaya devam ederse anahtar bildirilir ama slow
        /// SIFIRLANMAZ — çağıran yeni etkin değeri TryGetSlow ile okumalıdır.
        /// </summary>
        public void Tick(float now, List<int> changedOut)
        {
            if (_entries.Count == 0) return;

            _expiredScratch.Clear();
            _touchedScratch.Clear();

            foreach (var kv in _entries)
            {
                if (kv.Value.endTime <= now) _expiredScratch.Add(kv.Key);
            }
            if (_expiredScratch.Count == 0) return;

            // Once etkilenen anahtarlarin ONCEKI etkin degerini not et
            for (int i = 0; i < _expiredScratch.Count; i++)
                _touchedScratch.Add(DecomposeKey(_expiredScratch[i]));

            var beforeValues = new Dictionary<int, float>(_touchedScratch.Count);
            foreach (int key in _touchedScratch)
            {
                TryGetSlow(key, out float before);
                beforeValues[key] = before;
            }

            for (int i = 0; i < _expiredScratch.Count; i++)
                _entries.Remove(_expiredScratch[i]);

            foreach (int key in _touchedScratch)
            {
                TryGetSlow(key, out float after);
                if (after != beforeValues[key]) changedOut?.Add(key);
            }
        }
    }
}
```

> `Tick` içindeki `beforeValues` sözlüğü yalnız süresi dolan kanal varsa yaratılır (`_expiredScratch.Count == 0` erken döner). Sıcak yolda — hiçbir şey dolmadığında — tahsis yoktur.

- [ ] **Step 4: Testlerin geçtiğini doğrula**

`refresh_unity` → `read_console` (0 error) → `run_tests` (EditMode).
Beklenen: **74/74 PASS** (67 mevcut + 7 yeni SlowTable testi). Mevcut 7 SlowTable testi **değişmeden** geçmelidir — geçmiyorsa geriye dönük uyumluluk kırılmıştır.

- [ ] **Step 5: EnemySlowSystem'i yeni sözleşmeye uydur**

`Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs` içinde:

`_expiredBuffer` alanının adını `_changedBuffer` yap ve `ApplySlow` ile `Tick`'i değiştir:

```csharp
    /// <summary>
    /// Slow uygula (Tower kanalı). slowPercent cap'lenmiş NİHAİ değerdir —
    /// çağıran ModifierMath.EffectiveSlow'dan geçirmiş olmalıdır.
    /// </summary>
    public static void ApplySlow(EnemyProxy proxy, float slowPercent, float duration)
        => ApplySlow(proxy, Shaman.FusionCore.SlowChannel.Tower, slowPercent, duration);

    /// <summary>
    /// Kanal belirterek slow uygula. Her kanal kendi süresini tutar;
    /// düşmana yazılan hız kanalların maksimumundan türetilir.
    /// </summary>
    public static void ApplySlow(EnemyProxy proxy, Shaman.FusionCore.SlowChannel channel,
        float slowPercent, float duration)
    {
        if (proxy == null || proxy.isDead) return;
        if (slowPercent <= 0f || duration <= 0f) return;

        // Yalniz ETKIN yuzde degistiyse GPU'ya yaz (sure yenilemesi GPU'ya gitmez)
        if (_table.Apply(proxy.gpuIndex, channel, slowPercent, duration, Time.time))
        {
            _table.TryGetSlow(proxy.gpuIndex, out float pct);
            proxy.SetSpeedMultiplier(1f - pct);
        }
    }

    /// <summary>
    /// Etkin yüzdesi değişen düşmanların hızını yeniden yaz.
    /// EnemyGPUManager.Update başında çağrılır.
    ///
    /// DİKKAT: "kayıt silindi" demek "slow bitti" demek DEĞİLDİR — başka bir
    /// kanal hâlâ yaşıyor olabilir. Bu yüzden 1f yazmak yerine yeni etkin
    /// değer okunur.
    /// </summary>
    public static void Tick()
    {
        if (_table.Count == 0) return;

        _changedBuffer.Clear();
        _table.Tick(Time.time, _changedBuffer);
        if (_changedBuffer.Count == 0) return;

        var mgr = EnemyGPUManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < _changedBuffer.Count; i++)
        {
            var proxy = mgr.GetProxy(_changedBuffer[i]);
            if (proxy == null || proxy.isDead) continue;

            _table.TryGetSlow(_changedBuffer[i], out float pct);
            proxy.SetSpeedMultiplier(1f - pct);   // kanal kalmadiysa pct = 0 → 1f
        }
    }
```

`Clear()` içindeki `_expiredBuffer.Clear();` satırını `_changedBuffer.Clear();` yap.

- [ ] **Step 6: PassiveAoE aurasını PlayerAura kanalına bağla**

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
                    // EnemySlowSystem.Tick() hizi yeniden hesaplar — elle reset yok.
                    // AYRI KANAL: aura'nin surekli yenilenmesi kule slow'unun
                    // omrunu uzatmasin (bkz. Task 1 basligi).
                    // ApplySlow cap'lenmis NIHAI deger bekler.
                    float capped = Mathf.Min(_data.slowPercentage, Shaman.FusionCore.ModifierMath.SLOW_CAP);
                    EnemySlowSystem.ApplySlow(proxy, Shaman.FusionCore.SlowChannel.PlayerAura,
                        capped, SLOW_REAPPLY_DURATION);
                }
                break;
```

Sınıfın alan bloğunda şu iki satırı **sil**:

```csharp
    // Frost slow reset icin: onceki tick'te slow uygulanan GPU proxy index'leri
    private HashSet<int> _previouslySlowedGPU = new HashSet<int>();
    private HashSet<int> _currentlySlowedGPU = new HashSet<int>();
```

Yerine ekle:

```csharp
    /// <summary>
    /// Tick basina yeniden uygulanan slow'un suresi. tickRate'ten UZUN olmali —
    /// aksi halde tick'ler arasinda slow bir an icin duser ve dusman hizlanip yavaslar.
    /// Dusman auradan ciktiginda bu sure kadar gecikmeyle normale doner (kabul edilen tolerans).
    /// </summary>
    private const float SLOW_REAPPLY_DURATION = 0.75f;
```

`_currentlySlowedGPU.Clear();` satırını `ApplyAuraEffect` içinden **sil**, ve metodun sonundaki Frost reset bloğunu (`_previouslySlowedGPU` döngüsü + swap) tamamen **sil**.

`using System.Collections.Generic;` **kalır** — `_gpuProxyBuffer` hâlâ kullanıyor.

- [ ] **Step 7: SLOW_REAPPLY_DURATION > tickRate olduğunu doğrula**

```bash
grep -n "tickRate\|slowPercentage\|slowDuration\|auraType" Assets/Resources/PlayerAttacks/Aura.asset
```

Beklenen: `tickRate` < `0.75`. Değilse sabiti `tickRate`'in ~1.5 katına yükselt ve yorumda gerekçesini yaz.

- [ ] **Step 8: Başka GPU hız yazıcısı kalmadığını kanıtla**

```bash
grep -rn "SetSpeedMultiplier" Assets/meuthings/Scripts/
```

Beklenen: yalnız `Enemy/EnemyProxy.cs` (tanım + iç çağrı), `Enemy/EnemyGPUManager.cs` (tanım), `Enemy/EnemySlowSystem.cs` (iki yazım). Başka dosyada çağrı çıkarsa o da bu görevin kapsamındadır.

- [ ] **Step 9: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **74/74 PASS**.

- [ ] **Step 10: Playmode doğrulama**

`execute_code` ile bir GPU düşman spawn et ve şu sırayı uygula:

| Adım | Beklenen |
|---|---|
| `ApplySlow(proxy, Tower, 0.5f, 5f)` → `ActiveSlowCount` | **1** |
| `ApplySlow(proxy, PlayerAura, 0.25f, 0.75f)` → `ActiveSlowCount` | **2** (iki kanal) |
| etkin yüzde (reflection ile `TryGetSlow`) | **0.5** — zayıf aura güçlü slow'u EZMEZ |
| `DespawnEnemy(proxy.gpuIndex)` → `ActiveSlowCount` | **0** (iki kanal da silinir) |

- [ ] **Step 11: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/SlowTable.cs \
        Assets/meuthings/Tests/EditMode/SlowTableTests.cs \
        Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs \
        Assets/meuthings/Scripts/Combat/Attacks/PassiveAoE/PassiveAoEAttackBehaviour.cs
git commit -F - <<'EOF'
faz6: channel SlowTable and unify player aura into EnemySlowSystem

Frost aurasi GPU'ya dogrudan SetSpeedMultiplier yaziyordu; SET semantigi
oldugu icin totem slow'u ile birbirini eziyordu (canli bug, Aura.asset
slowPercentage 0.25 dagitilmis).

Aurayi oldugu gibi SlowTable'a baglamak yetmezdi: tek kayitli model
buyukluk ile omru birlestirdigi icin surekli yenilenen zayif aura,
guclu kule slow'unun suresini suresiz uzatiyordu. SlowTable artik
kanalli (Tower / PlayerAura) — her kaynak kendi suresini tutuyor,
etkin yuzde maksimumdan turetiliyor.

Tick sozlesmesi degisti: "silinen" degil "etkin yuzdesi degisen"
anahtarlari bildiriyor; EnemySlowSystem korukorune 1f yazmak yerine
yeni etkin degeri okuyor. Mevcut 7 SlowTable testi degismeden geciyor.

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

        /// <summary>
        /// Asıl "yenileme" davranışı: ikinci vuruş SONRAKİ bir anda gelir ve
        /// bitişi ileri taşır. Yukarıdaki iki test ikisi de now=0 kullandığı için
        /// "ikinci çağrının now'ını yok sayan" bir implementasyonu yakalayamaz.
        /// </summary>
        [Test]
        public void Apply_LaterHit_RefreshesEndPastOriginalExpiry()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 2f, 0f);   // bitiş = 2
            _table.Apply(7, DotChannel.Bleed, 10f, 2f, 1.5f); // bitiş = 3.5

            _table.Tick(2.5f, 0.5f, _hits);                    // orijinal bitişten SONRA

            Assert.AreEqual(1, _hits.Count, "Sonraki vuruş süreyi yenilemeliydi");
            Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
        }

        [Test]
        public void Apply_LaterHit_StillExpiresAtRefreshedEnd()
        {
            _table.Apply(7, DotChannel.Bleed, 10f, 2f, 0f);
            _table.Apply(7, DotChannel.Bleed, 10f, 2f, 1.5f); // bitiş = 3.5

            _table.Tick(4f, 0.5f, _hits);

            Assert.AreEqual(0, _hits.Count);
            Assert.AreEqual(0, _table.Count);
        }

        /// <summary>
        /// Anahtar birleştirme sınır durumu: gpuIndex 0 ve 8191 (GPU kapasitesinin
        /// alt/üst ucu) ile komşu indeksler çakışmamalı. key*2+channel şeması
        /// 8191/Burn = 16383 üretir; int taşması yok.
        /// </summary>
        [Test]
        public void Apply_BoundaryIndicesAndChannels_DoNotCollide()
        {
            _table.Apply(0, DotChannel.Bleed, 1f, 5f, 0f);
            _table.Apply(0, DotChannel.Burn, 2f, 5f, 0f);
            _table.Apply(1, DotChannel.Bleed, 4f, 5f, 0f);
            _table.Apply(8191, DotChannel.Burn, 8f, 5f, 0f);

            Assert.AreEqual(4, _table.Count, "Dört ayrı kayıt olmalıydı");

            _table.Tick(1f, 1f, _hits);
            _hits.Sort((a, b) => a.key.CompareTo(b.key));

            Assert.AreEqual(3, _hits.Count, "Üç ayrı düşman");
            Assert.AreEqual(0, _hits[0].key);
            Assert.AreEqual(3f, _hits[0].damage, 0.0001f, "0 numaralı düşman iki kanalı toplamalı");
            Assert.AreEqual(1, _hits[1].key);
            Assert.AreEqual(4f, _hits[1].damage, 0.0001f);
            Assert.AreEqual(8191, _hits[2].key);
            Assert.AreEqual(8f, _hits[2].damage, 0.0001f);
        }

        [Test]
        public void RemoveEnemy_BoundaryIndex_DoesNotTouchNeighbour()
        {
            _table.Apply(0, DotChannel.Bleed, 1f, 5f, 0f);
            _table.Apply(1, DotChannel.Bleed, 1f, 5f, 0f);
            _table.RemoveEnemy(0);

            Assert.AreEqual(1, _table.Count);
            _table.Tick(1f, 1f, _hits);
            Assert.AreEqual(1, _hits[0].key);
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
Beklenen: **93/93 PASS** (74 mevcut + 19 yeni).

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/DotTable.cs \
        Assets/meuthings/Scripts/FusionCore/DotTable.cs.meta \
        Assets/meuthings/Tests/EditMode/DotTableTests.cs \
        Assets/meuthings/Tests/EditMode/DotTableTests.cs.meta
git commit -F - <<'EOF'
faz6: add pure DotTable with 19 EditMode tests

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
Beklenen: 0 error, **93/93 PASS**.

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
- Produces: `TowerAttackData` üzerinde `starAoeRadius`, `starAoeDamageMultiplier`, `starBleedDps`, `starBleedDuration`, `starManaOnKill`, `starBonusTargets`, `starBonusTargetDamageMultiplier` alanları — **bu görevin Step 7'si** bu alanları asset'lerde doldurur (Tengri hariç; o Task 8'de).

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

CPU yolu da GPU yolu gibi **bonus hedefi ayırt etmek zorundadır**. Şu an `FireProjectile(target, true)` çağrısındaki bayrak yalnız yerel `isSplitDamage`'tır ve `HandleImpact`'e hiç ulaşmaz — bu hâliyle bir CPU bonus vuruşu frenzy yığını üretir, Hüma manası öder ve Semrük patlaması tetikler. Önce bayrağı zincirden geçir:

`FireProjectile` imzası ve callback'i:

```csharp
    private void FireProjectile(Transform target, bool isBonusTarget = false)
    {
        // ... (govde ayni)
        float damage = GetEffectiveDamage();
        if (isBonusTarget)
        {
            damage *= BonusTargetDamageMultiplier;
        }
```

ve impact callback'i:

```csharp
            System.Action onImpact = () =>
            {
                HandleImpact(target, finalDamage, capturedEnemy, isBonusTarget);
            };
```

`HandleImpact` imzası:

```csharp
    private void HandleImpact(Transform target, float damage, Enemy cachedEnemy = null,
        bool isBonusTarget = false)
```

(Ek hedef çağrıları `FireProjectile(target, true)` zaten `true` geçiyor — parametre adı `isSplitDamage`'tan `isBonusTarget`'a döndüğü için çağrı yerleri değişmez.)

Ardından `HandleImpact` metodunun `primaryEnemy.TakeDamage(damage);` satırından sonraki gövdesini şununla değiştir:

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

        // Hüma: öldüren vuruşta mana iadesi. Ek hedefte YOK — mermi başına tek iade
        // (GPU yolundaki !isBonusTarget koşuluyla birebir aynı).
        if (!isBonusTarget && _data.starManaOnKill > 0f && killedByThisHit)
        {
            ownerTower.AddMana(_data.starManaOnKill);
        }

        // Mana Siphon kontrolü
        if (ownerTower.HasManaSiphon && killedByThisHit)
        {
            ownerTower.AddMana(ownerTower.ManaPerKill);
        }

        // Semrük: AoE patlama. Ek hedefte tetiklenmez.
        if (!isBonusTarget && _data.starAoeRadius > 0f)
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

> **Not — CPU düşmanda kanama yok, gerekçesi:** `EnemyDotSystem` GPU-only'dir. "GPU birincil sistem" demek yeterli bir gerekçe DEĞİLDİR, çünkü `TowerDamageCoordinator` varken `FindNearestEnemy` önce CPU düşmanları arar ve GPU'ya ancak uygun CPU hedefi yoksa bakar (`TowerAttackBehaviour.cs:191-227`) — yani CPU yolu tercih edilen yoldur, ölü kod değil.
>
> Asıl gerekçe şudur: **sahnede CPU düşman üretilmiyor.** `EnemySpawner` yalnız `EnemyGPUManager.Instance.SpawnEnemy` çağırır, hiç GameObject yaratmaz; kod tabanında `Enemy` component'i ekleyen başka bir yol da yoktur. CPU `Enemy` ancak sahneye elle yerleştirilirse var olur. Bu yüzden Asena'nın kanaması pratikte her zaman işler.
>
> Yine de sınır kayda geçer: sahneye elle bir `Enemy` konursa Asena ona yalnız slow uygular. Faz 9'da CPU `Enemy` emekli edilirse konu tamamen kapanır.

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

    /// <summary>
    /// Ek hedeflere giden hasar oranı.
    ///
    /// DİKKAT (regresyon tuzağı): yıldız oranı YALNIZ yıldız mekaniği etkinken
    /// (starBonusTargets > 0) hesaba katılır. Aksi halde starBonusTargetDamageMultiplier
    /// varsayılanı (0.6) mevcut multi-target upgrade'lerin SplitDamageMultiplier
    /// varsayılanını (0.75) sessizce düşürür — yıldız olmayan her kule hasar kaybeder.
    /// </summary>
    private float BonusTargetDamageMultiplier
    {
        get
        {
            bool starActive = _data != null && _data.starBonusTargets > 0;
            float fromStar = starActive ? _data.starBonusTargetDamageMultiplier : 1f;

            if (ownerTower == null || !ownerTower.HasMultiTarget) return fromStar;
            if (!starActive) return ownerTower.SplitDamageMultiplier;

            // Ikisi de etkin — kucugu alinir (yildiz upgrade'i guclendirmez)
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

CPU ek hedef hasarı Step 3'te `isBonusTarget` parametresiyle zaten `BonusTargetDamageMultiplier`'a bağlandı — burada ek bir değişiklik gerekmez.

- [ ] **Step 5: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **93/93 PASS** (bu görev test eklemez — davranış Unity'ye bağımlı, playmode'da doğrulanır).

- [ ] **Step 6: Split-damage regresyon kontrolü (ZORUNLU)**

Bu görevin en riskli değişikliği `if (isSplitDamage && ownerTower.HasMultiTarget)` → `if (isBonusTarget)` geçişidir. `_splitDamageMultiplier` varsayılanı **0.75**, `starBonusTargetDamageMultiplier` varsayılanı **0.6** — yanlış birleştirme yıldız olmayan her multi-target kulesini %20 zayıflatır.

`execute_code` ile doğrula: yıldız alanları sıfır olan bir kuleye multi-target upgrade uygula, `BonusTargetDamageMultiplier`'ı reflection ile oku.

| Durum | Beklenen |
|---|---|
| `starBonusTargets == 0`, `HasMultiTarget == false` | `1.0` |
| `starBonusTargets == 0`, `HasMultiTarget == true` | **`0.75`** (upgrade değeri korunur) |
| `starBonusTargets == 2`, `HasMultiTarget == false` | `0.6` |
| `starBonusTargets == 2`, `HasMultiTarget == true` | `0.6` (küçüğü) |

İkinci satır bu görevin regresyon testidir; `0.6` çıkarsa görev başarısızdır.

Ayrıca yeni alanların mevcut asset'lerde sıfır kaldığını doğrula:

```bash
grep -l "starAoeRadius" Assets/meuthings/Data/TowerAttacks/*.asset
```

Beklenen: boş çıktı veya yalnız `starAoeRadius: 0` satırları. `read_console`'da yeni uyarı olmamalı.

- [ ] **Step 7: Bu görevin yıldız asset'lerini doldur**

Mekaniğin kendi görevinde etkinleştirilmesi zorunludur (Codex review #7) — aksi halde Step 8 doğrulaması boş veriyle koşar.

`execute_code` + `SerializedObject` ile (YAML'a elle dokunma — GUID/format riski):

| Asset | Alan | Değer | Kaynak |
|---|---|---|---|
| `Semruk_Ates` | `starAoeRadius` | `3.0` | §7 #1 "küçük AoE patlama" |
| `Semruk_Ates` | `starAoeDamageMultiplier` | `0.5` | placeholder |
| `Tulpar_Ruzgar` | `baseCooldown` | `0.55` | §7 #2 "yüksek hız VE menzil" |
| `Tulpar_Ruzgar` | `baseRange` | `22` | §7 #2 |
| `Asena_Dis` | `starBleedDps` | `8` | §7 #6 "kanatır (DoT)" |
| `Asena_Dis` | `starBleedDuration` | `4` | placeholder |
| `Asena_Dis` | `baseSlowOnHit` | `0.25` | §7 #6 "+ yavaşlatır" |
| `Asena_Dis` | `baseSlowDuration` | `1.5` | §6 Umay küpü süresiyle hizalı |
| `Huma_Kut` | `starManaOnKill` | `6` | §7 #7 "öldüren vuruşta mana iadesi" |
| `KokBori_Parca` | `starBonusTargets` | `2` | §8 #10 "çok hedefli parçalama" |
| `KokBori_Parca` | `starBonusTargetDamageMultiplier` | `0.7` | §8 #10 "en yüksek DPS" |

`Bozkurt_Pence` ve `Kam_Rituel` attack SO'ları değişmez — mekanikleri `TowerData` üzerinden gelir (Task 5 / Task 6).

- [ ] **Step 8: Yıldız etkilerini playmode'da doğrula**

`execute_code` ile her yıldızın stack'ini kur, reçetesini aç, GPU düşman spawn et.

> MCP playmode `Time.time`'ı ilerletmez, yani mermi uçuşu tamamlanmaz. Bu yüzden `HandleProxyImpact` **reflection ile doğrudan** çağrılır — impact hattı ölçülür, uçuş animasyonu değil. Görsel doğrulama Task 9'un insan turundadır.

| Yıldız | Ölçüm | Beklenen |
|---|---|---|
| Semrük | AoE yarıçapındaki ikinci düşmanın HP'si | ana hedefe ek olarak azalmış |
| Asena | `EnemyDotSystem.ActiveDotCount` ve `EnemySlowSystem.ActiveSlowCount` | ikisi de ≥ 1 |
| Hüma | öldüren impact sonrası `tower.CurrentMana` | artmış (+6, `AddMana` floor sonrası) |
| Hüma (negatif) | öldürmeyen impact sonrası mana | **değişmemiş** |
| Kök Böri | tek atışta hasar alan düşman sayısı | 3 (1 ana + 2 bonus) |
| Tulpar | `GetEffectiveCooldown` / `GetEffectiveRange` (reflection) | Kartal tabanından belirgin küçük / büyük |

- [ ] **Step 9: Commit**

```bash
git add Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs \
        Assets/meuthings/Data/TowerAttacks/Stars/Semruk_Ates.asset \
        Assets/meuthings/Data/TowerAttacks/Stars/Tulpar_Ruzgar.asset \
        Assets/meuthings/Data/TowerAttacks/Stars/Asena_Dis.asset \
        Assets/meuthings/Data/TowerAttacks/Stars/Huma_Kut.asset \
        Assets/meuthings/Data/TowerAttacks/Stars/KokBori_Parca.asset
git commit -F - <<'EOF'
faz6: add data-driven star on-hit effects and activate four stars

TowerAttackData'ya yildiz efekt blogu: AoE patlama (Semruk), kanama
(Asena), oldurmede mana (Huma), ek hedef (Kok Bori). Varsayilanlar 0 —
mevcut kuleler etkilenmez. Oldurme atfi TakeDamage senkron oldugu icin
vurus noktasinda kesin.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 5: Kimlik katkı kaydı + Bozkurt frenzy

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Create: `Assets/meuthings/Scripts/Building/ITowerIdentityModifier.cs`
- Create: `Assets/meuthings/Scripts/Building/TowerFrenzy.cs`
- Modify: `Assets/Resources/TowerData/Bozkurt.asset`

**Interfaces:**
- Consumes: `Tower.EffectiveData`, `Tower.IsPassive`, `Tower.IsDead`, mevcut `ConfigureIdentityComponents` deseni (`TowerManaAura` emsali)
- Produces:
  - `ITowerIdentityModifier` — `float DamageMultiplier { get; }`, `float CooldownMultiplier { get; }` (ikisi de `1f` = etkisiz)
  - `Tower.RegisterIdentityModifier(ITowerIdentityModifier)` / `UnregisterIdentityModifier(ITowerIdentityModifier)`
  - `Tower.IdentityDamageMultiplier { get; }` / `Tower.IdentityCooldownMultiplier { get; }` — **salt okunur, hesaplanan**; kayıtlı tüm katkıların çarpımı
  - `Tower.OnAttackDamageDealt` (instance event) + `Tower.NotifyAttackDamageDealt()`
  - `TowerData.frenzyAttackSpeedPerHit`, `frenzyMaxBonus`, `frenzyDuration`
  - Task 6 (`TowerRitualBuff`) aynı arayüzü uygular

> **Neden katkı modeli (paylaşımlı yazılabilir alan DEĞİL):** İlk taslakta `Tower` üzerinde iki yazılabilir çarpan alanı vardı ve `TowerFrenzy` ile `TowerRitualBuff` ikisi de oraya **mutlak atama** yapıyordu. Bunun iki kusuru vardı:
> 1. **Ezme.** Birinin `OnDisable`'ı `1f` yazınca diğerinin aktif katkısı silinirdi. Çakışmama garantisi yalnız asset değerlerinden geliyordu — kod invariant'ı değil, konvansiyon.
> 2. **Canlı bug.** `ConfigureIdentityComponents` çarpanları `1f`'e sıfırlayıp component'i `enabled = true` yapıyordu; ama **zaten enabled olan bir component'te `enabled = true` `OnEnable`'ı tetiklemez**. Sonuç: ayin sürerken stack'i değişen bir Kam'ın buff'ı silinir ve bir sonraki state değişimine kadar geri gelmezdi.
>
> Katkı modelinde `Tower` tek yazar, component'ler yalnız **okunur katkı** sunar. Çarpan her okunduğunda canlı hesaplanır; sıfırlama adımı yoktur, dolayısıyla `OnEnable` tuzağı da yoktur. Faz 7 (Ak Ana) ve Faz 8 (Ötüken) daha çok kimlik component'i getireceği için model baştan çoğul-yazar güvenli kurulur.

- [ ] **Step 1: Arayüzü ve Tower kaydını yaz**

`Assets/meuthings/Scripts/Building/ITowerIdentityModifier.cs`:

```csharp
/// <summary>
/// Kulenin efektif kimliğinden gelen geçici çarpan katkısı (Bozkurt çılgınlığı,
/// Kam ritual buff'ı, Faz 7-8 kimlikleri).
///
/// Uygulayan component Tower'a YAZMAZ — yalnız kendi katkısını sunar; Tower
/// kayıtlı tüm katkıları çarpar. Böylece iki kimlik aynı kulede bulunsa bile
/// birbirini ezemez.
///
/// 1f = etkisiz. CooldownMultiplier küçüldükçe kule hızlanır.
/// </summary>
public interface ITowerIdentityModifier
{
    float DamageMultiplier { get; }
    float CooldownMultiplier { get; }
}
```

`Tower.cs` içinde `StackDamageMultiplier` özelliğinin (~satır 135) hemen altına ekle:

```csharp
    // Kimlik katki kaydi — component'ler OnEnable'da kaydolur, OnDisable'da cikar
    private readonly List<ITowerIdentityModifier> _identityModifiers = new List<ITowerIdentityModifier>(2);

    /// <summary>
    /// Kimlik component'lerinin hasar katkılarının ÇARPIMI. Salt okunur —
    /// dışarıdan yazılamaz, her erişimde canlı hesaplanır (liste 0-2 elemanlı).
    /// </summary>
    public float IdentityDamageMultiplier
    {
        get
        {
            float result = 1f;
            for (int i = 0; i < _identityModifiers.Count; i++)
                result *= _identityModifiers[i].DamageMultiplier;
            return result;
        }
    }

    /// <summary>Kimlik component'lerinin cooldown katkılarının ÇARPIMI (küçük = hızlı).</summary>
    public float IdentityCooldownMultiplier
    {
        get
        {
            float result = 1f;
            for (int i = 0; i < _identityModifiers.Count; i++)
                result *= _identityModifiers[i].CooldownMultiplier;
            return result;
        }
    }

    public void RegisterIdentityModifier(ITowerIdentityModifier modifier)
    {
        if (modifier == null || _identityModifiers.Contains(modifier)) return;
        _identityModifiers.Add(modifier);
    }

    public void UnregisterIdentityModifier(ITowerIdentityModifier modifier)
    {
        if (modifier == null) return;
        _identityModifiers.Remove(modifier);
    }

    /// <summary>
    /// Bir saldırı hedefe HASAR UYGULADIĞINDA çağrılır (mermi ateşlendiğinde DEĞİL).
    /// Vuruş sayan kimlikler (Bozkurt frenzy) bu olaya bağlanır.
    /// Instance event — kule yok olunca abonelik de gider, sızıntı yok.
    /// </summary>
    public event Action OnAttackDamageDealt;

    public void NotifyAttackDamageDealt() => OnAttackDamageDealt?.Invoke();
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

**Bildirim mermi ateşlenirken DEĞİL, hasar uygulanırken yapılır.** FUSION_DESIGN §7 satır 5 "her **vuruş**" diyor; `arcController.Fire` yalnız fırlatmadır — mermi uçarken hedef ölebilir ve hasar hiç uygulanmayabilir. Ayrıca çok mermili salvo atış başına değil **hasar başına** saymalıdır.

`HandleProxyImpact` içinde, `proxy.TakeDamage(damage);` ve `bool killedByThisHit = proxy.isDead;` satırlarının **hemen altına** ekle:

```csharp
        // Frenzy YALNIZ ana hedefte sayilir — ek hedefler (Kok Bori) yigin uretmez.
        if (!isBonusTarget) ownerTower.NotifyAttackDamageDealt();
```

`HandleImpact` içinde, `bool killedByThisHit = primaryEnemy.IsDead;` satırının **hemen altına** aynı koşullu satırı ekle — CPU yolu da bonus hedefi ayırt eder (Task 4 Step 3'te bayrak zincirden geçirildi):

```csharp
        if (!isBonusTarget) ownerTower.NotifyAttackDamageDealt();
```

> **Yığın tanımı (bağlayıcı):** bir frenzy yığını = ana hedefe uygulanan bir hasar olayı. Çok mermili salvoda mermi başına bir yığın (her biri hasar uyguladığı için). Ek hedeflerde yığın yok.

- [ ] **Step 3: TowerData'ya frenzy alanlarını ekle**

`TowerData.cs` içinde `manaAuraRadius` alanının (~satır 52) altına ekle:

```csharp
    [Header("Bozkurt — Çılgınlık (FUSION_DESIGN §7)")]
    [Tooltip("Her HASAR UYGULAYAN vuruşta eklenen saldırı hızı bonusu (0.08 = +%8). 0 = frenzy yok.")]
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
/// kulenin kimlik mekaniğidir ve oyuncunun sürdürdüğü bir kaynaktır.
///
/// Tower'a YAZMAZ — ITowerIdentityModifier olarak katkı sunar (bkz. Task 5 notu).
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerFrenzy : MonoBehaviour, ITowerIdentityModifier
{
    private Tower _tower;
    private float _currentBonus;
    private float _lastHitTime;

    /// <summary>Mevcut saldırı hızı bonusu (doğrulama/UI için).</summary>
    public float CurrentBonus => _currentBonus;

    // ITowerIdentityModifier — frenzy yalniz hizi etkiler
    public float DamageMultiplier => 1f;
    public float CooldownMultiplier => 1f / (1f + _currentBonus);

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        _currentBonus = 0f;
        if (_tower == null) return;
        _tower.OnAttackDamageDealt += HandleDamageDealt;
        _tower.RegisterIdentityModifier(this);
    }

    private void OnDisable()
    {
        if (_tower == null) return;
        _tower.OnAttackDamageDealt -= HandleDamageDealt;
        _tower.UnregisterIdentityModifier(this);
        // Katki listeden ciktigi icin ayrica sifirlamaya gerek yok —
        // baska bir kimligin katkisi EZILMEZ.
        _currentBonus = 0f;
    }

    private void HandleDamageDealt()
    {
        if (_tower == null || _tower.EffectiveData == null) return;

        float perHit = _tower.EffectiveData.frenzyAttackSpeedPerHit;
        if (perHit <= 0f) return;

        _currentBonus = Mathf.Min(_currentBonus + perHit, _tower.EffectiveData.frenzyMaxBonus);
        _lastHitTime = Time.time;
    }

    private void Update()
    {
        if (_currentBonus <= 0f) return;
        if (_tower == null || _tower.EffectiveData == null) return;

        float duration = _tower.EffectiveData.frenzyDuration;
        if (duration <= 0f) return;

        // Son vurustan frenzyDuration sonra yigin tamamen soner (kademeli DEGIL)
        if (Time.time - _lastHitTime < duration) return;

        _currentBonus = 0f;
    }
}
```

- [ ] **Step 5: ConfigureIdentityComponents'e frenzy'yi bağla**

`Tower.ConfigureIdentityComponents` metodunu şununla değiştir:

```csharp
    private void ConfigureIdentityComponents()
    {
        TowerData effective = EffectiveData;

        // NOT: Kimlik carpanlari BURADA SIFIRLANMAZ. Carpanlar kayitli katkilardan
        // canli hesaplanir; bir component enabled kaldigi surece katkisi da gecerlidir.
        // (Onceki taslakta sifirlama + enabled=true vardi; zaten enabled olan bir
        // component'te enabled=true OnEnable'i tetiklemedigi icin buff kalici siliniyordu.)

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

- [ ] **Step 6: Bozkurt.asset'i doldur**

Mekaniğin kendi görevinde etkinleştirilmesi zorunludur — aksi halde Step 8 doğrulaması boş kalır.

`execute_code` + `SerializedObject` ile `Assets/Resources/TowerData/Bozkurt.asset`:

| Alan | Değer | Kaynak |
|---|---|---|
| `frenzyAttackSpeedPerHit` | `0.08` | §7 #5 "her vuruş saldırı hızını kısa süre yığar" |
| `frenzyMaxBonus` | `0.5` | placeholder |
| `frenzyDuration` | `3` | §7 #5 "kısa süre" |

- [ ] **Step 7: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **93/93 PASS**.

- [ ] **Step 8: Playmode doğrulama (deterministik — zaman gerektirmez)**

`execute_code` ile sahnede Bozkurt kimliği kur (Kurt tabanı + Kurt katı, `Recipe_Bozkurt` açık), sonra:

| Ölçüm | Beklenen |
|---|---|
| `GetComponent<TowerFrenzy>() != null` | **true** (alan artık dolu) |
| `tower.IdentityCooldownMultiplier` (vuruş öncesi) | `1.0` |
| 3× `tower.NotifyAttackDamageDealt()` sonrası | `1/(1+0.24) ≈ **0.8065**` |
| 20× çağrı sonrası (cap testi) | `1/(1+0.5) ≈ **0.6667**` — `frenzyMaxBonus` tavanı |
| `frenzy.enabled = false` sonrası | `1.0` (katkı listeden çıktı) |

Ayrıca **ezme regresyon testi**: aynı kuleye elle bir ikinci `ITowerIdentityModifier` (test amaçlı, `DamageMultiplier = 2f`) kaydet, `frenzy.enabled = false` yap, `IdentityDamageMultiplier`'ın hâlâ **2.0** döndüğünü doğrula. Eski tasarımda bu `1.0`'a düşerdi — katkı modelinin asıl kanıtı budur.

> Frenzy'nin **sönümü** `Time.time` gerektirir; MCP playmode zamanı dondurduğu için Task 9'daki insan turunda kontrol edilir.

- [ ] **Step 9: Commit**

```bash
git add Assets/meuthings/Scripts/Building/ITowerIdentityModifier.cs \
        Assets/meuthings/Scripts/Building/ITowerIdentityModifier.cs.meta \
        Assets/meuthings/Scripts/Building/Tower.cs \
        Assets/meuthings/Scripts/Building/TowerData.cs \
        Assets/meuthings/Scripts/Building/TowerFrenzy.cs \
        Assets/meuthings/Scripts/Building/TowerFrenzy.cs.meta \
        Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs \
        Assets/Resources/TowerData/Bozkurt.asset
git commit -F - <<'EOF'
faz6: add identity contribution registry and Bozkurt frenzy

Kimlik carpanlari artik Tower uzerinde yazilabilir alan degil, kayitli
ITowerIdentityModifier katkilarindan canli hesaplanan salt-okunur deger.
Iki kimlik ayni kulede birbirini ezemez; ConfigureIdentityComponents'te
sifirlama adimi kalkti (zaten-enabled component'te OnEnable tetiklenmedigi
icin buff kalici siliniyordu).

Frenzy yigini mermi FIRLATILDIGINDA degil HASAR UYGULANDIGINDA sayiliyor;
ek hedefler yigin uretmiyor.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 6: Kam — Ritual sırasında güçlenme

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`ConfigureIdentityComponents`)
- Create: `Assets/meuthings/Scripts/Building/TowerRitualBuff.cs`
- Modify: `Assets/Resources/TowerData/Kam.asset`

**Interfaces:**
- Consumes: `ITowerIdentityModifier`, `Tower.RegisterIdentityModifier` / `UnregisterIdentityModifier` (Task 5); `GameStateManager.OnGameStateChanged` (static); `GameStateManager.Instance.CurrentState`
- Produces: `TowerData.ritualDamageBonus`, `ritualAttackSpeedBonus`

> **Çakışma artık yapısal olarak zararsız.** Task 5'in katkı modeli sayesinde `TowerFrenzy` ve `TowerRitualBuff` aynı kulede bulunabilir; katkıları çarpılır, biri diğerini ezmez. Asset konvansiyonuna dayanan güvence ortadan kalktı. Yine de Kam'ın tabanı Umay olduğu için pratikte ikisi bir arada gelmez.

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
/// Ritual_Wave state'inde hasar ve saldırı hızı bonusu, ayin bitince kalkar.
///
/// Tower'a YAZMAZ — ITowerIdentityModifier olarak katkı sunar.
/// GameStateManager.OnGameStateChanged STATIC event → OnDisable'da unsubscribe ZORUNLU.
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerRitualBuff : MonoBehaviour, ITowerIdentityModifier
{
    private Tower _tower;
    private bool _buffActive;

    /// <summary>Buff şu an etkin mi (doğrulama/UI için).</summary>
    public bool IsBuffActive => _buffActive;

    public float DamageMultiplier
    {
        get
        {
            if (!_buffActive || _tower == null || _tower.EffectiveData == null) return 1f;
            return 1f + _tower.EffectiveData.ritualDamageBonus;
        }
    }

    public float CooldownMultiplier
    {
        get
        {
            if (!_buffActive || _tower == null || _tower.EffectiveData == null) return 1f;
            return 1f / (1f + _tower.EffectiveData.ritualAttackSpeedBonus);
        }
    }

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        GameStateManager.OnGameStateChanged += HandleStateChanged;
        if (_tower != null) _tower.RegisterIdentityModifier(this);

        // Kule ayin ORTASINDA insa edilmis/donusmus olabilir — mevcut state'e gore kur
        _buffActive = GameStateManager.Instance != null &&
                      GameStateManager.Instance.CurrentState == GameState.Ritual_Wave;
    }

    private void OnDisable()
    {
        GameStateManager.OnGameStateChanged -= HandleStateChanged;
        if (_tower != null) _tower.UnregisterIdentityModifier(this);
        _buffActive = false;
    }

    private void HandleStateChanged(GameState oldState, GameState newState)
    {
        _buffActive = newState == GameState.Ritual_Wave;
    }
}
```

> Buff durumu bir bayrak; çarpanlar okunduğu anda hesaplanıyor. Bu yüzden `ConfigureIdentityComponents` sırasında stack değişse bile — component enabled kaldığı sürece — buff aynen sürer. Codex'in bulduğu "ayin ortasında buff kaybolması" bugı bu yapıda oluşamaz.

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

- [ ] **Step 5: Kam.asset'i doldur**

`execute_code` + `SerializedObject` ile `Assets/Resources/TowerData/Kam.asset`:

| Alan | Değer | Kaynak |
|---|---|---|
| `ritualDamageBonus` | `0.4` | §8 #14 "Ritual sırasında güçlenir" |
| `ritualAttackSpeedBonus` | `0.3` | placeholder |

> Kam'ın "üç totemin karması" yarısı **zaten mevcut**: `Kam_Rituel.asset` Kartal benzeri menzil/hasar, Kurt benzeri cooldown ve Umay slow'unu taşıyor; `Kam.asset` Umay'ın mana aurasını koruyor (Faz 4'te kuruldu). Bu görev yalnız ritual yarısını ekler. Step 7 bunu doğrular.

- [ ] **Step 6: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **93/93 PASS**.

- [ ] **Step 7: Playmode doğrulama (deterministik)**

`execute_code` ile Kam kimliği kur (Umay tabanı + {Kartal, Kurt}, `Recipe_Kam` açık), sonra:

| Ölçüm | Beklenen |
|---|---|
| `FreeRoam` iken `tower.IdentityDamageMultiplier` | `1.0` |
| `GameStateManager` `Ritual_Wave`'e alınınca | `1.4` |
| aynı anda `IdentityCooldownMultiplier` | `1/1.3 ≈ **0.7692**` |
| `Ritual_Wave` iken `tower.RecalculateStack(false)` çağır, sonra tekrar oku | **hâlâ `1.4`** ← eski tasarımdaki bugın regresyon testi |
| `FreeRoam`'a dönünce | `1.0` |
| **Karma yarısı:** `Kam_Rituel` `baseSlowOnHit > 0` ve `Kam.asset` `manaAuraRegenPerSecond > 0` | ikisi de **true** (§8 #14 "üç totemin karması" Faz 4'ten geliyor) |

Dördüncü satır bu görevin en önemli doğrulamasıdır — Codex'in bulduğu canlı bugı doğrudan hedefler.

- [ ] **Step 8: Commit**

```bash
git add Assets/meuthings/Scripts/Building/TowerData.cs \
        Assets/meuthings/Scripts/Building/Tower.cs \
        Assets/meuthings/Scripts/Building/TowerRitualBuff.cs \
        Assets/meuthings/Scripts/Building/TowerRitualBuff.cs.meta \
        Assets/Resources/TowerData/Kam.asset
git commit -F - <<'EOF'
faz6: add Kam ritual buff as identity contribution

Ritual_Wave state'inde hasar/hiz bonusu; ayin bitince kalkiyor.
ITowerIdentityModifier olarak katki sunuyor — stack degisimi buff'i
silmiyor. OnGameStateChanged static event OnDisable'da unsubscribe.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 7: Tengri — periyodik zincir yıldırım

**Files:**
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs`
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs`
- Create: `Assets/meuthings/Scripts/Utils/PooledVFXAutoReturn.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`ConfigureAttackBehaviours` — tip eşleme)
- Modify: `CLAUDE.md` (satır 30 — kural kapsamı)

**Interfaces:**
- Consumes: `TowerAttackBehaviour` (soyut taban), `EnemyGPUManager.Instance.GetEnemiesInRadius`, `EnemyGPUManager.Instance.GetNearestEnemy`, `SimpleObjectPool.Instance.SpawnFromPool`, `Tower.IdentityCooldownMultiplier` (Task 5)
- Produces: `TowerChainLightningData : TowerAttackData`, `TowerChainLightningAttack : TowerAttackBehaviour`

> **Neden gerçekten yeni bir tip:** Tengri "periyodik"tir — normal saldırı cooldown döngüsünün dışında kendi zamanlayıcısı vardır ve mermi uçurmaz, hedeften hedefe sıçrar. `TowerProjectileAttack`'ın hedefleme + mermi + arc hattı bu davranışa uymaz.

- [ ] **Step 1: CLAUDE.md'deki fabrika kuralının kapsamını netleştir**

`CLAUDE.md` satır 30 şu an şöyle:

```
- New attacks → `AttackFactory.CreateAttack(data, gameObject)` + register in `AttackFactoryRegistry`
```

Metin "tüm saldırılar" gibi okunuyor ama `AttackFactoryRegistry` yalnız **oyuncu** `AttackData` alt sınıflarını kaydediyor (`ProjectileAttackData`, `OrbitingAttackData`, `NovaAttackData`, …). `TowerAttackData` o fabrikadan geçmiyor ve geçemez; kule tarafı `Tower.ConfigureAttackBehaviours` içindeki elle yazılmış tip eşlemesini kullanıyor.

Kullanıcı kararı (2026-07-23): **oyuncu ve kule saldırı sistemleri kasıtlı olarak ayrı kalacak** — oyuncuda yapılan değişikliğin kuleye sızması istenmiyor. Dolayısıyla kule için ayrı fabrika altyapısı KURULMAZ (2 tip için YAGNI); kuralın metni gerçeğe uydurulur.

Satır 30'u şununla değiştir:

```
- New **player** attacks → `AttackFactory.CreateAttack(data, gameObject)` + register in `AttackFactoryRegistry`
- New **tower** attacks → `TowerAttackData` alt sınıfı + `TowerAttackBehaviour` alt sınıfı + `Tower.ConfigureAttackBehaviours` tip eşlemesine dal ekle (kule tarafında fabrika YOK — oyuncu/kule sistemleri kasıtlı ayrı)
```

- [ ] **Step 2: Veri sınıfını yaz**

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

    [Tooltip("Sıçrama başına spawn edilen VFX prefabı (HAVUZLANIR — IPoolable + kendini havuza iade eden bir bileşen gerektirir). ZORUNLU: boşsa yıldırım görünmez.")]
    public GameObject jumpVFXPrefab;

    [Header("Hedef Arama")]
    [Tooltip("Menzilde hedef yokken yeni hedef arama aralığı (saniye). Her frame taramayı önler.")]
    public float targetScanInterval = 0.25f;
}
```

- [ ] **Step 3: Davranışı yaz**

`Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs`:

```csharp
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tengri zincir yıldırımı davranışı.
///
/// Kendi periyoduyla çalışır; periyot chainPeriod'dan gelir (baseCooldown DEĞİL).
/// Zincir yalnız GPU düşmanlarda yürür — sahnede CPU Enemy üretilmiyor (bkz. Task 4 notu).
/// Ziyaret edilen hedefler tekrar vurulmaz.
///
/// UPGRADE BİLEŞİMİ (bkz. Task 7 notu): splash/pierce/multi-target upgrade'leri
/// zincir yıldırıma UYGULANMAZ — zincir zaten çok hedeflidir ve üst üste binerse
/// hasar katlanır. Mana siphon ve tüm çarpan tabanlı upgrade'ler (hasar, menzil,
/// cooldown, mana, kritik) UYGULANIR.
/// </summary>
public class TowerChainLightningAttack : TowerAttackBehaviour
{
    private TowerChainLightningData _data;

    /// <summary>Menzilde hedef yokken bir sonraki taramanın zamanı (throttle).</summary>
    private float _nextScanTime;

    public override TowerAttackData BaseData => _data;

    // GC-friendly paylasilan tamponlar
    private static readonly List<EnemyProxy> _candidateBuffer = new List<EnemyProxy>(64);
    private readonly HashSet<int> _visited = new HashSet<int>();

    public void Initialize(TowerChainLightningData data)
    {
        _data = data;
    }

    protected override void TryAttack()
    {
        if (_data == null) return;

        // Throttle: hedef YOKKEN her frame O(aktif dusman) tarama yapma (CLAUDE.md).
        // Cooldown sifira dustugunde base Tick her frame TryAttack cagirir; menzilde
        // dusman yoksa cooldown sifirda kalir ve tarama sonsuz tekrarlanir.
        if (Time.time < _nextScanTime) return;
        _nextScanTime = Time.time + _data.targetScanInterval;

        if (EnemyGPUManager.Instance == null || EnemyGPUManager.Instance.ActiveCount == 0) return;

        float range = GetEffectiveRange();
        EnemyProxy first = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
        if (first == null) return;

        // Mana: periyot basina TEK sefer harcanir, sicrama sayisindan bagimsiz.
        // (Sicrama basina mana Tengri'yi kullanilamaz kilardi — bilincli karar.)
        ConsumeResource();

        RunChain(first);

        // Periyot: baseCooldown DEGIL, chainPeriod. Upgrade/stack/kimlik hiz carpanlari uygulanir.
        currentCooldown = _data.chainPeriod * ownerTower.CooldownMultiplier
                          * ownerTower.StackCooldownMultiplier
                          * ownerTower.IdentityCooldownMultiplier;
    }

    private void RunChain(EnemyProxy first)
    {
        _visited.Clear();

        float damage = GetEffectiveDamage();
        EnemyProxy current = first;
        Vector3 previousPoint = transform.position + Vector3.up * 1.5f;

        // Kuleyi ilk hedefe dondur
        Vector3 faceDir = first.position - transform.position;
        faceDir.y = 0f;
        if (faceDir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(faceDir);

        int totalHits = 1 + _data.chainJumps;
        for (int hit = 0; hit < totalHits; hit++)
        {
            if (current == null || current.isDead) break;

            _visited.Add(current.gpuIndex);
            Vector3 point = current.position;
            SpawnJumpVFX(previousPoint, point);
            previousPoint = point;

            current.TakeDamage(damage);

            // Mana siphon upgrade'i zincirde de gecerli — her oldurulen dusman icin
            if (ownerTower.HasManaSiphon && current.isDead)
                ownerTower.AddMana(ownerTower.ManaPerKill);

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

        Vector3 delta = to - from;
        Vector3 mid = (from + to) * 0.5f;
        Quaternion rot = delta.sqrMagnitude > 1e-6f
            ? Quaternion.LookRotation(delta)
            : Quaternion.identity;

        // Havuzdan al — Instantiate YASAK (CLAUDE.md).
        // IADE SORUMLULUGU PREFAB'DADIR: SimpleObjectPool.SpawnFromPool yalnizca
        // SetActive(true) yapar, sureli iade PLANLAMAZ. Prefab uzerinde
        // PooledVFXAutoReturn olmazsa her sicrama havuzdan bir obje alir ve
        // hicbir zaman geri vermez (sizinti). Task 8 Step 1 bunu kurar.
        SimpleObjectPool.Instance.SpawnFromPool(_data.jumpVFXPrefab, mid, rot);
    }

    /// <summary>
    /// Upgrade bileşimi. Splash/pierce/multi-target zincire uygulanmaz (yukarıdaki nota bakın);
    /// çarpan tabanlı upgrade'ler taban sınıfın GetEffective* yardımcılarından zaten gelir.
    /// </summary>
    public override void OnTowerUpgraded(TowerUpgradeData upgrade)
    {
        base.OnTowerUpgraded(upgrade);
    }
}
```

> **Bağlayıcı tasarım istisnası (Codex review #3):** `Tower` kimlik dönüşümünde `_appliedUpgrades`'i yeni davranışlara yeniden oynatır. `TowerProjectileAttack` splash/pierce/multi-target/mana-siphon efektlerini kendi impact hattında tüketir; `TowerChainLightningAttack` bunlardan yalnız **mana siphon**'u tüketir. Diğer üçü zincir yıldırımda **kasıtlı olarak uygulanmaz**: zincir zaten çok hedeflidir, üzerine splash + pierce + multi-target binmesi hasarı çarpan çarpan katlar. Bu sessiz bir eksiklik değil, kayda geçmiş bir istisnadır; Step 5'te doğrulanır ve Task 9'da Omurga #23 olarak roadmap'e yazılır.

- [ ] **Step 4: Kendini havuza iade eden VFX bileşenini yaz**

`SimpleObjectPool.SpawnFromPool` yalnız pozisyon yazıp `SetActive(true)` yapar (`SimpleObjectPool.cs:131-152`) — süreli iade planlamaz, `IPoolable` de planlamaz. Oyuncunun zincir saldırısı bu sorunu `ChainAttackBehaviour.ReturnVFXToPool` ile kendi içinde çözmüş; kule tarafında böyle bir mekanizma yok.

İade sorumluluğunu **VFX objesinin kendisine** vermek, saldırı component'ine vermekten üstündür: kimlik dönüşümünde `ConfigureAttackBehaviours` davranışları `Destroy` eder ve üzerlerindeki coroutine'ler ölür — uçan VFX havuza dönmeden kalır.

`Assets/meuthings/Scripts/Utils/PooledVFXAutoReturn.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Havuzdan çıkan kısa ömürlü VFX'i süresi dolunca havuza geri verir.
///
/// Neden objenin ÜZERİNDE: SimpleObjectPool.SpawnFromPool iade planlamaz ve
/// spawn eden component (ör. TowerChainLightningAttack) kimlik dönüşümünde
/// Destroy edilebilir — onun coroutine'ine bağlanan iade kaybolurdu.
///
/// Havuz anahtarı prefab.name olduğu için obje adı DEĞİŞTİRİLMEMELİ.
/// </summary>
[DisallowMultipleComponent]
public class PooledVFXAutoReturn : MonoBehaviour
{
    [Tooltip("Spawn'dan kaç saniye sonra havuza dönsün.")]
    [SerializeField] private float _lifetime = 0.35f;

    private float _returnAt;

    private void OnEnable()
    {
        // Havuzdan her cikista sifirlanir
        _returnAt = Time.time + _lifetime;
    }

    private void Update()
    {
        if (Time.time < _returnAt) return;

        if (SimpleObjectPool.Instance != null)
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        else
            gameObject.SetActive(false);   // havuz yoksa en azindan gizle
    }
}
```

- [ ] **Step 5: Tengri'nin upgrade istisnasını deterministik olarak doğrula**

Step 3'teki "splash/pierce/multi-target zincire uygulanmaz, mana siphon uygulanır" istisnası **kayda geçmiş bir karardır** — sessiz bir eksiklik olmadığını kanıtlamak gerekir. EditMode testleri bu davranışı kapsamaz (hepsi saf mantık).

`execute_code` ile, Tengri kimliği kurulduktan sonra (Task 8'den SONRA çalıştırılır — burada adım olarak yazılır, Task 9 Step 1'de koşulur):

| Uygulanan upgrade | Ölçüm | Beklenen |
|---|---|---|
| yok (taban) | tek periyotta hasar alan düşman sayısı | `1 + chainJumps` = **4** |
| splash | aynı ölçüm | **4** (değişmedi) |
| pierce | aynı ölçüm | **4** (değişmedi) |
| multi-target | aynı ölçüm | **4** (değişmedi) |
| mana siphon | zincir bir düşmanı öldürdüğünde `tower.CurrentMana` | **artmış** |

İlk dört satır istisnanın gerçekten uygulandığını, son satır mana siphon'un bilinçli olarak dahil edildiğini kanıtlar.

- [ ] **Step 6: ConfigureAttackBehaviours'a ikinci dalı ekle**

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
            // Kule attack tipi eslemesi (CLAUDE.md: kule tarafinda fabrika YOK —
            // oyuncu AttackFactoryRegistry'si TowerAttackData kabul etmez).
            // Yeni tip eklenirse buraya bir dal eklenir.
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

- [ ] **Step 7: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error) → `run_tests`.
Beklenen: 0 error, **93/93 PASS**.

- [ ] **Step 8: Commit**

```bash
git add Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs.meta \
        Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs \
        Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningAttack.cs.meta \
        Assets/meuthings/Scripts/Utils/PooledVFXAutoReturn.cs \
        Assets/meuthings/Scripts/Utils/PooledVFXAutoReturn.cs.meta \
        Assets/meuthings/Scripts/Building/Tower.cs \
        CLAUDE.md
git commit -F - <<'EOF'
faz6: add Tengri chain lightning attack type

Kendi periyoduyla tetiklenen, hedeften hedefe sicrayan yeni attack tipi.
Hedef yokken tarama targetScanInterval ile throttle'lanir (her frame
O(aktif dusman) tarama onlenir). Splash/pierce/multi-target zincire
kasitli uygulanmaz; mana siphon uygulanir.

CLAUDE.md satir 30 player/tower diye ikiye ayrildi — AttackFactoryRegistry
yalniz oyuncu AttackData'sini kaydediyor, kule tarafi tip eslemesi kullaniyor.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 8: Tengri asset tip göçü

> Diğer yedi yıldızın asset'leri kendi mekanik görevlerinde dolduruldu (Semrük/Tulpar/Asena/Hüma/Kök Böri → Task 4, Bozkurt → Task 5, Kam → Task 6). Bu görev yalnız Tengri'yi kapsar; tip değişimi gerektirdiği için ayrı durur.

**Files:**
- Replace: `Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset`
- Replace: `Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset.meta` ← **GUID burada yaşar; unutulursa referans kırılır**
- Modify: `Assets/Resources/TowerData/Tengri.asset`

**Interfaces:**
- Consumes: Task 4 (`star*` alanları), Task 7 (`TowerChainLightningData`)

> **Yöntem:** Asset düzenlemeleri `manage_scriptable_object` veya `execute_code` + `SerializedObject` ile yapılır — YAML'a elle dokunma (GUID/format riski).

**Placeholder değer tablosu (§8 #1; Faz 9'da ayarlanacak):**

| Asset | Alan | Değer | Kaynak |
|---|---|---|---|
| `Tengri_Yildirim` | tip → `TowerChainLightningData` | — | §8 #1 "periyodik zincir yıldırım" |
| `Tengri_Yildirim` | `chainPeriod` | `2.5` | placeholder |
| `Tengri_Yildirim` | `chainJumps` | `3` | placeholder |
| `Tengri_Yildirim` | `jumpRange` | `6` | placeholder |
| `Tengri_Yildirim` | `damageFalloffPerJump` | `0.7` | placeholder |
| `Tengri_Yildirim` | `jumpVFXPrefab` | **Step 1'de seçilir** | zorunlu — boşsa yıldırım görünmez |

- [ ] **Step 1: Zincir VFX prefabını havuza iade eder hâle getir**

`jumpVFXPrefab` boş bırakılırsa `SpawnJumpVFX` sessizce hiçbir şey yapmaz ve Tengri **görünmez** olur. Ama prefabı öylece atamak da yetmez: `SimpleObjectPool` süreli iade planlamadığı için her sıçrama havuzdan bir obje alıp geri vermez → **kalıcı sızıntı**.

1. Zincir VFX prefabını bul:

```bash
grep -rl "ChainLighting" Assets --include=*.prefab
```

2. Prefaba Task 7 Step 4'te yazılan `PooledVFXAutoReturn` bileşenini ekle, `_lifetime = 0.35` yap (`execute_code` + `PrefabUtility`).
3. Particle system'in `looping` bayrağını **kapat** — döngüsel sistem obje havuza dönene kadar yayım yapmaya devam eder.
4. Prefabı Step 2'de `Tengri_Yildirim.jumpVFXPrefab` alanına ata.

> Uygun bir `ChainLighting` prefabı yoksa kısa ömürlü bir impact/nova VFX prefabı kullanılabilir — **aynı iki koşul** geçerlidir: `PooledVFXAutoReturn` eklenmiş ve döngüsel yayım kapalı. Seçilen prefabın adını commit mesajına yaz.

- [ ] **Step 2: Tengri_Yildirim'i yeni tipe çevir**

`Tengri_Yildirim.asset` şu an `TowerProjectileData`. `m_Script` GUID'ini YAML'da elle değiştirmek YASAK. `execute_code` ile:

1. `TowerChainLightningData` örneği yarat (`ScriptableObject.CreateInstance`); eski asset'ten `attackName`, `icon`, `baseDamage`, `baseRange`, `manaCost`, `targetLayer`, `damagePerLevel` alanlarını kopyala; tablodaki chain alanlarını ve Step 1'de seçilen `jumpVFXPrefab`'ı ata.
2. `AssetDatabase.DeleteAsset("Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset")`.
3. `AssetDatabase.CreateAsset(yeni, aynı yol)` — **aynı dosya adı** korunur.
4. `Tengri.asset`'in `attacks` listesindeki referansı yeniye bağla (GUID değişti; bu adım atlanamaz).
5. `AssetDatabase.SaveAssets()`.

> **KRİTİK — `.meta` dosyası:** `DeleteAsset` + `CreateAsset` Unity'ye **yeni bir GUID** ürettirir ve bu GUID `Tengri_Yildirim.asset.meta` içinde yaşar. `.meta` commit'e dahil edilmezse temiz bir checkout'ta `.meta` eski GUID'i taşır, `Tengri.asset` ise yenisine bakar → **kırık referans, sessiz missing-reference**. Step 5'in `git add` listesinde `.meta` mutlaka olmalıdır.

- [ ] **Step 3: GUID ve referans bütünlüğünü doğrula**

Önce dosya sisteminde:

```bash
grep -n "guid" Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset.meta
grep -n "guid" Assets/Resources/TowerData/Tengri.asset
```

`.meta`'daki GUID, `Tengri.asset`'in `attacks` girdisindeki GUID ile **aynı** olmalı.

Commit'ten SONRA, staged içerik üzerinde tekrar doğrula (asıl kırılma buradaydı):

```bash
git show HEAD:Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset.meta | grep guid
git show HEAD:Assets/Resources/TowerData/Tengri.asset | grep guid
```

İkisi eşleşmiyorsa commit hatalıdır — `.meta` eksik kalmıştır.

Ardından Unity tarafında:

`execute_code` ile 10 yıldız `TowerData`'sını yükle ve her birinin `attacks` listesinde null olmayan en az 1 giriş olduğunu doğrula:

```
Semruk, Tulpar, Bozkurt, Asena, Huma, AkAna, Tengri, KokBori, OtukenAna, Kam
```

Beklenen: 10/10 geçerli. Ayrıca:
- `Tengri.attacks[0] is TowerChainLightningData` → **true**
- `((TowerChainLightningData)Tengri.attacks[0]).jumpVFXPrefab != null` → **true**

- [ ] **Step 4: Derle ve testleri koştur**

`refresh_unity` → `read_console` (0 error, **0 missing-script / missing-reference uyarısı**) → `run_tests`.
Beklenen: 0 error, **93/93 PASS**.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset \
        Assets/meuthings/Data/TowerAttacks/Stars/Tengri_Yildirim.asset.meta \
        Assets/Resources/TowerData/Tengri.asset
git commit -F - <<'EOF'
faz6: migrate Tengri attack asset to chain lightning type

Tengri_Yildirim TowerChainLightningData tipine cevrildi, havuz uyumlu
jumpVFXPrefab atandi ve Tengri.asset referansi yenilendi (GUID degisti).

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Task 9: Doğrulama + soak testi + faz kapanışı

**Files:**
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`
- Modify: `.superpowers/sdd/progress.md`

> Bozkurt (Task 5 Step 8), Kam (Task 6 Step 7) ve split-damage regresyonu (Task 4 Step 6) kendi görevlerinde deterministik olarak doğrulandı. Bu görev kalan yıldızları, sızıntı soak testini ve zaman gerektiren insan turunu kapsar.

- [x] **Step 1: Kalan yıldızlar için playmode duman testi**

`execute_code` ile her yıldız için: stack'i kur, reçeteyi `FusionUnlockManager.UnlockFusion` ile aç, GPU düşman spawn et, kuleye mana ver ve etkiyi ölç.

| Yıldız | Ölçülecek | Beklenen |
|---|---|---|
| Semrük | AoE menzilindeki ikinci düşmanın HP'si | ana hedefe ek olarak azalmış |
| Tulpar | `GetEffectiveCooldown` / `GetEffectiveRange` (reflection) | Kartal tabanından belirgin küçük / büyük |
| Asena | `EnemyDotSystem.ActiveDotCount` + `EnemySlowSystem.ActiveSlowCount` | ikisi de ≥ 1 |
| Hüma | öldüren vuruş sonrası `tower.CurrentMana` | artmış (+6, `AddMana` floor sonrası) |
| Kök Böri | tek atışta hasar alan düşman sayısı | 3 (1 ana + 2 bonus) |
| Tengri | tek periyot sonrası hasar alan düşman sayısı (5 düşman kümesinde) | 1 + `chainJumps` = **4** |

Ayrıca **Task 7 Step 5'teki upgrade istisna matrisini burada koştur** — splash/pierce/multi-target uygulandığında zincir kurban sayısının **4'te kaldığını**, mana siphon'un ise zincir öldürmesinde mana ödediğini doğrula.

> **Zaman kısıtı (kayda geçmiş):** MCP playmode `Time.time`'ı ilerletmez. Mermi uçuş süresi gerektiren ölçümler (Semrük, Hüma, Kök Böri) `arcController` çağrısını beklemek yerine `HandleProxyImpact`'i reflection ile **doğrudan** çağırarak yapılır — impact hattı test edilir, uçuş animasyonu değil. Tengri mermi kullanmadığı için `TryAttack` doğrudan çağrılabilir; `_nextScanTime` de reflection ile sıfırlanır. Bu bir kısayol değil, donmuş zaman altında tek deterministik yoldur ve sınırı Step 3'ün insan turu kapatır.

- [x] **Step 2: Sızıntı soak testi (Kabul kriteri 2)**

`execute_code` ile: 200 GPU düşman spawn et, hepsine `EnemyDotSystem.ApplyDot(..., Bleed, 5f, 2f)` ve `EnemySlowSystem.ApplySlow(..., 0.3f, 2f)` uygula, sayaçları oku, sonra hepsini `DespawnEnemy` ile kaldır ve tekrar oku.
Beklenen: sırasıyla **200 / 200**, ardından **0 / 0**.

**Zincir VFX havuz sızıntısı (Codex re-review):** ayrıca Tengri'yi 20 periyot boyunca çalıştır ve `ChainLighting` havuzunun aktif obje sayısını başta/sonda oku. `PooledVFXAutoReturn` çalışıyorsa sayı sabit kalır; çalışmıyorsa periyot × sıçrama kadar büyür.

- [x] **Step 3: İnsan turu (kullanıcı yapar — MCP ile yapılamaz)**

> **Kapanış kararı (2026-07-23):** Kullanıcı Faz 6'nın kapatılmasını onayladı. Aşağıdaki gerçek zamanlı/görsel maddeler yapılmış sayılmadı; MCP'nin donmuş `Time.time` sınırı nedeniyle Faz 9 görsel/balans spot-check turuna açık Minor olarak devredildi. Deterministik mekanik ve sızıntı karşılıkları Step 1-2'de geçti.

Zaman gerektiren veya görsel olan maddeler:

1. **Bozkurt:** aralıksız ateş ederken atış hızının arttığını, hedef bitince ~3 sn içinde normale döndüğünü gör (sönüm — Task 5'te doğrulanamayan tek parça).
2. **Asena:** vurulan düşmanın hem yavaşladığını hem yarım saniyede bir kanama hasar yazısı aldığını gör.
3. **Semrük:** patlamanın çevredeki düşmanları da vurduğunu gör.
4. **Tengri:** yıldırımın düşmandan düşmana sıçradığını, **VFX'in göründüğünü** ve sıçramada hasarın azaldığını gör.
5. **Kök Böri:** tek atışta üç düşmana mermi gittiğini gör.
6. **Hüma:** öldürünce kule manasının sıçradığını gör.
7. **Kam:** ayin başlayınca hızlandığını, ayin bitince normale döndüğünü gör; **ayin sürerken kuleye kat ekleyip buff'ın kaybolmadığını** doğrula.
8. **Tulpar:** Kartal'a göre gözle görülür daha hızlı ve daha uzun menzilli olduğunu gör.
9. **Oyuncu aurası regresyonu:** slow-aurası olan oyuncu, Umay tabanlı bir kulenin menzilindeki düşmana yaklaşıp uzaklaştığında düşmanın hızının **sıçramadığını** gör (Task 1'in asıl amacı).
10. **Multi-target regresyonu:** yıldız olmayan, multi-target upgrade'li bir kulenin ek hedef hasarının azalmadığını gör (Task 4 Step 6'nın sahne karşılığı).

- [x] **Step 4: Roadmap ve ledger'ı kapat**

`docs/superpowers/plans/2026-07-20-fusion-roadmap.md`:
- Faz 6 durumunu **DONE** yap.
- Log girdisi ekle: commit aralığı, test sayısı (93/93), açık kalan Minor'lar, Codex review bulgularının durumu.
- Yeni omurga kararlarını **listenin sonuna** ekle (Faz 5'te #19'a kadar gelinmişti):
  - **#20** — Süreli hasar tek merkezden yönetilir (`EnemyDotSystem` + saf `DotTable`); kanal başına en güçlü dps kazanır, süre yenilenir, yığmaz. Kule kendi DoT coroutine'ini tutmaz.
  - **#21** — GPU düşman hızını yazan tek yer `EnemySlowSystem`'dir. Sürekli auralar "kalıcı SET" değil "tick başına kısa süreli apply" modelini kullanır.
  - **#22** — Durumlu kimlik mekanikleri `Tower`'a **yazmaz**; `ITowerIdentityModifier` olarak salt-okunur katkı sunar, `Tower` katkıları çarpar. Gerekçe: paylaşımlı yazılabilir alan hem ezmeye hem de "zaten-enabled component'te `OnEnable` tetiklenmez" bugına açıktı.
  - **#23** — Kule attack tipleri fabrika kullanmaz; `Tower.ConfigureAttackBehaviours` tip eşlemesiyle bağlanır. Oyuncu ve kule saldırı sistemleri kasıtlı olarak ayrıdır (CLAUDE.md satır 30 buna göre düzeltildi). Zincir yıldırım gibi doğası gereği çok hedefli tipler splash/pierce/multi-target upgrade'lerini **kasıtlı olarak** tüketmez.

`.superpowers/sdd/progress.md`'yi Faz 6 ledger'ı olarak yeniden yaz: BASE commit, 9 görev, doğrulama kanıtı, Codex review bulgularının izi.

- [x] **Step 5: Commit**

```bash
git add docs/superpowers/plans/2026-07-20-fusion-roadmap.md \
        docs/superpowers/plans/2026-07-20-fusion-06-yildiz-mekanikleri.md \
        .superpowers/sdd/progress.md
git commit -F - <<'EOF'
faz6: verify star mechanics in playmode and close phase

8 yildizin her biri beklenen davranisi gosteriyor; DoT/slow tablolari
200 dusmanlik despawn sonrasi sifira donuyor. Roadmap Faz 6 DONE;
omurga kararlari #20-#23 eklendi.

Co-Authored-By: Claude Opus 4.8 <noreply@anthropic.com>
EOF
```

---

## Kabul Kriterleri

1. **§7-§8 kimlik sütunu sahnede görünüyor:** 8 yıldızın her biri Task 9 Step 1 tablosundaki ölçümü geçiyor ve Step 3 insan turunda hissediliyor.
2. **Sızıntı yok:** 200 düşman DoT + slow altındayken despawn edildiğinde `EnemyDotSystem.ActiveDotCount` ve `EnemySlowSystem.ActiveSlowCount` **0**'a dönüyor (Task 9 Step 2).
3. **Hüma yalnız kendi öldürdüğünde mana alıyor:** `killedByThisHit` senkron `isDead` üzerinden türetiliyor; ek hedeflerde (`isBonusTarget`) uygulanmıyor. Kam buff'ı `Ritual_Wave` dışına çıkınca `1f`'e dönüyor.
3a. **Kimlik buff'ı stack değişiminde hayatta kalıyor:** ayin sürerken `RecalculateStack` çağrılan bir Kam hâlâ `1.4` hasar çarpanı gösteriyor (Task 6 Step 7).
3b. **Kimlikler birbirini ezmiyor:** iki `ITowerIdentityModifier` kayıtlıyken birinin devre dışı kalması diğerinin katkısını düşürmüyor (Task 5 Step 8).
4. **Artık-modifier'lı formlar çalışıyor:** "Semrük + saldırı hızı" (§8 satır 2) hem AoE patlamayı hem `StackCooldownMultiplier` bonusunu taşıyor — yıldız efektleri attack data'dan, modifier'lar stack'ten geldiği için iki yol birbirine karışmıyor.
4a. **Slow kaynakları birbirinin ömrünü uzatmıyor:** sürekli yeniden uygulanan oyuncu aurası, güçlü bir kule slow'unun süresini uzatamıyor — kanallar bağımsız (Task 1 Step 1 regresyon testi).
5. **Slow tek yazıcı:** `grep -rn "SetSpeedMultiplier" Assets/meuthings/Scripts/` çıktısında `EnemyProxy`, `EnemyGPUManager`, `EnemySlowSystem` dışında dosya yok.
6. **Regresyon yok:** derleme 0 error, EditMode **93/93 PASS**, mevcut (yıldız olmayan) kulelerin davranışı değişmemiş. Özellikle: multi-target upgrade'li yıldız olmayan kule ek hedef hasarını **0.75** oranında uygulamaya devam ediyor (Task 4 Step 6) — `starBonusTargetDamageMultiplier` varsayılanı sızmıyor.

## Riskler ve Bilinen Sınırlar

- **CPU `Enemy` yolu DoT almaz.** `EnemyDotSystem` GPU-only. Gerekçe "GPU birincildir" DEĞİL: koordinatör varken hedefleme aslında önce CPU'ya bakar. Asıl gerekçe `EnemySpawner`'ın hiç CPU düşman üretmemesi (bkz. Task 4 Step 3 notu). Sahneye elle bir `Enemy` konursa Asena ona yalnız slow uygular.
- **`SLOW_REAPPLY_DURATION` gecikmesi.** Oyuncu aurasından çıkan düşman ~0.75 sn boyunca yavaş kalır. Eski davranış anındaydı ama SlowTable'ı eziyordu; gecikme bilinçli bir takas.
- **DoT son kısmi tick kaybı.** Süresi tick aralığı içinde dolan kayıt son parçasını uygulamaz; sapma ≤ `0.5 × dps`. Kabul edildi, `DotTable.Tick` dokümanında yazılı.
- **`TowerDamageCoordinator` GPU'yu kapsamıyor.** Kök Böri ve Tengri çok hedefli GPU hasarı uygular ama koordinatör yalnız CPU `Enemy` üzerinde claim tutar — aşırı-öldürme koordinasyonu GPU'da zaten yoktu, bu faz durumu değiştirmiyor. Mevcut bir eksik, yeni bir regresyon değil.
- **Tengri mana akışı.** Periyot başına bir kez `ConsumeResource` çağrılır; sıçrama sayısından bağımsızdır. Kasıtlı — sıçrama başına mana Tengri'yi kullanılamaz kılardı.
- **Frenzy sönümü kademesizdir.** `frenzyDuration` dolunca bonus 0'a düşer (doğrusal azalma değil). Basit ve okunur; playtest kademeli sönüm isterse Faz 9'da eklenir.
- **Zincir VFX'inin havuza iadesi prefabın sorumluluğudur.** `SimpleObjectPool.SpawnFromPool` süreli iade planlamaz; `PooledVFXAutoReturn` prefaba eklenmezse Tengri her sıçramada havuzdan obje alıp geri vermez. Task 8 Step 1 bunu kurar, Task 9 Step 2 soak ile doğrular.
- **Zincir yıldırım splash/pierce/multi-target upgrade'lerini tüketmez.** Kayda geçmiş tasarım istisnası (Omurga #23), sessiz eksiklik değil — zincir zaten çok hedefli olduğu için üst üste binme hasarı katlardı. Mana siphon ve tüm çarpan tabanlı upgrade'ler uygulanır.
- **Donmuş zaman altında doğrulama.** MCP playmode `Time.time`'ı ilerletmediği için mermi uçuşu gerektiren ölçümler `HandleProxyImpact` reflection çağrısıyla yapılır; frenzy sönümü ve DoT tick ritmi yalnız Task 9 Step 3'ün insan turunda görülebilir.
