# Faz 2 — Stack Çekirdeği Implementation Plan

> **Durum: READY**
> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dolu hücreye küp yerleştirmek "swap+destroy fusion" yerine "kat ekleme" olsun: 3 kata kadar totem stack'i, üst küp modifier'ları (toplamsal + cap), kat hasar/maliyet çarpanları, fiziksel küp görselleri ve katman listesinin kayıt/yüklemesi.

**Architecture:** Saf modifier matematiği yeni `Shaman.FusionCore` asmdef'inde (EditMode testli). `Tower` üst katman listesi + stack çarpan cache'i tutar (upgrade çarpanlarından ayrı — Omurga #5); `TowerAttackBehaviour.GetEffective*` iki çarpan setini de uygular. `BuildingManager.PlaceTower`'ın dolu-hücre dalı komple değişir: fusion swap silinir, `existingTower.AddLayer(_selectedTower)` gelir. Efektif kimlik bu fazda HEP taban (türetilmiş kimlikler); yıldız çözümlemesi Faz 4.

**Tech Stack:** Unity 6000.3, C#, Unity Test Framework (EditMode, NUnit), UnityMCP (`run_tests`, `read_console`, `execute_code`).

## Global Constraints

- Omurga Kararları #1-#8 (roadmap) aynen geçerli: `_data` = taban, stack çarpanları upgrade'den ayrı, cap'ler tüketim noktasında, kayıt `layerDataNames`, maliyet = küp maliyeti × kat çarpanı (Umay indirimi YOK), kat MaxHP/MaxMana değiştirmez.
- Placeholder balans (§4, §5, §11): hasar ×1.2 (2 kat) / ×1.4 (3 kat); maliyet ×1.5 / ×2; cap'ler +%60 hız, %60 slow, %30 mana indirimi.
- Naming: `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` const; Türkçe yorumlar.
- Pooled obje YOK bu fazda (kuleler zaten `Instantiate`; segment görselleri kule GO'suna parent'lı `Instantiate` — kule ile yaşar/ölür).
- Her task sonunda: `read_console` compile temiz + ilgili testler geçiyor + commit.

---

### Task 1: FusionCore asmdef + ModifierMath + EditMode testleri

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/Shaman.FusionCore.asmdef`
- Create: `Assets/meuthings/Scripts/FusionCore/ModifierMath.cs`
- Create: `Assets/meuthings/Tests/EditMode/Shaman.FusionCore.Tests.asmdef`
- Test: `Assets/meuthings/Tests/EditMode/ModifierMathTests.cs`

**Interfaces:**
- Produces (sonraki task'lar ve Faz 4'ün kullanacağı):
  - `struct Shaman.FusionCore.ModifierContribution { float damageBonus, rangeBonus, attackSpeedBonus, slowBonus, slowDuration, manaCostReduction }` (Serializable — TowerData alanı olacak)
  - `struct Shaman.FusionCore.ResolvedModifiers` (aynı alanlar, ham toplam)
  - `static class Shaman.FusionCore.ModifierMath`: `Accumulate(IReadOnlyList<ModifierContribution>)`, `DamageMultiplier(ResolvedModifiers, float heightMultiplier)`, `CooldownMultiplier(ResolvedModifiers)`, `RangeMultiplier(ResolvedModifiers)`, `ManaCostMultiplier(ResolvedModifiers)`, `EffectiveSlow(float baseSlow, ResolvedModifiers)`; const cap'ler.

- [ ] **Step 1: asmdef dosyalarını oluştur**

`Assets/meuthings/Scripts/FusionCore/Shaman.FusionCore.asmdef`:
```json
{
    "name": "Shaman.FusionCore",
    "rootNamespace": "Shaman.FusionCore",
    "references": [],
    "autoReferenced": true,
    "noEngineReferences": false
}
```

`Assets/meuthings/Tests/EditMode/Shaman.FusionCore.Tests.asmdef`:
```json
{
    "name": "Shaman.FusionCore.Tests",
    "rootNamespace": "Shaman.FusionCore.Tests",
    "references": [
        "Shaman.FusionCore",
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner"
    ],
    "includePlatforms": ["Editor"],
    "precompiledReferences": ["nunit.framework.dll"],
    "overrideReferences": true,
    "defineConstraints": ["UNITY_INCLUDE_TESTS"],
    "autoReferenced": false
}
```

Not: `com.unity.test-framework` paketi Unity 6'da varsayılan gelir; yoksa UnityMCP `manage_packages` ile ekle. Uyarı: mevcut gameplay kodu Assembly-CSharp'ta — Assembly-CSharp custom asmdef'leri otomatik referansladığı için `Tower` vb. `Shaman.FusionCore` tiplerini görebilir; tersi mümkün değildir (FusionCore, Assembly-CSharp tiplerine ASLA referans veremez — saf kalmasının garantisi).

- [ ] **Step 2: Başarısız testleri yaz**

`Assets/meuthings/Tests/EditMode/ModifierMathTests.cs`:
```csharp
using NUnit.Framework;
using System.Collections.Generic;
using Shaman.FusionCore;

public class ModifierMathTests
{
    // Kartal küpü: +%15 hasar, +%25 menzil (FUSION_DESIGN §6)
    private static ModifierContribution Kartal() => new ModifierContribution
    { damageBonus = 0.15f, rangeBonus = 0.25f };

    // Kurt küpü: +%30 saldırı hızı
    private static ModifierContribution Kurt() => new ModifierContribution
    { attackSpeedBonus = 0.30f };

    // Umay küpü: %25 slow (1.5sn), -%15 saldırı mana maliyeti
    private static ModifierContribution Umay() => new ModifierContribution
    { slowBonus = 0.25f, slowDuration = 1.5f, manaCostReduction = 0.15f };

    [Test]
    public void Accumulate_IkiKartal_HasarVeMenzilToplanir()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kartal(), Kartal() });
        Assert.AreEqual(0.30f, r.damageBonus, 1e-5f);   // §5: 2× Kartal = +%30 hasar
        Assert.AreEqual(0.50f, r.rangeBonus, 1e-5f);    // +%50 menzil
    }

    [Test]
    public void Accumulate_BosListe_SifirDoner()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution>());
        Assert.AreEqual(0f, r.damageBonus);
        Assert.AreEqual(0f, r.attackSpeedBonus);
    }

    [Test]
    public void Accumulate_SlowSuresi_MaksimumAlinir()
    {
        var uzun = new ModifierContribution { slowBonus = 0.1f, slowDuration = 2.5f };
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Umay(), uzun });
        Assert.AreEqual(0.35f, r.slowBonus, 1e-5f);     // ham toplam (cap'siz)
        Assert.AreEqual(2.5f, r.slowDuration, 1e-5f);
    }

    [Test]
    public void CooldownMultiplier_SaldiriHiziCapPlusYuzdeAltmis()
    {
        // 3× Kurt teorik +%90 ama cap +%60 → çarpan 1/1.6
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kurt(), Kurt(), Kurt() });
        Assert.AreEqual(1f / 1.6f, ModifierMath.CooldownMultiplier(r), 1e-5f);
    }

    [Test]
    public void EffectiveSlow_CapYuzdeAltmis()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Umay(), Umay() });
        // taban %15 + %50 küp = %65 → cap %60 (§5 örneği: %15+%25=%40 cap altı)
        Assert.AreEqual(0.60f, ModifierMath.EffectiveSlow(0.15f, r), 1e-5f);
        var tek = ModifierMath.Accumulate(new List<ModifierContribution> { Umay() });
        Assert.AreEqual(0.40f, ModifierMath.EffectiveSlow(0.15f, tek), 1e-5f);
    }

    [Test]
    public void ManaCostMultiplier_CapYuzdeOtuz()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Umay(), Umay(), Umay() });
        // -%45 teorik → cap -%30 → çarpan 0.70
        Assert.AreEqual(0.70f, ModifierMath.ManaCostMultiplier(r), 1e-5f);
    }

    [Test]
    public void DamageMultiplier_KatCarpaniIleBirlesir()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kartal(), Kartal() });
        // 3 katlı stack (×1.4) + %30 bonus → 1.4 × 1.30 = 1.82
        Assert.AreEqual(1.82f, ModifierMath.DamageMultiplier(r, 1.4f), 1e-5f);
    }

    [Test]
    public void RangeMultiplier_YuzdeArtis()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kartal() });
        Assert.AreEqual(1.25f, ModifierMath.RangeMultiplier(r), 1e-5f);
    }
}
```

- [ ] **Step 3: Testlerin derlenemediğini/başarısız olduğunu doğrula**

UnityMCP `run_tests` (mode: EditMode, filter: `ModifierMathTests`). Beklenen: compile hatası (`ModifierMath` yok) — kırmızı durum teyit edildi.

- [ ] **Step 4: ModifierMath'i yaz**

`Assets/meuthings/Scripts/FusionCore/ModifierMath.cs`:
```csharp
using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Tek bir üst küpün stack'e kattığı modifier değerleri (FUSION_DESIGN §6).
    /// TowerData üzerinde serialize edilir; oranlar 0.15 = +%15 biçimindedir.
    /// </summary>
    [Serializable]
    public struct ModifierContribution
    {
        public float damageBonus;
        public float rangeBonus;
        public float attackSpeedBonus;
        public float slowBonus;
        public float slowDuration;
        public float manaCostReduction;
    }

    /// <summary>
    /// Üst küp katkılarının HAM toplamı. Cap'ler burada değil,
    /// tüketim noktasındaki çarpan fonksiyonlarında uygulanır (Omurga #4).
    /// </summary>
    public struct ResolvedModifiers
    {
        public float damageBonus;
        public float rangeBonus;
        public float attackSpeedBonus;
        public float slowBonus;
        public float slowDuration;
        public float manaCostReduction;
    }

    /// <summary>
    /// Modifier birleşim matematiği (FUSION_DESIGN §5).
    /// Toplamsal birleşim: final = baz × (1 + Σbonus). Saf mantık — Unity bağımlılığı yok.
    /// </summary>
    public static class ModifierMath
    {
        // Placeholder cap'ler (§5) — playtest ile ayarlanır
        public const float ATTACK_SPEED_CAP = 0.60f;
        public const float SLOW_CAP = 0.60f;
        public const float MANA_REDUCTION_CAP = 0.30f;

        /// <summary>Katkıları toplar; slow süresi max alınır, cap uygulanmaz.</summary>
        public static ResolvedModifiers Accumulate(IReadOnlyList<ModifierContribution> contributions)
        {
            var r = new ResolvedModifiers();
            if (contributions == null) return r;

            for (int i = 0; i < contributions.Count; i++)
            {
                var c = contributions[i];
                r.damageBonus += c.damageBonus;
                r.rangeBonus += c.rangeBonus;
                r.attackSpeedBonus += c.attackSpeedBonus;
                r.slowBonus += c.slowBonus;
                r.manaCostReduction += c.manaCostReduction;
                if (c.slowDuration > r.slowDuration) r.slowDuration = c.slowDuration;
            }
            return r;
        }

        /// <summary>Kat çarpanı × (1 + hasar bonusu). heightMultiplier: FusionBalance'tan gelir.</summary>
        public static float DamageMultiplier(ResolvedModifiers m, float heightMultiplier)
            => heightMultiplier * (1f + m.damageBonus);

        /// <summary>Saldırı hızı bonusu cap'lenir; cooldown çarpanı = 1 / (1 + hız).</summary>
        public static float CooldownMultiplier(ResolvedModifiers m)
            => 1f / (1f + Math.Min(m.attackSpeedBonus, ATTACK_SPEED_CAP));

        public static float RangeMultiplier(ResolvedModifiers m)
            => 1f + m.rangeBonus;

        /// <summary>Mana indirimi cap'lenir; maliyet çarpanı = 1 - indirim.</summary>
        public static float ManaCostMultiplier(ResolvedModifiers m)
            => 1f - Math.Min(m.manaCostReduction, MANA_REDUCTION_CAP);

        /// <summary>Taban slow + küp slow toplamı, tek noktada cap'lenir (§5).</summary>
        public static float EffectiveSlow(float baseSlow, ResolvedModifiers m)
            => Math.Min(baseSlow + m.slowBonus, SLOW_CAP);
    }
}
```

- [ ] **Step 5: Testleri koş — hepsi yeşil**

`run_tests` (EditMode, `ModifierMathTests`). Beklenen: 8/8 PASS. `read_console` temiz.

- [ ] **Step 6: Commit**

```powershell
git add Assets/meuthings/Scripts/FusionCore Assets/meuthings/Tests
git commit -m "faz2: FusionCore asmdef + ModifierMath (toplamsal birlesim, cap'ler) + EditMode testleri"
```

### Task 2: FusionBalance sabitleri + TowerData stack alanları

**Files:**
- Create: `Assets/meuthings/Scripts/Building/FusionBalance.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`

**Interfaces:**
- Produces:
  - `static class FusionBalance`: `DamageHeightMultiplier(int stackHeight)`, `LayerCostMultiplier(int resultingHeight)` + const'lar
  - `TowerData.upperModifier` (`ModifierContribution`), `TowerData.stackSegmentPrefab` (`GameObject`)

- [ ] **Step 1: FusionBalance'ı yaz**

`Assets/meuthings/Scripts/Building/FusionBalance.cs`:
```csharp
/// <summary>
/// Totem stack balans placeholder'ları (FUSION_DESIGN §4, §11).
/// TÜM sayılar playtest ile ayarlanacak — Faz 9 balans passı bu dosyadan tarar.
/// </summary>
public static class FusionBalance
{
    public const float HEIGHT2_DAMAGE_MULT = 1.2f;
    public const float HEIGHT3_DAMAGE_MULT = 1.4f;
    public const float HEIGHT2_COST_MULT = 1.5f;
    public const float HEIGHT3_COST_MULT = 2.0f;

