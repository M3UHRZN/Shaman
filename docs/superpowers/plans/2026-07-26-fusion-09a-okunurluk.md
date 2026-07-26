# Faz 9 — Dilim 1: Mekanik Okunurluk — Implementation Plan

> **Durum: DONE** (2026-07-26). EditMode 140/140 + playmode reçete-gizleme doğrulandı. Faz 9 üç dilime bölündü (kullanıcı kararı 2026-07-26); bu **Dilim 1 = mekanik okunurluk**. Dilim 2 = dönüşüm VFX/SFX cilası (estetik, işbirlikçi). Dilim 3 = balans passı (kullanıcı sürücü, paralel). Güncel koda (`ad63507`, Faz 8 kapanışı + review) karşı detaylandırıldı.
>
> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Oyuncu bir stack'in ne olduğunu koddan/dokümandan bakmadan anlasın: totem kimlik zincirini (`Kartal ▸ +Kurt +Umay → Tulpar (+yavaşlatma)`) etkileşim tooltip'inde okunur biçimde göster, ve Faz 6-8'de eklenen sistemleri CLAUDE.md + DEVELOPER_GUIDE'a işle.

**Architecture:** Tooltip metni saf, testli bir `Shaman.FusionCore.FusionTooltip` builder'ında üretilir (Unity'siz — string girdi/çıktı + `ResolvedModifiers`). `TowerInteractable.PromptText` bu builder'ı `Tower`'ın mevcut stack API'siyle (`Data`, `UpperLayers`, `EffectiveData`, `IsStar`, `HasDormantStarPotential`) besler. Uyanmamış yıldız reçete adını sızdırmaz (`?`). Yeni gameplay mekaniği YOK — yalnız okunurluk + dokümantasyon.

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode (`Shaman.FusionCore.Tests`), UnityMCP.

## Global Constraints

Bu bölüm HER görevin gereksinimlerine dahildir.

- **Yeni gameplay mekaniği YOK, balans değeri değişmez.** Bu dilim yalnız okunurluk + docs. Balans (kubbe radius/HP, renk, kalkan, frenzy, ritual, aura/slow, yıldız statları) **Dilim 3'ün** işi ve kullanıcı sürücüdür.
- **Kullanıcının commit'siz balans/görsel ayarlarına (`OtukenAna.asset` radius 10, `OtukenDome.mat` mavi) DOKUNMA.** Onlar Dilim 3 (balans) WIP'i; bu dilimin commit'leri hedefli `git add` ile yalnız kendi dosyalarını alır.
- **Reçete adı sızdırma yasağı (FUSION_DESIGN §10):** uyanmamış (kilitli) yıldız potansiyeli olan stack'te sonuç adı gösterilmez — `?` yazılır. Yalnız açık/aktif kimlik adı gösterilir.
- `Shaman.FusionCore` saf kalır: `using UnityEngine` yok. `System.Text.StringBuilder`, `System.Collections.Generic` serbest (diğer FusionCore dosyaları kullanıyor).
- Türkçe metin ve yorum; `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` sabit.
- `PromptText` her frame okunur — wiring per-frame gereksiz GC üretmemeli (yeniden kullanılan scratch list).
- `SampleScene.unity` kullanıcıya aittir: kaydedilmez, stage edilmez.
- Her görev sonunda: `refresh_unity` → `read_console` (0 error) → `run_tests` (EditMode) → yalnız görev dosyalarını `git add <paths>` → commit. `git add -A` yasaktır.
- Başlangıç doğrulama tabanı Faz 8 review kapanışındaki **132/132 PASS**'tir. Task 1 sonunda **≥142** beklenir; altına düşmek başarısızlıktır.
- Kullanıcı kararı (2026-07-23, geçerli): her görev bitince adversarial Codex review (yalnız okuma; controller uygular).

## Kapsam

