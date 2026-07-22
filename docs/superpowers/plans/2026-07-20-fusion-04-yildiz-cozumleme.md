# Faz 4 — Kimlik Çözümleme, Yıldız Dönüşümü ve Retroaktif Uyanış Implementation Plan

> **Durum: READY** — 2026-07-22'de Faz 3 sonrası güncel koda karşı detaylandırıldı.
> **For agentic workers:** REQUIRED SUB-SKILL: `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans`. Adımlar checkbox (`- [ ]`) ile takip edilir.
> **Yalın worker sözleşmesi (kullanıcı kararı):** Her task'ın Codex worker'ı implementasyon + kendi UnityMCP doğrulaması + self-review + commit'i tek başına tamamlar. Controller task başına ikinci review yapmaz; yalnız worker raporundaki Important/Critical bulguyu kullanıcıya taşır ve faz sonunda tek whole-phase review yapar.

**Goal:** Runtime stack bileşimini kilit durumuna göre deterministik çözüp 10 yıldız kimliğine dönüştürmek; yıldızın kendi saldırı/baz statlarını kullanırken yalnız reçetede tüketilmeyen üst küp modifier'larını korumak ve sonradan açılan reçeteleri sahadaki kulelere geri bildirimli biçimde retroaktif uygulamak.

**Architecture:** Saf ve string-anahtarlı `StackResolver` `Shaman.FusionCore` içinde 27 tablo satırı + öncelik/lock edge-case'leriyle test edilir. Unity tarafında `TowerFusionData` yalnız reçete verisidir; `FusionUnlockManager` tek reçete kataloğu ve kilit kaynağıdır. `Tower._data` değişmeden taban totem olarak kalır, `_effectiveData` saldırı/baz stat kimliğini taşır; çözüm değişince attack behaviour'lar yeniden kurulur, per-instance upgrade callback'leri replay edilir, yıldız görseli ve geri bildirimi event üzerinden yenilenir.

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode (`Shaman.FusionCore.Tests`), ScriptableObject, TextMeshPro, SimpleObjectPool, UnityMCP (`manage_script`, `manage_asset`, `manage_scriptable_object`, `execute_code`, `refresh_unity`, `read_console`, `run_tests`, `manage_editor`).

## Global Constraints

- `FUSION_DESIGN.md` kaynak gerçektir; §2, §3, §4 ve §10 bu fazın bağlayıcı kapsamıdır.
- `Tower._data` / `Tower.Data` **daima taban totemdir**. Yıldız dönüşümünde değiştirilmez; tip upgrade anahtarı taban kalır.
- Efektif kimlik save'e yazılmaz. Yalnız taban asset adı + üst katman adları saklanır; yüklemede aktif kilit durumuyla yeniden çözülür.
- Resolver'da kilitli reçeteler aday havuzuna girmez. Öncelik: tam yıldız > aynı-totem alt çift > çapraz alt çift > türetilmiş.
- Reçetede kullanılan küplerin modifier'ları tekrar uygulanmaz. Yalnız `leftoverUpperKeys` modifier üretir. Kat hasar çarpanı yıldızda da uygulanır.
- Üst iki küpün çözümleme sırası önemsizdir; `_upperLayers` sırası save/görsel için korunur.
- Yıldız küp prefabını değiştirmez. Runtime stack görseli korunur; yıldız yalnız saldırı seti + kalıcı tepe işareti + uyanış geri bildirimiyle görünür.
- Faz 4 yıldızları v0 saldırı/stat kimliği alır; Semrük AoE, Bozkurt frenzy, Asena DoT, Hüma mana iadesi, Tengri zincir, Kök Böri shard, Kam ritual, Ak Ana duvarı ve Ötüken kubbesi Faz 6-8 kapsamındadır.
- Stable asset/save key'leri ASCII ve boşluksuzdur: `Semruk`, `Huma`, `AkAna`, `KokBori`, `OtukenAna`. Oyuncuya görünen `towerName` Türkçe karakterlidir.
- `Resources/FusionData` reçete key'leri `Recipe_<ResultKey>` biçimindedir; save `fusion.name` saklamaya devam eder.
- Yıldız dönüşümü ücretsizdir; kat maliyetine veya `BuildingManager.GetLayerCost` hesabına dokunulmaz.
- Geçici VFX `SimpleObjectPool` üzerinden spawn edilir. Kalıcı crown child, pooled VFX değildir ve kule yaşam döngüsüyle oluşturulup yok edilir.
- Yeni singleton yoktur. Retroaktif tarama mevcut `FusionUnlockManager` içinde `GridSystem.GetAllTowers()` ile olay anında yapılır.
- Static event abonelikleri `OnEnable`/`OnDisable` arasında simetrik kapatılır.
- Türkçe yorum stili; `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` const.
- Her task: worker hedef dosyaları önce okur → uygular → `refresh_unity` → `read_console` (0 yeni error) → ilgili test/smoke → self-review → yalnız task dosyalarını stage edip commit eder.
- Baseline gürültüsü: ProBuilder `[SerializeReference]` Cylinder/Cube ve `Leak Detected: Persistent`; yeni compile/runtime error değildir.

---

## Güncel Kod Gerçekleri (2026-07-22)

| Gerçek | Sonuç |
|---|---|
| `Tower.RecalculateStack()` private ve tüm `_upperLayers` modifier'larını topluyor | Public yeniden çözümleme API'sine dönüşecek; resolver'ın yalnız leftover listesi modifier üretir |
| `ConfigureAttackBehaviours()` `_data.attacks` okuyor, eski component'leri `Destroy` edip listeyi temizliyor | `EffectiveData.attacks` okuyacak ve `_appliedUpgrades` callback'lerini yeni behaviour'lara replay edecek |
| `Tower.MaxHP/MaxMana` `_data` okuyor | §4 gereği `EffectiveData` okuyacak; dönüşüm bedava heal/mana vermeyecek, mevcut değer yeni max'a clamp edilecek |
| `TowerManaAura` her tick `Tower.Data` okuyor | Tam kimlik değişimi için `EffectiveData` okuyacak; Umay-taban yıldızların aura değeri yıldız asset'inde açıkça tanımlanacak |
| `FusionUnlockManager` yalnız `HashSet<TowerFusionData>` tutuyor; reçete kataloğu yok | Inspector `_allFusionRecipes` + saf `RecipeDef` cache + result map eklenecek |
| `SaveManager.LoadGame()` binaları fusion kilitlerinden **önce** yüklüyor | Kilitler bina spawnından önce yüklenecek; böylece load anında doğru efektif kimlik çözülür |
| `TowerInteractable.CanInteract()` yalnız pasif/mana eksik kuleyi prompt adayı yapıyor | Bu mantık bozulmayacak; kimlik satırı yalnız mevcut prompt'a eklenir, kalıcı tooltip `TowerUpgradeManager` seçim panelidir |
| `TowerUpgradeManager.UpdateTowerInfo()` yalnız `Data.towerName`, level, HP gösteriyor | Taban + efektif kimlik + stack + dormant `?` satırı eklenecek |
| `BuildingManager` ghost'u her frame taşır; identity preview yok | Hedef/kat değişmedikçe resolver tekrar çağrılmayan cache'li `TowerGhostIdentityPreview` eklenecek |
| `DamageNumber` yalnız sayısal hasar metnidir | Uyanış bildirimi için değiştirilmez; ayrı pooled `TowerAwakeningFeedback` kullanılır |
| `SampleScene.BuildingManager.availableTowers` güncel YAML'da tekrar 5 eleman (`Kartal,Kurt,Umay,Water,Magma`) | Faz 4 asset göçünde liste exact `[Kartal,Kurt,Umay]` yapılacak; yıldızlar doğrudan yerleştirilemez |
| Ölü yardımcılar: `BuildingManager.SpawnTower`, `SpawnTowerWithUpgrades`; `GridSystem.TrySwapTower`; `Tower.GetAppliedUpgrades` | Faz sonunda silinir; çağrı olmadığı `rg` ile tekrar kanıtlanır |

**Save sırası kararı:** `FusionUnlockManager.LoadSaveData` → `LoadBuildingData` → type upgrades. Böylece kule oluşturulurken recipe set hazırdır; type upgrade manager daha sonra `tower.Data` (taban) anahtarıyla mevcut davranışı korur.