    /// <summary>Kat hasar çarpanı — kimlikten bağımsız, stack yüksekliğine göre (§4).</summary>
    public static float DamageHeightMultiplier(int stackHeight)
    {
        if (stackHeight >= 3) return HEIGHT3_DAMAGE_MULT;
        if (stackHeight == 2) return HEIGHT2_DAMAGE_MULT;
        return 1f;
    }

    /// <summary>Kat ekleme maliyet çarpanı — oluşacak yeni yüksekliğe göre (§11).</summary>
    public static float LayerCostMultiplier(int resultingHeight)
    {
        if (resultingHeight >= 3) return HEIGHT3_COST_MULT;
        if (resultingHeight == 2) return HEIGHT2_COST_MULT;
        return 1f;
    }
}
```

- [ ] **Step 2: TowerData'ya stack alanlarını ekle**

`TowerData.cs`'te `[Header("Kule Boyutu")]` bloğunun üstüne ekle:
```csharp
    [Header("Totem Stack — Üst Küp Modifier'ı (FUSION_DESIGN §6)")]
    [Tooltip("Bu küp 2./3. kat olarak eklendiğinde stack'e kattığı modifier")]
    public Shaman.FusionCore.ModifierContribution upperModifier;

    [Tooltip("Kat görseli — collider'sız küp prefabı; stack'te üst katlar bununla çizilir")]
    public GameObject stackSegmentPrefab;
