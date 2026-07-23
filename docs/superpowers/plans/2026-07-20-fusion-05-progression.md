# Faz 5 — Progression + Kilit Zinciri (14 Düğüm)

> **Durum: READY** — 2026-07-23 tarihinde güncel koda karşı detaylandırıldı.
>
> **For agentic workers:** REQUIRED SUB-SKILL: `superpowers:subagent-driven-development` ile görev görev uygulanır. Adımlar checkbox (`- [ ]`) ile takip edilir.

**Goal:** FUSION_DESIGN §9 kilit zincirini skill tree'ye kurmak — taban totemler tek tek, sonra 2. Kat İzni, 6 adet 2-kat yıldız, 3. Kat İzni, 4 adet 3-kat yıldız — ve Faz 2/4'ten kalan debug kilit bypass'larını gerçek state ile değiştirmek.

**Architecture:** Kilit durumu `Shaman.FusionCore.ProgressionState` adlı saf C# sınıfında yaşar (UnityEngine bağımlılığı yok, EditMode'da test edilir) — Faz 3'ün `SlowTable` ve Faz 4'ün `StackResolver` deseninin aynısı. `FusionUnlockManager` bu state'in MonoBehaviour köprüsü olur: TowerData/TowerFusionData asset referanslarını string anahtara çevirir, save/load yapar, event yayar. `SkillTreeUI` iki yeni düğüm tipini işler; `BuildingManager` ve hotbar kilitli totemi reddeder.

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode testleri (`Shaman.FusionCore.Tests` asmdef), UnityMCP (`refresh_unity` / `read_console` / `run_tests`).

## Global Constraints

- Turkish comments — mevcut stil korunur. Kod içi Türkçe yorumlarda ASCII kullan (mevcut FusionCore dosyaları böyle: "cagirilir", "onizleme").
- Naming: `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` const.
- `Shaman.FusionCore` asmdef'i `"references": []` — **UnityEngine dahil hiçbir şeye referans veremez**. Saf mantık oraya, Unity'ye dokunan her şey `Assembly-CSharp`'a.
- Static event abone edilen her yerde `OnDisable`/`OnDestroy`'da unsubscribe (CLAUDE.md zorunlu deseni).
- `Resources.Load` anahtarı = asset adı. Totem anahtarları: `Kartal`, `Kurt`, `Umay`. Reçete anahtarları: `Recipe_Semruk`, `Recipe_Tulpar`, `Recipe_Bozkurt`, `Recipe_Asena`, `Recipe_Huma`, `Recipe_AkAna`, `Recipe_Tengri`, `Recipe_KokBori`, `Recipe_OtukenAna`, `Recipe_Kam`.
- **Omurga #1**: `Tower._data` (taban kimlik) asla değişmez — bu faz ona dokunmaz.
- **Omurga #6**: efektif kimlik kaydedilmez, yüklemede yeniden çözülür — bu faz save şemasına yalnız *kilit* alanları ekler.
- Her görev sonunda: `refresh_unity` → `read_console` (0 error) → `run_tests` EditMode → commit.

## Kararlar (bu detaylandırmada alındı)

1. **Kartal düğümsüz, kodda default-açık.** `FusionUnlockManager._startingTotem` inspector alanı Kartal'ı gösterir; `ProgressionState` ctor'ı onu açık başlatır. Ağaçta `totem_kartal` düğümü **yok** → toplam 14 düğüm (tasarımdaki sayı birebir tutar). Zincirin kökü `totem_kurt` olur.
2. **MainSkillTree tek seferlik editor seeder ile kurulur** (Task 6). Elle 14 düğüm girmek hataya açık ve tekrarlanamaz.
3. **`_debugUnlockAllRecipes` / `_debugAllowHeight2` / `_debugAllowHeight3` tamamen silinir.** Yerlerini `ProgressionState` alır. Bu, Faz 4 review'ündeki Minor #4'ü (dormant-star önizlemesi ulaşılamaz) kapatır.
4. **Kilit kimliği tek anahtara indirilir.** `_unlockedFusions` (`HashSet<TowerFusionData>`) yerine `ProgressionState` string anahtar tutar; `IsFusionUnlocked(fusion)` → `state.IsRecipeUnlocked(fusion.name)`. Bu, Faz 4 review'ündeki Minor #5'i (iki farklı kilit kimliği) kapatır.

## Mevcut Kod Haritası (keşif sonucu — uygulayıcı bunu bilmiyor)

| Yer | Bugünkü durum |
|---|---|
| `FusionUnlockManager.cs:21,29-30` | `_debugUnlockAllRecipes = true`, `_debugAllowHeight2/3 = true` — her şey açık |
| `FusionUnlockManager.cs:23` | `_unlockedFusions` = `HashSet<TowerFusionData>` (asset referansı) |
| `FusionUnlockManager.cs:84-98` | `GetUnlockedRecipeKeys()` debug flag'e göre ya hepsini ya `_unlockedFusions`'ı döner |
| `FusionUnlockManager.cs:33-39` | `IsStackHeightUnlocked(int)` — **imza korunacak**, `BuildingManager.cs:553` bunu çağırıyor |
| `FusionUnlockSaveData.cs:9` | yalnız `unlockedFusionNames` |
| `TowerSkillTreeData.cs:7-11` | `SkillNodeType { TowerUpgrade, FusionUnlock }` |
| `SkillTreeUI.cs:221-229` | `OnNodeClicked` switch — 2 dal |
| `SkillTreeUI.cs:323-367` | `GetNodeState` — satın alınmışlık manager'lardan **türetiliyor** (panel yeniden açılınca doğru kalsın diye). Yeni tipler de aynı deseni izlemeli |
| `SkillTreeUI.cs:235-277` | `TryPayNodeCost(node)` ortak maliyet metodu — **yeniden kullan, kopyalama** |
| `BuildingManager.cs:232` | `StartBuilding(TowerData)` — tüm seçim yolları (hotkey, `OnBuildPressed`, `SelectTower`) buradan geçer → tek guard noktası |
| `BuildingManager.cs:21,64` | `availableTowers` listesi + `AvailableTowers` property (hotbar bunu okur) |
| `TowerHotbarSlotUI.cs:58-64` | `SetAffordable(bool)` grey overlay'i sürer; `TowerHotbarUI.cs:106-113` her mana değişiminde çağırır → kilit görseli ayrı bayrak istiyor, yoksa ezilir |
| `TowerHotbarSlotUI.cs` | **Button/onClick YOK** — hotbar salt görsel, seçim 1/2/3 hotkey'leriyle. "Tıklanamaz" maddesi konusuz |
| `SkillTreeEditorWindow.cs:173` | düğüm rengi `type == FusionUnlock ? COLOR_FUSION : COLOR_UPGRADE` (ikili) |
| `SkillTreeEditorWindow.cs:467-480` | tip bazlı alan çizimi |
| `Assets/Resources/MainSkillTree.asset` | **tamamen boş — hiç düğüm yok**. Ezme riski yok |

## Dosya Yapısı