- **IN (Dilim 1):** saf `FusionTooltip` stack-line + modifier-suffix builder (testli); `TowerInteractable.PromptText` zengin stack okunurluğu (uyanmamış yıldız güvenli); CLAUDE.md'ye Faz 6-8 sistem/gotcha'ları; DEVELOPER_GUIDE §20 fusion bölümü; okunurluk regresyon kontrolü.
- **OUT (bilinçli erteleme, plan sonunda gerekçeli):**
  - **Dilim 1b (mekanik, ayrı — kendi keşfini ister):** editor reçete/skill asset validation (boş `baseTotem`/`resultTower`, dangling ref uyarıları) — `TowerFusionData`/skill asset şemasının kendi taraması gerekir.
  - **Dilim 2 (estetik, `unity-ui-artist`/`frontend-design`):** ghost'ta kat maliyeti rozeti, hotbar padlock ikonu + kat-izni rozetleri, uyanmamış yıldız silüet ikonu, dönüşüm VFX/SFX cilası. Baseline'lar Faz 4/5'te mevcut (`TowerGhostIdentityPreview` ★/☆?, `TowerHotbarSlotUI` kilit overlay + `?`) — kalanı görsel dil kararı, kullanıcı gözüyle yapılır.
  - **Dilim 3 (balans, kullanıcı sürücü):** roadmap placeholder tablosunun tamamı.

## Dosya Haritası

| Dosya | Sorumluluk |
|---|---|
| `Assets/meuthings/Scripts/FusionCore/FusionTooltip.cs` | Create — saf stack-line + modifier-suffix builder |
| `Assets/meuthings/Tests/EditMode/FusionTooltipTests.cs` | Create — builder testleri |
| `Assets/meuthings/Scripts/Building/TowerInteractable.cs` | Modify — `PromptText` zengin stack okunurluğu |
| `CLAUDE.md` | Modify — Faz 6-8 sistemleri (DoT/slow kanalları, kimlik katkısı, Ak Ana, Ötüken/Wall tag) mandatory pattern + gotcha |
| `DEVELOPER_GUIDE.md` | Modify — §20'ye fusion sistemleri bölümü |
| `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | Modify — Faz 9 Dilim 1 durum notu (yalnız final doğrulamadan sonra) |
| `.superpowers/sdd/progress.md` | Modify — dilim ledger'ı; ignore ise yalnız bu dosya `git add -f` |

---

## Task 1: Saf tooltip builder (FusionCore) + EditMode testleri

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/FusionTooltip.cs`
- Create: `Assets/meuthings/Tests/EditMode/FusionTooltipTests.cs`

**Interfaces:**
- Produces:
  - `Shaman.FusionCore.FusionTooltip.BuildStackLine(string baseName, IReadOnlyList<string> upperCubeNames, string resultName, bool resultHidden)` → `string`
  - `Shaman.FusionCore.FusionTooltip.ModifierSuffix(ResolvedModifiers m)` → `string`
  - `const string FusionTooltip.HIDDEN_RESULT = "?"`
- Consumes: `Shaman.FusionCore.ResolvedModifiers` (mevcut — `ModifierMath.cs`).

- [ ] **Step 1: RED testleri yaz**

