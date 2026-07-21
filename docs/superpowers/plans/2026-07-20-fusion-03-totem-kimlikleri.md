# Faz 3 — Totem Taban Kimlikleri (Slow Sistemi + Umay Aurası) Implementation Plan

> **Durum: READY** — 2026-07-21'de güncel koda karşı detaylandırıldı.
> **For agentic workers:** REQUIRED SUB-SKILL: `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans`. Adımlar checkbox (`- [ ]`) ile takip edilir.

**Goal:** Üç totemi (Kartal/Kurt/Umay) birbirinden hissedilir biçimde farklı oynanan arketiplere dönüştür; bunun için GPU düşman slow altyapısını ve kule mana rejeni aurasını kur.

**Architecture:** Slow'un saf defter mantığı (`SlowTable`) `Shaman.FusionCore` asmdef'ine gider ve EditMode'da test edilir; Unity/GPU köprüsü (`EnemySlowSystem`) Assembly-CSharp'ta static bir cephe olarak durur ve GPU'ya YALNIZ `EnemyProxy.SetSpeedMultiplier` üzerinden yazar. Saldırı tarafı `TowerAttackBehaviour`'a iki efektif-stat metodu ekler; `TowerProjectileAttack` hasar noktasında slow uygular. Umay aurası ayrı bir `TowerManaAura` MonoBehaviour'ı olarak `Tower.Initialize`'de koşullu eklenir.

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode testleri (`Shaman.FusionCore.Tests` asmdef), UnityMCP (`refresh_unity`, `read_console`, `run_tests`, `execute_code`, `manage_editor`).

## Global Constraints

- Türkçe yorum stili korunur; `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` sabit.
- GPU düşmana hız yazımı **yalnız** `proxy.SetSpeedMultiplier()` üzerinden (CLAUDE.md gotcha 5a). `_enemyDataCPU[idx]` + full-struct `SetData` YASAK.
- `Physics.OverlapSphere`, `FindObjectOfType`, `Instantiate` (havuzlu objeler için) YASAK. Proximity için `GridSystem.GetAllTowers()` / `EnemyGPUManager.GetEnemiesInRadius()`.
- Mesafe karşılaştırmalarında `sqrMagnitude`.
- Pahalı Update mantığı throttle edilir (`_nextTickTime` deseni).
- Kule mana ekonomisi tam sayıdır: `AddMana()` `Mathf.Floor`, `TryUseMana()` `Mathf.Ceil` uygular → auraya accumulator gerekir.
- Her task sonunda: `refresh_unity` → `read_console` (temiz derleme) → gerekiyorsa `run_tests` → commit.
- Baseline konsol gürültüsü (yok saymalık): ProBuilder `[SerializeReference]` Cylinder/Cube uyarıları, `Leak Detected: Persistent`.

---

## Kod Gerçekleri (bu plan bunlara dayanıyor — 2026-07-21 taraması)