| Dosya | Sorumluluk |
|---|---|
| `Assets/meuthings/Scripts/FusionCore/ProgressionState.cs` | **Yeni.** Saf kilit durumu: totemler, kat izinleri, reçeteler. Tek sorumluluk: "ne açık?" |
| `Assets/meuthings/Tests/EditMode/ProgressionStateTests.cs` | **Yeni.** ProgressionState davranış testleri |
| `Assets/meuthings/Scripts/Building/TowerSkillTreeData.cs` | Node tipi + alanları genişler |
| `Assets/meuthings/Scripts/Editor/SkillTreeEditorWindow.cs` | Yeni tiplerin çizimi/renkleri |
| `Assets/meuthings/Scripts/Building/FusionUnlockSaveData.cs` | Kilit save şeması genişler |
| `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs` | ProgressionState köprüsü; debug flag'ler gider |
| `Assets/meuthings/Scripts/Building/TowerFusionData.cs` | Ölü `MatchesStack()` silinir |
| `Assets/meuthings/Scripts/Building/BuildingManager.cs` | Kilitli totem seçilemez |
| `Assets/meuthings/Scripts/UI/TowerHotbarSlotUI.cs` | Kilit görseli (affordable'dan bağımsız) |
| `Assets/meuthings/Scripts/UI/TowerHotbarUI.cs` | Kilit state'i dinle + uygula |
| `Assets/meuthings/Scripts/UI/SkillTreeUI.cs` | 2 yeni düğüm tipi işleyicisi + durum türetme |
| `Assets/meuthings/Scripts/Editor/MainSkillTreeSeeder.cs` | **Yeni.** 14 düğümü idempotent kuran menü komutu |

---

## Task 1: ProgressionState (saf mantık + testler)

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/ProgressionState.cs`
- Test: `Assets/meuthings/Tests/EditMode/ProgressionStateTests.cs`

**Interfaces:**
- Consumes: yok (saf sınıf, sıfırdan)
- Produces: `Shaman.FusionCore.ProgressionState` — Task 3 bunu sarar.
  ```csharp
  ProgressionState(string startingTotemKey)
  bool IsTotemUnlocked(string totemKey)
  bool UnlockTotem(string totemKey)          // yeni açıldıysa true
  bool IsRecipeUnlocked(string recipeKey)
  bool UnlockRecipe(string recipeKey)        // yeni açıldıysa true
  bool IsStackHeightUnlocked(int height)     // 1 => her zaman true
  bool UnlockStackHeight(int height)         // yalnız 2 veya 3
  IReadOnlyCollection<string> UnlockedTotems { get; }
  IReadOnlyCollection<string> UnlockedRecipes { get; }
  bool IsHeight2Unlocked { get; }
  bool IsHeight3Unlocked { get; }
  void Reset()
  void LoadFrom(IEnumerable<string> totemKeys, IEnumerable<string> recipeKeys, bool height2, bool height3)
  ```

- [ ] **Step 1: Testi yaz (RED)**

`Assets/meuthings/Tests/EditMode/ProgressionStateTests.cs`:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class ProgressionStateTests
{
    private static ProgressionState New() => new ProgressionState("Kartal");

    [Test]
    public void Yeni_BaslangicTotemiAcik()
    {
        Assert.IsTrue(New().IsTotemUnlocked("Kartal"));
    }

    [Test]
    public void Yeni_DigerTotemlerKilitli()
    {
        ProgressionState state = New();
        Assert.IsFalse(state.IsTotemUnlocked("Kurt"));
        Assert.IsFalse(state.IsTotemUnlocked("Umay"));
    }

    [Test]
    public void Yeni_BaslangicTotemiYoksaHicbiriAcikDegil()
    {
        var state = new ProgressionState(null);
        Assert.IsFalse(state.IsTotemUnlocked("Kartal"));
        Assert.AreEqual(0, state.UnlockedTotems.Count);
    }

    [Test]
    public void Yeni_Kat1Acik_Kat2ve3Kilitli()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.IsStackHeightUnlocked(1));
        Assert.IsFalse(state.IsStackHeightUnlocked(2));
        Assert.IsFalse(state.IsStackHeightUnlocked(3));
    }

    [Test]
    public void IsStackHeightUnlocked_UcUstuHerZamanKapali()
    {
        ProgressionState state = New();
        state.UnlockStackHeight(2);
        state.UnlockStackHeight(3);
        Assert.IsFalse(state.IsStackHeightUnlocked(4));
        Assert.IsTrue(state.IsStackHeightUnlocked(0));
    }

    [Test]
    public void UnlockTotem_IlkCagriTrue_IkinciCagriFalse()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.UnlockTotem("Kurt"));
        Assert.IsFalse(state.UnlockTotem("Kurt"));
        Assert.IsTrue(state.IsTotemUnlocked("Kurt"));
    }

    [Test]
    public void UnlockTotem_BaslangicTotemiIcinFalse()
    {
        Assert.IsFalse(New().UnlockTotem("Kartal"));
    }

    [Test]
    public void UnlockTotem_BosAnahtarFalse()
    {
        ProgressionState state = New();
        Assert.IsFalse(state.UnlockTotem(null));
        Assert.IsFalse(state.UnlockTotem(""));
        Assert.IsFalse(state.IsTotemUnlocked(null));
    }

    [Test]
    public void UnlockRecipe_IlkCagriTrue_IkinciCagriFalse()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.UnlockRecipe("Recipe_Semruk"));
        Assert.IsFalse(state.UnlockRecipe("Recipe_Semruk"));
        Assert.IsTrue(state.IsRecipeUnlocked("Recipe_Semruk"));
    }

    [Test]
    public void IsRecipeUnlocked_AcilmamisRecete_False()
    {
        Assert.IsFalse(New().IsRecipeUnlocked("Recipe_Tengri"));
    }

    [Test]
    public void UnlockStackHeight_IkiVeUc_Calisir()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.UnlockStackHeight(2));
        Assert.IsTrue(state.IsStackHeightUnlocked(2));
        Assert.IsTrue(state.UnlockStackHeight(3));
        Assert.IsTrue(state.IsStackHeightUnlocked(3));
    }

    [Test]
    public void UnlockStackHeight_TekrarCagriFalse()
    {
        ProgressionState state = New();
        state.UnlockStackHeight(2);
        Assert.IsFalse(state.UnlockStackHeight(2));
    }

    [Test]
    public void UnlockStackHeight_GecersizYukseklikFalse()
    {
        ProgressionState state = New();
        Assert.IsFalse(state.UnlockStackHeight(1));
        Assert.IsFalse(state.UnlockStackHeight(4));
        Assert.IsFalse(state.UnlockStackHeight(0));
    }

    [Test]
    public void Reset_BaslangicDisiniTemizler()
    {
        ProgressionState state = New();
        state.UnlockTotem("Kurt");
        state.UnlockRecipe("Recipe_Semruk");
        state.UnlockStackHeight(2);

        state.Reset();

        Assert.IsTrue(state.IsTotemUnlocked("Kartal"));
        Assert.IsFalse(state.IsTotemUnlocked("Kurt"));
        Assert.IsFalse(state.IsRecipeUnlocked("Recipe_Semruk"));
        Assert.IsFalse(state.IsStackHeightUnlocked(2));
    }

    [Test]
    public void LoadFrom_OncekiDurumuEzer()
    {
        ProgressionState state = New();
        state.UnlockTotem("Kurt");
        state.UnlockRecipe("Recipe_Semruk");

        state.LoadFrom(new List<string> { "Umay" },
                       new List<string> { "Recipe_AkAna" }, true, false);

        Assert.IsFalse(state.IsTotemUnlocked("Kurt"));
        Assert.IsFalse(state.IsRecipeUnlocked("Recipe_Semruk"));
        Assert.IsTrue(state.IsTotemUnlocked("Umay"));
        Assert.IsTrue(state.IsRecipeUnlocked("Recipe_AkAna"));
        Assert.IsTrue(state.IsStackHeightUnlocked(2));
        Assert.IsFalse(state.IsStackHeightUnlocked(3));
    }

    [Test]
    public void LoadFrom_BaslangicTotemiHepKorunur()
    {
        ProgressionState state = New();
        state.LoadFrom(new List<string> { "Kurt" }, null, false, false);
        Assert.IsTrue(state.IsTotemUnlocked("Kartal"));
        Assert.IsTrue(state.IsTotemUnlocked("Kurt"));
    }

    [Test]
    public void LoadFrom_NullListelerGuvenli()
    {
        ProgressionState state = New();
        Assert.DoesNotThrow(() => state.LoadFrom(null, null, false, false));
        Assert.IsTrue(state.IsTotemUnlocked("Kartal"));
    }
}
```

- [ ] **Step 2: Testin başarısız olduğunu doğrula (RED)**

UnityMCP: `refresh_unity` (compile=request) → `read_console`.
Beklenen: `CS0246: The type or namespace name 'ProgressionState' could not be found`.

- [ ] **Step 3: ProgressionState'i yaz (GREEN)**

`Assets/meuthings/Scripts/FusionCore/ProgressionState.cs`:

```csharp
using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Progression kilit durumu: acik taban totemler, kat izinleri, acik yildiz receteleri.
    /// Saf mantik — UnityEngine bagimliligi YOK, EditMode'da test edilir.
    /// Tum kimlikler string anahtar (asset adi); cevirme isi FusionUnlockManager'da.
    /// </summary>
    public class ProgressionState
    {
        private readonly HashSet<string> _totems = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _recipes = new HashSet<string>(StringComparer.Ordinal);
        private readonly string _startingTotemKey;
        private bool _height2;
        private bool _height3;

        public ProgressionState(string startingTotemKey)
        {
            _startingTotemKey = string.IsNullOrEmpty(startingTotemKey) ? null : startingTotemKey;
            Reset();
        }

        public IReadOnlyCollection<string> UnlockedTotems => _totems;
        public IReadOnlyCollection<string> UnlockedRecipes => _recipes;
        public bool IsHeight2Unlocked => _height2;
        public bool IsHeight3Unlocked => _height3;

        /// <summary>Baslangic totemi disindaki her sey kilitli hale doner.</summary>
        public void Reset()
        {
            _totems.Clear();
            _recipes.Clear();
            _height2 = false;
            _height3 = false;
            if (_startingTotemKey != null) _totems.Add(_startingTotemKey);
        }

        public bool IsTotemUnlocked(string totemKey)
            => !string.IsNullOrEmpty(totemKey) && _totems.Contains(totemKey);

        /// <summary>Yeni acildiysa true; zaten acikken false — cift odeme korumasi.</summary>
        public bool UnlockTotem(string totemKey)
            => !string.IsNullOrEmpty(totemKey) && _totems.Add(totemKey);

        public bool IsRecipeUnlocked(string recipeKey)
            => !string.IsNullOrEmpty(recipeKey) && _recipes.Contains(recipeKey);

        /// <summary>Yeni acildiysa true; zaten acikken false — cift odeme korumasi.</summary>
        public bool UnlockRecipe(string recipeKey)
            => !string.IsNullOrEmpty(recipeKey) && _recipes.Add(recipeKey);

        /// <summary>1. kat her zaman acik; 2 ve 3 izne bagli; 3'un ustu yok (§2 stack limiti).</summary>
        public bool IsStackHeightUnlocked(int height)
        {
            if (height <= 1) return true;
            if (height == 2) return _height2;
            if (height == 3) return _height3;
            return false;
        }

        /// <summary>Yalniz 2 ve 3 acilabilir. Yeni acildiysa true.</summary>
        public bool UnlockStackHeight(int height)
        {
            if (height == 2)
            {
                if (_height2) return false;
                _height2 = true;
                return true;
            }

            if (height == 3)
            {
                if (_height3) return false;
                _height3 = true;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Kayittan yukle. Once Reset cagirilir — baslangic totemi her zaman acik kalir,
        /// eski kayitta o totem listelenmemis olsa bile.
        /// </summary>
        public void LoadFrom(IEnumerable<string> totemKeys, IEnumerable<string> recipeKeys,
            bool height2Unlocked, bool height3Unlocked)
        {
            Reset();

            if (totemKeys != null)
                foreach (string key in totemKeys) UnlockTotem(key);

            if (recipeKeys != null)
                foreach (string key in recipeKeys) UnlockRecipe(key);

            _height2 = height2Unlocked;
            _height3 = height3Unlocked;
        }
    }
}
```

- [ ] **Step 4: Testlerin geçtiğini doğrula (GREEN)**

UnityMCP: `refresh_unity` → `read_console` (0 error) → `run_tests` mode=EditMode assembly_names=`["Shaman.FusionCore.Tests"]`.
Beklenen: **67/67 PASS** (mevcut 50 + yeni 17), 0 failed.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/ProgressionState.cs \
        Assets/meuthings/Scripts/FusionCore/ProgressionState.cs.meta \
        Assets/meuthings/Tests/EditMode/ProgressionStateTests.cs \
        Assets/meuthings/Tests/EditMode/ProgressionStateTests.cs.meta
git commit -m "faz5: add ProgressionState pure lock model with EditMode tests"
```

---

## Task 2: Düğüm tipleri + editor window desteği

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerSkillTreeData.cs:7-11` (enum), `:28-33` (alanlar)
- Modify: `Assets/meuthings/Scripts/Editor/SkillTreeEditorWindow.cs:32-33` (renkler), `:173` (çizim), `:467-480` (alan çizimi)

**Interfaces:**
- Consumes: yok
- Produces: `SkillNodeType.TowerUnlock`, `SkillNodeType.StackPermission`, `SkillTreeNode.targetUnlockTower` (`TowerData`), `SkillTreeNode.stackPermissionHeight` (`int`) — Task 5 ve Task 6 bunları kullanır.

- [ ] **Step 1: Enum'a iki tip ekle**

`TowerSkillTreeData.cs`, mevcut enum'u değiştir:

```csharp
/// <summary>
/// Yetenek agaci node tipi.
/// </summary>
public enum SkillNodeType
{
    TowerUpgrade,
    FusionUnlock,
    TowerUnlock,       // taban totem acma (Faz 5)
    StackPermission    // 2. / 3. kat izni (Faz 5)
}
```

> Enum'a **sona** ekle — mevcut asset'lerde serialize edilmiş int değerleri kaymasın.

- [ ] **Step 2: Node alanlarını ekle**

`TowerSkillTreeData.cs` içinde, `[Header("Hedef (FusionUnlock tipi için)")] public TowerFusionData fusionData;` satırının **hemen altına**:

```csharp
    [Header("Hedef (TowerUnlock tipi için)")]
    [Tooltip("Acilacak taban totem — Kartal baslangicta acik oldugu icin agacta yer almaz")]
    public TowerData targetUnlockTower;

    [Header("Hedef (StackPermission tipi için)")]
    [Tooltip("Acilacak kat yuksekligi: 2 veya 3")]
    [Range(2, 3)] public int stackPermissionHeight = 2;
```

- [ ] **Step 3: Editor window renklerini ekle**

`SkillTreeEditorWindow.cs`, `COLOR_FUSION` tanımının altına:

```csharp
    private static readonly Color COLOR_TOWER_UNLOCK = new Color(0.4f, 0.8f, 0.45f, 1f);
    private static readonly Color COLOR_STACK_PERMISSION = new Color(0.75f, 0.4f, 0.85f, 1f);
```

- [ ] **Step 4: Düğüm çizimini dört tipe çıkar**

`SkillTreeEditorWindow.cs:173`, tek satırlık ternary'yi değiştir:

```csharp
            Color nodeColor = GetNodeColor(node.type);
            EditorGUI.DrawRect(nodeRect, nodeColor);
```

Ve sınıfa yardımcı metodu ekle (`DrawBorder` metodunun yanına):

```csharp
    private static Color GetNodeColor(SkillNodeType type)
    {
        switch (type)
        {
            case SkillNodeType.FusionUnlock:    return COLOR_FUSION;
            case SkillNodeType.TowerUnlock:     return COLOR_TOWER_UNLOCK;
            case SkillNodeType.StackPermission: return COLOR_STACK_PERMISSION;
            default:                            return COLOR_UPGRADE;
        }
    }
```

- [ ] **Step 5: Alan çizimine iki dal ekle**

`SkillTreeEditorWindow.cs`, mevcut `else if (node.type == SkillNodeType.FusionUnlock) { ... }` bloğunun **sonrasına**:

```csharp
        else if (node.type == SkillNodeType.TowerUnlock)
        {
            node.targetUnlockTower = (TowerData)EditorGUILayout.ObjectField(
                "Acilacak Totem", node.targetUnlockTower, typeof(TowerData), false);
        }
        else if (node.type == SkillNodeType.StackPermission)
        {
            node.stackPermissionHeight = EditorGUILayout.IntSlider(
                "Kat Yuksekligi", node.stackPermissionHeight, 2, 3);
        }
```

- [ ] **Step 6: Derlemeyi doğrula**

UnityMCP: `refresh_unity` (compile=request) → `read_console` types=`["error"]`.
Beklenen: 0 error. `run_tests` EditMode → 67/67 PASS (değişmemiş olmalı).

Ek manuel kontrol: Unity'de skill tree editor penceresini aç, yeni bir düğüm ekle, tipini `TowerUnlock` yap — "Acilacak Totem" alanı görünmeli; `StackPermission` yap — 2-3 slider'ı görünmeli.

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Scripts/Building/TowerSkillTreeData.cs \
        Assets/meuthings/Scripts/Editor/SkillTreeEditorWindow.cs
git commit -m "faz5: add TowerUnlock and StackPermission node types"
```

---

## Task 3: FusionUnlockManager — gerçek kilit state'i

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockSaveData.cs`
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerFusionData.cs` (ölü `MatchesStack` silinir)

**Interfaces:**
- Consumes: `Shaman.FusionCore.ProgressionState` (Task 1)
- Produces — Task 4 ve Task 5 bunları çağırır:
  ```csharp
  bool IsTotemUnlocked(TowerData totem)
  void UnlockTotem(TowerData totem)
  void UnlockStackHeight(int height)
  bool IsStackHeightUnlocked(int height)                 // İMZA DEĞİŞMİYOR
  bool IsFusionUnlocked(TowerFusionData fusion)          // İMZA DEĞİŞMİYOR
  static event Action<TowerData> OnTotemUnlocked
  static event Action<int> OnStackPermissionUnlocked
  ```

- [ ] **Step 1: Save şemasını genişlet**

`FusionUnlockSaveData.cs` içeriğini şu hale getir (mevcut `unlockedFusionNames` alanı **korunur** — eski kayıtlar okunabilsin):

```csharp
using System.Collections.Generic;

/// <summary>
/// Fusion / progression kilit kayit verisi.
/// </summary>
[System.Serializable]
public class FusionUnlockSaveData
{
    public List<string> unlockedFusionNames = new List<string>();
    public List<string> unlockedTotemNames = new List<string>();
    public bool stackHeight2Unlocked;
    public bool stackHeight3Unlocked;
}
```

- [ ] **Step 2: FusionUnlockManager'ı ProgressionState'e geçir**

`FusionUnlockManager.cs` — aşağıdaki değişiklikleri uygula.

**2a.** Event bloğunun altına iki yeni static event ekle:

```csharp
    /// <summary>
    /// Taban totem acildiginda tetiklenir.
    /// UYARI: Static event — OnDisable/OnDestroy'da unsubscribe yapin!
    /// </summary>
    public static event Action<TowerData> OnTotemUnlocked;

    /// <summary>
    /// Kat izni acildiginda tetiklenir (2 veya 3).
    /// UYARI: Static event — OnDisable/OnDestroy'da unsubscribe yapin!
    /// </summary>
    public static event Action<int> OnStackPermissionUnlocked;
```

**2b.** Alanları değiştir.

**SİLİNECEKLER:** `_debugUnlockAllRecipes`, `_unlockedFusions`, `_debugAllowHeight2`, `_debugAllowHeight3`, `AllFusionRecipes` property'si ve "Kat İzinleri — Faz 5'te..." header bloğu.

**KALACAKLAR (dokunma):** `_allFusionRecipes` (inspector katalog listesi — 10 reçete asset'i burada bağlı, silinirse katalog boşalır), `GetAllRecipeKeys()` (dormant-star önizlemesi `ResolveStack(includeLocked: true)` üzerinden bunu kullanır).

Alan bloğu şu hale gelir:

```csharp
    [Header("Yildiz Recete Katalogu")]
    [SerializeField] private List<TowerFusionData> _allFusionRecipes = new();

    [Header("Baslangic")]
    [Tooltip("Oyun basinda acik gelen taban totem (Kartal)")]
    [SerializeField] private TowerData _startingTotem;

    private readonly List<RecipeDef> _recipeDefinitions = new();
    private readonly Dictionary<string, TowerData> _resultByKey = new();
    private readonly Dictionary<string, TowerFusionData> _recipeByKey = new();
    private ProgressionState _progression;
```

**2c.** `Awake` içinde, `RebuildCatalog()` çağrısının **önüne**:

```csharp
        _progression = new ProgressionState(_startingTotem != null ? _startingTotem.name : null);
```

**2d.** `RebuildCatalog()` içinde `_recipeByKey`'i de doldur. `_recipeDefinitions.Clear();` satırının yanına `_recipeByKey.Clear();`, ve katalog ekleme satırlarının yanına `_recipeByKey.Add(recipe.name, recipe);`.

**2e.** `IsStackHeightUnlocked` gövdesini değiştir (imza aynı):

```csharp
    /// <summary>Verilen stack yuksekligine cikma izni acik mi?</summary>
    public bool IsStackHeightUnlocked(int height)
        => _progression != null && _progression.IsStackHeightUnlocked(height);
```

**2f.** `GetUnlockedRecipeKeys()` gövdesini değiştir:

```csharp
    public HashSet<string> GetUnlockedRecipeKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (_progression == null) return keys;

        foreach (string key in _progression.UnlockedRecipes)
            if (_recipeByKey.ContainsKey(key)) keys.Add(key);

        return keys;
    }