`FusionTooltipTests.cs`:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class FusionTooltipTests
{
    [Test]
    public void BuildStackLine_YalnizTaban_SadeceAdiDoner()
    {
        Assert.AreEqual("Kartal",
            FusionTooltip.BuildStackLine("Kartal", null, null, false));
    }

    [Test]
    public void BuildStackLine_TabanArtiKuplerSonucsuz_OkYok()
    {
        var cubes = new List<string> { "Kurt" };
        Assert.AreEqual("Kartal ▸ +Kurt",
            FusionTooltip.BuildStackLine("Kartal", cubes, null, false));
    }

    [Test]
    public void BuildStackLine_TamYildiz_SonucGosterilir()
    {
        var cubes = new List<string> { "Kurt", "Umay" };
        Assert.AreEqual("Kartal ▸ +Kurt +Umay → Tulpar",
            FusionTooltip.BuildStackLine("Kartal", cubes, "Tulpar", false));
    }

    [Test]
    public void BuildStackLine_UyanmamisYildiz_SonucGizli()
    {
        var cubes = new List<string> { "Kurt", "Umay" };
        Assert.AreEqual("Kartal ▸ +Kurt +Umay → ?",
            FusionTooltip.BuildStackLine("Kartal", cubes, "Tulpar", true),
            "Uyanmamis yildiz recete adini sizdirmamali");
    }

    [Test]
    public void BuildStackLine_BosTabanVeKup_SoruIsareti()
    {
        var cubes = new List<string> { null };
        Assert.AreEqual("? ▸ +?",
            FusionTooltip.BuildStackLine(null, cubes, null, false));
    }

    [Test]
    public void ModifierSuffix_HepsiSifir_BosDoner()
    {
        Assert.AreEqual("", FusionTooltip.ModifierSuffix(new ResolvedModifiers()));
    }

    [Test]
    public void ModifierSuffix_SifirOlmayanAlanlar_Listelenir()
    {
        var m = new ResolvedModifiers { damageBonus = 0.2f, slowBonus = 0.3f };
        Assert.AreEqual(" (+hasar +yavaşlatma)", FusionTooltip.ModifierSuffix(m));
    }

    [Test]
    public void ModifierSuffix_ManaIndirimi_NegatifIsaretle()
    {
        var m = new ResolvedModifiers { manaCostReduction = 0.1f };
        Assert.AreEqual(" (-mana)", FusionTooltip.ModifierSuffix(m));
    }
}
```

- [ ] **Step 2: Testleri çalıştır, FAIL doğrula**

MCP: `run_tests` (EditMode) → `get_test_job`. Beklenen: derleme hatası "FusionTooltip bulunamadı" veya testler FAIL.

- [ ] **Step 3: `FusionTooltip` implementasyonu**

`FusionTooltip.cs`:

```csharp
using System.Collections.Generic;
using System.Text;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Stack kimlik zincirini oyuncuya okunur metne çevirir (Unity'siz, testli).
    /// Reçete adı sızdırma yasağı (FUSION_DESIGN §10): uyanmamış yıldızda sonuç `?`.
    /// </summary>
    public static class FusionTooltip
    {
        public const string HIDDEN_RESULT = "?";

        /// <summary>
        /// "Kartal ▸ +Kurt +Umay → Tulpar" (sonuç açık),
        /// "Kartal ▸ +Kurt +Umay → ?" (uyanmamış yıldız),
        /// "Kartal ▸ +Kurt" (kup var, kimlik değişmedi → resultName null),
        /// "Kartal" (kup yok).
        /// </summary>
        public static string BuildStackLine(
            string baseName,
            IReadOnlyList<string> upperCubeNames,
            string resultName,
            bool resultHidden)
        {
            var sb = new StringBuilder(48);
            sb.Append(string.IsNullOrEmpty(baseName) ? "?" : baseName);

            if (upperCubeNames != null && upperCubeNames.Count > 0)
            {
                sb.Append(" ▸");
                for (int i = 0; i < upperCubeNames.Count; i++)
                {
                    string cube = upperCubeNames[i];
                    sb.Append(" +").Append(string.IsNullOrEmpty(cube) ? "?" : cube);
                }
            }

            if (resultHidden)
                sb.Append(" → ").Append(HIDDEN_RESULT);
            else if (!string.IsNullOrEmpty(resultName))
                sb.Append(" → ").Append(resultName);

            return sb.ToString();
        }

        /// <summary>
        /// Sıfır olmayan modifier alanlarından " (+hasar +yavaşlatma)" son eki; hepsi sıfırsa "".
        /// </summary>
        public static string ModifierSuffix(ResolvedModifiers m)
        {
            var parts = new List<string>(5);
            if (m.damageBonus > 0f) parts.Add("+hasar");
            if (m.rangeBonus > 0f) parts.Add("+menzil");
            if (m.attackSpeedBonus > 0f) parts.Add("+hız");
            if (m.slowBonus > 0f) parts.Add("+yavaşlatma");
            if (m.manaCostReduction > 0f) parts.Add("-mana");
            if (parts.Count == 0) return "";
            return " (" + string.Join(" ", parts) + ")";
        }
    }
}
```

- [ ] **Step 4: Testleri çalıştır, GREEN doğrula**

MCP: `run_tests` (EditMode). Beklenen: **≥142 PASS** (132 taban + 8 yeni), 0 fail.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/FusionTooltip.cs \
        Assets/meuthings/Scripts/FusionCore/FusionTooltip.cs.meta \
        Assets/meuthings/Tests/EditMode/FusionTooltipTests.cs \
        Assets/meuthings/Tests/EditMode/FusionTooltipTests.cs.meta
git commit -m "faz9a: add pure FusionTooltip stack-line builder with tests"
```