```

- [ ] **Step 3: Totem asset'lerine modifier değerlerini gir**

`manage_scriptable_object` (veya inspector) ile §6 değerleri:
- `Kartal`: `upperModifier.damageBonus = 0.15`, `upperModifier.rangeBonus = 0.25`
- `Kurt`: `upperModifier.attackSpeedBonus = 0.30`
- `Umay`: `upperModifier.slowBonus = 0.25`, `upperModifier.slowDuration = 1.5`, `upperModifier.manaCostReduction = 0.15`
- Üçüne de `stackSegmentPrefab`: kulenin kendi görsel küpü için elde mevcut bir prefab yoksa geçici olarak `prefab` alanındaki kule prefabının görsel kökünden türetilmiş basit bir prefab ata (yoksa: `GameObject > 3D Object > Cube`'dan `TotemSegment_Kartal/Kurt/Umay` adlı, collider'ı silinmiş, materyali ayrık 3 prefab oluştur — placeholder görsel, Faz 9'da sanat passı).

- [ ] **Step 4: Compile + commit**

`read_console` temiz →
```powershell
git add -A
git commit -m "faz2: FusionBalance sabitleri + TowerData upperModifier/stackSegmentPrefab alanlari"
```

### Task 3: Tower stack state — katman listesi, çarpan cache'i, AddLayer

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (Initialize:181-203 bölgesi + yeni region + GetSaveData/LoadSaveData:473-519)
- Modify: `Assets/meuthings/Scripts/Building/TowerSaveData.cs`

**Interfaces:**
- Consumes: `ModifierMath`, `FusionBalance`, `TowerData.upperModifier` (Task 1-2)
- Produces (Task 4-6 ve Faz 3-4'ün kullanacağı):
  - `IReadOnlyList<TowerData> Tower.UpperLayers`, `int Tower.StackHeight` (1-3)
  - `bool Tower.CanAddLayer()`, `void Tower.AddLayer(TowerData cube)`
  - `float Tower.StackDamageMultiplier / StackCooldownMultiplier / StackRangeMultiplier / StackManaCostMultiplier` (default 1f)
  - `Shaman.FusionCore.ResolvedModifiers Tower.StackModifiers`
  - `TowerSaveData.layerDataNames` (`List<string>`, yalnız üst katmanlar)
  - `event System.Action<Tower> Tower.OnStackChanged` (instance — görsel/UI dinler)

- [ ] **Step 1: TowerSaveData'ya alan ekle**

```csharp
public List<string> layerDataNames;    // Üst katman TowerData asset adları (taban towerDataName'de) — null: tek kat (eski kayıt)
```

- [ ] **Step 2: Tower'a stack region'ı ekle**

`Tower.cs` — `#region Upgrade System Fields`'ın bittiği yerin altına yeni region:
```csharp
    #region Totem Stack (FUSION_DESIGN — Faz 2)

    [Header("Totem Stack")]
    [SerializeField] private List<TowerData> _upperLayers = new List<TowerData>();

    /// <summary>Stack değiştiğinde tetiklenir (görsel/UI yeniden çizer). Instance event.</summary>
    public event System.Action<Tower> OnStackChanged;

    private Shaman.FusionCore.ResolvedModifiers _stackModifiers;

    public IReadOnlyList<TowerData> UpperLayers => _upperLayers;
    public int StackHeight => 1 + _upperLayers.Count;
    public Shaman.FusionCore.ResolvedModifiers StackModifiers => _stackModifiers;

    // Stack çarpanları — upgrade çarpanlarından AYRI (Omurga #5); GetEffective* ikisini de uygular
    public float StackDamageMultiplier { get; private set; } = 1f;
    public float StackCooldownMultiplier { get; private set; } = 1f;
    public float StackRangeMultiplier { get; private set; } = 1f;
    public float StackManaCostMultiplier { get; private set; } = 1f;

    /// <summary>Yeni kat eklenebilir mi? (Kat izni kontrolü BuildingManager'da — burada yalnız fiziksel sınır.)</summary>
    public bool CanAddLayer() => !_isDead && StackHeight < 3;

    /// <summary>
    /// Stack'e kat ekle. Maliyet/izin kontrolü ÇAĞIRANIN sorumluluğu (BuildingManager / SaveManager).
    /// </summary>
    public void AddLayer(TowerData cube)
    {
        if (cube == null || !CanAddLayer()) return;

        _upperLayers.Add(cube);
        RecalculateStack();
        OnStackChanged?.Invoke(this);
    }

    /// <summary>
    /// Stack çarpanlarını yeniden hesapla. Faz 2: efektif kimlik HEP taban (türetilmiş);
    /// Faz 4'te yıldız çözümlemesi bu metodun içine eklenecek.
    /// </summary>
    private void RecalculateStack()
    {
        var contributions = new List<Shaman.FusionCore.ModifierContribution>(_upperLayers.Count);
        foreach (var layer in _upperLayers)
        {
            if (layer != null) contributions.Add(layer.upperModifier);
        }

        _stackModifiers = Shaman.FusionCore.ModifierMath.Accumulate(contributions);
        float heightMult = FusionBalance.DamageHeightMultiplier(StackHeight);

        StackDamageMultiplier = Shaman.FusionCore.ModifierMath.DamageMultiplier(_stackModifiers, heightMult);
        StackCooldownMultiplier = Shaman.FusionCore.ModifierMath.CooldownMultiplier(_stackModifiers);
        StackRangeMultiplier = Shaman.FusionCore.ModifierMath.RangeMultiplier(_stackModifiers);
        StackManaCostMultiplier = Shaman.FusionCore.ModifierMath.ManaCostMultiplier(_stackModifiers);
    }

    #endregion
```