| Gerçek | Konum |
|--------|-------|
| `SetSpeedMultiplier(index, mult)` **SET** semantiği — `_commandsCPU[index].speedMultSet = Mathf.Max(0f, multiplier)` | `EnemyGPUManager.cs:736-744` |
| Sentinel `speedMultSet = -1f` = yoksay; `0` geçerli (freeze) | `EnemyGPUManager.cs:151-159` |
| `DespawnEnemy(index)` index'i `_freeList`'e geri iter → **index geri dönüşür** | `EnemyGPUManager.cs:536-569` |
| `Update()` `_activeCount <= 0` iken erken döner | `EnemyGPUManager.cs:851-853` |
| `_proxies` **private**, public erişimci YOK → Task 2'de `GetProxy` eklenecek | `EnemyGPUManager.cs:522` |
| CPU `Enemy.ApplySlow(slowPercent, duration)` ZATEN VAR; "en güçlü kazanır + süre max" semantiği | `Enemy.cs:747-762` |
| `GridSystem.GetAllTowers()` her çağrıda yeni `List<Tower>` allocate eder | `GridSystem.cs:178-190` |
| `Tower.AddMana(float)` → `Mathf.Floor`, pasif moddan çıkarır | `Tower.cs:626-635` |
| `Tower.Initialize` sonunda `TowerInteractable` + `TowerStackVisual` koşullu ekleniyor | `Tower.cs:272-278` |
| `Tower.StackModifiers` → `ResolvedModifiers` (ham toplam, cap'siz) | `Tower.cs:122` |
| `ModifierMath.EffectiveSlow(baseSlow, m)` = `min(baseSlow + m.slowBonus, 0.60)` — **kullanılmıyor, boşta bekliyor** | `ModifierMath.cs:81-82` |
| Kule attack SO'ları `Assets/meuthings/Data/TowerAttacks/` (Resources DEĞİL) | — |
| Mevcut bağlantı (Faz 1 kalıntısı): Kartal→`basic`, Kurt→`Fireball`, Umay→`Laser` | TowerData `attacks[0]` |
| Totem TowerData'larda debug statları: Kartal `baseHP 10000 / maxMana 1000000` | `Resources/TowerData/*.asset` |

**Kritik çıkarım:** `SetSpeedMultiplier` SET olduğu için üst üste slow yazımı çifte yavaşlatma yaratmaz — ama tabloda tutulan **etkin** değer tek doğruluk kaynağı olmak zorundadır. Ve `gpuIndex` geri dönüştüğü için despawn'da tablo temizlenmezse **yeni düşman eski slow'u miras alır**. Task 2 bu iki noktayı adresler.

## Kapsam Kararları (v1)

- **Slow birleşim kuralı**: yüzde = `max(mevcut, yeni)`, bitiş = `max(mevcut bitiş, now + süre)`. Mevcut CPU `Enemy.ApplySlow` ile birebir aynı semantik — tutarlılık için kasıtlı.
- **Slow yalnız doğrudan isabette** uygulanır. Splash/pierce slow uygulamaz (tasarımda tanımsız → YAGNI).
- **Aura bedava**: Umay aura verirken kendi manasından harcamaz (§6'da bedel tanımlı değil). Kendine mana vermez (§5).
- **CPU `Enemy` desteği dahil** — `ApplySlow` zaten var, tek satır bağlanır. Draft'taki "GPU-only fallback" gerekmiyor.
- **Kat ekleme/yerleştirme maliyeti** bu fazın konusu değil (Omurga #7) — ama üç totemin `placementManaCost`'u arketiple tutarlı hale getirilir (Task 5).

---

## Dosya Haritası

| Eylem | Dosya | Sorumluluk |
|-------|-------|-----------|
| Create | `Assets/meuthings/Scripts/FusionCore/SlowTable.cs` | Saf slow defteri: en-güçlü-kazanır, süre yenileme, süresi dolanları raporlama. Unity bağımlılığı YOK. |
| Create | `Assets/meuthings/Tests/EditMode/SlowTableTests.cs` | `SlowTable` EditMode testleri (7 test) |
| Create | `Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs` | GPU köprüsü: `SlowTable` + `proxy.SetSpeedMultiplier` + despawn temizliği |
| Modify | `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs` | `GetProxy()` ekle; `Update()` başında `EnemySlowSystem.Tick()`; `DespawnEnemy()` içinde `OnEnemyDespawned()`; `OnDestroy()` içinde `Clear()` |
| Modify | `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs` | `baseSlowOnHit`, `baseSlowDuration` alanları |
| Modify | `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs` | `GetEffectiveSlowOnHit()`, `GetEffectiveSlowDuration()` |
| Modify | `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs` | `HandleProxyImpact` (GPU) + `HandleImpact` (CPU) içinde slow uygula |
| Create | `Assets/meuthings/Scripts/Building/TowerManaAura.cs` | Umay aurası: 1sn tick, accumulator, kendisi hariç menzil filtresi |
| Modify | `Assets/meuthings/Scripts/Building/TowerData.cs` | `manaAuraRegenPerSecond`, `manaAuraRadius` alanları |
| Modify | `Assets/meuthings/Scripts/Building/Tower.cs` | `Initialize`'de koşullu `TowerManaAura` |
| Create | `Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset` | Kartal saldırısı (uzun menzil / yüksek hasar / yavaş) |
| Create | `Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset` | Kurt saldırısı (kısa menzil / düşük hasar / çok hızlı) |
| Create | `Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset` | Umay saldırısı (orta + %15 slow 1.5sn) |
| Modify | `Assets/Resources/TowerData/{Kartal,Kurt,Umay}.asset` | attacks yeniden bağla + HP/mana/maliyet/aura statları |
| Modify | `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | Durum + günlük + Omurga #14/#15 + balans satırları |

---

## Interfaces (fazlar arası sözleşme)

```csharp
namespace Shaman.FusionCore
{
    public class SlowTable
    {
        public int Count { get; }
        public bool Apply(int key, float percent, float duration, float now);
        public bool TryGetSlow(int key, out float percent);
        public void Remove(int key);
        public void Clear();
        public void Tick(float now, List<int> expiredOut);
    }
}

public static class EnemySlowSystem
{
    public static int ActiveSlowCount { get; }
    public static void ApplySlow(EnemyProxy proxy, float slowPercent, float duration);
    public static void Tick();
    public static void OnEnemyDespawned(int gpuIndex);
    public static void Clear();
}

// EnemyGPUManager'a eklenen:
public EnemyProxy GetProxy(int index);

// TowerAttackBehaviour'a eklenen (protected):
protected float GetEffectiveSlowOnHit();     // ModifierMath.EffectiveSlow(BaseData.baseSlowOnHit, StackModifiers)
protected float GetEffectiveSlowDuration();  // max(BaseData.baseSlowDuration, StackModifiers.slowDuration)
```

---

### Task 1: SlowTable — saf slow defteri (FusionCore)

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/SlowTable.cs`
- Test: `Assets/meuthings/Tests/EditMode/SlowTableTests.cs`

**Interfaces:**
- Consumes: yok (saf mantık, Faz 2'nin `Shaman.FusionCore` asmdef'i mevcut).
- Produces: `Shaman.FusionCore.SlowTable` — Task 2 bunu sarar.

- [ ] **Step 1: Failing test dosyasını yaz**

`Assets/meuthings/Tests/EditMode/SlowTableTests.cs`:

```csharp
using NUnit.Framework;
using System.Collections.Generic;
using Shaman.FusionCore;

public class SlowTableTests
{
    [Test]
    public void Apply_YeniKayit_SlowKaydedilir()
    {
        var t = new SlowTable();
        Assert.IsTrue(t.Apply(5, 0.15f, 1.5f, 0f));
        Assert.AreEqual(1, t.Count);
        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.15f, pct, 1e-5f);
    }

    [Test]
    public void Apply_DahaGucluSlow_EnGucluKazanir()
    {
        var t = new SlowTable();
        t.Apply(5, 0.15f, 1.5f, 0f);
        Assert.IsTrue(t.Apply(5, 0.40f, 1.5f, 0.5f)); // yüzde değişti → true
        t.TryGetSlow(5, out float pct);
        Assert.AreEqual(0.40f, pct, 1e-5f);
    }

    [Test]
    public void Apply_DahaZayifSlow_YuzdeDegismez()
    {
        var t = new SlowTable();
        t.Apply(5, 0.40f, 1.5f, 0f);
        Assert.IsFalse(t.Apply(5, 0.15f, 1.5f, 0.5f)); // yüzde aynı kaldı → false
        t.TryGetSlow(5, out float pct);
        Assert.AreEqual(0.40f, pct, 1e-5f);
    }

    [Test]
    public void Apply_TekrarVurus_SureYenilenir()
    {
        var t = new SlowTable();
        var expired = new List<int>();
        t.Apply(5, 0.15f, 1.5f, 0f);      // bitiş = 1.5
        t.Apply(5, 0.15f, 1.5f, 1.0f);    // bitiş = 2.5'e yenilendi

        t.Tick(2.0f, expired);
        Assert.AreEqual(0, expired.Count, "2.0'da hâlâ yavaş olmalı");
        Assert.AreEqual(1, t.Count);

        t.Tick(2.6f, expired);
        Assert.AreEqual(1, expired.Count);
        Assert.AreEqual(5, expired[0]);
        Assert.AreEqual(0, t.Count);
    }

    [Test]
    public void Apply_ZayifAmaUzunSlow_SureyiUzatirYuzdeyiDusurmez()
    {
        var t = new SlowTable();
        var expired = new List<int>();
        t.Apply(5, 0.40f, 1.0f, 0f);      // güçlü, kısa
        t.Apply(5, 0.10f, 5.0f, 0f);      // zayıf, uzun

        t.TryGetSlow(5, out float pct);
        Assert.AreEqual(0.40f, pct, 1e-5f, "yüzde düşmemeli");
        t.Tick(2.0f, expired);
        Assert.AreEqual(0, expired.Count, "süre uzatılmış olmalı");
    }

    [Test]
    public void Remove_KayitSilinir()
    {
        var t = new SlowTable();
        t.Apply(5, 0.15f, 1.5f, 0f);
        t.Remove(5);
        Assert.AreEqual(0, t.Count);
        Assert.IsFalse(t.TryGetSlow(5, out _));
    }

    [Test]
    public void Apply_GecersizDeger_KayitOlusmaz()
    {
        var t = new SlowTable();
        Assert.IsFalse(t.Apply(5, 0f, 1.5f, 0f));
        Assert.IsFalse(t.Apply(5, 0.15f, 0f, 0f));
        Assert.AreEqual(0, t.Count);
    }
}
```

- [ ] **Step 2: Testin BAŞARISIZ olduğunu doğrula (RED)**

UnityMCP: `refresh_unity` → `read_console` (types: `["error"]`).
Beklenen: `The type or namespace name 'SlowTable' could not be found` (CS0246).
Bu derleme hatası bu adımın RED'idir. `run_tests` çalıştırma — derleme kırık.

- [ ] **Step 3: Minimal implementasyonu yaz**

`Assets/meuthings/Scripts/FusionCore/SlowTable.cs`:

```csharp
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Slow defteri (FUSION_DESIGN §5). Saf mantık — Unity bağımlılığı yok.
    /// Kural: yüzde = max(mevcut, yeni); bitiş = max(mevcut bitiş, now + süre).
    /// Yani en güçlü slow kazanır, yeni vuruş süreyi YENİLER (yığmaz).
    /// Bu semantik CPU tarafındaki Enemy.ApplySlow ile birebir aynıdır.
    /// </summary>
    public class SlowTable
    {
        private struct Entry
        {
            public float percent;
            public float endTime;
        }

        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        private readonly List<int> _expiredScratch = new List<int>(32);

        public int Count => _entries.Count;

        /// <summary>
        /// Slow uygula. Dönüş: etkin YÜZDE değiştiyse true (çağıran GPU'ya yazmalı).
        /// Yalnız süre yenilendiyse false döner — GPU'ya gereksiz yazım olmaz.
        /// </summary>
        public bool Apply(int key, float percent, float duration, float now)
        {
            if (percent <= 0f || duration <= 0f) return false;

            float end = now + duration;

            if (_entries.TryGetValue(key, out Entry e))
            {
                float newPercent = percent > e.percent ? percent : e.percent;
                float newEnd = end > e.endTime ? end : e.endTime;
                bool percentChanged = newPercent > e.percent;
                _entries[key] = new Entry { percent = newPercent, endTime = newEnd };
                return percentChanged;
            }

            _entries[key] = new Entry { percent = percent, endTime = end };
            return true;
        }

        public bool TryGetSlow(int key, out float percent)
        {
            if (_entries.TryGetValue(key, out Entry e))
            {
                percent = e.percent;
                return true;
            }
            percent = 0f;
            return false;
        }

        public void Remove(int key) => _entries.Remove(key);

        public void Clear() => _entries.Clear();

        /// <summary>
        /// Süresi dolanları tablodan çıkarır ve key'lerini expiredOut'a ekler.
        /// expiredOut temizlenmez — çağıran doldurmadan önce Clear() eder.
        /// </summary>
        public void Tick(float now, List<int> expiredOut)
        {
            if (_entries.Count == 0) return;

            _expiredScratch.Clear();
            foreach (var kv in _entries)
            {
                if (kv.Value.endTime <= now) _expiredScratch.Add(kv.Key);
            }

            for (int i = 0; i < _expiredScratch.Count; i++)
            {
                _entries.Remove(_expiredScratch[i]);
                expiredOut?.Add(_expiredScratch[i]);
            }
        }
    }
}
```

- [ ] **Step 4: Testlerin GEÇTİĞİNİ doğrula (GREEN)**

UnityMCP: `refresh_unity` → `read_console` (hata yok) → `run_tests` (mode: `EditMode`).
Beklenen: **15/15 passed** (Faz 2'den 8 `ModifierMathTests` + bu task'tan 7 `SlowTableTests`).

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/SlowTable.cs Assets/meuthings/Scripts/FusionCore/SlowTable.cs.meta Assets/meuthings/Tests/EditMode/SlowTableTests.cs Assets/meuthings/Tests/EditMode/SlowTableTests.cs.meta
git commit -m "faz3: SlowTable — saf slow defteri (en-guclu-kazanir + sure yenileme), 7 EditMode testi"
```

---

### Task 2: EnemySlowSystem — GPU köprüsü ve yaşam döngüsü

**Files:**
- Create: `Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs`
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs` (4 nokta)

**Interfaces:**
- Consumes: `Shaman.FusionCore.SlowTable` (Task 1); `EnemyProxy.SetSpeedMultiplier(float)`; `EnemyProxy.gpuIndex`, `.isDead`.
- Produces: `EnemySlowSystem.ApplySlow(EnemyProxy, float, float)` — Task 3 çağırır. `EnemySlowSystem.ActiveSlowCount` — Task 6 doğrulamada okur. `EnemyGPUManager.GetProxy(int)`.

- [ ] **Step 1: EnemySlowSystem'i yaz**

`Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs`:

```csharp
using System.Collections.Generic;
using UnityEngine;
using Shaman.FusionCore;

/// <summary>
/// GPU düşmanları için merkezi slow yönetimi (FUSION_DESIGN §5).
///
/// Neden merkezi: EnemyGPUManager.SetSpeedMultiplier SET semantiğidir
/// (_commandsCPU[i].speedMultSet = deger). Birden fazla kule bağımsız yazarsa
/// son yazan kazanır ve süre takibi kaybolur. Tablo tek doğruluk kaynağıdır.
///
/// gpuIndex free-list'ten geri dönüştüğü için despawn'da kayıt SİLİNMEK ZORUNDA —
/// yoksa aynı slot'u alan yeni düşman eski slow'u miras alır.
/// </summary>
public static class EnemySlowSystem
{
    private static readonly SlowTable _table = new SlowTable();
    private static readonly List<int> _expiredBuffer = new List<int>(32);

    /// <summary>Şu an yavaşlatılmış düşman sayısı (doğrulama/debug).</summary>
    public static int ActiveSlowCount => _table.Count;

    /// <summary>
    /// Slow uygula. slowPercent cap'lenmiş NİHAİ değerdir —
    /// çağıran ModifierMath.EffectiveSlow'dan geçirmiş olmalıdır.
    /// </summary>
    public static void ApplySlow(EnemyProxy proxy, float slowPercent, float duration)
    {
        if (proxy == null || proxy.isDead) return;
        if (slowPercent <= 0f || duration <= 0f) return;

        // Yalnız etkin yüzde değiştiyse GPU'ya yaz (süre yenilemesi GPU'ya gitmez)
        if (_table.Apply(proxy.gpuIndex, slowPercent, duration, Time.time))
        {
            _table.TryGetSlow(proxy.gpuIndex, out float pct);
            proxy.SetSpeedMultiplier(1f - pct);
        }
    }

    /// <summary>
    /// Süresi dolanları tam hıza döndür. EnemyGPUManager.Update başında çağrılır.
    /// </summary>
    public static void Tick()
    {
        if (_table.Count == 0) return;

        _expiredBuffer.Clear();
        _table.Tick(Time.time, _expiredBuffer);
        if (_expiredBuffer.Count == 0) return;

        var mgr = EnemyGPUManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < _expiredBuffer.Count; i++)
        {
            var proxy = mgr.GetProxy(_expiredBuffer[i]);
            if (proxy == null || proxy.isDead) continue;
            proxy.SetSpeedMultiplier(1f);
        }
    }

    /// <summary>
    /// Slot geri dönüşümü koruması — DespawnEnemy içinden çağrılır.
    /// Ölüm de despawn'dan geçtiği için tek kanca yeterli.
    /// </summary>
    public static void OnEnemyDespawned(int gpuIndex)
    {
        _table.Remove(gpuIndex);
    }

    /// <summary>Sahne/manager teardown'ında tabloyu boşalt (static state sızıntısı yok).</summary>
    public static void Clear()
    {
        _table.Clear();
        _expiredBuffer.Clear();
    }
}
```

- [ ] **Step 2: EnemyGPUManager'a `GetProxy` ekle**

`EnemyGPUManager.cs` — `ApplyDamage` metodunun HEMEN ÖNÜNE, "CPU → GPU YAZIMLARI" bölüm başlığından sonra ekle:

```csharp
    /// <summary>
    /// Index'teki proxy'yi döndür (yoksa null). Slow/efekt sistemleri için okuma erişimi.
    /// </summary>
    public EnemyProxy GetProxy(int index)
    {
        if (index < 0 || index >= _maxEnemies) return null;
        return _proxies[index];
    }
```

- [ ] **Step 3: `Update()` başına Tick, `DespawnEnemy()` içine temizlik, `OnDestroy()` içine Clear ekle**

`EnemyGPUManager.Update()` — mevcut ilk satır `if (_activeCount <= 0) return;` idi. **Tick bu erken dönüşten ÖNCE** olmalı (son düşman öldükten sonra da tablo tükenmeli):

```csharp
    private void Update()
    {
        // Slow suresi dolanlari tam hiza dondur — _activeCount kontrolunden ONCE
        EnemySlowSystem.Tick();

        if (_activeCount <= 0) return;
```

`DespawnEnemy(int index)` — `_proxies[index] = null;` satırının HEMEN ÖNÜNE:

```csharp
        // Slow kaydini temizle — index free-list'e donuyor, yeni dusman miras almasin
        EnemySlowSystem.OnEnemyDespawned(index);

        _proxies[index] = null;
```

`OnDestroy()` — metodun ilk satırı olarak:

```csharp
    private void OnDestroy()
    {
        EnemySlowSystem.Clear();

        _enemyBuffer?.Release();
```

- [ ] **Step 4: Derlemeyi doğrula**

UnityMCP: `refresh_unity` → `read_console` (types: `["error","warning"]`).
Beklenen: yeni hata/uyarı yok (baseline ProBuilder gürültüsü hariç).
Ardından `run_tests` (EditMode) → **15/15 passed** (regresyon yok).

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs.meta Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs
git commit -m "faz3: EnemySlowSystem — GPU koprusu, despawn'da slot temizligi, Update tick"
```

---

### Task 3: Saldırıda slow — veri alanları + efektif statlar + isabet kancası

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs`

**Interfaces:**
- Consumes: `EnemySlowSystem.ApplySlow` (Task 2); `ModifierMath.EffectiveSlow` (Faz 2); `Tower.StackModifiers` (Faz 2); `Enemy.ApplySlow(float,float)` (mevcut).
- Produces: `TowerAttackData.baseSlowOnHit` / `.baseSlowDuration` — Task 5 asset'lerde doldurur.

- [ ] **Step 1: `TowerAttackData`'ya slow alanlarını ekle**

`TowerAttackData.cs` — `[Header("Upgrade Stats (Optional)")]` bloğundan ÖNCE ekle:

```csharp
    [Header("Slow (FUSION_DESIGN §6)")]
    [Tooltip("Vuruşta uygulanan taban yavaşlatma (0.15 = %15). 0 = slow yok.")]
    [Range(0f, 1f)]
    public float baseSlowOnHit = 0f;

    [Tooltip("Taban slow süresi (saniye). Üst küp süresiyle max alınır.")]
    public float baseSlowDuration = 0f;
```

- [ ] **Step 2: `TowerAttackBehaviour`'a efektif slow metodlarını ekle**

`TowerAttackBehaviour.cs` — `GetEffectiveRange()` metodundan SONRA, `#endregion`'dan ÖNCE ekle:

```csharp
    /// <summary>
    /// Taban slow + üst küp slow'u, tek noktada cap'lenir (§5, Omurga #4).
    /// Umay küpü Kartal tabanlı bir kuleye de slow kazandırır — bu yüzden
    /// baseSlowOnHit == 0 olsa bile stack bonusu hesaba katılır.
    /// </summary>
    protected float GetEffectiveSlowOnHit()
    {
        float baseSlow = BaseData != null ? BaseData.baseSlowOnHit : 0f;
        if (ownerTower == null) return baseSlow;
        return Shaman.FusionCore.ModifierMath.EffectiveSlow(baseSlow, ownerTower.StackModifiers);
    }

    /// <summary>
    /// Slow süresi: taban ile üst küp süresinin BÜYÜĞÜ (§5 — yığılmaz, yenilenir).
    /// </summary>
    protected float GetEffectiveSlowDuration()
    {
        float baseDur = BaseData != null ? BaseData.baseSlowDuration : 0f;
        if (ownerTower == null) return baseDur;
        return Mathf.Max(baseDur, ownerTower.StackModifiers.slowDuration);
    }
```

- [ ] **Step 3: GPU isabet noktasına slow'u bağla**

`TowerProjectileAttack.HandleProxyImpact` — `proxy.TakeDamage(damage);` satırından HEMEN SONRA ekle:

```csharp
        // Slow (Umay tabanı / Umay küpü) — hasar sonrası, ölmediyse
        float slowPct = GetEffectiveSlowOnHit();
        if (slowPct > 0f && !proxy.isDead)
        {
            EnemySlowSystem.ApplySlow(proxy, slowPct, GetEffectiveSlowDuration());
        }
```

- [ ] **Step 4: CPU isabet noktasına slow'u bağla**

`TowerProjectileAttack.HandleImpact` — `primaryEnemy.TakeDamage(damage);` satırından SONRA, `TowerDamageCoordinator.ConfirmDamage` bloğundan ÖNCE ekle:

```csharp
        // Slow (CPU dusman) — Enemy.ApplySlow zaten en-guclu-kazanir + sure yenileme yapiyor
        float slowPctCpu = GetEffectiveSlowOnHit();
        if (slowPctCpu > 0f && !primaryEnemy.IsDead)
        {
            primaryEnemy.ApplySlow(slowPctCpu, GetEffectiveSlowDuration());
        }
```

- [ ] **Step 5: Derlemeyi doğrula ve commit et**

UnityMCP: `refresh_unity` → `read_console` (types: `["error"]`) → hata yok.
`run_tests` (EditMode) → **15/15 passed**.

```bash
git add Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs Assets/meuthings/Scripts/Building/Attacks/TowerAttackBehaviour.cs Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs
git commit -m "faz3: vurusta slow — TowerAttackData alanlari, GetEffectiveSlow*, GPU+CPU isabet kancasi"
```

---

### Task 4: Umay mana rejeni aurası

**Files:**
- Create: `Assets/meuthings/Scripts/Building/TowerManaAura.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`

**Interfaces:**
- Consumes: `GridSystem.Instance.GetAllTowers()`; `Tower.AddMana(float)`; `Tower.IsPassive`, `.IsDead`, `.Data`.
- Produces: `TowerData.manaAuraRegenPerSecond` / `.manaAuraRadius` — Task 5 Umay'da doldurur.

- [ ] **Step 1: `TowerData`'ya aura alanlarını ekle**

`TowerData.cs` — `[Header("Kule Boyutu")]` bloğundan ÖNCE ekle:

```csharp
    [Header("Mana Aurası (FUSION_DESIGN §6 — Umay)")]
    [Tooltip("Menzildeki DİĞER kulelere saniyede verilen mana. 0 = aura yok.")]
    public float manaAuraRegenPerSecond = 0f;

    [Tooltip("Aura yarıçapı (dünya birimi). 0 = aura yok.")]
    public float manaAuraRadius = 0f;
```

- [ ] **Step 2: `TowerManaAura`'yı yaz**

`Assets/meuthings/Scripts/Building/TowerManaAura.cs`:

```csharp
using UnityEngine;

/// <summary>
/// Umay aurası (FUSION_DESIGN §5, §6): menzildeki DİĞER kulelere periyodik mana rejeni.
/// Kendine uygulanmaz — kendi kendini besleme döngüsü kapalı (§5).
/// Aura vermek Umay'ın kendi manasından harcamaz (v1 kararı).
/// Kule mana ekonomisi tam sayı olduğu için (AddMana → Mathf.Floor) accumulator kullanır.
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerManaAura : MonoBehaviour
{
    private const float TICK_INTERVAL = 1f;

    private Tower _tower;
    private float _nextTickTime;
    private float _accumulator;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void Update()
    {
        if (Time.time < _nextTickTime) return;
        _nextTickTime = Time.time + TICK_INTERVAL;

        if (_tower == null || _tower.Data == null) return;
        if (_tower.IsDead || _tower.IsPassive) return;   // pasif kule aura vermez

        float rate = _tower.Data.manaAuraRegenPerSecond;
        float radius = _tower.Data.manaAuraRadius;
        if (rate <= 0f || radius <= 0f) return;

        // Kesirli rejen kaybolmasin — birikince tam sayi olarak dagit
        _accumulator += rate * TICK_INTERVAL;
        int give = Mathf.FloorToInt(_accumulator);
        if (give <= 0) return;
        _accumulator -= give;

        if (GridSystem.Instance == null) return;

        var towers = GridSystem.Instance.GetAllTowers();
        float radiusSqr = radius * radius;
        Vector3 origin = transform.position;

        for (int i = 0; i < towers.Count; i++)
        {
            Tower other = towers[i];
            if (other == null || other == _tower) continue;   // §5: kendine YOK
            if (other.IsDead) continue;
            if ((other.transform.position - origin).sqrMagnitude > radiusSqr) continue;

            other.AddMana(give);   // pasif kuleyi uyandirabilir (AddMana mevcut davranisi)
        }
    }
}
```

- [ ] **Step 3: `Tower.Initialize`'de koşullu bağla**

`Tower.cs` — `Initialize` metodunun sonundaki `TowerStackVisual` bloğundan SONRA ekle:

```csharp
        // Mana aurasi (Umay) — yalniz aura tanimliysa aktif
        TowerManaAura aura = GetComponent<TowerManaAura>();
        if (data.manaAuraRegenPerSecond > 0f && data.manaAuraRadius > 0f)
        {
            if (aura == null) aura = gameObject.AddComponent<TowerManaAura>();
            aura.enabled = true;
        }
        else if (aura != null)
        {
            aura.enabled = false;
        }
```

- [ ] **Step 4: Derlemeyi doğrula ve commit et**

UnityMCP: `refresh_unity` → `read_console` (types: `["error"]`) → hata yok.
`run_tests` (EditMode) → **15/15 passed**.

```bash
git add Assets/meuthings/Scripts/Building/TowerManaAura.cs Assets/meuthings/Scripts/Building/TowerManaAura.cs.meta Assets/meuthings/Scripts/Building/TowerData.cs Assets/meuthings/Scripts/Building/Tower.cs
git commit -m "faz3: TowerManaAura — Umay mana rejeni aurasi (kendine haric, tam sayi accumulator)"
```

---

### Task 5: Üç totemin arketip statları (asset pass)

**Files:**
- Create: `Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset`
- Create: `Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset`
- Create: `Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset`
- Modify: `Assets/Resources/TowerData/Kartal.asset`, `Kurt.asset`, `Umay.asset`

**Interfaces:**
- Consumes: `TowerAttackData.baseSlowOnHit/.baseSlowDuration` (Task 3); `TowerData.manaAuraRegenPerSecond/.manaAuraRadius` (Task 4).
- Produces: Task 6'nın playmode doğrulaması bu değerlere dayanır.

**Neden yeni asset:** Mevcut bağlantılar Faz 1 kalıntısı (Kartal→`basic`, Kurt→`Fireball`, Umay→`Laser`) ve emekli MagmaTower/WaterTower ile paylaşımlı. `basic.asset`'i KOPYALAYARAK üretiyoruz — böylece `speedCurve`/`trajectoryCurve` AnimationCurve'leri ve `visualPrefab` referansı sağlam gelir (sıfırdan `CreateInstance` boş curve üretir ve `ArcProjectileController` bozulur).

**Neden debug statlarını değiştiriyoruz:** Kartal'da `maxMana: 1000000` var. Sonsuz mana, Umay aurasının etkisini de mana maliyeti farklarını da GÖZLEMLENEMEZ kılar — Faz 3'ün kabul kriterleri bunlara bakıyor. Değerler placeholder'dır, Faz 9 balans passında taranır.

**Hedef değerler:**

| Saldırı SO | attackName | baseDamage | baseCooldown | baseRange | manaCost | baseSpeed | baseSlowOnHit | baseSlowDuration | DPS |
|---|---|---|---|---|---|---|---|---|---|
| `Kartal_Ok` | Kartal Oku | 28 | 1.4 | 18 | 4 | 22 | 0 | 0 | 20.0 |
| `Kurt_Isirik` | Kurt Isırığı | 6 | 0.28 | 9 | 1 | 18 | 0 | 0 | 21.4 |
| `Umay_Nefes` | Umay Nefesi | 12 | 0.7 | 12 | 2 | 14 | 0.15 | 1.5 | 17.1 |

| TowerData | baseHP | maxMana | placementManaCost | manaAuraRegenPerSecond | manaAuraRadius |
|---|---|---|---|---|---|
| Kartal | 120 | 250 | 30 | 0 | 0 |
| Kurt | 100 | 250 | 20 | 0 | 0 |
| Umay | 140 | 250 | 25 | 2 | 6 |

- [ ] **Step 1: Üç saldırı asset'ini `basic.asset`'ten kopyala ve doldur**

UnityMCP `execute_code` ile (tek çağrı). CodeDom tuzakları: interpolated string içinde escape'li tırnak KULLANMA (string `+` ile birleştir), lambda/Action KULLANMA, `Object` yerine `UnityEngine.Object` yaz.

```csharp
using UnityEditor;
using UnityEngine;

string src = "Assets/meuthings/Data/TowerAttacks/basic.asset";
string[] paths = new string[] {
    "Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset",
    "Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset",
    "Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset"
};
string[] names   = new string[] { "Kartal Oku", "Kurt Isirigi", "Umay Nefesi" };
float[] dmg      = new float[] { 28f, 6f, 12f };
float[] cd       = new float[] { 1.4f, 0.28f, 0.7f };
float[] rng      = new float[] { 18f, 9f, 12f };
float[] mana     = new float[] { 4f, 1f, 2f };
float[] spd      = new float[] { 22f, 18f, 14f };
float[] slowPct  = new float[] { 0f, 0f, 0.15f };
float[] slowDur  = new float[] { 0f, 0f, 1.5f };

for (int i = 0; i < paths.Length; i++)
{
    if (AssetDatabase.LoadAssetAtPath<TowerProjectileData>(paths[i]) == null)
    {
        bool ok = AssetDatabase.CopyAsset(src, paths[i]);
        Debug.Log("Copy " + paths[i] + " -> " + ok);
    }
}
AssetDatabase.Refresh();

for (int i = 0; i < paths.Length; i++)
{
    TowerProjectileData d = AssetDatabase.LoadAssetAtPath<TowerProjectileData>(paths[i]);
    if (d == null) { Debug.LogError("YUKLENEMEDI: " + paths[i]); continue; }
    d.attackName = names[i];
    d.baseDamage = dmg[i];
    d.baseCooldown = cd[i];
    d.baseRange = rng[i];
    d.manaCost = mana[i];
    d.baseSpeed = spd[i];
    d.baseSlowOnHit = slowPct[i];
    d.baseSlowDuration = slowDur[i];
    EditorUtility.SetDirty(d);
    Debug.Log("OK " + d.name + " dmg=" + d.baseDamage + " cd=" + d.baseCooldown + " rng=" + d.baseRange + " slow=" + d.baseSlowOnHit);
}
AssetDatabase.SaveAssets();
AssetDatabase.Refresh();
```

Beklenen konsol: 3× `Copy ... -> True`, 3× `OK Kartal_Ok dmg=28 ...` biçiminde satır. `manage_asset` boolean'ına GÜVENME — sonucu bu log'larla doğrula.

- [ ] **Step 2: TowerData'ları yeni saldırılara bağla ve statları normalize et**

UnityMCP `execute_code`:

```csharp
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

string[] towerPaths = new string[] {
    "Assets/Resources/TowerData/Kartal.asset",
    "Assets/Resources/TowerData/Kurt.asset",
    "Assets/Resources/TowerData/Umay.asset"
};
string[] attackPaths = new string[] {
    "Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset",
    "Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset",
    "Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset"
};
float[] hp        = new float[] { 120f, 100f, 140f };
float[] maxMana   = new float[] { 250f, 250f, 250f };
float[] placeCost = new float[] { 30f, 20f, 25f };
float[] auraRate  = new float[] { 0f, 0f, 2f };
float[] auraRad   = new float[] { 0f, 0f, 6f };

for (int i = 0; i < towerPaths.Length; i++)
{
    TowerData t = AssetDatabase.LoadAssetAtPath<TowerData>(towerPaths[i]);
    TowerAttackData a = AssetDatabase.LoadAssetAtPath<TowerAttackData>(attackPaths[i]);
    if (t == null || a == null) { Debug.LogError("EKSIK: " + towerPaths[i]); continue; }

    t.attacks = new List<TowerAttackData>();
    t.attacks.Add(a);
    t.baseHP = hp[i];
    t.maxMana = maxMana[i];
    t.placementManaCost = placeCost[i];
    t.manaAuraRegenPerSecond = auraRate[i];
    t.manaAuraRadius = auraRad[i];
    EditorUtility.SetDirty(t);
    Debug.Log("TOWER " + t.name + " attack=" + a.name + " hp=" + t.baseHP + " mana=" + t.maxMana + " cost=" + t.placementManaCost + " aura=" + t.manaAuraRegenPerSecond + "/" + t.manaAuraRadius);
}
AssetDatabase.SaveAssets();
AssetDatabase.Refresh();
```

Beklenen konsol:
```
TOWER Kartal attack=Kartal_Ok hp=120 mana=250 cost=30 aura=0/0
TOWER Kurt attack=Kurt_Isirik hp=100 mana=250 cost=20 aura=0/0
TOWER Umay attack=Umay_Nefes hp=140 mana=250 cost=25 aura=2/6
```

- [ ] **Step 3: Diskten geri okuyarak doğrula**

```bash
cd "C:/Users/metin/Documents/Unity/Shaman"
grep -E "m_Name|baseDamage|baseCooldown|baseRange|manaCost|baseSlowOnHit|baseSlowDuration" Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset
grep -E "m_Name|baseHP|maxMana|placementManaCost|manaAura" Assets/Resources/TowerData/Kartal.asset Assets/Resources/TowerData/Kurt.asset Assets/Resources/TowerData/Umay.asset
```

Beklenen: yukarıdaki tablolarla birebir eşleşme. `Umay_Nefes` içinde `baseSlowOnHit: 0.15` ve `baseSlowDuration: 1.5`; `Umay.asset` içinde `manaAuraRegenPerSecond: 2` ve `manaAuraRadius: 6`.

- [ ] **Step 4: Commit**

```bash
git add Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset Assets/meuthings/Data/TowerAttacks/Kartal_Ok.asset.meta Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset Assets/meuthings/Data/TowerAttacks/Kurt_Isirik.asset.meta Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset Assets/meuthings/Data/TowerAttacks/Umay_Nefes.asset.meta Assets/Resources/TowerData/Kartal.asset Assets/Resources/TowerData/Kurt.asset Assets/Resources/TowerData/Umay.asset
git commit -m "faz3: uc totemin arketip statlari — Kartal_Ok/Kurt_Isirik/Umay_Nefes SO'lari + HP/mana/maliyet/aura normalizasyonu"
```

---

### Task 6: Playmode doğrulama + roadmap kapanışı

**Files:**
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`

**Interfaces:**
- Consumes: Task 1-5'in tamamı.
- Produces: Faz 4 için `DONE` durumu + Omurga #14/#15.

- [ ] **Step 1: Playmode'a gir ve senaryo betiğini çalıştır**

UnityMCP `manage_editor` (action: `play`). **Not:** playmode'a giriş domain reload nedeniyle MCP köprüsünü düşürür ("No Unity Editor instances found") — bir an sonra geri gelir, çağrıyı tekrarla.

Ardından `execute_code`:

```csharp
using UnityEngine;

// --- 1) Umay kulesi kur, GPU dusman spawn et, tek atis simule et ---
TowerData umay = Resources.Load<TowerData>("TowerData/Umay");
TowerData kurt = Resources.Load<TowerData>("TowerData/Kurt");
Debug.Log("STAT Umay attack=" + umay.attacks[0].name + " dmg=" + umay.attacks[0].baseDamage + " cd=" + umay.attacks[0].baseCooldown + " rng=" + umay.attacks[0].baseRange);
Debug.Log("STAT Umay slow=" + umay.attacks[0].baseSlowOnHit + " dur=" + umay.attacks[0].baseSlowDuration + " aura=" + umay.manaAuraRegenPerSecond + "/" + umay.manaAuraRadius);
Debug.Log("SLOWCOUNT baslangic=" + EnemySlowSystem.ActiveSlowCount);
```

Beklenen:
```
STAT Umay attack=Umay_Nefes dmg=12 cd=0.7 rng=12
STAT Umay slow=0.15 dur=1.5 aura=2/6
SLOWCOUNT baslangic=0
```

- [ ] **Step 2: Slow uygulanışını ve süre dolmasını doğrula**

`execute_code` (düşman spawn edip doğrudan `EnemySlowSystem` üzerinden slow uygular — mermi uçuşu beklemeden):

```csharp
using UnityEngine;

var mgr = EnemyGPUManager.Instance;
if (mgr == null) { Debug.LogError("EnemyGPUManager yok — playmode'da misin?"); }
else
{
    EnemyData ed = Resources.FindObjectsOfTypeAll<EnemyData>()[0];
    EnemyProxy p = mgr.SpawnEnemy(ed, new Vector3(5f, 0f, 5f));
    Debug.Log("SPAWN idx=" + p.gpuIndex);

    // Umay tabani: %15, 1.5sn
    EnemySlowSystem.ApplySlow(p, 0.15f, 1.5f);
    Debug.Log("SLOW1 count=" + EnemySlowSystem.ActiveSlowCount);   // beklenen 1

    // Daha guclu slow (Umay tabani + Umay kupu = min(0.15+0.25, 0.60) = 0.40)
    EnemySlowSystem.ApplySlow(p, 0.40f, 1.5f);
    Debug.Log("SLOW2 count=" + EnemySlowSystem.ActiveSlowCount);   // hala 1 (ayni dusman)

    // Daha zayif slow yuzdeyi dusurmemeli
    EnemySlowSystem.ApplySlow(p, 0.10f, 1.5f);
    Debug.Log("SLOW3 count=" + EnemySlowSystem.ActiveSlowCount);   // hala 1
}
```

Beklenen: `SLOW1 count=1`, `SLOW2 count=1`, `SLOW3 count=1`.

**~2 saniye bekleyip** ayrı bir `execute_code`:

```csharp
Debug.Log("SLOW_EXPIRE count=" + EnemySlowSystem.ActiveSlowCount);
```

Beklenen: `SLOW_EXPIRE count=0` (süre doldu, `Tick` temizledi).

- [ ] **Step 3: Despawn sızıntısını doğrula**

```csharp
using UnityEngine;

var mgr = EnemyGPUManager.Instance;
EnemyData ed = Resources.FindObjectsOfTypeAll<EnemyData>()[0];
EnemyProxy p = mgr.SpawnEnemy(ed, new Vector3(6f, 0f, 6f));
EnemySlowSystem.ApplySlow(p, 0.40f, 30f);      // uzun sureli slow
Debug.Log("LEAK_ONCE count=" + EnemySlowSystem.ActiveSlowCount);   // 1
mgr.DespawnEnemy(p.gpuIndex);
Debug.Log("LEAK_SONRA count=" + EnemySlowSystem.ActiveSlowCount);  // 0 olmali
```

Beklenen: `LEAK_ONCE count=1`, `LEAK_SONRA count=0`. `count=1` kalırsa Task 2 Step 3'teki `DespawnEnemy` kancası eksiktir.

- [ ] **Step 4: Aurayı doğrula — komşu kazanır, Umay kazanmaz**

```csharp
using UnityEngine;

var towers = GridSystem.Instance.GetAllTowers();
Tower umayTower = null;
Tower komsu = null;
for (int i = 0; i < towers.Count; i++)
{
    if (towers[i] == null || towers[i].Data == null) continue;
    if (towers[i].Data.manaAuraRegenPerSecond > 0f) umayTower = towers[i];
    else komsu = towers[i];
}
if (umayTower == null || komsu == null)
{
    Debug.LogWarning("AURA_TEST atlandi — sahada bir Umay ve bir baska kule olmali (elle yerlestir).");
}
else
{
    float d = Vector3.Distance(umayTower.transform.position, komsu.transform.position);
    Debug.Log("AURA_SETUP mesafe=" + d + " yaricap=" + umayTower.Data.manaAuraRadius);
    Debug.Log("AURA_T0 umay=" + umayTower.CurrentMana + " komsu=" + komsu.CurrentMana);
}
```

Kuleleri elle yerleştirdikten sonra (mesafe < 6), **~3 saniye bekleyip**:

```csharp
Debug.Log("AURA_T3 umay=" + umayTower.CurrentMana + " komsu=" + komsu.CurrentMana);
```

Beklenen: `komsu` manası ~+6 artmış (2/sn × 3sn), `umay` manası artmamış (§5 — kendine yok). Umay zaten dolu manadaysa komşunun manasını `TryUseMana` ile düşür veya komşuyu ateş ettir.

- [ ] **Step 5: Üç totemin farklı oynadığını doğrula**

```csharp
using UnityEngine;

string[] isim = new string[] { "Kartal", "Kurt", "Umay" };
for (int i = 0; i < isim.Length; i++)
{
    TowerData t = Resources.Load<TowerData>("TowerData/" + isim[i]);
    TowerAttackData a = t.attacks[0];
    float dps = a.baseCooldown > 0f ? a.baseDamage / a.baseCooldown : 0f;
    Debug.Log("ARKETIP " + t.name + " menzil=" + a.baseRange + " cd=" + a.baseCooldown + " hasar=" + a.baseDamage + " dps=" + dps + " mana/atis=" + a.manaCost + " yerlestirme=" + t.placementManaCost);
}
```

Beklenen: menzil 18 > 12 > 9, cooldown 1.4 > 0.7 > 0.28, DPS'ler 20.0 / 17.1 / 21.4 bandında (birbirine yakın, profiller farklı).

- [ ] **Step 6: Konsolu temizlik için oku, playmode'dan çık**

`read_console` (types: `["error","exception"]`) → **0 hata / 0 exception** (baseline gürültü hariç).
`manage_editor` (action: `stop`).

Oyuncunun başlangıç manası yeni yerleştirme maliyetlerini (30/20/25) karşılıyor mu — hotbar'dan en az iki kule kurulabildiğini gözle doğrula. Karşılamıyorsa maliyetleri düşür ve Task 5 Step 2'yi tekrar çalıştır, roadmap'e not düş.

- [ ] **Step 7: Roadmap'i güncelle**

`docs/superpowers/plans/2026-07-20-fusion-roadmap.md`:

1. Durum Çizelgesi'nde Faz 3 satırını `TASLAK` → `DONE`, `[ ]` → `[x]` yap.
2. "Omurga Kararları"na ekle:

```markdown
14. **Slow tek merkezden yönetilir**: `EnemySlowSystem` (GPU) + `Enemy.ApplySlow` (CPU). Kural: yüzde = max(mevcut, yeni), bitiş = max(mevcut, now+süre) — en güçlü kazanır, vuruş süreyi yeniler. `EnemyGPUManager.SetSpeedMultiplier` SET semantiğidir, bu yüzden tablodaki etkin değer tek doğruluk kaynağıdır; kuleler doğrudan `SetSpeedMultiplier` ÇAĞIRMAZ. `gpuIndex` free-list'ten geri dönüştüğü için `DespawnEnemy` içinde `EnemySlowSystem.OnEnemyDespawned` çağrısı ZORUNLUDUR. Slow yalnız doğrudan isabette uygulanır (splash/pierce hariç, v1).
15. **Aura deseni**: `TowerData.manaAuraRegenPerSecond/manaAuraRadius > 0` ise `Tower.Initialize` `TowerManaAura` ekler. Aura kendine uygulanmaz (§5), verirken kaynak kulenin manasından harcamaz (v1), pasif/ölü kule aura vermez. Yeni aura tipleri (Faz 6 Kam, Faz 8 Ötüken) bu deseni izler: TowerData alanı + ayrı MonoBehaviour + Initialize'de koşullu ekleme.
```

3. "Balans Placeholder Kayıtları" tablosuna ekle:

```markdown
| Umay taban slow %15 / 1.5sn | §6 | `Umay_Nefes.asset` baseSlowOnHit/baseSlowDuration |
| Umay aura 2 mana/sn, yarıçap 6 | §6 | `Umay.asset` manaAuraRegenPerSecond/manaAuraRadius |
| Üç totem arketip statları (menzil 18/9/12, cd 1.4/0.28/0.7, hasar 28/6/12) | §6 | `Kartal_Ok`/`Kurt_Isirik`/`Umay_Nefes` asset'leri |
| Totem HP/mana/yerleştirme (120-100-140 / 250 / 30-20-25) | §11 | `Resources/TowerData/*.asset` |
```

4. "Bilinen Riskler" altındaki "Kule arası slow birleşimi tasarımda tanımsız" maddesini çöz olarak işaretle (Omurga #14'e taşındı).
5. Durum Günlüğü'ne satır ekle:

```markdown
- 2026-07-21 — **Faz 3 TAMAMLANDI** (subagent-driven, 6 task). Slow altyapısı: `SlowTable` (FusionCore, 7 EditMode testi) + `EnemySlowSystem` (GPU köprüsü, despawn'da slot temizliği, Update tick) + `TowerAttackData.baseSlowOnHit/Duration` + `GetEffectiveSlowOnHit/Duration` + GPU/CPU isabet kancaları. Umay aurası: `TowerManaAura` (1sn tick, accumulator, kendisi hariç) + TowerData aura alanları + `Tower.Initialize` koşullu ekleme. Arketipler: `Kartal_Ok`/`Kurt_Isirik`/`Umay_Nefes` SO'ları + debug statlarının (maxMana 1000000) normalizasyonu. Playmode doğrulandı (slow uygulanma/süre dolma/despawn sızıntısı yok, aura komşuya veriyor kendine vermiyor). **Açık işler (bloklamaz):** (a) slow görsel geri bildirimi yok (mavi tint/VFX) → Faz 9; (b) splash/pierce slow uygulamıyor (v1 kararı); (c) yerleştirme maliyetleri 30/20/25 placeholder → Faz 9 balans passı.
```

- [ ] **Step 8: Commit**

```bash
git add docs/superpowers/plans/2026-07-20-fusion-roadmap.md docs/superpowers/plans/2026-07-20-fusion-03-totem-kimlikleri.md
git commit -m "faz3: totem kimlikleri tamamlandi — roadmap Durum/Omurga/gunluk guncellendi"
```

---

## Kabul Kriterleri (faz kapanış kontrolü)

1. **Slow**: Umay'ın tek vuruşu %15 slow uygular; Umay küpüyle `EffectiveSlow` %40'a çıkar (cap %60); süresi biten düşman tam hıza döner; despawn edilen proxy tabloda sızıntı bırakmaz (`ActiveSlowCount == 0`).
2. **Aura**: yalnız menzildeki DİĞER kuleler mana kazanır, Umay kendisi kazanmaz; mana tam sayı; pasif kule aura vermez.
3. **Arketipler**: menzil 18/9/12, cooldown 1.4/0.28/0.7 — üç totem hissedilir biçimde farklı; DPS'ler 17-22 bandında dengeli.
4. **Testler**: EditMode 15/15 geçiyor (8 `ModifierMathTests` + 7 `SlowTableTests`).
5. **Derleme**: `read_console` temiz; playmode'da 0 exception.

## Bilinen Sınırlar (Faz 3 kapsamı dışı, kasıtlı)

- Slow'un görsel geri bildirimi yok (mavi tint / ayak izi VFX) → Faz 9.
- Splash/pierce slow uygulamaz — yalnız doğrudan isabet.
- Aura'nın menzil göstergesi (gizmo/decal) yok → Faz 9.
- `GridSystem.GetAllTowers()` her aura tick'inde liste allocate eder (1/sn, Umay başına) — profiler'da sorun çıkarsa Faz 9'da cache'lenir.
- Yıldız kimlikleri (Semrük/Tulpar/…) Faz 4'ün konusu; bu faz yalnız taban arketiplerini kurar.