**Stat dönüşüm kararı:** `EffectiveData.baseHP/maxMana` aktif baz stattır. Kimlik değişiminde mevcut HP/mana aynen korunur ve yalnız yeni maksimuma clamp edilir; ücretsiz heal/refill yoktur.

**Aura kararı:** Tam yıldız kimliği kendi aura alanlarını kullanır. Faz 4 v0'da Umay-tabanlı `Huma`, `AkAna`, `Kam`, `OtukenAna` asset'leri Umay mana aurasını açıkça taşır; diğer yıldızlarda aura 0'dır.

---

## Yaklaşım Karşılaştırması ve Seçim

1. **Saf resolver + manager catalog (SEÇİLEN):** Öncelik ve multiset mantığı Unity'siz testlenir; SO yalnız veri, manager kilit/catalog bridge olur. Retroaktif ve preview aynı fonksiyonu kullanır.
2. **Her `TowerFusionData` içinde doğrudan eşleştirme:** Az dosya, fakat 27 satır/lock/öncelik davranışı MonoBehaviour/SO bağımlılığına gömülür ve ghost/retro/save yollarında kolayca ayrışır.
3. **Yeni `StackResolveService` singleton:** Sorumluluk temiz görünür, fakat `FusionUnlockManager` zaten katalog ve lock sahibi olduğundan ikinci yaşam döngüsü/execution-order kaynağı yaratır.

Seçilen yaklaşım DRY ve test edilebilir; yeni singleton eklemeden tek çözümleme yolu sağlar.

---

## Dosya Haritası

| Eylem | Dosya | Sorumluluk |
|---|---|---|
| Create | `Assets/meuthings/Scripts/FusionCore/StackResolver.cs` | Saf multiset/lock/öncelik çözümleme |
| Create | `Assets/meuthings/Tests/EditMode/StackResolverTests.cs` | 27 tablo satırı + 8 edge-case |
| Modify | `Assets/meuthings/Scripts/Building/TowerFusionData.cs` | v2 recipe şeması ve `RecipeDef` dönüşümü |
| Create | `Assets/meuthings/Scripts/Building/TowerIdentityPreview.cs` | Runtime/ghost tooltip için küçük immutable sonuç |
| Modify | `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs` | Recipe catalog, lock key seti, preview, retroaktif tarama, debug unlock |
| Modify | `Assets/meuthings/Scripts/Utils/SaveManager.cs` | Fusion unlock verisini binalardan önce yükleme; restore'da sessiz `AddLayer` |
| Modify | `Assets/meuthings/Scripts/Building/Tower.cs` | `EffectiveData`, leftover modifier, attack rebuild/replay, event, max stat clamp |
| Modify | `Assets/meuthings/Scripts/Building/TowerManaAura.cs` | Aura verisini `EffectiveData` üzerinden okuma |
| Modify | `Assets/meuthings/Scripts/Building/TowerData.cs` | Star crown/awakening alanları; ölü `isFusionResult/stackLevel` kaldırma |
| Create | `Assets/meuthings/Scripts/Building/TowerStarVisual.cs` | Kalıcı crown ve identity-change geri bildirimi |
| Create | `Assets/meuthings/Scripts/UI/TowerAwakeningFeedback.cs` | Pooled particle + world-text + ses geri bildirimi |
| Create | `Assets/meuthings/Scripts/Building/TowerGhostIdentityPreview.cs` | Ghost üzerinde `★ ad` / `☆ ?` etiketi |
| Modify | `Assets/meuthings/Scripts/Building/BuildingManager.cs` | Cache'li ghost identity preview; ölü spawn helpers temizliği |
| Modify | `Assets/meuthings/Scripts/Building/TowerInteractable.cs` | Mevcut mana prompt'una efektif kimlik/dormant satırı ekleme |
| Modify | `Assets/meuthings/Scripts/Building/TowerUpgradeManager.cs` | Seçim panelinde taban/efektif/stack/dormant gösterimi |
| Modify | `Assets/meuthings/Scripts/Building/GridSystem.cs` | Ölü `TrySwapTower` kaldırma |
| Create | `Assets/meuthings/Data/TowerAttacks/Stars/*.asset` (10) | Yıldızların v0 projectile saldırı setleri |
| Create | `Assets/Resources/TowerData/{Semruk,Tulpar,Bozkurt,Asena,Huma,AkAna,Tengri,KokBori,Kam,OtukenAna}.asset` | 10 yıldız TowerData |
| Replace | `Assets/Resources/FusionData/*.asset` | Eski 2 recipe yerine 10 v2 recipe |
| Create | `Assets/meuthings/Prefabs/Towers/Fusion/StarCrown_V0.prefab` | Kalıcı ortak yıldız crown |
| Create | `Assets/meuthings/Prefabs/UI/TowerAwakeningFeedback.prefab` | Pooled world feedback |
| Modify | `Assets/Scenes/SampleScene.unity` | `_allFusionRecipes` listesi + `_debugUnlockAllRecipes: 1` |
| Modify | `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | Faz kapanışı ve yeni omurga kararları |

---

## Fazlar Arası Interface Sözleşmeleri

```csharp
namespace Shaman.FusionCore
{
    public enum ResolveKind { Derived, SubPairStar, FullStar }

    public struct RecipeDef
    {
        public string recipeKey;
        public string baseKey;
        public string[] upperKeys;
        public string resultKey;
    }

    public struct ResolveResult
    {
        public string effectiveKey;
        public string matchedRecipeKey;
        public List<string> leftoverUpperKeys;
        public ResolveKind kind;
    }

    public static class StackResolver
    {
        public static ResolveResult Resolve(
            string baseKey,
            IReadOnlyList<string> upperKeys,
            IReadOnlyList<RecipeDef> recipes,
            ISet<string> unlockedRecipeKeys);
    }
}

public readonly struct TowerIdentityPreview
{
    public TowerData EffectiveData { get; }
    public bool IsStar { get; }
    public bool HasDormantStar { get; }
}

public class Tower : MonoBehaviour
{
    public TowerData Data { get; }              // taban; değişmez
    public TowerData EffectiveData { get; }     // taban veya yıldız
    public bool IsStar { get; }
    public bool HasDormantStarPotential { get; }
    public Shaman.FusionCore.ResolveKind IdentityKind { get; }

    public static event Action<Tower, TowerData, TowerData, bool> OnAnyEffectiveIdentityChanged;
    public event Action<Tower, TowerData, TowerData, bool> OnEffectiveIdentityChanged;

    public bool AddLayer(TowerData cube, bool playFeedback = true);
    public bool RecalculateStack(bool playFeedback = false);
    public TowerIdentityPreview PreviewAddLayer(TowerData pendingLayer);
}

public class FusionUnlockManager : MonoBehaviour
{
    public IReadOnlyList<TowerFusionData> AllFusionRecipes { get; }
    public HashSet<string> GetUnlockedRecipeKeys();
    public HashSet<string> GetAllRecipeKeys();
    public ResolveResult ResolveStack(TowerData baseData, IReadOnlyList<TowerData> uppers, bool includeLocked);
    public TowerData GetResultTower(string effectiveKey);
    public TowerIdentityPreview PreviewStack(TowerData baseData, IReadOnlyList<TowerData> uppers, TowerData pendingUpper = null);
    public void ResolveAllPlacedTowers(bool playFeedback);
}
```

---

### Task 1: `StackResolver` — saf çözümleme ve 27 satırlık tablo

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/StackResolver.cs`
- Create: `Assets/meuthings/Tests/EditMode/StackResolverTests.cs`

**Interfaces:**
- Consumes: string asset key'leri, recipe listesi, unlocked recipe key seti.
- Produces: yukarıdaki `RecipeDef`, `ResolveResult`, `ResolveKind`, `StackResolver.Resolve`.

- [ ] **Step 1: RED — data-driven resolver testlerini yaz**

`StackResolverTests.cs` içinde ortak recipe kataloğunu exact key'lerle kur:

```csharp
private static List<RecipeDef> Recipes() => new List<RecipeDef>
{
    R("Recipe_Semruk",    "Kartal", new[] { "Kartal" },           "Semruk"),
    R("Recipe_Tulpar",    "Kartal", new[] { "Kurt" },             "Tulpar"),
    R("Recipe_Bozkurt",   "Kurt",   new[] { "Kurt" },             "Bozkurt"),
    R("Recipe_Asena",     "Kurt",   new[] { "Umay" },             "Asena"),
    R("Recipe_Huma",      "Umay",   new[] { "Kartal" },           "Huma"),
    R("Recipe_AkAna",     "Umay",   new[] { "Umay" },             "AkAna"),
    R("Recipe_Tengri",    "Kartal", new[] { "Kartal", "Kartal" }, "Tengri"),
    R("Recipe_KokBori",   "Kurt",   new[] { "Kurt", "Kurt" },     "KokBori"),
    R("Recipe_Kam",       "Umay",   new[] { "Kartal", "Kurt" },   "Kam"),
    R("Recipe_OtukenAna", "Umay",   new[] { "Umay", "Umay" },     "OtukenAna")
};

private static RecipeDef R(string recipeKey, string baseKey, string[] uppers, string resultKey)
    => new RecipeDef { recipeKey = recipeKey, baseKey = baseKey, upperKeys = uppers, resultKey = resultKey };

private static TestCaseData C(string baseKey, string[] uppers, string expectedKey,
    ResolveKind expectedKind, params string[] leftovers)
    => new TestCaseData(baseKey, uppers, expectedKey, expectedKind, leftovers);

private static HashSet<string> AllUnlocked()
    => new HashSet<string>(Recipes().ConvertAll(r => r.recipeKey));

private static readonly object[] TableCases =
{
    // §7 — 2 kat (9)
    C("Kartal", new[]{"Kartal"}, "Semruk", ResolveKind.FullStar),
    C("Kartal", new[]{"Kurt"},   "Tulpar", ResolveKind.FullStar),
    C("Kartal", new[]{"Umay"},   "Kartal", ResolveKind.Derived, "Umay"),
    C("Kurt",   new[]{"Kartal"}, "Kurt",   ResolveKind.Derived, "Kartal"),
    C("Kurt",   new[]{"Kurt"},   "Bozkurt",ResolveKind.FullStar),
    C("Kurt",   new[]{"Umay"},   "Asena",  ResolveKind.FullStar),
    C("Umay",   new[]{"Kartal"}, "Huma",   ResolveKind.FullStar),
    C("Umay",   new[]{"Kurt"},   "Umay",   ResolveKind.Derived, "Kurt"),
    C("Umay",   new[]{"Umay"},   "AkAna",  ResolveKind.FullStar),

    // §8 — 3 kat (18)
    C("Kartal", new[]{"Kartal","Kartal"}, "Tengri",    ResolveKind.FullStar),
    C("Kartal", new[]{"Kartal","Kurt"},   "Semruk",    ResolveKind.SubPairStar, "Kurt"),
    C("Kartal", new[]{"Kartal","Umay"},   "Semruk",    ResolveKind.SubPairStar, "Umay"),
    C("Kartal", new[]{"Kurt","Kurt"},     "Tulpar",    ResolveKind.SubPairStar, "Kurt"),
    C("Kartal", new[]{"Kurt","Umay"},     "Tulpar",    ResolveKind.SubPairStar, "Umay"),
    C("Kartal", new[]{"Umay","Umay"},     "Kartal",    ResolveKind.Derived, "Umay", "Umay"),
    C("Kurt",   new[]{"Kartal","Kartal"}, "Kurt",      ResolveKind.Derived, "Kartal", "Kartal"),
    C("Kurt",   new[]{"Kartal","Kurt"},   "Bozkurt",   ResolveKind.SubPairStar, "Kartal"),
    C("Kurt",   new[]{"Kartal","Umay"},   "Asena",     ResolveKind.SubPairStar, "Kartal"),
    C("Kurt",   new[]{"Kurt","Kurt"},     "KokBori",   ResolveKind.FullStar),
    C("Kurt",   new[]{"Kurt","Umay"},     "Bozkurt",   ResolveKind.SubPairStar, "Umay"),
    C("Kurt",   new[]{"Umay","Umay"},     "Asena",     ResolveKind.SubPairStar, "Umay"),
    C("Umay",   new[]{"Kartal","Kartal"}, "Huma",      ResolveKind.SubPairStar, "Kartal"),
    C("Umay",   new[]{"Kartal","Kurt"},   "Kam",       ResolveKind.FullStar),
    C("Umay",   new[]{"Kartal","Umay"},   "AkAna",     ResolveKind.SubPairStar, "Kartal"),
    C("Umay",   new[]{"Kurt","Kurt"},     "Umay",      ResolveKind.Derived, "Kurt", "Kurt"),
    C("Umay",   new[]{"Kurt","Umay"},     "AkAna",     ResolveKind.SubPairStar, "Kurt"),
    C("Umay",   new[]{"Umay","Umay"},     "OtukenAna", ResolveKind.FullStar)
};

[TestCaseSource(nameof(TableCases))]
public void Resolve_DesignTableRows_BirebirCozulur(string baseKey, string[] uppers,
    string expectedKey, ResolveKind expectedKind, string[] expectedLeftovers)
{
    ResolveResult result = StackResolver.Resolve(baseKey, uppers, Recipes(), AllUnlocked());
    Assert.AreEqual(expectedKey, result.effectiveKey);
    Assert.AreEqual(expectedKind, result.kind);
    CollectionAssert.AreEqual(expectedLeftovers, result.leftoverUpperKeys);
    if (expectedKind == ResolveKind.Derived) Assert.IsNull(result.matchedRecipeKey);
    else Assert.IsNotNull(result.matchedRecipeKey);
}
```

Testler şunları assert etsin: `effectiveKey`, `kind`, full/subpair durumunda `matchedRecipeKey != null`, derived durumda null ve `leftoverUpperKeys` sıralı eşitliği. Ek 8 test:

1. Üst küp sırası tersken aynı sonuç.
2. Semrük ve Tulpar açıkken `Kartal+{Kartal,Kurt}` → Semrük + Kurt.
3. Semrük kilitli/Tulpar açıkken aynı stack → Tulpar + Kartal.
4. Tüm recipe'ler kilitliyken → derived + tüm uppers.
5. Tengri açıkken full star, açık Semrük'ü ezer.
6. Tengri kilitli/Semrük açıkken → Semrük subpair.
7. Null recipe/unlock/upper listeleri exception üretmeden derived döner.
8. Aynı öncelikte duplicate recipe olursa `recipeKey` ordinal tie-break deterministiktir.

- [ ] **Step 2: RED'i doğrula**

Run: UnityMCP `refresh_unity` → `run_tests(mode="EditMode", assembly_names=["Shaman.FusionCore.Tests"])`
Expected: compile/test FAIL; `StackResolver`, `RecipeDef` ve `ResolveKind` tanımsız.

- [ ] **Step 3: Minimal saf implementasyonu yaz**

`StackResolver.cs` kuralları:

```csharp
using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    public enum ResolveKind { Derived, SubPairStar, FullStar }

    public struct RecipeDef
    {
        public string recipeKey;
        public string baseKey;
        public string[] upperKeys;
        public string resultKey;
    }

    public struct ResolveResult
    {
        public string effectiveKey;
        public string matchedRecipeKey;
        public List<string> leftoverUpperKeys;
        public ResolveKind kind;
    }

    public static class StackResolver
    {
        public static ResolveResult Resolve(string baseKey,
            IReadOnlyList<string> upperKeys,
            IReadOnlyList<RecipeDef> recipes,
            ISet<string> unlockedRecipeKeys)
        {
            List<string> uppers = CopyValidKeys(upperKeys);
            ResolveResult derived = new ResolveResult
            {
                effectiveKey = baseKey,
                matchedRecipeKey = null,
                leftoverUpperKeys = new List<string>(uppers),
                kind = ResolveKind.Derived
            };

            if (string.IsNullOrEmpty(baseKey) || recipes == null ||
                unlockedRecipeKeys == null || unlockedRecipeKeys.Count == 0)
                return derived;

            RecipeDef? full = null;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (!IsUnlocked(recipe, unlockedRecipeKeys)) continue;
                if (!string.Equals(recipe.baseKey, baseKey, StringComparison.Ordinal)) continue;
                if (!MultisetEquals(recipe.upperKeys, uppers)) continue;
                if (!full.HasValue || CompareKey(recipe, full.Value) < 0) full = recipe;
            }

            if (full.HasValue)
            {
                RecipeDef recipe = full.Value;
                return StarResult(recipe, new List<string>(), ResolveKind.FullStar);
            }

            if (uppers.Count != 2) return derived;

            RecipeDef? best = null;
            bool bestIsSameTotem = false;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (!IsUnlocked(recipe, unlockedRecipeKeys)) continue;
                if (!string.Equals(recipe.baseKey, baseKey, StringComparison.Ordinal)) continue;
                if (recipe.upperKeys == null || recipe.upperKeys.Length != 1) continue;
                if (!uppers.Contains(recipe.upperKeys[0])) continue;

                bool isSameTotem = string.Equals(recipe.upperKeys[0], baseKey, StringComparison.Ordinal);
                if (!best.HasValue || (isSameTotem && !bestIsSameTotem) ||
                    (isSameTotem == bestIsSameTotem && CompareKey(recipe, best.Value) < 0))
                {
                    best = recipe;
                    bestIsSameTotem = isSameTotem;
                }
            }

            if (!best.HasValue) return derived;

            RecipeDef selected = best.Value;
            List<string> leftovers = new List<string>(uppers);
            leftovers.Remove(selected.upperKeys[0]);
            return StarResult(selected, leftovers, ResolveKind.SubPairStar);
        }

        private static ResolveResult StarResult(RecipeDef recipe, List<string> leftovers, ResolveKind kind)
            => new ResolveResult
            {
                effectiveKey = recipe.resultKey,
                matchedRecipeKey = recipe.recipeKey,
                leftoverUpperKeys = leftovers,
                kind = kind
            };

        private static bool IsUnlocked(RecipeDef recipe, ISet<string> unlocked)
            => !string.IsNullOrEmpty(recipe.recipeKey) && unlocked.Contains(recipe.recipeKey);

        private static int CompareKey(RecipeDef a, RecipeDef b)
            => string.Compare(a.recipeKey, b.recipeKey, StringComparison.Ordinal);

        private static List<string> CopyValidKeys(IReadOnlyList<string> source)
        {
            var result = new List<string>();
            if (source == null) return result;
            for (int i = 0; i < source.Count; i++)
                if (!string.IsNullOrEmpty(source[i])) result.Add(source[i]);
            return result;
        }

        private static bool MultisetEquals(string[] expected, List<string> actual)
        {
            if (expected == null || expected.Length != actual.Count) return false;
            var remaining = new List<string>(actual);
            for (int i = 0; i < expected.Length; i++)
                if (string.IsNullOrEmpty(expected[i]) || !remaining.Remove(expected[i])) return false;
            return remaining.Count == 0;
        }
    }
}
```

- [ ] **Step 4: GREEN + self-review**

Run full `Shaman.FusionCore.Tests`. Expected: **50/50 PASS** (mevcut 15 + yeni 35), 0 fail.
Self-review: UnityEngine referansı yok; upper order önemsiz; full star ilk; same-totem priority; deterministic tie-break; leftover duplicate doğru tüketiliyor.

- [ ] **Step 5: Commit**

```powershell
git add Assets/meuthings/Scripts/FusionCore/StackResolver.cs Assets/meuthings/Scripts/FusionCore/StackResolver.cs.meta Assets/meuthings/Tests/EditMode/StackResolverTests.cs Assets/meuthings/Tests/EditMode/StackResolverTests.cs.meta
git commit -m "faz4: add deterministic stack resolver and 27-row table tests"
```

---

### Task 2: Recipe v2 şeması, katalog, lock API ve save-load sırası

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerFusionData.cs`
- Create: `Assets/meuthings/Scripts/Building/TowerIdentityPreview.cs`
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs`
- Modify: `Assets/meuthings/Scripts/Utils/SaveManager.cs`

**Interfaces:**
- Consumes: Task 1 `RecipeDef`, `ResolveResult`, `StackResolver.Resolve`.
- Produces: `FusionUnlockManager.ResolveStack`, `PreviewStack`, `GetResultTower`, `ResolveAllPlacedTowers`.

- [ ] **Step 1: `TowerFusionData` v2'yi yaz**

Eski `tower1/tower2/Matches` alanlarını tamamen kaldır:

```csharp
[CreateAssetMenu(fileName = "NewFusion", menuName = "Building/Tower Fusion")]
public class TowerFusionData : ScriptableObject
{
    [Header("Yıldız Reçetesi")]
    public TowerData baseTotem;
    public TowerData upperA;
    [Tooltip("2 kat reçetede null; 3 kat tam yıldızda ikinci üst küp")]
    public TowerData upperB;
    public TowerData resultTower;

    public bool IsValid => baseTotem != null && upperA != null && resultTower != null;

    public Shaman.FusionCore.RecipeDef ToRecipeDef()
    {
        string[] uppers = upperB == null
            ? new[] { upperA != null ? upperA.name : null }
            : new[] { upperA != null ? upperA.name : null, upperB.name };
        return new Shaman.FusionCore.RecipeDef
        {
            recipeKey = name,
            baseKey = baseTotem != null ? baseTotem.name : null,
            upperKeys = uppers,
            resultKey = resultTower != null ? resultTower.name : null
        };
    }

    public bool MatchesStack(TowerData baseData, IReadOnlyList<TowerData> uppers)
    {
        if (!IsValid || baseData != baseTotem || uppers == null) return false;
        int expected = upperB == null ? 1 : 2;
        if (uppers.Count != expected) return false;
        var remaining = new List<TowerData>(uppers);
        if (!remaining.Remove(upperA)) return false;
        if (upperB != null && !remaining.Remove(upperB)) return false;
        return remaining.Count == 0;
    }
}
```

- [ ] **Step 2: `TowerIdentityPreview` değer tipini oluştur**

```csharp
public readonly struct TowerIdentityPreview
{
    public TowerData EffectiveData { get; }
    public bool IsStar { get; }
    public bool HasDormantStar { get; }

    public TowerIdentityPreview(TowerData effectiveData, bool isStar, bool hasDormantStar)
    {
        EffectiveData = effectiveData;
        IsStar = isStar;
        HasDormantStar = hasDormantStar;
    }
}
```

- [ ] **Step 3: `FusionUnlockManager`ı katalog sahibi yap**

Exact alanlar:

```csharp
[Header("Yıldız Reçete Kataloğu")]
[SerializeField] private List<TowerFusionData> _allFusionRecipes = new();
[SerializeField] private bool _debugUnlockAllRecipes = true; // Faz 5 kaldırır/false yapar

private readonly HashSet<TowerFusionData> _unlockedFusions = new();
private readonly List<RecipeDef> _recipeDefinitions = new();
private readonly Dictionary<string, TowerData> _resultByKey = new();
public IReadOnlyList<TowerFusionData> AllFusionRecipes => _allFusionRecipes;
```

`Awake` sonunda `RebuildCatalog()` çağır. `RebuildCatalog` null/geçersiz/duplicate recipe'leri warning ile atlar; `recipe.name` ve `resultTower.name` duplicate ise ilkini korur. Public API:

```csharp
public HashSet<string> GetUnlockedRecipeKeys()
{
    var keys = new HashSet<string>(StringComparer.Ordinal);
    if (_debugUnlockAllRecipes)
        foreach (var recipe in _allFusionRecipes) if (recipe != null && recipe.IsValid) keys.Add(recipe.name);
    else
        foreach (var recipe in _unlockedFusions) if (recipe != null) keys.Add(recipe.name);
    return keys;
}

public HashSet<string> GetAllRecipeKeys()
{
    var keys = new HashSet<string>(StringComparer.Ordinal);
    foreach (var recipe in _allFusionRecipes) if (recipe != null && recipe.IsValid) keys.Add(recipe.name);
    return keys;
}

public ResolveResult ResolveStack(TowerData baseData, IReadOnlyList<TowerData> uppers, bool includeLocked)
{
    var upperKeys = new List<string>();
    if (uppers != null)
        for (int i = 0; i < uppers.Count; i++) if (uppers[i] != null) upperKeys.Add(uppers[i].name);
    ISet<string> keys = includeLocked ? GetAllRecipeKeys() : GetUnlockedRecipeKeys();
    return StackResolver.Resolve(baseData != null ? baseData.name : null, upperKeys, _recipeDefinitions, keys);
}

public TowerData GetResultTower(string effectiveKey)
{
    if (string.IsNullOrEmpty(effectiveKey)) return null;
    _resultByKey.TryGetValue(effectiveKey, out TowerData result);
    return result;
}

public TowerIdentityPreview PreviewStack(TowerData baseData, IReadOnlyList<TowerData> uppers, TowerData pendingUpper = null)
{
    var combined = new List<TowerData>();
    if (uppers != null) for (int i = 0; i < uppers.Count; i++) combined.Add(uppers[i]);
    if (pendingUpper != null) combined.Add(pendingUpper);

    ResolveResult current = ResolveStack(baseData, combined, false);
    ResolveResult all = ResolveStack(baseData, combined, true);
    TowerData effective = current.kind == ResolveKind.Derived ? baseData : GetResultTower(current.effectiveKey);
    bool dormant = all.kind != ResolveKind.Derived &&
                   !string.Equals(all.effectiveKey, current.effectiveKey, StringComparison.Ordinal);
    return new TowerIdentityPreview(effective != null ? effective : baseData,
        current.kind != ResolveKind.Derived, dormant);
}
```