- [ ] **Step 3: Initialize'da stack'i sıfırla**

`Initialize` içinde `ResetUpgradeState();` satırının hemen üstüne:
```csharp
        // Stack state sıfırla (yeniden init durumu)
        _upperLayers.Clear();
        RecalculateStack();
```
DİKKAT: `ResetUpgradeState()` içine stack sıfırlaması KOYMA — Omurga #5.

- [ ] **Step 4: GetSaveData/LoadSaveData'yı genişlet**

`GetSaveData` içinde return edilen nesneye alan ekle (`isPassive = _isPassive` satırından sonra):
```csharp
            layerDataNames = GetLayerNames(),
```
ve region içine yardımcı:
```csharp
    private List<string> GetLayerNames()
    {
        var names = new List<string>();
        foreach (var layer in _upperLayers)
        {
            if (layer != null) names.Add(layer.name);
        }
        return names;
    }
```
Katman geri yükleme `SaveManager.LoadBuildingData`'da yapılır (Task 6) — `Tower.LoadSaveData` değişmez (HP/mana/upgrade yüklemeye devam eder).

- [ ] **Step 5: Compile doğrula + commit**

`read_console` temiz. Henüz davranış değişikliği yok (AddLayer'ı kimse çağırmıyor).
```powershell
git add -A
git commit -m "faz2: Tower stack state (katman listesi, carpan cache, AddLayer, kayit alani)"
```

### Task 4: TowerAttackBehaviour — stack çarpanlarını efektif statlara uygula

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs:63-123` (Effective Stats region)

**Interfaces:**
- Consumes: `Tower.Stack*Multiplier` (Task 3)
- Produces: `GetEffectiveDamage/Cooldown/ManaCost/Range` stack dahil döner — TÜM mevcut ve gelecek attack davranışları otomatik kazanır.

- [ ] **Step 1: Dört metodu güncelle**

`GetEffectiveDamage` içinde `baseDmg *= ownerTower.DamageMultiplier;` satırının hemen altına:
```csharp
            baseDmg *= ownerTower.StackDamageMultiplier;   // Totem stack: kat çarpanı × (1+Σbonus)
```

`GetEffectiveCooldown` içinde `cd *= ownerTower.CooldownMultiplier;` altına:
```csharp
            cd *= ownerTower.StackCooldownMultiplier;      // Totem stack: saldırı hızı bonusu (cap'li)
```

`GetEffectiveManaCost` içinde `cost *= ownerTower.ManaEfficiencyMultiplier;` altına:
```csharp
            cost *= ownerTower.StackManaCostMultiplier;    // Umay küpü: saldırı mana indirimi (cap'li)
```

`GetEffectiveRange` gövdesini şu hale getir (flat upgrade bonusu + stack yüzde çarpanı):
```csharp
        float range = BaseData.baseRange;
        if (ownerTower != null)
        {
            range += ownerTower.RangeBonus;
            range *= ownerTower.StackRangeMultiplier;      // Kartal küpü: +%25 menzil (yüzde)
        }
        return range;
```

- [ ] **Step 2: ConsumeResource tutarlılığı**

`ConsumeResource` şu an `BaseData.manaCost` (ham) gönderiyor; `Tower.TryUseMana` içinde yalnız `_manaEfficiencyMultiplier` uygulanıyor — stack indirimi kaçar. `ConsumeResource`'u şuna çevir:
```csharp
    protected void ConsumeResource()
    {
        if (ownerTower != null)
        {
            // Stack indirimi burada uygulanır; TryUseMana içinde upgrade verimliliği + ceil uygulanır
            ownerTower.TryUseMana(BaseData.manaCost * ownerTower.StackManaCostMultiplier);
        }
    }
```

- [ ] **Step 3: Compile + commit**

`read_console` temiz →
```powershell
git add -A
git commit -m "faz2: efektif statlara stack carpanlari (hasar/cooldown/mana/menzil)"
```

### Task 5: TowerStackVisual — fiziksel küp stack'i + collider büyütme

**Files:**
- Create: `Assets/meuthings/Scripts/Building/TowerStackVisual.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (Initialize — otomatik ekleme, TowerInteractable deseniyle aynı)

**Interfaces:**
- Consumes: `Tower.OnStackChanged`, `TowerData.stackSegmentPrefab`, `TowerData.towerHeight` (segment yüksekliği)
- Produces: kule GO'su altında `StackSegments` alt objesi; `BoxCollider` varsa yüksekliği stack'e göre güncellenir (EnemyObstacleProvider box collider'ı otomatik okur; TowerUpgradeManager raycast seçimi yüksek stack'te de çalışır).

- [ ] **Step 1: TowerStackVisual'ı yaz**

```csharp
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Totem stack'inin fiziksel küp görsellerini yönetir (FUSION_DESIGN §4 görsel kural:
/// katman küpleri her zaman görünür; yıldız yalnız VFX/tepe işaretiyle belli olur — Faz 4).
/// Tower.Initialize tarafından otomatik eklenir; OnStackChanged ile yeniden çizer.
/// </summary>
public class TowerStackVisual : MonoBehaviour
{
    private Tower _tower;
    private Transform _segmentRoot;
    private readonly List<GameObject> _segments = new List<GameObject>();
    private float _baseColliderHeight = -1f;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        if (_tower != null) _tower.OnStackChanged += Rebuild;
    }

    private void OnDisable()
    {
        if (_tower != null) _tower.OnStackChanged -= Rebuild;
    }

    /// <summary>Segment görsellerini stack durumuna göre baştan kur.</summary>
    public void Rebuild(Tower tower)
    {
        if (_segmentRoot == null)
        {
            var rootObj = new GameObject("StackSegments");
            rootObj.transform.SetParent(transform, false);
            _segmentRoot = rootObj.transform;
        }

        foreach (var seg in _segments)
        {
            if (seg != null) Destroy(seg);
        }
        _segments.Clear();

        float segmentHeight = tower.Data != null ? tower.Data.towerHeight : 2f;

        for (int i = 0; i < tower.UpperLayers.Count; i++)
        {
            var layerData = tower.UpperLayers[i];
            if (layerData == null || layerData.stackSegmentPrefab == null) continue;

            var seg = Instantiate(layerData.stackSegmentPrefab, _segmentRoot);
            seg.transform.localPosition = Vector3.up * segmentHeight * (i + 1);
            _segments.Add(seg);
        }

        UpdateCollider(tower, segmentHeight);
    }

    /// <summary>BoxCollider varsa yüksekliğini stack'e göre büyüt (hedefleme/raycast/obstacle tutarlılığı).</summary>
    private void UpdateCollider(Tower tower, float segmentHeight)
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;

        if (_baseColliderHeight < 0f) _baseColliderHeight = box.size.y;

        float extra = segmentHeight * tower.UpperLayers.Count;
        var size = box.size;
        var center = box.center;
        center.y += (_baseColliderHeight + extra - size.y) * 0.5f;
        size.y = _baseColliderHeight + extra;
        box.size = size;
        box.center = center;
    }
}
```

- [ ] **Step 2: Tower.Initialize'da otomatik ekle**

`Initialize` içindeki `TowerInteractable` bloğunun altına:
```csharp
        // Stack görseli — yoksa ekle
        if (GetComponent<TowerStackVisual>() == null)
            gameObject.AddComponent<TowerStackVisual>();
```

- [ ] **Step 3: Compile + commit**

```powershell
git add -A
git commit -m "faz2: TowerStackVisual - fiziksel kup segmentleri + collider buyutme"
```

### Task 6: BuildingManager kat ekleme akışı + eski fusion kodunun sökümü + kayıt restore

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/BuildingManager.cs` (UpdateGhostPosition:374-385, PlaceTower:418-534, CanFuse/GetFusionResult/fusionRules:21,589-609)
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs` (kat izni stub)
- Modify: `Assets/meuthings/Scripts/Utils/SaveManager.cs` (LoadBuildingData:129-162)

**Interfaces:**
- Consumes: `Tower.AddLayer/CanAddLayer/StackHeight` (Task 3), `FusionBalance.LayerCostMultiplier` (Task 2)
- Produces:
  - `FusionUnlockManager.IsStackHeightUnlocked(int height)` — Faz 5'te gerçek skill düğümüne bağlanacak stub (şimdilik inspector debug bool'ları, default true)
  - `BuildingManager.GetLayerCost(Tower target)` — UI/tooltip'lerin de kullanacağı maliyet hesabı
  - Dolu hücre akışı: `CanAddLayerTo` → ghost onay; `PlaceTower` → `AddLayer`