```

**2g.** `UnlockFusion` ve `IsFusionUnlocked` gövdelerini değiştir:

```csharp
    /// <summary>Fusion kilidini ac ve mevcut kuleleri yeniden cozumle.</summary>
    public void UnlockFusion(TowerFusionData fusion)
    {
        if (fusion == null || _progression == null) return;
        if (!_progression.UnlockRecipe(fusion.name)) return;

        OnFusionUnlocked?.Invoke(fusion);
        ResolveAllPlacedTowers(true);

#if UNITY_EDITOR
        Debug.Log($"Fusion acildi: {fusion.name} -> {fusion.resultTower?.towerName}");
#endif
    }

    public bool IsFusionUnlocked(TowerFusionData fusion)
        => fusion != null && _progression != null && _progression.IsRecipeUnlocked(fusion.name);
```

**2h.** Totem ve kat izni API'sini ekle (`IsFusionUnlocked`'ın altına):

```csharp
    public bool IsTotemUnlocked(TowerData totem)
        => totem != null && _progression != null && _progression.IsTotemUnlocked(totem.name);

    /// <summary>Taban totem kilidini ac. Maliyet CAGIRANIN sorumlulugu (SkillTreeUI oder).</summary>
    public void UnlockTotem(TowerData totem)
    {
        if (totem == null || _progression == null) return;
        if (!_progression.UnlockTotem(totem.name)) return;

        OnTotemUnlocked?.Invoke(totem);

#if UNITY_EDITOR
        Debug.Log($"Totem acildi: {totem.towerName}");
#endif
    }

    /// <summary>Kat iznini ac (2 veya 3). Maliyet CAGIRANIN sorumlulugu.</summary>
    public void UnlockStackHeight(int height)
    {
        if (_progression == null) return;
        if (!_progression.UnlockStackHeight(height)) return;

        OnStackPermissionUnlocked?.Invoke(height);

#if UNITY_EDITOR
        Debug.Log($"Kat izni acildi: {height}");
#endif
    }