`UnlockFusion` yalnız `_unlockedFusions.Add` başarılıysa event atsın, sonra `ResolveAllPlacedTowers(true)` çağırsın. `IsFusionUnlocked` debug-all açıksa katalog recipe'leri için true döndürsün. `LoadSaveData` seti temizleyip asset adlarıyla geri yüklesin, event/VFX üretmeden `ResolveAllPlacedTowers(false)` çağırsın. `ResolveAllPlacedTowers` null-safe `GridSystem.GetAllTowers()` döngüsünde `tower.RecalculateStack(playFeedback)` çağırır.

- [ ] **Step 4: Save load sırasını düzelt**

`SaveManager.LoadGame()` içinde fusion data yüklemesini `LoadBuildingData` çağrısından **önce** taşı:

```csharp
PlayerStats.Instance.LoadSaveData(saveData.playerData);

if (FusionUnlockManager.Instance != null)
    FusionUnlockManager.Instance.LoadSaveData(saveData.fusionUnlockData);

LoadBuildingData(saveData.buildingData);
```

Eski aşağıdaki fusion-load bloğunu sil. `LoadBuildingData` kat restore çağrısını Task 4 imzasına hazırla: `tower.AddLayer(layerType, false);` (Task 4 tamamlanana dek bu satır compile RED olacaktır; iki task ardışık uygulanır).

- [ ] **Step 5: Compile/smoke + self-review**

Task 4 imzası henüz yoksa `AddLayer(layerType)` bırakıp Task 4'te `false` ekle; task bağımsız compile olmalı. UnityMCP `refresh_unity`, `read_console`: 0 error. `execute_code` ile boş manager katalogunda `GetUnlockedRecipeKeys().Count == 0`, null stack resolve → Derived kontrol et. Self-review: save key `fusion.name` değişmedi; debug unlock save'e yazılmıyor; duplicate katalog deterministik.

- [ ] **Step 6: Commit**

```powershell
git add Assets/meuthings/Scripts/Building/TowerFusionData.cs Assets/meuthings/Scripts/Building/TowerIdentityPreview.cs Assets/meuthings/Scripts/Building/TowerIdentityPreview.cs.meta Assets/meuthings/Scripts/Building/FusionUnlockManager.cs Assets/meuthings/Scripts/Utils/SaveManager.cs
git commit -m "faz4: migrate fusion recipes to catalog-backed v2 schema"
```

---

### Task 3: 10 yıldız + 10 saldırı + 10 recipe asset'i

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Create: `Assets/meuthings/Data/TowerAttacks/Stars/*.asset` (10)
- Create: `Assets/Resources/TowerData/*.asset` (10 yıldız)
- Rename+rewrite: `Assets/Resources/TowerData/MagmaTower.asset` → `Semruk.asset` (GUID korunur)
- Rename+rewrite: `Assets/Resources/TowerData/WaterTower.asset` → `AkAna.asset` (GUID korunur)
- Create: `Assets/Resources/TowerData/*.asset` (kalan 8 yıldız)
- Rename+rewrite: `Assets/Resources/FusionData/Fire_Fire_Magma.asset` → `Recipe_Semruk.asset` (GUID korunur)
- Rename+rewrite: `Assets/Resources/FusionData/Fire_Ice_Water.asset` → `Recipe_AkAna.asset` (GUID korunur)
- Create: `Assets/Resources/FusionData/Recipe_*.asset` (kalan 8)
- Modify: `Assets/Scenes/SampleScene.unity`

**Interfaces:**
- Consumes: Task 2 v2 `TowerFusionData`, manager catalog.
- Produces: stable result key → `TowerData` ve recipe key → result bağlantıları.

- [ ] **Step 1: `TowerData` yıldız görsel/feedback alanlarını ekle, ölü statik fusion alanlarını kaldır**

`isFusionResult` ve `stackLevel` alanlarını kaldır; `towerHeight` kalır. Ekle:

```csharp
[Header("Yıldız Kimliği (FUSION_DESIGN §4, §10)")]
[Tooltip("Yıldız aktifken stack tepesinde kalıcı görünen işaret")]
public GameObject starCrownPrefab;
[Tooltip("Kimlik uyanırken pool'dan çıkan kısa particle+text prefabı")]
public GameObject starAwakeningPrefab;
[Tooltip("Kimlik uyanışında bir kez çalınan ses")]
public AudioClip starAwakeningClip;
```

- [ ] **Step 2: 10 projectile attack SO üret**

UnityMCP ile base attack asset'ini duplicate et; GUID'ler yeni olsun, curve/visualPrefab/targetLayer/baseSpeed korunur. Exact Faz 4 v0 değerleri:

| Asset key | Clone source | attackName | Damage | Cooldown | Range | Mana | Slow / duration |
|---|---|---|---:|---:|---:|---:|---|
| `Semruk_Ates` | `Kartal_Ok` | Semrük Ateşi | 34 | 1.30 | 18 | 5 | 0 / 0 |
| `Tulpar_Ruzgar` | `Kartal_Ok` | Tulpar Rüzgârı | 20 | 0.60 | 20 | 3 | 0 / 0 |
| `Bozkurt_Pence` | `Kurt_Isirik` | Bozkurt Pençesi | 7 | 0.20 | 9 | 1 | 0 / 0 |
| `Asena_Dis` | `Kurt_Isirik` | Asena Dişi | 9 | 0.28 | 10 | 1 | 0.25 / 1.5 |
| `Huma_Kut` | `Umay_Nefes` | Hüma Kut Işığı | 18 | 0.70 | 15 | 2 | 0.15 / 1.5 |
| `AkAna_Nefes` | `Umay_Nefes` | Ak Ana Nefesi | 15 | 0.80 | 12 | 2 | 0.40 / 1.5 |
| `Tengri_Yildirim` | `Kartal_Ok` | Tengri Yıldırımı | 42 | 1.10 | 20 | 6 | 0 / 0 |
| `KokBori_Parca` | `Kurt_Isirik` | Kök Böri Parçası | 9 | 0.16 | 10 | 2 | 0 / 0 |
| `Kam_Rituel` | `Umay_Nefes` | Kam Ritüeli | 22 | 0.50 | 14 | 3 | 0.15 / 1.5 |
| `OtukenAna_Toprak` | `Umay_Nefes` | Ötüken Ana Toprağı | 20 | 0.70 | 13 | 3 | 0.40 / 1.5 |

`projectileCount=1`; özel AoE/chain/DoT/frenzy alanı ekleme.

- [ ] **Step 3: 10 yıldız `TowerData` üret (2 rename + 8 create)**

Base totemin `prefab`, `icon`, `towerHeight`, `stackSegmentPrefab`, valid/invalid color değerlerini kopyala. `placementManaCost=0`, `upperModifier` tüm alanları 0, attacks yalnız karşılık gelen SO. Exact data:

| Asset key / display | Base görsel | Attack | HP | Max mana | Aura rate/radius |
|---|---|---|---:|---:|---|
| `Semruk` / Semrük | Kartal | Semruk_Ates | 140 | 260 | 0 / 0 |
| `Tulpar` / Tulpar | Kartal | Tulpar_Ruzgar | 130 | 260 | 0 / 0 |
| `Bozkurt` / Bozkurt | Kurt | Bozkurt_Pence | 120 | 260 | 0 / 0 |
| `Asena` / Asena | Kurt | Asena_Dis | 125 | 260 | 0 / 0 |
| `Huma` / Hüma | Umay | Huma_Kut | 155 | 270 | 2 / 6 |
| `AkAna` / Ak Ana | Umay | AkAna_Nefes | 180 | 280 | 2 / 6 |
| `Tengri` / Tengri | Kartal | Tengri_Yildirim | 160 | 300 | 0 / 0 |
| `KokBori` / Kök Böri | Kurt | KokBori_Parca | 145 | 300 | 0 / 0 |
| `Kam` / Kam | Umay | Kam_Rituel | 175 | 300 | 2 / 6 |
| `OtukenAna` / Ötüken Ana | Umay | OtukenAna_Toprak | 220 | 320 | 2 / 7 |