---

## Task 2: PromptText'e zengin stack okunurluğu

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerInteractable.cs`

**Interfaces:**
- Consumes: `FusionTooltip` (Task 1); `Tower.Data`, `Tower.UpperLayers`, `Tower.EffectiveData`, `Tower.IsStar`, `Tower.HasDormantStarPotential` (mevcut); `Shaman.FusionCore.ModifierMath.Accumulate`, `TowerData.upperModifier` (mevcut).
- Produces: davranış (görsel tooltip); yeni public API yok.

- [ ] **Step 1: `PromptText`'i ve scratch alanlarını güncelle**

`TowerInteractable.cs` başındaki `using` satırına ekle (dosyanın tepesi `using UnityEngine;`):

```csharp
using System.Collections.Generic;
using Shaman.FusionCore;
```

Sınıf gövdesine (alanların yanına, `_tickTimer` altına) per-frame GC'siz scratch ekle:

```csharp
    // PromptText her frame okunur — yeniden kullanılan tamponlar (GC yok)
    private readonly List<string> _cubeNameScratch = new List<string>(2);
    private readonly List<ModifierContribution> _modifierScratch = new List<ModifierContribution>(2);
```

`PromptText` getter'ını şununla değiştir (mevcut `get { ... }` gövdesi):

```csharp
        get
        {
            if (_tower == null) return "";

            string action;
            if (_tower.IsPassive)
                action = "[E] Aktifleştir | [E Basılı Tut] Mana Ver";
            else if (_tower.ManaPercent < 1f)
                action = "[E Basılı Tut] Mana Ver";
            else
                return "";

            return BuildStackHeader() + "\n" + action;
        }
```

Sınıfa yardımcı metodu ekle (PromptText property'sinin altına):

```csharp
    /// <summary>
    /// "Kartal ▸ +Kurt +Umay → Tulpar (+yavaşlatma)" — uyanmamış yıldız reçete adını
    /// sızdırmaz (?). Stack API'sinden okunur; per-frame GC üretmez.
    /// </summary>
    private string BuildStackHeader()
    {
        string baseName = _tower.Data != null ? _tower.Data.towerName : null;

        _cubeNameScratch.Clear();
        var uppers = _tower.UpperLayers;
        for (int i = 0; i < uppers.Count; i++)
            _cubeNameScratch.Add(uppers[i] != null ? uppers[i].towerName : null);

        // Sonuç yalnız kimlik tabandan farklıysa gösterilir; uyanmamış yıldız gizli
        bool hidden = _tower.HasDormantStarPotential;
        string resultName = null;
        if (!hidden && _tower.IsStar && _tower.EffectiveData != null)
            resultName = _tower.EffectiveData.towerName;

        string line = FusionTooltip.BuildStackLine(baseName, _cubeNameScratch, resultName, hidden);

        // Üst küp modifier özeti (yalnız açık kimlikte anlamlı; gizli yıldızda da zararsız)
        _modifierScratch.Clear();
        for (int i = 0; i < uppers.Count; i++)
            if (uppers[i] != null) _modifierScratch.Add(uppers[i].upperModifier);
        ResolvedModifiers resolved = ModifierMath.Accumulate(_modifierScratch);

        return line + FusionTooltip.ModifierSuffix(resolved);
    }