```

**2i.** `GetSaveData` / `LoadSaveData` gövdelerini değiştir:

```csharp
    public FusionUnlockSaveData GetSaveData()
    {
        var data = new FusionUnlockSaveData();
        if (_progression == null) return data;

        foreach (string key in _progression.UnlockedRecipes) data.unlockedFusionNames.Add(key);
        foreach (string key in _progression.UnlockedTotems) data.unlockedTotemNames.Add(key);
        data.stackHeight2Unlocked = _progression.IsHeight2Unlocked;
        data.stackHeight3Unlocked = _progression.IsHeight3Unlocked;

        return data;
    }

    public void LoadSaveData(FusionUnlockSaveData data)
    {
        if (_progression == null) return;

        if (data == null)
        {
            _progression.Reset();
        }
        else
        {
            _progression.LoadFrom(data.unlockedTotemNames, data.unlockedFusionNames,
                data.stackHeight2Unlocked, data.stackHeight3Unlocked);
        }

        ResolveAllPlacedTowers(false);
    }
```

**2j.** Dosya başına `using Shaman.FusionCore;` zaten var (`RecipeDef` için) — doğrula, yoksa ekle.

- [ ] **Step 3: Ölü kodu sil**

`TowerFusionData.cs` içinden `MatchesStack` metodunu **tamamen sil** (çağıranı yok — Faz 4 review Minor #3) ve artık gereksizse `using System.Collections.Generic;` satırını da kaldır.

- [ ] **Step 4: Derleme + test doğrula**

UnityMCP: `refresh_unity` → `read_console` types=`["error"]` → 0 error.
`run_tests` EditMode → **67/67 PASS**.

> **Bu adımda oyun bilinçli olarak "kırık" görünür:** artık hiçbir reçete ve kat izni açık değil, çünkü onları açacak düğümler Task 6'da kuruluyor. Kule yerleştirme çalışır, kat ekleme reddedilir. Bu beklenen ara durum.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/Building/FusionUnlockManager.cs \
        Assets/meuthings/Scripts/Building/FusionUnlockSaveData.cs \
        Assets/meuthings/Scripts/Building/TowerFusionData.cs
git commit -m "faz5: replace debug unlock flags with real ProgressionState"
```