Önce UnityMCP `manage_asset move/rename` ile `MagmaTower.asset`→`Semruk.asset`, `WaterTower.asset`→`AkAna.asset`; GUID'leri rename öncesi/sonrası readback ile eşitle. Bu iki asset dahil tabloyu yeniden yaz; kalan 8 asset'i oluştur. Böylece `Resources/TowerData` exact 13 kimlik (3 totem + 10 yıldız) olur. Görsel alanları Task 5 prefabları oluşturulana dek null bırak.

- [ ] **Step 4: 10 v2 recipe asset'i üret**

| Recipe key | baseTotem | upperA | upperB | resultTower |
|---|---|---|---|---|
| `Recipe_Semruk` | Kartal | Kartal | null | Semruk |
| `Recipe_Tulpar` | Kartal | Kurt | null | Tulpar |
| `Recipe_Bozkurt` | Kurt | Kurt | null | Bozkurt |
| `Recipe_Asena` | Kurt | Umay | null | Asena |
| `Recipe_Huma` | Umay | Kartal | null | Huma |
| `Recipe_AkAna` | Umay | Umay | null | AkAna |
| `Recipe_Tengri` | Kartal | Kartal | Kartal | Tengri |
| `Recipe_KokBori` | Kurt | Kurt | Kurt | KokBori |
| `Recipe_Kam` | Umay | Kartal | Kurt | Kam |
| `Recipe_OtukenAna` | Umay | Umay | Umay | OtukenAna |

Önce UnityMCP `manage_asset move/rename` ile `Fire_Fire_Magma.asset`→`Recipe_Semruk.asset`, `Fire_Ice_Water.asset`→`Recipe_AkAna.asset`; GUID'leri koru ve v2 alanlarını tablodaki değerlere rewrite et. Kalan 8 recipe'yi yeni oluştur. Raw YAML elle yazma.

- [ ] **Step 5: SampleScene katalog wiring**

UnityMCP/SerializedObject ile:

1. `FusionUnlockManager._allFusionRecipes` dizisine yukarıdaki 10 asset'i **bu sırayla** ata.
2. `_debugUnlockAllRecipes = true` yap.
3. `BuildingManager.availableTowers` listesini exact `[Kartal, Kurt, Umay]` yap; star/legacy entry bırakma.
4. Scene save et. Faz 5 gerçek progression bağlandığında debug flag false yapılacak.

- [ ] **Step 6: Asset readback doğrulaması + self-review**

`execute_code` ile `Resources.LoadAll<TowerFusionData>("FusionData")`: count=10, her biri `IsValid`, unique recipe name=10, unique result name=10. `Resources.LoadAll<TowerData>("TowerData")`: count=13. Her `TowerData` exact attack GUID ve tablo değerlerini assert eden log üret. BuildingManager readback exact `Kartal,Kurt,Umay`. `refresh_unity` + console 0 error. Self-review: `KokBori` en yüksek v0 tek-hedef DPS; özel mekanik eklenmedi; stars hotbar listesine eklenmedi.

- [ ] **Step 7: Commit**

Yalnız Task 3 script/asset/meta/scene dosyalarını stage et:

```powershell
git commit -m "faz4: add ten star identities and v2 fusion recipe catalog"
```

---

### Task 4: `Tower.EffectiveData` entegrasyonu, leftover modifier ve attack rebuild

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerManaAura.cs`
- Modify: `Assets/meuthings/Scripts/Utils/SaveManager.cs`

**Interfaces:**
- Consumes: Task 2 manager APIs, Task 3 star assets.
- Produces: `EffectiveData`, public `RecalculateStack`, preview ve identity-change eventleri.

- [ ] **Step 1: Tower runtime state/property/eventlerini ekle**

```csharp
private TowerData _effectiveData;
private ResolveKind _identityKind;

public TowerData EffectiveData => _effectiveData != null ? _effectiveData : _data;
public ResolveKind IdentityKind => _identityKind;
public bool IsStar => EffectiveData != null && EffectiveData != _data;
public bool HasDormantStarPotential => GetCurrentIdentityPreview().HasDormantStar;

public static event Action<Tower, TowerData, TowerData, bool> OnAnyEffectiveIdentityChanged;
public event Action<Tower, TowerData, TowerData, bool> OnEffectiveIdentityChanged;
```

`MaxHP/MaxMana` içinde `_data` yerine `EffectiveData` kullan.

- [ ] **Step 2: `AddLayer` ve resolver entegrasyonunu yaz**

`AddLayer` bool dönsün; null/limit false, başarılı ekleme true:

```csharp
public bool AddLayer(TowerData cube, bool playFeedback = true)
{
    if (cube == null || !CanAddLayer()) return false;
    _upperLayers.Add(cube);
    RecalculateStack(playFeedback);
    OnStackChanged?.Invoke(this);
    return true;
}
```

`RecalculateStack` algoritması exact sırada:

1. `previousEffective = EffectiveData`, eski max HP/mana'yı kaydet.
2. Manager varsa `ResolveStack(_data, _upperLayers, false)`; yoksa Derived.
3. `effectiveData = Derived ? _data : manager.GetResultTower(result.effectiveKey)`; null result fallback `_data` + warning.
4. `leftoverUpperKeys`i `_upperLayers` içinde duplicate-aware tüket; yalnız bulunan leftover `upperModifier` katkılarını `ModifierMath.Accumulate`e ver.
5. Dört stack çarpanını mevcut Faz 2 matematiğiyle ve evrensel height multiplier ile hesapla.
6. Efektif kimlik değiştiyse `_effectiveData/_identityKind` ata, `ConfigureAttackBehaviours()` çağır, identity componentlerini yenile, current HP/mana'yı yeni max'a clamp et, iki event'i `playFeedback` ile tetikle.
7. Aynı kimlikte yalnız leftover değiştiyse attack behaviour rebuild etme.

Duplicate-aware mapping helper, her leftover key için kullanılmamış ilk aynı-named layer'ı seçsin; `Resources.Load` kullanma.

- [ ] **Step 3: Initialize ve attack rebuild sırasını düzelt**

`Initialize` sırası:

```csharp
_data = data;
_gridPosition = gridPos;
_isPassive = false;
_isDead = false;
_upperLayers.Clear();
ResetUpgradeState();
_effectiveData = null;
_identityKind = ResolveKind.Derived;
RecalculateStack(false); // ilk attack set burada kurulur
_currentHP = MaxHP;
_currentMana = MaxMana;
```

Eski bağımsız `ConfigureAttackBehaviours()` çağrısını sil. `ConfigureAttackBehaviours()` `EffectiveData.attacks` okur. Yeni behaviour'lar listeye eklendikten sonra:

```csharp
for (int i = 0; i < _attackBehaviours.Count; i++)
    for (int j = 0; j < _appliedUpgrades.Count; j++)
        if (_appliedUpgrades[j] != null)
            _attackBehaviours[i].OnTowerUpgraded(_appliedUpgrades[j]);
```

Bu replay upgrade statlarını tekrar hesaplamaz; yalnız yeni behaviour callback'idir.

- [ ] **Step 4: Identity componentleri/aura ve preview**

`ConfigureIdentityComponents()` aura enable kararını `EffectiveData.manaAuraRegenPerSecond/radius` ile verir. `TowerManaAura.Update` içindeki rate/radius okumaları da `_tower.EffectiveData` olur.

```csharp
public TowerIdentityPreview GetCurrentIdentityPreview()
    => FusionUnlockManager.Instance != null
        ? FusionUnlockManager.Instance.PreviewStack(_data, _upperLayers)
        : new TowerIdentityPreview(_data, false, false);

public TowerIdentityPreview PreviewAddLayer(TowerData pendingLayer)
    => FusionUnlockManager.Instance != null
        ? FusionUnlockManager.Instance.PreviewStack(_data, _upperLayers, pendingLayer)
        : new TowerIdentityPreview(_data, false, false);