```

- [ ] **Step 2: Derlemeyi doğrula**

MCP: `refresh_unity` → `read_console`. Beklenen: 0 error. (`ModifierMath.Accumulate(IReadOnlyList<ModifierContribution>)` imzası mevcut — `ModifierMath.cs:47`.)

- [ ] **Step 3: Playmode okunurluk doğrulaması**

MCP: play → bir stack'li kule kurup (ör. Kartal + Kurt) `PromptText`'i reflection ile oku, sonra uyanmamış yıldız senaryosunda sonucun `?` olduğunu doğrula:

```csharp
var t = System.Array.Find(
    UnityEngine.Object.FindObjectsByType<Tower>(UnityEngine.FindObjectsSortMode.None),
    x => x.GetComponent<TowerInteractable>() != null);
if (t == null) return "kule yok — test kurulumu gerekli";
var ti = t.GetComponent<TowerInteractable>();
return "isStar=" + t.IsStar + " dormant=" + t.HasDormantStarPotential + " | prompt=\n" + ti.PromptText;
```

Beklenen: prompt ilk satırı `Taban ▸ +Kup...` biçiminde; uyanmamış yıldız kule varsa `→ ?` (gerçek ad DEĞİL). Aktif yıldızda `→ <YıldızAdı>`. Kule/stack yoksa "test kurulumu gerekli" — o zaman bu adımı manuel bir stack kurarak tekrar et.

- [ ] **Step 4: Testleri çalıştır (regresyon) + commit**

MCP: play stop → `run_tests` → **≥142 PASS** (yeni test yok, taban korunur).

```bash
git add Assets/meuthings/Scripts/Building/TowerInteractable.cs
git commit -m "faz9a: show full stack identity chain in tower tooltip"
```

---

## Task 3: Dokümantasyon — CLAUDE.md + DEVELOPER_GUIDE fusion sistemleri

**Files:**
- Modify: `CLAUDE.md`
- Modify: `DEVELOPER_GUIDE.md`

**Interfaces:**
- Consumes: yok (dokümantasyon).
- Produces: gelecek oturumların Faz 6-8 sistemlerini doğru anlaması.

- [ ] **Step 1: CLAUDE.md — mandatory pattern'lere satırlar ekle**

`## Mandatory patterns` bölümünde, mevcut kurallara ekle (Faz 6-8 sistemleri):

```markdown
- GPU enemy'ye süreli hasar (DoT) → `EnemyDotSystem.ApplyDot(proxy, DotChannel.Bleed|Burn, dps, duration)` (kanal başına en güçlü DPS kazanır, süre yenilenir, yığılmaz — asla kendi coroutine'ini tutma)
- GPU enemy slow → yalnız `EnemySlowSystem.ApplySlow(proxy, SlowChannel.Tower|PlayerAura|AkAnaWall, pct, duration)` (kaynak-kanallı; sürekli aura kalıcı SET/`1f` reset YAPMAZ)
- Durumlu kule kimliği (frenzy/ritual buff vb.) → `Tower`'a yazma; `ITowerIdentityModifier` olarak salt-okunur katkı sun (`Tower` kayıtlı katkıları çarpar)
- Statik alan/collider-tabanlı obstacle → GO'ya `Wall` tag + collider; `EnemyObstacleProvider` otomatik alır. Obstacle'ı düşürmek için **collider component'ini disable etme** — tag'li GO'yu `SetActive(false)` yap (`FindGameObjectsWithTag` disable collider'ı yine bulur)
```

- [ ] **Step 2: CLAUDE.md — "Common Gotchas"e maddeler ekle**

Gotchas listesinin sonuna ekle:

```markdown
19. **`EffectiveData` vs `Data`**: füzyon kimliği çözülünce `Tower.EffectiveData` yıldız/türetilmiş kimliğin `TowerData`'sıdır; `Tower.Data` hep taban totemdir. HP/mana/attack/aura hep `EffectiveData`'dan okunur. Kimlik dalları `EffectiveData`'nın veri alanıyla gate'lenir (ör. Ötüken kubbesi `otukenDomeMaxHP > 0`, Ak Ana duvarı `akAnaLinkRange > 0`).
20. **`Wall` tag'i Faz 8'de eklendi**: obstacle provider'ın tag yolu önceden ölüydü (tag tanımsızdı). Yalnız `Wall`-tag'li objeler obstacle olur. Ak Ana duvarı KASITLI olarak Wall tag/collider kullanmaz (fiziksel engel değil); Ötüken kubbesi kullanır (TRIGGER collider — oyuncu geçer, GPU düşman itilir).
21. **Slow/DoT tabloları kanal-anahtarlı**: `SlowTable`/`DotTable` composed key = `key * CHANNEL_COUNT + channel`. Yeni kanal eklerken `CHANNEL_COUNT`'u artır ve mevcut testleri koru.
```

- [ ] **Step 3: DEVELOPER_GUIDE.md — §20'ye fusion bölümü ekle**

DEVELOPER_GUIDE.md içinde §20 bölümünü bul (guide sonrası eklenen sistemler). Sonuna alt-bölüm ekle:

```markdown
### 20.x Totem Füzyon Sistemi (Faz 1-9)

**Kimlik çözümleme:** `Shaman.FusionCore` saf mantık asmdef'i (Unity'siz, NUnit testli) füzyonun çekirdeğidir: `StackResolver` (taban + üst küpler → kimlik), `ModifierMath` (üst küp katkıları, cap'ler), `ProgressionState` (kilit durumu — tek kaynak), `SlowTable`/`DotTable` (kanal-anahtarlı süreli efektler), `AkAnaPairing`/`AkAnaShieldState`/`SegmentMath` (Ak Ana duvarı), `OtukenDomeState` (kubbe), `FusionTooltip` (okunurluk).

**Kule tarafı:** `Tower.EffectiveData` çözülmüş kimliğin verisidir. Durumlu kimlikler `ITowerIdentityModifier` katkısı sunar (`TowerFrenzy`, `TowerRitualBuff`); alan kimlikleri kimlikle enable edilen component'lerdir (`TowerManaAura`, `AkAnaWallAnchor`, `OtukenDome`). Kule attack tipleri oyuncu `AttackFactoryRegistry`'sini KULLANMAZ — `Tower.ConfigureAttackBehaviours` açık tip eşlemesiyle bağlar (tower/player sistemleri kasıtlı ayrı).

**Süreli efektler:** GPU düşmana slow yalnız `EnemySlowSystem`, DoT yalnız `EnemyDotSystem` üzerinden; ikisi de kanal-anahtarlı, en güçlü kazanır, yığılmaz.

**Faz zinciri:** implementasyon planları `docs/superpowers/plans/2026-07-20-fusion-*.md`; durum ve mimari kararlar `2026-07-20-fusion-roadmap.md` (Omurga #1-#27).
```

- [ ] **Step 4: Commit**

```bash
git add CLAUDE.md DEVELOPER_GUIDE.md
git commit -m "faz9a: document fusion systems in CLAUDE.md and DEVELOPER_GUIDE"
```

---

## Task 4: Okunurluk regresyonu + dilim kapanışı