- [ ] **Step 1: FusionUnlockManager'a kat izni stub'ı ekle**

`FusionUnlockManager` sınıfına (Awake'in üstüne) ekle:
```csharp
    [Header("Kat İzinleri — Faz 5'te skill tree düğümüne bağlanacak (geçici debug)")]
    [SerializeField] private bool _debugAllowHeight2 = true;
    [SerializeField] private bool _debugAllowHeight3 = true;

    /// <summary>Verilen stack yüksekliğine çıkma izni açık mı? (FUSION_DESIGN §9 kilit zinciri)</summary>
    public bool IsStackHeightUnlocked(int height)
    {
        if (height <= 1) return true;
        if (height == 2) return _debugAllowHeight2;
        if (height == 3) return _debugAllowHeight3;
        return false;
    }
```

- [ ] **Step 2: BuildingManager'a kat ekleme yardımcıları ekle, eski fusion API'sini sil**

`CanFuse` ve `GetFusionResult` metodlarını ve `fusionRules` alanını (satır 21) TAMAMEN SİL. Yerine (aynı bölgeye) ekle:
```csharp
    /// <summary>Bu kuleye seçili küple kat eklenebilir mi? (fiziksel sınır + kat izni)</summary>
    public bool CanAddLayerTo(Tower target)
    {
        if (target == null || _selectedTower == null) return false;
        if (!target.CanAddLayer()) return false;

        int resultingHeight = target.StackHeight + 1;
        if (FusionUnlockManager.Instance != null &&
            !FusionUnlockManager.Instance.IsStackHeightUnlocked(resultingHeight))
            return false;

        return true;
    }

    /// <summary>Kat ekleme maliyeti: eklenen küpün maliyeti × kat çarpanı (§11 — Umay indirimi uygulanmaz).</summary>
    public float GetLayerCost(Tower target)
    {
        if (_selectedTower == null || target == null) return float.MaxValue;
        return _selectedTower.placementManaCost * FusionBalance.LayerCostMultiplier(target.StackHeight + 1);
    }
```

- [ ] **Step 3: UpdateGhostPosition dolu-hücre dalını değiştir**

Satır 378-385'teki blok:
```csharp
                else
                {
                    Tower existingTower = GridSystem.Instance.GetTower(_targetGridPos);
                    if (existingTower != null && CanFuse(existingTower.Data, _selectedTower))
                    {
                        _canPlace = hasEnoughMana;
                    }
                }
```
şu olur (kat maliyeti farklı olduğundan mana kontrolü hedefe göre yapılır; ghost küpü stack tepesine kaldırılır):
```csharp
                else
                {
                    Tower existingTower = GridSystem.Instance.GetTower(_targetGridPos);
                    if (existingTower != null && CanAddLayerTo(existingTower))
                    {
                        bool canAffordLayer = _playerStats == null ||
                                              _playerStats.CurrentMana >= GetLayerCost(existingTower);
                        _canPlace = canAffordLayer;
                        hasEnoughMana = canAffordLayer;

                        // Ghost'u eklenecek katın yüksekliğine kaldır (kat ekleme önizlemesi)
                        float segH = existingTower.Data != null ? existingTower.Data.towerHeight : 2f;
                        _ghostObject.transform.position = worldPos + Vector3.up * segH * existingTower.StackHeight;
                    }
                }
```
Not: `hasEnoughMana` yerel değişkeni ghost renginde kullanılıyor — dolu hücrede kat maliyetine göre ezilmesi bilinçli (yetersizse kırmızı).

- [ ] **Step 4: PlaceTower dolu-hücre dalını komple değiştir**

Satır 429-492 arasındaki `if (existingTower != null) { ... }` bloğunun İÇERİĞİNİ şu hale getir (upgrade transferi, TrySwapTower, Destroy — hepsi gider; stack tek instance olduğundan upgrade'ler zaten üstünde kalır):
```csharp
        if (existingTower != null)
        {
            // Kat ekleme (FUSION_DESIGN §1 — dolu hücreye küp = kat)
            if (!CanAddLayerTo(existingTower)) return;

            float layerCost = GetLayerCost(existingTower);
            if (_playerStats != null)
            {
                if (!_playerStats.TrySpendMana(layerCost))
                {
                    Debug.LogWarning($"Yetersiz mana! Gerekli: {layerCost}, Mevcut: {_playerStats.CurrentMana}");
                    return;
                }
            }

            // KİLİTLE - bundan sonra başka yerleştirme yapılamaz
            _placementLocked = true;
            _canPlace = false;

            existingTower.AddLayer(_selectedTower);

            #if UNITY_EDITOR
            Debug.Log($"Kat eklendi: {existingTower.Data.towerName} stack={existingTower.StackHeight}");
            #endif
        }
```
Boş hücre dalı (else) DEĞİŞMEZ.

- [ ] **Step 5: SaveManager restore — katmanları geri yükle**

`LoadBuildingData` içinde `tower.LoadSaveData(towerData);` satırından hemen sonra ekle:
```csharp
            // Üst katmanları geri yükle (maliyetsiz — Omurga #6); eski kayıtta alan null olabilir
            if (towerData.layerDataNames != null)
            {
                foreach (var layerName in towerData.layerDataNames)
                {
                    TowerData layerType = Resources.Load<TowerData>($"TowerData/{layerName}");
                    if (layerType != null)
                        tower.AddLayer(layerType);
                    else
                        Debug.LogWarning($"Katman TowerData bulunamadı: {layerName}");
                }
            }
```

- [ ] **Step 6: Compile + derinlemesine playmode doğrulaması**

`read_console` temiz. Sonra playmode senaryosu (UnityMCP `execute_code` + elle):
1. Kartal yerleştir (mana düşer). Üstüne Kurt ekle → mana `Kurt.placementManaCost × 1.5` düşer, kule yerinde kalır (aynı instance), üstte Kurt segmenti görünür.
2. `execute_code` ile assert:
```csharp
var t = GridSystem.Instance.GetAllTowers()[0];
Debug.Log($"H:{t.StackHeight} dmgMult:{t.StackDamageMultiplier:F2} cdMult:{t.StackCooldownMultiplier:F3}");
// Beklenen: H:2 dmgMult:1.20 (kat ×1.2, Kurt hasar bonusu yok) cdMult:0.769 (1/1.3)
```
3. Üçüncü kat ekle → H:3; 4. kat denemesi ghost kırmızı (CanAddLayer false).
4. `FusionUnlockManager._debugAllowHeight2 = false` yap (inspector) → dolu hücre ghost'u kırmızı.
5. Save → Load → stack yüksekliği ve çarpanlar korunmuş; upgrade'li kuleyle tekrarla (upgrade + stack birlikte).
6. Kule ölünce (pasif 30sn) tüm segmentler onunla yok oluyor.

- [ ] **Step 7: Commit**

```powershell
git add -A
git commit -m "faz2: kat ekleme akisi - swap+destroy fusion soku, AddLayer + maliyet carpani + kayit restore"
```

### Task 7: Faz kapanışı

- [ ] **Step 1: Testler + konsol son kontrol**

`run_tests` (EditMode, tümü) → yeşil; `read_console` temiz.

- [ ] **Step 2: Roadmap güncelle + commit**

Roadmap: Faz 2 `[x]` + günlük satırı ("stack çekirdeği canlı; türetilmiş kimlikler çalışıyor"). Commit: `faz2: stack cekirdegi tamamlandi`.

## Self-Review Notları

- **Spec kapsaması**: §1 (kat ekleme akışı, taban kimliği korunur), §2 (runtime katman listesi + kayıt), §5 (toplamsal + cap + Umay indirimi kapsam dışılığı), §4 kat çarpanı, §11 maliyet — hepsi task'lara bağlı. §3 çözümleme ve §6 taban arketip statları bilinçli olarak Faz 3-4'te.
- **Tip tutarlılığı**: `AddLayer(TowerData)` / `CanAddLayer()` / `Stack*Multiplier` adları Task 3'te tanımlanıp Task 4-6'da aynen kullanılıyor; `IsStackHeightUnlocked(int)` Task 6 Step 1-2'de tutarlı.
- **Bilinçli sınırlar**: slow modifier'ı hesaplanıyor ama tüketen sistem yok (Faz 3'te `EffectiveSlow` bağlanır — değer boşta durması zararsız). Uyanmamış yıldız göstergesi Faz 4 (henüz yıldız yok). `SpawnTower`/`SpawnTowerWithUpgrades` ölü yardımcıları bu fazda dokunulmadan kalır (Faz 4'te temizlik).