```

- [ ] **Step 5: Save restore sessizliği**

`SaveManager.LoadBuildingData` kat restore çağrısı `tower.AddLayer(layerType, false)` olur. Efektif kimlik veya recipe adı `TowerSaveData`ya eklenmez.

- [ ] **Step 6: UnityMCP entegrasyon smoke**

Playmode/execute_code:

- `Kartal + Kartal` → `Data.name == Kartal`, `EffectiveData.name == Semruk`, `IsStar=true`.
- `Kartal + {Kartal,Kurt}` tüm açık → `EffectiveData=Semruk`, `IdentityKind=SubPairStar`, leftover Kurt nedeniyle `StackCooldownMultiplier≈0.76923`, damage yalnız height `1.4`.
- `Kartal + {Kartal,Kartal}` → `Tengri`, leftover modifier sıfır, damage height `1.4`.
- Dönüşümden önce verilen synthetic upgrade `HasUpgrade` olarak kalır; attack behaviour count doğru, duplicate behaviour tick listesi yok.
- Kimlik değişiminde mevcut HP/mana artmaz, yalnız max altına clamp olur.

Sonra EditMode 50/50, console 0 error. Self-review: Data taban; EffectiveData save edilmez; base upgrade anahtarı bozulmadı; aura effective asset'ten.

- [ ] **Step 7: Commit**

```powershell
git add Assets/meuthings/Scripts/Building/Tower.cs Assets/meuthings/Scripts/Building/TowerManaAura.cs Assets/meuthings/Scripts/Utils/SaveManager.cs
git commit -m "faz4: resolve tower effective identity and preserve leftover modifiers"
```

---

### Task 5: Crown, uyanış feedback'i, dormant ghost ve tooltip UX

**Files:**
- Create: `Assets/meuthings/Scripts/Building/TowerStarVisual.cs`
- Create: `Assets/meuthings/Scripts/UI/TowerAwakeningFeedback.cs`
- Create: `Assets/meuthings/Scripts/Building/TowerGhostIdentityPreview.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`
- Modify: `Assets/meuthings/Scripts/Building/BuildingManager.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerInteractable.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerUpgradeManager.cs`
- Create: `Assets/meuthings/Prefabs/Towers/Fusion/StarCrown_V0.prefab`
- Create: `Assets/meuthings/Prefabs/UI/TowerAwakeningFeedback.prefab`
- Modify: 10 yıldız `TowerData` asset'i

**Interfaces:**
- Consumes: Task 4 identity events/preview.
- Produces: §10'un crown + VFX + sound + short notification + dormant `?` göstergesi.

- [ ] **Step 1: Kalıcı crown componentini yaz**

`TowerStarVisual` aynı GO'daki Tower'a bağlanır; `OnEffectiveIdentityChanged` ve `OnStackChanged` instance eventlerine `OnEnable`de subscribe, `OnDisable`da unsubscribe. `RefreshCrown()`:

- `tower.IsStar == false` veya `EffectiveData.starCrownPrefab == null`: mevcut crown destroy.
- Prefab değişmediyse instance'ı koru, yalnız konumu güncelle.
- Yeni crown gerekiyorsa tower child olarak instantiate et; `localPosition = Vector3.up * (tower.Data.towerHeight * tower.StackHeight + 0.25f)`.
- Identity event `playFeedback && tower.IsStar` ise `TowerAwakeningFeedback.Spawn(EffectiveData, transform.position)`.

Bu persistent child pooled değildir; stack görselini değiştirmez.

- [ ] **Step 2: Pooled uyanış feedback scriptini yaz**

```csharp
public class TowerAwakeningFeedback : MonoBehaviour, IPoolable
{
    private const float DURATION = 1.6f;
    [SerializeField] private TMPro.TextMeshPro _label;
    private float _endTime;
    private bool _active;

    public static void Spawn(TowerData identity, Vector3 position)
    {
        if (identity == null || identity.starAwakeningPrefab == null || SimpleObjectPool.Instance == null) return;
        GameObject go = SimpleObjectPool.Instance.SpawnFromPool(identity.starAwakeningPrefab,
            position + Vector3.up * 2f, Quaternion.identity);
        TowerAwakeningFeedback feedback = go != null ? go.GetComponent<TowerAwakeningFeedback>() : null;
        if (feedback != null) feedback.Show(identity.towerName, identity.starAwakeningClip);
    }

    public void Show(string displayName, AudioClip clip)
    {
        if (_label != null) _label.text = displayName + " uyandı!";
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
        _endTime = Time.time + DURATION;
        _active = true;
    }

    private void Update()
    {
        if (_active && Time.time >= _endTime && SimpleObjectPool.Instance != null)
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
    }

    public void OnSpawnFromPool() { _active = false; }
    public void OnReturnToPool() { _active = false; }
}
```

Label billboard/fade için aynı componentte camera rotation + alpha uygulanır; particle system pool tarafından temizlenip play edilir.

- [ ] **Step 3: Ghost preview componenti + cache**

`TowerGhostIdentityPreview` runtime bir TextMeshPro child oluşturur ve:

```csharp
public void Show(TowerIdentityPreview preview)
{
    if (preview.IsStar && preview.EffectiveData != null)
        SetText("★ " + preview.EffectiveData.towerName, Color.yellow);
    else if (preview.HasDormantStar)
        SetText("☆ ?", Color.gray);
    else
        Hide();
}
```

`BuildingManager.CreateGhost` ghost'a component ekler. `UpdateGhostPosition` dolu hücrede yalnız `(existingTower, _selectedTower, existingTower.StackHeight)` cache tuple değişince `existingTower.PreviewAddLayer(_selectedTower)` çağırır; boş/geçersiz hücrede Hide. Böylece resolver her frame allocate etmez.

- [ ] **Step 4: Tooltip/prompt UI**

`TowerUpgradeManager.UpdateTowerInfo()` exact satırlar:

```csharp
string baseName = _selectedTower.Data != null ? _selectedTower.Data.towerName : "Unknown";
string effectiveName = _selectedTower.EffectiveData != null ? _selectedTower.EffectiveData.towerName : baseName;
string dormant = _selectedTower.HasDormantStarPotential ? "\nUyanmamış yıldız: ?" : "";
_towerInfoText.text = $"{effectiveName}\nTaban: {baseName} | Kat: {_selectedTower.StackHeight}/3" +
                      $"\nLevel: {_selectedTower.UpgradeLevel}" +
                      $"\nHP: {_selectedTower.CurrentHP:F0}/{_selectedTower.MaxHP:F0}{dormant}";
```

Manager `Tower.OnAnyEffectiveIdentityChanged` eventine OnEnable/OnDisable simetrik bağlanır; değişen tower selected ise `UpdateTowerInfo()`.

`TowerInteractable.PromptText`, yalnız zaten gösterilecek mana/pasif action textinin önüne `EffectiveData.towerName` ve varsa `Uyanmamış yıldız: ?` ekler. `CanInteract` değişmez; full-mana tower diğer interaction'ları bloklamaz.

- [ ] **Step 5: Prefab/asset wiring**

UnityMCP ile:

- `StarCrown_V0.prefab`: collider'sız, altın emissive 8 uçlu `LineRenderer` yıldızı; persistent marker.
- `TowerAwakeningFeedback.prefab`: `TowerAwakeningFeedback`, TextMeshPro label, kısa ParticleSystem; prefab adı clone'da korunur.
- Ortak awakening clip: `Assets/Thirdparty/Vefects/Trails VFX URP/Sounds/WAV/Vefects_SFX_Trail_Cosmos.wav`.
- 10 star TowerData'nın `starCrownPrefab`, `starAwakeningPrefab`, `starAwakeningClip` alanlarını bağla.
- `Tower.Initialize` sonunda `TowerStarVisual` koşullu auto-add et.

- [ ] **Step 6: Runtime UX smoke + self-review**

Playmode:

1. Debug all açıkken Kartal+Kartal crown görünür; stack küpleri aynı kalır.
2. Debug all kapalı, recipe locked: ghost `☆ ?`; upgrade panel `Uyanmamış yıldız: ?`, isim gizli.
3. `UnlockFusion(Recipe_Semruk)`: crown + pooled particle + ses + `Semrük uyandı!`; panel anında yenilenir.
4. Aynı recipe ikinci kez unlock: feedback tekrarlanmaz.
5. Console 0 exception; pool return sonrası feedback inactive.

Self-review: hidden recipe name hiçbir locked preview stringine sızmıyor; TowerInteractable seçim önceliğini değiştirmiyor; static event unsubscribe var.

- [ ] **Step 7: Commit**

```powershell
git commit -m "faz4: add star crown, awakening feedback, and dormant previews"
```

---

### Task 6: Ölü fusion kodu, tam entegrasyon doğrulaması ve roadmap kapanışı

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/BuildingManager.cs`
- Modify: `Assets/meuthings/Scripts/Building/GridSystem.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`