---

## Task 4: Kilitli totem seçilemez (BuildingManager + hotbar)

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/BuildingManager.cs:169-186` (`OnBuildPressed`), `:232-254` (`StartBuilding`)
- Modify: `Assets/meuthings/Scripts/UI/TowerHotbarSlotUI.cs`
- Modify: `Assets/meuthings/Scripts/UI/TowerHotbarUI.cs`

**Interfaces:**
- Consumes: `FusionUnlockManager.IsTotemUnlocked(TowerData)`, `FusionUnlockManager.OnTotemUnlocked` (Task 3)
- Produces: `TowerHotbarSlotUI.SetLocked(bool)`

- [ ] **Step 1: StartBuilding'e kilit guard'ı ekle**

`BuildingManager.cs`, `StartBuilding` içindeki `if (tower == null || tower.prefab == null)` bloğunun **hemen altına**:

```csharp
        // Kilitli totem secilemez — tum secim yollari (hotkey, OnBuildPressed,
        // SelectTower, UI) buradan gectigi icin tek guard yeterli.
        if (FusionUnlockManager.Instance != null &&
            !FusionUnlockManager.Instance.IsTotemUnlocked(tower))
        {
#if UNITY_EDITOR
            Debug.Log($"Totem henuz kilitli: {tower.towerName}");
#endif
            return;
        }
```

- [ ] **Step 2: OnBuildPressed kilitli index'te takılmasın**

`BuildingManager.cs`, `OnBuildPressed` içindeki `else if (availableTowers.Count > 0)` dalını değiştir:

```csharp
        else if (availableTowers.Count > 0)
        {
            int index = FindUnlockedTowerIndex(_currentTowerIndex);
            if (index >= 0)
            {
                _currentTowerIndex = index;
                StartBuilding(availableTowers[index]);
            }
        }
```

Ve sınıfa yardımcı metodu ekle (`SelectTower` metodunun altına):

```csharp
    /// <summary>
    /// startIndex'ten baslayarak dairesel tarayip ilk acik totemin index'ini dondurur.
    /// Hicbiri acik degilse -1.
    /// </summary>
    private int FindUnlockedTowerIndex(int startIndex)
    {
        if (availableTowers.Count == 0) return -1;
        if (FusionUnlockManager.Instance == null) return startIndex;

        for (int step = 0; step < availableTowers.Count; step++)
        {
            int index = (startIndex + step) % availableTowers.Count;
            if (FusionUnlockManager.Instance.IsTotemUnlocked(availableTowers[index]))
                return index;
        }

        return -1;
    }
```

- [ ] **Step 3: Slot'a kilit görseli ekle**

`TowerHotbarSlotUI.cs` — `_data` alanının yanına `private bool _locked;` ekle, `Bind` sonuna `SetLocked(false);` ekle ve iki metodu şu hale getir:

```csharp
    public void SetAffordable(bool affordable)
    {
        _affordable = affordable;
        ApplyOverlay();
    }

    /// <summary>
    /// Totem skill tree'de henuz acilmadi. Kilit gorseli affordable'dan BAGIMSIZ
    /// tutulur, yoksa her mana degisiminde gelen SetAffordable cagrisi kilidi ezer.
    /// </summary>
    public void SetLocked(bool locked)
    {
        _locked = locked;
        if (_costText != null)
            _costText.text = locked
                ? "?"
                : (_data != null ? Mathf.CeilToInt(_data.placementManaCost).ToString() : "-");
        ApplyOverlay();
    }

    private void ApplyOverlay()
    {
        if (_greyedOverlay == null) return;
        var c = _greyedOverlay.color;
        c.a = _locked ? _lockedOverlayAlpha
            : (_affordable ? _affordableOverlayAlpha : _unaffordableOverlayAlpha);
        _greyedOverlay.color = c;
    }