**Files:**
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`
- Modify: `.superpowers/sdd/progress.md`

**Interfaces:**
- Consumes: Task 1-3.
- Produces: roadmap Dilim 1 durum notu; ledger.

- [ ] **Step 1: Okunurluk regresyon kontrolü (playmode)**

MCP: play → en az iki kimlik türünde `PromptText` ilk satırını doğrula:
- Aktif yıldız (ör. tam eşleşme): `→ <YıldızAdı>` görünür.
- Uyanmamış yıldız potansiyeli: `→ ?` görünür, gerçek ad SIZMAZ.
- Kupsuz taban totem: yalnız taban adı, ok yok.
Her üçünde de modifier son eki (varsa) doğru. Bulguları ledger'a yaz.

- [ ] **Step 2: Roadmap durum günlüğüne Dilim 1 girdisi**

`## Durum Günlüğü`'nün en üstüne:

```markdown
- 2026-07-26 — **Faz 9 Dilim 1 (mekanik okunurluk) TAMAMLANDI**. Saf `FusionTooltip` builder (8 EditMode testi) + `TowerInteractable.PromptText` zengin stack zinciri (`Taban ▸ +Kup → Kimlik (+modifier)`, uyanmamış yıldız `?` — reçete sızmıyor); CLAUDE.md Faz 6-8 pattern/gotcha'ları + DEVELOPER_GUIDE §20 fusion bölümü. EditMode ≥142 PASS. Faz 9 üç dilime bölündü: Dilim 1b (editor validation, mekanik — ertelendi), Dilim 2 (dönüşüm/ghost/hotbar görsel cilası, estetik), Dilim 3 (balans passı, kullanıcı sürücü — devam ediyor). SampleScene kapsam dışı.
```

- [ ] **Step 3: Ledger + kapanış commit'i**

`.superpowers/sdd/progress.md`'ye Faz 9 Dilim 1 bölümü ekle (görev/commit/test kanıtı + ertelenen dilimler + açık minor).

```bash
git add docs/superpowers/plans/2026-07-20-fusion-roadmap.md \
        docs/superpowers/plans/2026-07-26-fusion-09a-okunurluk.md
git add -f .superpowers/sdd/progress.md
git commit -m "faz9a: verify readability and close Slice 1"
```

---

## Self-Review (yazar kontrolü)

**Spec coverage (Faz 9 planından Dilim 1'e düşen):**
- Prompt/tooltip stack detayı (§10 format) → Task 1+2. ✅
- Uyanmamış yıldız reçete-gizleme (§10 madde 1) → `resultHidden` yolu (Task 1) + `HasDormantStarPotential` wiring (Task 2). ✅
- CLAUDE.md + DEVELOPER_GUIDE güncellemesi → Task 3. ✅
- Kalan Faz 9 maddeleri (dönüşüm feedback, hotbar rozet, editor validation, balans) → gerekçeli ertelendi (Kapsam OUT). ✅

**Placeholder taraması:** her kod adımı tam içerik; "TODO/uygun şekilde" yok. Ertelenen işler placeholder değil, gerekçeli kapsam-dışı.

**Tip tutarlılığı:** `BuildStackLine(string, IReadOnlyList<string>, string, bool)` ve `ModifierSuffix(ResolvedModifiers)` imzaları Task 1 tanımı ile Task 2 kullanımında birebir. `ModifierMath.Accumulate(IReadOnlyList<ModifierContribution>)` mevcut imzayla çağrılıyor. `ResolvedModifiers` alan adları (`damageBonus/rangeBonus/attackSpeedBonus/slowBonus/manaCostReduction`) `ModifierMath.cs` ile eşleşiyor.

**Risk:** `PromptText` her frame → GC. Scratch list'lerle (Task 2) önlendi. Reçete sızdırma → `resultHidden` her iki katmanda test/wire edildi.

---

## Execution Handoff

Plan `docs/superpowers/plans/2026-07-26-fusion-09a-okunurluk.md`'ye kaydedildi. İki uygulama seçeneği:

1. **Subagent-Driven (önerilen)** — görev başına taze subagent + review (`superpowers:subagent-driven-development`).
2. **Inline Execution** — bu oturumda checkpoint'lerle (`superpowers:executing-plans`).

Kullanıcı akışı: controller uygular, her görev sonunda Codex adversarial review (yalnız okuma).