**Interfaces:**
- Consumes: Task 1-5 tüm Faz 4 zinciri.
- Produces: temiz stack-only runtime; Faz 5/6/7/8 için doğrulanmış `EffectiveData` sözleşmesi.

- [ ] **Step 1: Ölü kod çağrı taraması**

Run:

```powershell
rg -n "SpawnTowerWithUpgrades|SpawnTower\(|TrySwapTower|GetAppliedUpgrades" Assets/meuthings/Scripts
```

Expected: yalnız tanımlar. Başka çağrı varsa silme; raporda Important olarak dur ve kullanıcıya taşı.

- [ ] **Step 2: Kanıtlanan ölü metodları sil**

- `BuildingManager.SpawnTower`
- `BuildingManager.SpawnTowerWithUpgrades`
- `GridSystem.TrySwapTower`
- `Tower.GetAppliedUpgrades`

`Tower` içindeki private `_appliedUpgrades` korunur; attack rebuild replay için gereklidir.

- [ ] **Step 3: EditMode final doğrulama**

Run `Shaman.FusionCore.Tests`. Expected **50/50 PASS**, 0 fail/skipped. `read_console`: 0 yeni error.

- [ ] **Step 4: Resolver/retroaktif playmode matrisi**

UnityMCP `execute_code` ile debug-all geçici false ve gerçek recipe asset'leri kullan:

1. **Locked derived:** Kartal+Kartal → EffectiveData Kartal, dormant=true.
2. **Retroactive:** `UnlockFusion(Recipe_Semruk)` → aynı Tower instance/GridCell, Data Kartal, EffectiveData Semruk, feedback bir kez.
3. **Same > cross:** Kartal+{Kartal,Kurt}, Semruk+Tulpar açık → Semruk + leftover Kurt (`cooldown≈0.76923`).
4. **Cross fallback:** yalnız Tulpar açık → Tulpar + leftover Kartal (`damage=1.4*1.15=1.61`, range=1.25).
5. **Full > subpair:** Tengri aç → Kartal+{Kartal,Kartal} Tengri, leftover boş, damage height=1.4.
6. **Upper order:** Kartal/Kurt ve Kurt/Kartal üst sıraları aynı efektif sonucu/modifier'ı verir.
7. **Type upgrade:** `tower.Data` Kartal kaldığı için Kartal type upgrade uygulanır; EffectiveData değişimi upgrade'i silmez/iki kez uygulamaz.
8. **No replacement:** instance ID, GridCell tower referansı ve TowerStackVisual segment child sayısı dönüşüm öncesi/sonrası aynı.

- [ ] **Step 5: Save/load yeniden çözümleme**

Programmatik smoke:

1. Locked stack'in `TowerSaveData` verisini al; yalnız `towerDataName=Kartal`, `layerDataNames=[Kartal]`, recipe/effective alanı olmadığını doğrula.
2. `FusionUnlockManager.LoadSaveData` içine `Recipe_Semruk` içeren data ver.
3. Aynı save datadan yeni tower kurup `AddLayer(layer,false)` çağır; doğrudan Semruk çözülmeli, feedback çıkmamalı.
4. Gerçek `SaveManager.LoadGame` sırasını console instrumentation kullanmadan gözle: manager unlock count bina restore anında hazır; 0 warning/error.

- [ ] **Step 6: Human spot-check listesi**

- Ghost locked star üzerinde `☆ ?`, isim gizli.
- Açık recipe placement'ta `★ Semrük` preview.
- Crown stack tepesinde, küplerle çakışmıyor.
- Retro unlock'ta ses/particle/text bir kez.
- Upgrade panel base + effective + kat gösteriyor.
- 10 yıldız attack temposu/menzili birbirinden seçilebilir; özel Faz 6-8 mekanikleri beklenmez.

- [ ] **Step 7: Roadmap kapanışı**

`fusion-roadmap.md`:

- Faz 4 → `DONE`, `[x]`.
- Omurga #16: ASCII stable key / localized display name.
- Omurga #17: EffectiveData baz HP/mana + clamp/no free refill.
- Omurga #18: recipe catalog/preview/retro tek resolver yolu.
- Durum Günlüğü: commit range, EditMode 50/50, playmode matrisi, bilinen Faz 6-8 özel mekanik defer'ları.
- Faz 5 sıradaki TASLAK olarak kalır.

- [ ] **Step 8: Final self-review + commit**

Self-review:

- `rg "tower1|tower2|TrySwapTower|SpawnTowerWithUpgrades"` gameplay kodunda 0.
- `rg "EffectiveData"` attack/aura/UI tüketicileri beklenen yerlerde.
- Star asset'leri BuildingManager availableTowers/hotbar'a girmemiş.
- Scene değişikliği yalnız recipe catalog/debug alanları.
- Git status'ta kullanıcıya ait `.claude/settings.local.json`, export txt veya ilgisiz asset stage edilmemiş.

```powershell
git add Assets/meuthings/Scripts/Building/BuildingManager.cs Assets/meuthings/Scripts/Building/GridSystem.cs Assets/meuthings/Scripts/Building/Tower.cs docs/superpowers/plans/2026-07-20-fusion-roadmap.md
git commit -m "faz4: verify star resolution flow and close phase"
```

---

## Kabul Kriterleri (Faz Kapanış Gate)

1. §7-§8'in 27 satırı data-driven resolver testlerinde exact; upper order ve lock priority testleri geçer.
2. EditMode toplamı 50/50; compile ve runtime console'da yeni error yok.
3. `Tower.Data` taban kalır; `EffectiveData` yıldız olur; aynı Tower/GridCell/stack segmentleri korunur.
4. Yıldız kendi attack SO ve baseHP/maxMana değerini kullanır; dönüşüm ücretsiz heal/refill vermez.
5. Full recipe tükettiği küp modifier'ını tekrar uygulamaz; subpair yalnız bir leftover modifier uygular; height damage multiplier her durumda vardır.
6. Attack rebuild per-instance/type upgrade durumunu korur ve callback'i yalnız yeni behaviour'a replay eder.
7. Locked recipe sonradan açılınca sahadaki uygun kuleler aynı eventte yükselir; crown + pooled VFX + ses + `X uyandı!` bir kez görünür.
8. Locked potansiyel ghost ve seçim panelinde `?` ile görünür; recipe adı gizlidir.
9. Save'de efektif identity yoktur; fusion unlock bina restore öncesi yüklenir ve kule sessizce yeniden çözülür.
10. `Resources/TowerData` exact 13 asset (3+10), 10 attack SO, 10 valid recipe, hotbar exact 3 totem ve SampleScene catalog wiring readback ile doğrulanır.
11. `BuildingManager` eski spawn/swap fusion yardımcıları ve `GridSystem.TrySwapTower` kanıtlı biçimde silinmiştir.
12. Faz 6-8 özel mekanikleri bu fazda yanlışlıkla uygulanmamıştır.

## Scope Dışı / Sonraki Fazlara Devreden

- Faz 5: 14 progression düğümü, gerçek recipe/height kilitleri; `_debugUnlockAllRecipes` kaldırılır veya false yapılır.
- Faz 6: Semrük/Tulpar/Bozkurt/Asena/Hüma/Tengri/Kök Böri/Kam mekanikleri ve PassiveAoE slow writer birleşimi.
- Faz 7: Ak Ana duvar/DoT/slow/kalkan.
- Faz 8: Ötüken kubbe/route validation/target type.
- Faz 9: final görsel, ikon, localization, balans, ghost/crown polish.

## Execution Handoff

Plan READY olduğunda uygulanacak yöntem kullanıcı tarafından zaten seçildi: **Codex worker task'ı komple yapar (implement + UnityMCP verify + self-review + commit); controller task raporundaki yalnız Important/Critical bulguları kullanıcıya taşır ve faz sonunda tek whole-phase review yapar.**