```

`_affordable` alanını da ekle ve "Greyed Look" header'ına yeni alanı ekle:

```csharp
    [SerializeField, Range(0f, 1f)] private float _lockedOverlayAlpha = 0.85f;
```

```csharp
    private bool _affordable = true;
```

- [ ] **Step 4: Hotbar kilit state'ini dinlesin**

`TowerHotbarUI.cs`:

`Start()` içinde, `BuildSlots();` çağrısının altına:

```csharp
        FusionUnlockManager.OnTotemUnlocked += HandleTotemUnlocked;
```

`Start()` sonundaki "İlk sync" bloğuna ekle:

```csharp
        RefreshLockStates();
```

`OnDestroy()` başına (CLAUDE.md static event kuralı):

```csharp
        FusionUnlockManager.OnTotemUnlocked -= HandleTotemUnlocked;
```

Ve iki metot ekle:

```csharp
    private void HandleTotemUnlocked(TowerData totem)
    {
        RefreshLockStates();
    }

    private void RefreshLockStates()
    {
        if (FusionUnlockManager.Instance == null) return;

        for (int i = 0; i < _slots.Count; i++)
        {
            TowerData data = _slots[i].Data;
            if (data == null) continue;
            _slots[i].SetLocked(!FusionUnlockManager.Instance.IsTotemUnlocked(data));
        }
    }
```

- [ ] **Step 5: Derleme doğrula**

UnityMCP: `refresh_unity` → `read_console` types=`["error"]` → 0 error. `run_tests` EditMode → 67/67 PASS.

- [ ] **Step 6: Playmode duman testi**

Playmode'a gir. Beklenen:
- Hotbar'da **Kartal normal**, Kurt ve Umay koyu gri, maliyet yerine `?`.
- `2` ve `3` tuşları hiçbir şey yapmaz (konsolda "Totem henuz kilitli" logu).
- `1` ile Kartal seçilir, yerleştirilir.
- Dolu hücreye ikinci küp koymaya çalış → ghost kırmızı, yerleşmez (kat izni yok).

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Scripts/Building/BuildingManager.cs \
        Assets/meuthings/Scripts/UI/TowerHotbarUI.cs \
        Assets/meuthings/Scripts/UI/TowerHotbarSlotUI.cs
git commit -m "faz5: block locked totems in build flow and hotbar"
```

---

## Task 5: SkillTreeUI — iki yeni düğüm tipi

**Files:**
- Modify: `Assets/meuthings/Scripts/UI/SkillTreeUI.cs:221-229` (switch), `:307-318` civarı (yeni handler'lar), `:342-350` (durum türetme)

**Interfaces:**
- Consumes: `SkillNodeType.TowerUnlock` / `.StackPermission`, `SkillTreeNode.targetUnlockTower` / `.stackPermissionHeight` (Task 2); `FusionUnlockManager.IsTotemUnlocked` / `UnlockTotem` / `IsStackHeightUnlocked` / `UnlockStackHeight` (Task 3); mevcut `TryPayNodeCost(node)`
- Produces: yok (uç nokta)

- [ ] **Step 1: Switch'e iki dal ekle**

`SkillTreeUI.cs`, `OnNodeClicked` switch'ini genişlet:

```csharp
        switch (node.type)
        {
            case SkillNodeType.TowerUpgrade:
                HandleTowerUpgradeNode(node);
                break;
            case SkillNodeType.FusionUnlock:
                HandleFusionUnlockNode(node);
                break;
            case SkillNodeType.TowerUnlock:
                HandleTowerUnlockNode(node);
                break;
            case SkillNodeType.StackPermission:
                HandleStackPermissionNode(node);
                break;
        }
```

- [ ] **Step 2: İki handler ekle**

`HandleFusionUnlockNode` metodunun **altına** (maliyet akışı için mevcut `TryPayNodeCost` yeniden kullanılıyor — kopyalama):

```csharp
    private void HandleTowerUnlockNode(SkillTreeNode node)
    {
        if (FusionUnlockManager.Instance == null) return;
        if (node.targetUnlockTower == null) return;

        // Zaten acilmis mi? (cift tiklama korumasi — bedava isaretle, odeme alma)
        if (FusionUnlockManager.Instance.IsTotemUnlocked(node.targetUnlockTower))
        {
            _purchasedNodeIds.Add(node.nodeId);
            RefreshNodeStates();
            return;
        }

        if (!TryPayNodeCost(node))
        {
            RefreshNodeStates();
            return;
        }

        FusionUnlockManager.Instance.UnlockTotem(node.targetUnlockTower);
        _purchasedNodeIds.Add(node.nodeId);
        RefreshNodeStates();
    }

    private void HandleStackPermissionNode(SkillTreeNode node)
    {
        if (FusionUnlockManager.Instance == null) return;

        int height = node.stackPermissionHeight;
        if (height < 2 || height > 3) return;

        if (FusionUnlockManager.Instance.IsStackHeightUnlocked(height))
        {
            _purchasedNodeIds.Add(node.nodeId);
            RefreshNodeStates();
            return;
        }

        if (!TryPayNodeCost(node))
        {
            RefreshNodeStates();
            return;
        }

        FusionUnlockManager.Instance.UnlockStackHeight(height);
        _purchasedNodeIds.Add(node.nodeId);
        RefreshNodeStates();
    }
```

- [ ] **Step 3: Durum türetmeyi genişlet**

`GetNodeState` içinde, mevcut FusionUnlock kontrolünün **altına** (panel kapatılıp açılınca düğümler "açılmamış" görünmesin — `_purchasedNodeIds` runtime HashSet, save'lenmiyor):

```csharp
        // TowerUnlock tipi icin
        if (node.type == SkillNodeType.TowerUnlock &&
            FusionUnlockManager.Instance != null &&
            node.targetUnlockTower != null &&
            FusionUnlockManager.Instance.IsTotemUnlocked(node.targetUnlockTower))
        {
            _purchasedNodeIds.Add(node.nodeId);
            return NodeState.Purchased;
        }

        // StackPermission tipi icin
        if (node.type == SkillNodeType.StackPermission &&
            FusionUnlockManager.Instance != null &&
            FusionUnlockManager.Instance.IsStackHeightUnlocked(node.stackPermissionHeight))
        {
            _purchasedNodeIds.Add(node.nodeId);
            return NodeState.Purchased;
        }
```

- [ ] **Step 4: Derleme doğrula**

UnityMCP: `refresh_unity` → `read_console` types=`["error"]` → 0 error. `run_tests` EditMode → 67/67 PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/UI/SkillTreeUI.cs
git commit -m "faz5: handle TowerUnlock and StackPermission nodes in skill tree UI"
```

---

## Task 6: 14 düğümü kur + uçtan uca doğrula + fazı kapat

**Files:**
- Create: `Assets/meuthings/Scripts/Editor/MainSkillTreeSeeder.cs`
- Modify: `Assets/Resources/MainSkillTree.asset` (seeder üretir)
- Modify: sahnedeki `FusionUnlockManager` GameObject'i — `_startingTotem` = `Kartal.asset`
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` (Durum Çizelgesi + Durum Günlüğü)

**Interfaces:**
- Consumes: Task 1-5'in tamamı
- Produces: yok (faz kapanışı)

- [ ] **Step 1: Seeder'ı yaz**

`Assets/meuthings/Scripts/Editor/MainSkillTreeSeeder.cs`:

```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// FUSION_DESIGN §9 kilit zincirini MainSkillTree.asset icine kurar.
/// Idempotent — her calistirmada 14 dugumu bastan yazar.
/// Kartal agacta YOKTUR: FusionUnlockManager._startingTotem ile baslangicta aciktir.
/// </summary>
public static class MainSkillTreeSeeder
{
    private const string TREE_PATH = "Assets/Resources/MainSkillTree.asset";
    private const string TOWER_DIR = "Assets/Resources/TowerData";
    private const string FUSION_DIR = "Assets/Resources/FusionData";

    private const float COL = 220f;
    private const float ROW = 170f;

    [MenuItem("Shaman/Fusion/Seed MainSkillTree (Faz 5)")]
    public static void Seed()
    {
        var tree = AssetDatabase.LoadAssetAtPath<TowerSkillTreeData>(TREE_PATH);
        if (tree == null)
        {
            Debug.LogError($"MainSkillTree bulunamadi: {TREE_PATH}");
            return;
        }

        var nodes = new List<SkillTreeNode>();

        // --- Satir 0: taban totemler (Kartal baslangicta acik, dugumu yok) ---
        nodes.Add(TotemNode("totem_kurt", "Kurt", "Kurt", 60, 0,
            new Vector2(-COL * 0.5f, 0f)));
        nodes.Add(TotemNode("totem_umay", "Umay", "Umay", 120, 0,
            new Vector2(COL * 0.5f, 0f), "totem_kurt"));

        // --- Satir 1: 2. kat izni ---
        nodes.Add(PermissionNode("izin_kat2", "2. Kat Izni", 2, 200, 1,
            new Vector2(0f, ROW), "totem_kurt", "totem_umay"));

        // --- Satir 2: 2 kat yildizlari (6) ---
        string[] tier2Ids    = { "yildiz_semruk", "yildiz_tulpar", "yildiz_bozkurt",
                                 "yildiz_asena", "yildiz_huma", "yildiz_akana" };
        string[] tier2Names  = { "Semruk", "Tulpar", "Bozkurt", "Asena", "Huma", "Ak Ana" };
        string[] tier2Recipe = { "Recipe_Semruk", "Recipe_Tulpar", "Recipe_Bozkurt",
                                 "Recipe_Asena", "Recipe_Huma", "Recipe_AkAna" };

        for (int i = 0; i < tier2Ids.Length; i++)
        {
            float x = (i - (tier2Ids.Length - 1) * 0.5f) * COL;
            nodes.Add(FusionNode(tier2Ids[i], tier2Names[i], tier2Recipe[i], 300, 1,
                new Vector2(x, ROW * 2f), "izin_kat2"));
        }

        // --- Satir 3: 3. kat izni ---
        nodes.Add(PermissionNode("izin_kat3", "3. Kat Izni", 3, 600, 3,
            new Vector2(0f, ROW * 3f), "izin_kat2"));

        // --- Satir 4: 3 kat yildizlari (4) — hat devamliligi onkosullari (§9) ---
        nodes.Add(FusionNode("yildiz_tengri", "Tengri", "Recipe_Tengri", 900, 4,
            new Vector2(-COL * 1.5f, ROW * 4f), "izin_kat3", "yildiz_semruk"));
        nodes.Add(FusionNode("yildiz_kokbori", "Kok Bori", "Recipe_KokBori", 900, 4,
            new Vector2(-COL * 0.5f, ROW * 4f), "izin_kat3", "yildiz_bozkurt"));
        nodes.Add(FusionNode("yildiz_otuken", "Otuken Ana", "Recipe_OtukenAna", 900, 4,
            new Vector2(COL * 0.5f, ROW * 4f), "izin_kat3", "yildiz_akana"));
        // Kam ISTISNASI (§9): yalnizca 3. Kat Izni ister, hat onkosulu YOK
        nodes.Add(FusionNode("yildiz_kam", "Kam", "Recipe_Kam", 900, 4,
            new Vector2(COL * 1.5f, ROW * 4f), "izin_kat3"));

        tree.nodes = nodes;
        EditorUtility.SetDirty(tree);
        AssetDatabase.SaveAssets();

        Debug.Log($"MainSkillTree kuruldu: {nodes.Count} dugum.");
    }

    private static SkillTreeNode TotemNode(string id, string displayName, string towerAsset,
        int gold, int soul, Vector2 pos, params string[] prereqs)
    {
        var node = BaseNode(id, displayName, gold, soul, pos, prereqs);
        node.type = SkillNodeType.TowerUnlock;
        node.targetUnlockTower =
            AssetDatabase.LoadAssetAtPath<TowerData>($"{TOWER_DIR}/{towerAsset}.asset");
        if (node.targetUnlockTower == null)
            Debug.LogError($"TowerData bulunamadi: {towerAsset}");
        node.description = $"{displayName} totemini insa edilebilir yapar.";
        return node;
    }

    private static SkillTreeNode PermissionNode(string id, string displayName, int height,
        int gold, int soul, Vector2 pos, params string[] prereqs)
    {
        var node = BaseNode(id, displayName, gold, soul, pos, prereqs);
        node.type = SkillNodeType.StackPermission;
        node.stackPermissionHeight = height;
        node.description = $"Totem yiginini {height}. kata cikarmaya izin verir.";
        return node;
    }

    private static SkillTreeNode FusionNode(string id, string displayName, string recipeAsset,
        int gold, int soul, Vector2 pos, params string[] prereqs)
    {
        var node = BaseNode(id, displayName, gold, soul, pos, prereqs);
        node.type = SkillNodeType.FusionUnlock;
        node.fusionData =
            AssetDatabase.LoadAssetAtPath<TowerFusionData>($"{FUSION_DIR}/{recipeAsset}.asset");
        if (node.fusionData == null)
            Debug.LogError($"TowerFusionData bulunamadi: {recipeAsset}");
        node.description = $"{displayName} yildiz kimligini uyandirir.";
        return node;
    }

    private static SkillTreeNode BaseNode(string id, string displayName,
        int gold, int soul, Vector2 pos, string[] prereqs)
    {
        return new SkillTreeNode
        {
            nodeId = id,
            displayName = displayName,
            goldCost = gold,
            soulCost = soul,
            uiPosition = pos,
            prerequisiteNodeIds = new List<string>(prereqs ?? new string[0])
        };
    }
}
```

> Maliyetler **placeholder** — FUSION_DESIGN §9 sayı vermiyor, Faz 9 balans taramasında ayarlanacak.

- [ ] **Step 2: Seeder'ı çalıştır ve sonucu doğrula**

Unity menüsü: **Shaman → Fusion → Seed MainSkillTree (Faz 5)**.
Beklenen konsol: `MainSkillTree kuruldu: 14 dugum.` ve **hiç `bulunamadi` hatası olmaması**.

Doğrula:
```bash
grep -c "nodeId:" Assets/Resources/MainSkillTree.asset
```
Beklenen çıktı: `14`

- [ ] **Step 3: FusionUnlockManager'ın başlangıç totemini ata**

Sahnede `FusionUnlockManager` GameObject'ini seç, inspector'da **Baslangic → Starting Totem** alanına `Assets/Resources/TowerData/Kartal.asset` sürükle. Sahneyi kaydet.

Doğrula (UnityMCP `execute_code`, `using` direktifi kullanma — CodeDom metot gövdesi bekler):
```csharp
var mgr = UnityEngine.Object.FindFirstObjectByType<FusionUnlockManager>();
UnityEngine.Debug.Log(mgr != null
    ? "startingTotem atandi mi: " + (mgr.IsTotemUnlocked(
        UnityEngine.Resources.Load<TowerData>("TowerData/Kartal")))
    : "FusionUnlockManager bulunamadi");
```
> Bu kontrol playmode'da çalıştırılmalı (`_progression` `Awake`'de kuruluyor).

- [ ] **Step 4: Uçtan uca ilerleme turu (playmode)**

Sıfır kayıtla başla. Sırayla doğrula:

| # | Adım | Beklenen |
|---|---|---|
| 1 | Hotbar'a bak | Kartal normal; Kurt/Umay koyu gri + `?` |
| 2 | Skill tree'yi aç | 14 düğüm görünür; yalnız `totem_kurt` **Available** (yeşil kutu), gerisi Locked |
| 3 | `yildiz_semruk`'a tıkla | Hiçbir şey olmaz (önkoşul yok) |
| 4 | `totem_kurt` al | Hotbar'da Kurt anında normale döner; `2` tuşu çalışır |
| 5 | `totem_umay` al | Umay açılır; `izin_kat2` Available olur |
| 6 | 2 adet Kartal'ı yan yana koy, birine ikinci Kartal koymaya çalış | Ghost kırmızı, yerleşmez |
| 7 | `izin_kat2` al | Aynı yerleştirme artık çalışır → stack 2 olur, **türetilmiş** kalır (Semrük kilitli), taç yok |
| 8 | Ghost'u tekrar o kulenin üstüne getir | `☆ ?` uyanmamış yıldız etiketi görünür (Faz 4 review Minor #4 artık kapalı) |
| 9 | `yildiz_semruk` al | Sahadaki stack **retroaktif** Semrük'e döner: taç belirir, "Semruk uyandi!" feedback'i çıkar |
| 10 | `yildiz_tengri`'ye bak | Locked (`izin_kat3` yok) |
| 11 | `izin_kat3` al | `yildiz_kam` Available olur; `yildiz_tengri` de Available (semruk zaten alındı) |
| 12 | `yildiz_kokbori`'ye bak | Locked (`yildiz_bozkurt` alınmadı) — hat devamlılığı çalışıyor |
| 13 | Kaydet → oyunu kapat → yükle | Totem kilitleri, kat izinleri, reçete kilitleri korunur; skill tree paneli yeniden açılınca alınmış düğümler **Purchased** görünür; sahadaki Semrük Semrük kalır |

- [ ] **Step 5: Konsolu ve testleri son kez doğrula**

UnityMCP: `read_console` types=`["error","warning"]` → yalnız bilinen Unity "Persistent allocation" gürültüsü.
`run_tests` EditMode → **67/67 PASS**.

- [ ] **Step 6: Roadmap'i güncelle**

`docs/superpowers/plans/2026-07-20-fusion-roadmap.md`:
- Durum Çizelgesi: **Faz 5 → DONE**
- Durum Günlüğü'ne satır ekle: `2026-XX-XX — Faz 5 tamamlandi: ProgressionState + 14 dugumluk kilit zinciri; debug unlock flag'leri kaldirildi (Faz 4 review Minor #4 ve #5 kapandi).`
- Omurga Kararları'na **#16** ekle:
  > **#16 (Faz 5)** — Tum progression kilitleri tek kaynakta: `Shaman.FusionCore.ProgressionState`. Totem / kat izni / recete kilidi **string anahtar** (asset adi) ile tutulur, asset referansi ile DEGIL. Yeni bir kilit turu eklenecekse ProgressionState'e alan + `FusionUnlockSaveData`'ya alan + `LoadFrom` parametresi eklenir; MonoBehaviour tarafinda ikinci bir kilit seti TUTULMAZ.

- [ ] **Step 7: Commit**

```bash
git add Assets/meuthings/Scripts/Editor/MainSkillTreeSeeder.cs \
        Assets/meuthings/Scripts/Editor/MainSkillTreeSeeder.cs.meta \
        Assets/Resources/MainSkillTree.asset \
        Assets/Scenes/SampleScene.unity \
        docs/superpowers/plans/2026-07-20-fusion-roadmap.md
git commit -m "faz5: seed 14-node unlock chain and close phase"
```

---

## Kabul Kriterleri

1. Zincir §9 sırasıyla ilerliyor; önkoşulsuz yıldız düğümü açılamıyor; **Kam yalnız `izin_kat3` istiyor** (hat önkoşulu yok).
2. Kilitli totem hotbar'da koyu gri + `?`; 1/2/3 hotkey'i onu seçmiyor; açılınca anında kullanılabilir.
3. Kat izni yokken dolu hücre ghost'u kırmızı (`IsStackHeightUnlocked` imzası değişmediği için `BuildingManager` yolu otomatik çalışır).
4. Save→Load: totem kilitleri, kat izinleri, reçete kilitleri eksiksiz dönüyor; panel yeniden açılınca düğüm durumları doğru türetiliyor.
5. `_debugUnlockAllRecipes` / `_debugAllowHeight2` / `_debugAllowHeight3` kodda **yok**.
6. EditMode 67/67 PASS, konsol 0 error.

## Riskler ve Bilinen Sınırlar

- **Pacing (§9, bilinçli risk):** `izin_kat2` üç totemin de alınmasını istiyor — ilk yıldız uzakta kalabilir. Alternatif "2 taban yeter"e düşürmek; playtest kararı, Faz 9'a bırakılıyor.
- **Maliyetler placeholder** — Faz 9 balans taramasında ayarlanacak. Faz 5 kabulü maliyet değerlerine bakmaz.
- **MCP playmode zaman donması** (roadmap Bilinen Riskler): MCP üzerinden playmode'da `Time.time` ilerlemiyor. Task 6 Step 4 tablosu **elle** oynanarak doğrulanmalı, MCP ile değil.
- **`Tower.HasDormantStarPotential` cache'i** (`785faf4`): önizleme `RecalculateStack` ile invalidate oluyor; `UnlockFusion` → `ResolveAllPlacedTowers` zinciri bunu tetikliyor. **Ama `UnlockTotem` ve `UnlockStackHeight` tetiklemiyor** — gerek de yok, çünkü ikisi de `PreviewStack` sonucunu değiştirmiyor (yalnız açık *reçete* kümesi etkiliyor). Bu faz o zinciri bozacak bir değişiklik yaparsa cache invalidation gözden geçirilmeli.
- **`OnFusionUnlocked` hâlâ abonesiz** (Faz 4 review Minor #3) — bu faz da tüketici eklemiyor. Faz 9 UI/UX işinde ya kullanılır ya silinir.
