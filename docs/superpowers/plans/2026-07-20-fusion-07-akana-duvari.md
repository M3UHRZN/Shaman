# Faz 7 — Ak Ana Güç Duvarı — Implementation Plan

> **Durum: DONE** (2026-07-26). Uygulama, otomatik doğrulamalar ve kullanıcı görsel kontrolü tamamlandı.
>
> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** İki Ak Ana arasında fiziksel yolu kapatmayan bir enerji perdesi kur; perdeden geçen düşmanlara ağır Burn DoT + ağır slow uygula, yalnız düşman mermilerini sınırlı kalkan enerjisiyle yok et ve eşsiz Ak Ana'ya daha hafif bir halka cezası ver.

**Architecture:** Ak Ana kimliği `Tower.ConfigureIdentityComponents` tarafından eklenen `AkAnaWallAnchor` component'iyle temsil edilir. Anchor'lar sahne bağımsız statik `AkAnaWallRegistry`ye kaydolur; registry yalnız register/unregister olaylarında saf `MutualNearestPairing` sonucunu yeniden hesaplar ve aktif `AkAnaWall` entity'lerini kurar. Eşleşme, geometri ve kalkan kapasitesi `Shaman.FusionCore` içinde Unity'den bağımsız test edilir; runtime ceza yazımı mevcut `EnemyDotSystem` ve `EnemySlowSystem` üzerinden yapılır.

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode (`Shaman.FusionCore.Tests`), UnityMCP (`refresh_unity`, `read_console`, `run_tests`, `execute_code`).

## Global Constraints

Bu bölüm HER görevin gereksinimlerine dahildir.

- `SampleScene.unity` kullanıcıya aittir: açılabilir/Play Mode'da kullanılabilir ama **kaydedilmez, stage edilmez, değiştirilmez**. Faz 7 sahne wiring'i istemez.
- Yeni singleton yoktur. `AkAnaWallRegistry` static olay registry'sidir; `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` ile static state sıfırlanır.
- `Shaman.FusionCore` saf kalır: `using UnityEngine` yok; zaman `now`, konumlar `float x/z` olarak verilir.
- GPU proximity: `EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, listBuffer)`; CPU proximity: `SpatialGrid.Instance.GetEnemiesInRadius`. `Physics.OverlapSphere` yasaktır.
- GPU hasarı yalnız `proxy.TakeDamage`; GPU slow yalnız `EnemySlowSystem.ApplySlow`.
- Ak Ana sürekli alanı `SlowChannel.AkAnaWall` kullanır; `Tower` ve `PlayerAura` kanallarının sürelerini uzatmaz.
- Düşman mermisi pool'da kalır. Kalkan `EnemyProjectile.DestroyByShield()` üzerinden `SimpleObjectPool.ReturnToPool` çağırır; `Destroy(projectile)` yoktur.
- Duvar fiziksel engel değildir: collider, `Wall` tag'i, obstacle/provider/compute yazımı yoktur.
- Kalıcı duvar entity'si gameplay yapısıdır; olay anında yaratılır ve eşleşme değişince kaldırılır. Kısa ömürlü VFX/mermi yaratılmaz.
- Static kayıt/event temizliği `OnDisable`/`OnDestroy` ve subsystem reset ile yapılır.
- Update maliyetleri `_nextLogicUpdateTime`; mesafe karşılaştırmaları kare mesafe ile yapılır.
- Yorumlar Türkçe; `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` sabit.
- Faz 7 v1 balans değerleri: link 8, duvar yarı-kalınlık 0.75, tick 0.25 sn, Burn 24 DPS/0.75 sn, slow %55/0.75 sn, kalkan 5 mermi/4 sn, solo halka yarıçap 2.5, Burn 8 DPS/0.75 sn, slow %25/0.75 sn. Faz 9 bunları tune eder; Faz 7'de sıfır/değersiz alan bırakılmaz.
- Her görev sonunda: `refresh_unity` → `read_console` (0 compile error) → `run_tests` (EditMode) → yalnız görev dosyalarını `git add <paths>` → commit. `git add -A` yasaktır.
- Başlangıç doğrulama tabanı Faz 6 kapanışındaki **93/93 PASS**'tir. Task 1 sonunda 99, Task 2 sonunda 108 test beklenir; sonraki görevlerde 108'in altına düşmek başarısızlıktır.

## Kapsam

- **IN:** karşılıklı-en-yakın eşleşme, kalıcı placement sıra numarası, retroaktif Ak Ana uyanışı/kimlik kaybı, duvar Burn+slow, solo halka, düşman mermisi aktif listesi, swept segment testi, 5 mermi kapasitesi ve 4 sn tam dolum, basit enerji perdesi prefabı, save/load ve soak doğrulaması.
- **OUT:** boss/özel mermi istisnası, dost mermisi sınıflandırma sistemi, fiziksel yol kapatma, collider, obstacle buffer, compute shader, Ötüken kubbesi, final ses/ikon/balans cilası.

## Dosya Haritası

| Dosya | Sorumluluk |
|---|---|
| `Assets/meuthings/Scripts/FusionCore/AkAnaPairing.cs` | Create — karşılıklı-en-yakın çiftleri saf ve deterministik hesaplar |
| `Assets/meuthings/Scripts/FusionCore/AkAnaShieldState.cs` | Create — kapasite/tükenme/tam dolum zamanını saf yönetir |
| `Assets/meuthings/Scripts/FusionCore/SegmentMath.cs` | Create — XZ nokta-segment ve segment-segment kare mesafeleri |
| `Assets/meuthings/Tests/EditMode/AkAnaMechanicsTests.cs` | Create — pairing, geometri ve kalkan testleri |
| `Assets/meuthings/Scripts/FusionCore/SlowTable.cs` | Modify — `SlowChannel.AkAnaWall`, kanal sayısı 3 |
| `Assets/meuthings/Tests/EditMode/SlowTableTests.cs` | Modify — Ak Ana kanal izolasyonu regresyonu |
| `Assets/meuthings/Scripts/Building/TowerSaveData.cs` | Modify — `long placementOrder` |
| `Assets/meuthings/Scripts/Building/Tower.cs` | Modify — kalıcı sıra, anchor wiring'i |
| `Assets/meuthings/Scripts/Utils/SaveManager.cs` | Modify — sıra numarasını Initialize öncesinde restore eder |
| `Assets/meuthings/Scripts/Building/TowerData.cs` | Modify — Ak Ana duvar/halka/kalkan alanları |
| `Assets/Resources/TowerData/AkAna.asset` | Modify — kesin v1 değerleri ve prefab referansı |
| `Assets/meuthings/Scripts/Enemy/EnemyProjectile.cs` | Modify — aktif liste, önceki pozisyon, kalkanla pool'a iade |
| `Assets/meuthings/Scripts/Building/AkAnaWallAnchor.cs` | Create — kimlik yaşam döngüsü, solo halka tick'i |
| `Assets/meuthings/Scripts/Building/AkAnaWallRegistry.cs` | Create — anchor registry, olay-bazlı yeniden eşleşme, wall ownership |
| `Assets/meuthings/Scripts/Building/AkAnaWall.cs` | Create — segment cezası, swept projectile shield, görsel hizalama |
| `Assets/meuthings/Materials/AkAnaWall.mat` | Create — URP translucent cyan materyal |
| `Assets/meuthings/Prefabs/Building/AkAnaWall.prefab` | Create — collider'sız kalıcı duvar entity'si |
| `Assets/meuthings/Prefabs/Building/AkAnaSoloField.prefab` | Create — collider'sız eşsiz-Ak-Ana ceza alanı telegraph'ı |
| `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | Modify — Faz 7 DONE yalnız final doğrulamadan sonra |
| `.superpowers/sdd/progress.md` | Modify — görev commit/test ledger'i; ignore ise yalnız bu dosya `git add -f` |

---

## Task 1: Saf karşılıklı-en-yakın eşleşme

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/AkAnaPairing.cs`
- Create: `Assets/meuthings/Tests/EditMode/AkAnaMechanicsTests.cs`

**Interfaces:**
- Produces: `AkAnaNode`, `AkAnaPair`, `MutualNearestPairing.Compute(IReadOnlyList<AkAnaNode>, List<AkAnaPair>)`.
- Pair sonucu input sırasından bağımsızdır; tie-break sırası mesafe → küçük `placementOrder` → küçük `key`.

- [x] **Step 1: Altı RED testi yaz**

`AkAnaMechanicsTests.cs` içine şu testleri ekle:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class AkAnaMechanicsTests
{
private static AkAnaNode N(int key, float x, float z, long order, float range = 8f)
    => new AkAnaNode(key, x, z, range, order);

    [Test]
    public void Pairing_IkiMenzilIciDugum_TekCiftKurulur()
    {
        var nodes = new[] { N(1, 0f, 0f, 1), N(2, 5f, 0f, 2) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(1, 2) }, pairs);
    }

    [Test]
    public void Pairing_TekYonluMenzil_CiftKurulmaz()
    {
        var nodes = new[] { N(1, 0f, 0f, 1, 8f), N(2, 6f, 0f, 2, 4f) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        Assert.AreEqual(0, pairs.Count);
    }

    [Test]
    public void Pairing_A_B_Gorur_B_CyiSecer_YalnizBCKurulur()
    {
        var nodes = new[] { N(1, 0f, 0f, 1), N(2, 5f, 0f, 2), N(3, 6f, 0f, 3) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(2, 3) }, pairs);
    }

    [Test]
    public void Pairing_EsitMesafe_ErkenYerlesenKazanir()
    {
        var nodes = new[] { N(1, 0f, 0f, 30), N(2, -2f, 0f, 20), N(3, 2f, 0f, 10) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(1, 3) }, pairs);
    }

    [Test]
    public void Pairing_DortDugum_HerDugumEnFazlaBirCifteGirer()
    {
        var nodes = new[]
        {
            N(1, 0f, 0f, 1), N(2, 1f, 0f, 2),
            N(3, 10f, 0f, 3), N(4, 11f, 0f, 4)
        };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(1, 2), new AkAnaPair(3, 4) }, pairs);
    }

    [Test]
    public void Pairing_InputSirasiDegisseDeAyniKeyCiftleriDoner()
    {
        var first = new[] { N(1, 0f, 0f, 1), N(2, 1f, 0f, 2), N(3, 10f, 0f, 3), N(4, 11f, 0f, 4) };
        var reversed = new[] { first[3], first[2], first[1], first[0] };
        var a = new List<AkAnaPair>();
        var b = new List<AkAnaPair>();
        MutualNearestPairing.Compute(first, a);
        MutualNearestPairing.Compute(reversed, b);
        CollectionAssert.AreEqual(a, b);
    }
}
```

- [x] **Step 2: RED doğrula**

`refresh_unity` → `read_console`. Ardından `run_tests(EditMode, test_names=["AkAnaMechanicsTests"])`.

Expected: compile/test FAIL; `AkAnaNode`/`MutualNearestPairing` henüz yok.

- [x] **Step 3: Saf implementasyonu yaz**

`AkAnaPairing.cs` sözleşmesi:

```csharp
using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    public readonly struct AkAnaNode
    {
        public readonly int key;
        public readonly float x;
        public readonly float z;
        public readonly float linkRange;
        public readonly long placementOrder;

        public AkAnaNode(int key, float x, float z, float linkRange, long placementOrder)
        {
            this.key = key;
            this.x = x;
            this.z = z;
            this.linkRange = linkRange;
            this.placementOrder = placementOrder;
        }
    }

    public readonly struct AkAnaPair : IEquatable<AkAnaPair>
    {
        public readonly int firstKey;
        public readonly int secondKey;

        public AkAnaPair(int a, int b)
        {
            firstKey = Math.Min(a, b);
            secondKey = Math.Max(a, b);
        }

        public bool Equals(AkAnaPair other)
            => firstKey == other.firstKey && secondKey == other.secondKey;
        public override bool Equals(object obj) => obj is AkAnaPair other && Equals(other);
        public override int GetHashCode() => (firstKey * 397) ^ secondKey;
    }

    public static class MutualNearestPairing
    {
        private const float DISTANCE_EPSILON = 0.0001f;

        public static void Compute(IReadOnlyList<AkAnaNode> nodes, List<AkAnaPair> pairsOut)
        {
            if (pairsOut == null) throw new ArgumentNullException(nameof(pairsOut));
            pairsOut.Clear();
            if (nodes == null || nodes.Count < 2) return;

            int[] nearest = new int[nodes.Count];
            for (int i = 0; i < nearest.Length; i++) nearest[i] = -1;

            for (int i = 0; i < nodes.Count; i++)
            {
                AkAnaNode source = nodes[i];
                float rangeSq = source.linkRange * source.linkRange;
                float bestDistanceSq = float.MaxValue;

                for (int j = 0; j < nodes.Count; j++)
                {
                    if (i == j) continue;
                    AkAnaNode candidate = nodes[j];
                    float dx = candidate.x - source.x;
                    float dz = candidate.z - source.z;
                    float distanceSq = dx * dx + dz * dz;
                    if (distanceSq > rangeSq) continue;

                    int current = nearest[i];
                    bool closer = distanceSq < bestDistanceSq - DISTANCE_EPSILON;
                    bool tied = Math.Abs(distanceSq - bestDistanceSq) <= DISTANCE_EPSILON;
                    bool earlier = current < 0 ||
                        candidate.placementOrder < nodes[current].placementOrder ||
                        (candidate.placementOrder == nodes[current].placementOrder &&
                         candidate.key < nodes[current].key);

                    if (!closer && !(tied && earlier)) continue;
                    nearest[i] = j;
                    bestDistanceSq = distanceSq;
                }
            }

            for (int i = 0; i < nearest.Length; i++)
            {
                int j = nearest[i];
                if (j < 0 || nearest[j] != i) continue;
                if (nodes[i].key < nodes[j].key)
                    pairsOut.Add(new AkAnaPair(nodes[i].key, nodes[j].key));
            }

            pairsOut.Sort((a, b) =>
            {
                int first = a.firstKey.CompareTo(b.firstKey);
                return first != 0 ? first : a.secondKey.CompareTo(b.secondKey);
            });
        }
    }
}
```

- [x] **Step 4: GREEN + tam regresyon**

`refresh_unity` → `read_console` (0 error) → `run_tests(EditMode)`.

Expected: **99/99 PASS**.

- [x] **Step 5: Commit**

```powershell
git add Assets/meuthings/Scripts/FusionCore/AkAnaPairing.cs `
        Assets/meuthings/Scripts/FusionCore/AkAnaPairing.cs.meta `
        Assets/meuthings/Tests/EditMode/AkAnaMechanicsTests.cs `
        Assets/meuthings/Tests/EditMode/AkAnaMechanicsTests.cs.meta
git commit -m "faz7: add deterministic Ak Ana pairing core"
```

---

## Task 2: Segment geometrisi, kalkan state'i ve ayrı slow kanalı

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/SegmentMath.cs`
- Create: `Assets/meuthings/Scripts/FusionCore/AkAnaShieldState.cs`
- Modify: `Assets/meuthings/Tests/EditMode/AkAnaMechanicsTests.cs`
- Modify: `Assets/meuthings/Scripts/FusionCore/SlowTable.cs`
- Modify: `Assets/meuthings/Tests/EditMode/SlowTableTests.cs`

**Interfaces:**
- Produces: `SegmentMath.PointToSegmentDistanceSquared`, `SegmentMath.SegmentToSegmentDistanceSquared`.
- Produces: `AkAnaShieldState.Reset`, `Refresh`, `TryAbsorb`, `Remaining`, `IsAvailable`.
- Produces: `SlowChannel.AkAnaWall = 2`; eski enum değerleri değişmez.

- [x] **Step 1: Dokuz RED test ekle**

`AkAnaMechanicsTests.cs` sınıfının kapanışından önce sekiz test:

```csharp
[Test]
public void PointDistance_NoktaSegmentUzerinde_Sifirdir()
    => Assert.AreEqual(0f, SegmentMath.PointToSegmentDistanceSquared(2f, 0f, 0f, 0f, 4f, 0f), 1e-5f);

[Test]
public void PointDistance_UcunDisinda_EnYakinUcuKullanir()
    => Assert.AreEqual(4f, SegmentMath.PointToSegmentDistanceSquared(6f, 0f, 0f, 0f, 4f, 0f), 1e-5f);

[Test]
public void SegmentDistance_KesisenSegmentler_Sifirdir()
    => Assert.AreEqual(0f, SegmentMath.SegmentToSegmentDistanceSquared(
        0f, 0f, 4f, 0f, 2f, -2f, 2f, 2f), 1e-5f);

[Test]
public void SegmentDistance_ParalelSegmentler_DogruKareMesafeyiDoner()
    => Assert.AreEqual(9f, SegmentMath.SegmentToSegmentDistanceSquared(
        0f, 0f, 4f, 0f, 0f, 3f, 4f, 3f), 1e-5f);

[Test]
public void Shield_BesMermiyiYutar_AltincidaKapali()
{
    var shield = new AkAnaShieldState();
    shield.Reset(5, 4f);
    for (int i = 0; i < 5; i++) Assert.IsTrue(shield.TryAbsorb(0f));
    Assert.IsFalse(shield.TryAbsorb(0f));
    Assert.AreEqual(0, shield.Remaining);
}

[Test]
public void Shield_CooldownOncesiDolmaz()
{
    var shield = new AkAnaShieldState();
    shield.Reset(1, 4f);
    Assert.IsTrue(shield.TryAbsorb(10f));
    shield.Refresh(13.99f);
    Assert.IsFalse(shield.IsAvailable);
}

[Test]
public void Shield_CooldownSonundaTamDolar()
{
    var shield = new AkAnaShieldState();
    shield.Reset(2, 4f);
    shield.TryAbsorb(10f);
    shield.TryAbsorb(10f);
    shield.Refresh(14f);
    Assert.AreEqual(2, shield.Remaining);
}

[Test]
public void Shield_Reset_YeniKapasiteyiUygular()
{
    var shield = new AkAnaShieldState();
    shield.Reset(5, 4f);
    shield.TryAbsorb(0f);
    shield.Reset(3, 2f);
    Assert.AreEqual(3, shield.Remaining);
}
```

`SlowTableTests.cs` içine bir test:

```csharp
[Test]
public void Apply_AkAnaWallKanali_TowerSuresiniUzatmaz()
{
    var table = new SlowTable();
    table.Apply(4, SlowChannel.Tower, 0.45f, 1f, 0f);
    table.Apply(4, SlowChannel.AkAnaWall, 0.55f, 0.75f, 0.8f);

    var changed = new List<int>();
    table.Tick(1.1f, changed);

    Assert.IsTrue(table.TryGetSlow(4, out float percent));
    Assert.AreEqual(0.55f, percent, 1e-5f);
    Assert.AreEqual(1, table.Count, "Tower kaydı dolmalı; duvar kanalı tek başına kalmalı");
}
```

- [x] **Step 2: RED doğrula**

`refresh_unity` → `read_console` → `run_tests(EditMode, test_names=["AkAnaMechanicsTests","SlowTableTests"])`.

Expected: yeni tip/metotlar bulunamadığı için FAIL.

- [x] **Step 3: Saf tipleri uygula**

`SegmentMath.cs`:

```csharp
using System;

namespace Shaman.FusionCore
{
    public static class SegmentMath
    {
        private const float EPSILON = 0.00001f;

        public static float PointToSegmentDistanceSquared(
            float px, float pz, float ax, float az, float bx, float bz)
        {
            float abx = bx - ax;
            float abz = bz - az;
            float lengthSq = abx * abx + abz * abz;
            if (lengthSq <= EPSILON)
            {
                float dx = px - ax;
                float dz = pz - az;
                return dx * dx + dz * dz;
            }

            float t = ((px - ax) * abx + (pz - az) * abz) / lengthSq;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            float qx = ax + abx * t;
            float qz = az + abz * t;
            float qdx = px - qx;
            float qdz = pz - qz;
            return qdx * qdx + qdz * qdz;
        }

        public static float SegmentToSegmentDistanceSquared(
            float ax, float az, float bx, float bz,
            float cx, float cz, float dx, float dz)
        {
            if (Intersects(ax, az, bx, bz, cx, cz, dx, dz)) return 0f;
            return Math.Min(
                Math.Min(PointToSegmentDistanceSquared(ax, az, cx, cz, dx, dz),
                         PointToSegmentDistanceSquared(bx, bz, cx, cz, dx, dz)),
                Math.Min(PointToSegmentDistanceSquared(cx, cz, ax, az, bx, bz),
                         PointToSegmentDistanceSquared(dx, dz, ax, az, bx, bz)));
        }

        private static bool Intersects(float ax, float az, float bx, float bz,
            float cx, float cz, float dx, float dz)
        {
            float o1 = Orientation(ax, az, bx, bz, cx, cz);
            float o2 = Orientation(ax, az, bx, bz, dx, dz);
            float o3 = Orientation(cx, cz, dx, dz, ax, az);
            float o4 = Orientation(cx, cz, dx, dz, bx, bz);
            if (((o1 > EPSILON && o2 < -EPSILON) || (o1 < -EPSILON && o2 > EPSILON)) &&
                ((o3 > EPSILON && o4 < -EPSILON) || (o3 < -EPSILON && o4 > EPSILON)))
                return true;

            return (Math.Abs(o1) <= EPSILON && OnSegment(ax, az, bx, bz, cx, cz)) ||
                   (Math.Abs(o2) <= EPSILON && OnSegment(ax, az, bx, bz, dx, dz)) ||
                   (Math.Abs(o3) <= EPSILON && OnSegment(cx, cz, dx, dz, ax, az)) ||
                   (Math.Abs(o4) <= EPSILON && OnSegment(cx, cz, dx, dz, bx, bz));
        }

        private static float Orientation(float ax, float az, float bx, float bz, float px, float pz)
            => (bx - ax) * (pz - az) - (bz - az) * (px - ax);

        private static bool OnSegment(float ax, float az, float bx, float bz, float px, float pz)
            => px >= Math.Min(ax, bx) - EPSILON && px <= Math.Max(ax, bx) + EPSILON &&
               pz >= Math.Min(az, bz) - EPSILON && pz <= Math.Max(az, bz) + EPSILON;
    }
}
```

`AkAnaShieldState` tam sözleşmesi:

```csharp
namespace Shaman.FusionCore
{
    public struct AkAnaShieldState
    {
        private int _capacity;
        private int _remaining;
        private float _rechargeDuration;
        private float _rechargeAt;

        public int Remaining => _remaining;
        public bool IsAvailable => _remaining > 0;

        public void Reset(int capacity, float rechargeDuration)
        {
            _capacity = capacity > 0 ? capacity : 0;
            _remaining = _capacity;
            _rechargeDuration = rechargeDuration > 0f ? rechargeDuration : 0f;
            _rechargeAt = float.PositiveInfinity;
        }

        public void Refresh(float now)
        {
            if (_remaining > 0 || now < _rechargeAt) return;
            _remaining = _capacity;
            _rechargeAt = float.PositiveInfinity;
        }

        public bool TryAbsorb(float now)
        {
            Refresh(now);
            if (_remaining <= 0) return false;
            _remaining--;
            if (_remaining == 0) _rechargeAt = now + _rechargeDuration;
            return true;
        }
    }
}
```

`SlowTable.cs` değişikliği:

```csharp
public enum SlowChannel
{
    Tower = 0,
    PlayerAura = 1,
    AkAnaWall = 2
}

private const int CHANNEL_COUNT = 3;
```

- [x] **Step 4: GREEN + regresyon**

`refresh_unity` → `read_console` (0 error) → `run_tests(EditMode)`.

Expected: **108/108 PASS**.

- [x] **Step 5: Commit**

```powershell
git add Assets/meuthings/Scripts/FusionCore/SegmentMath.cs `
        Assets/meuthings/Scripts/FusionCore/SegmentMath.cs.meta `
        Assets/meuthings/Scripts/FusionCore/AkAnaShieldState.cs `
        Assets/meuthings/Scripts/FusionCore/AkAnaShieldState.cs.meta `
        Assets/meuthings/Scripts/FusionCore/SlowTable.cs `
        Assets/meuthings/Tests/EditMode/AkAnaMechanicsTests.cs `
        Assets/meuthings/Tests/EditMode/SlowTableTests.cs
git commit -m "faz7: add wall geometry and shield state"
```

---

## Task 3: Kalıcı placement order ve Ak Ana veri sözleşmesi

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerSaveData.cs`
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`
- Modify: `Assets/meuthings/Scripts/Utils/SaveManager.cs`
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Modify: `Assets/Resources/TowerData/AkAna.asset`

**Interfaces:**
- `Tower.Initialize(TowerData data, Vector2Int gridPos, long restoredPlacementOrder = 0)`.
- `Tower.PlacementOrder` ve `TowerSaveData.placementOrder`.
- `TowerData` Ak Ana alanları Task 5-6 tarafından tüketilir.

- [x] **Step 1: Placement order'ı implement et**

`Tower` alan/property ve Initialize başı:

```csharp
private static long _nextPlacementOrder;
[SerializeField] private long _placementOrder;
public long PlacementOrder => _placementOrder;

public void Initialize(TowerData data, Vector2Int gridPos, long restoredPlacementOrder = 0)
{
    _data = data;
    _gridPosition = gridPos;
    if (restoredPlacementOrder > 0)
    {
        _placementOrder = restoredPlacementOrder;
        if (_nextPlacementOrder < restoredPlacementOrder)
            _nextPlacementOrder = restoredPlacementOrder;
    }
    else
    {
        _placementOrder = ++_nextPlacementOrder;
    }
    // mevcut Initialize gövdesi aynı sırayla devam eder
}
```

`GetSaveData` `placementOrder = _placementOrder` yazar. `TowerSaveData`ya `public long placementOrder;` ekle. `SaveManager.LoadBuildingData` çağrısı:

```csharp
tower.Initialize(towerType, towerData.gridPosition, towerData.placementOrder);
```

Eski kayıtta `0` gelir; yükleme sırası ilk kalıcı sırayı üretir ve sonraki save bunu yazar.

- [x] **Step 2: Ak Ana alanlarını TowerData'ya ekle**

```csharp
[Header("Ak Ana — Güç Duvarı (FUSION_DESIGN §7)")]
public GameObject akAnaWallPrefab;
public GameObject akAnaSoloFieldPrefab;
public float akAnaLinkRange = 0f;
public float akAnaWallHalfWidth = 0.75f;
public float akAnaEffectTickInterval = 0.25f;
public float akAnaWallBurnDps = 0f;
public float akAnaWallBurnDuration = 0.75f;
[Range(0f, 0.95f)] public float akAnaWallSlowPercent = 0f;
public float akAnaWallSlowDuration = 0.75f;
public int akAnaShieldCapacity = 0;
public float akAnaShieldRechargeDuration = 4f;
public float akAnaSoloRadius = 0f;
public float akAnaSoloBurnDps = 0f;
[Range(0f, 0.95f)] public float akAnaSoloSlowPercent = 0f;
```

Ak Ana kimlik koşulu `akAnaLinkRange > 0f`; diğer 12 TowerData varsayılan `0` ile davranış kazanmaz.

- [x] **Step 3: AkAna.asset kesin değerlerini yaz**

`Assets/Resources/TowerData/AkAna.asset`:

```yaml
  akAnaWallPrefab: {fileID: 0}
  akAnaSoloFieldPrefab: {fileID: 0}
  akAnaLinkRange: 8
  akAnaWallHalfWidth: 0.75
  akAnaEffectTickInterval: 0.25
  akAnaWallBurnDps: 24
  akAnaWallBurnDuration: 0.75
  akAnaWallSlowPercent: 0.55
  akAnaWallSlowDuration: 0.75
  akAnaShieldCapacity: 5
  akAnaShieldRechargeDuration: 4
  akAnaSoloRadius: 2.5
  akAnaSoloBurnDps: 8
  akAnaSoloSlowPercent: 0.25
```

Prefab referansı Task 6'da atomik olarak oluşturulup bağlanır; bu görev sonunda runtime component henüz alanları tüketmediği için davranış değişmez.

- [x] **Step 4: Compile, save round-trip smoke ve regresyon**

`refresh_unity` → `read_console`. `execute_code` ile iki geçici Tower oluştur: ilki `Initialize(..., 42)`, ikincisi normal `Initialize(...)`. Assert ilk `PlacementOrder == 42`, `GetSaveData().placementOrder == 42`, ikinci sıra `43`; geçici GO/SO'ları temizle.

Ardından `run_tests(EditMode)`; Expected **108/108 PASS**.

- [x] **Step 5: Commit**

```powershell
git add Assets/meuthings/Scripts/Building/TowerSaveData.cs `
        Assets/meuthings/Scripts/Building/Tower.cs `
        Assets/meuthings/Scripts/Utils/SaveManager.cs `
        Assets/meuthings/Scripts/Building/TowerData.cs `
        Assets/Resources/TowerData/AkAna.asset
git commit -m "faz7: persist tower placement order and Ak Ana data"
```

---

## Task 4: EnemyProjectile aktif registry ve shield dönüşü

**Files:**
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyProjectile.cs`

**Interfaces:**
- Produces: `EnemyProjectile.ActiveProjectiles`, `PreviousPosition`, `DestroyByShield()`.
- Dost oyuncu/kule mermileri bu tipe sahip olmadığı için registry'ye girmez ve duvardan etkilenmez.

- [x] **Step 1: Aktif listeyi pool yaşam döngüsüne bağla**

```csharp
private static readonly List<EnemyProjectile> _activeProjectiles = new();
public static IReadOnlyList<EnemyProjectile> ActiveProjectiles => _activeProjectiles;
public Vector3 PreviousPosition { get; private set; }

public void OnSpawnFromPool()
{
    _hasHit = false;
    _spawnTime = Time.time;
    PreviousPosition = transform.position;
    if (!_activeProjectiles.Contains(this)) _activeProjectiles.Add(this);
    if (PlayerStats.Instance != null) _playerTransform = PlayerStats.Instance.transform;
}

public void OnReturnToPool()
{
    _activeProjectiles.Remove(this);
    _playerTransform = null;
}

private void OnDisable() => _activeProjectiles.Remove(this);
```

`Update` içinde hareketten hemen önce `PreviousPosition = transform.position;` yaz. Public kalkan API'si:

```csharp
public bool DestroyByShield()
{
    if (_hasHit || !isActiveAndEnabled) return false;
    _hasHit = true;
    ReturnToPool();
    return true;
}
```

Static listeyi `SubsystemRegistration` reset metoduyla temizle; scene/domain reload kapalıyken eski Unity-null referansı kalmasın.

- [x] **Step 2: PlayMode yaşam döngüsü smoke'u**

Play Mode'da geçici EnemyProjectile üret, `OnSpawnFromPool` çağır ve listede olduğunu doğrula. `DestroyByShield()` sonrası false değil true, GO inactive ve listede yok olmalı. Aynı mermiye ikinci çağrı false dönmeli. Obje temizlenir; sahne kaydedilmez.

- [x] **Step 3: Zorunlu doğrulama zinciri**

`refresh_unity` → `read_console` (0 error) → `run_tests(EditMode)`; Expected **108/108 PASS**.

- [x] **Step 4: Commit**

```powershell
git add Assets/meuthings/Scripts/Enemy/EnemyProjectile.cs
git commit -m "faz7: expose pooled enemy projectiles to shields"
```

---

## Task 5: Ak Ana anchor registry ve olay-bazlı duvar yaşam döngüsü

**Files:**
- Create: `Assets/meuthings/Scripts/Building/AkAnaWallAnchor.cs`
- Create: `Assets/meuthings/Scripts/Building/AkAnaWallRegistry.cs`
- Create: `Assets/meuthings/Scripts/Building/AkAnaWall.cs` (bu görevde yaşam döngüsü + görsel hizalama; efekt Task 6)
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs`

**Interfaces:**
- `AkAnaWallAnchor.Configure(Tower, TowerData)`, `SetPaired(bool)`, `IsPaired`.
- `AkAnaWallRegistry.Register/Unregister/Recompute`, `ActiveAnchorCount`, `ActiveWallCount`.
- `AkAnaWall.Configure(AkAnaWallAnchor, AkAnaWallAnchor)`, `Deactivate()`.

- [x] **Step 1: Anchor yaşam döngüsünü yaz**

Anchor `OnEnable`da yalnız `_tower != null && _data != null` ise kaydolur; `OnDisable`da kaydı siler. `Configure` eski kaydı kaldırıp tower/data'yı atar ve aktifse yeniden register eder. Task 5 sürümü:

```csharp
using UnityEngine;

public sealed class AkAnaWallAnchor : MonoBehaviour
{
    private Tower _tower;
    private TowerData _data;

    public Tower Tower => _tower;
    public TowerData Data => _data;
    public bool IsPaired { get; private set; }

    public void Configure(Tower tower, TowerData data)
    {
        if (isActiveAndEnabled && _tower != null && _data != null)
            AkAnaWallRegistry.Unregister(this);
        _tower = tower;
        _data = data;
        if (isActiveAndEnabled && _tower != null && _data != null)
            AkAnaWallRegistry.Register(this);
    }

    public void SetPaired(bool paired) => IsPaired = paired;

    private void OnEnable()
    {
        Tower.OnTowerDestroyed += HandleTowerDestroyed;
        if (_tower != null && _data != null) AkAnaWallRegistry.Register(this);
    }

    private void OnDisable()
    {
        Tower.OnTowerDestroyed -= HandleTowerDestroyed;
        AkAnaWallRegistry.Unregister(this);
        IsPaired = false;
    }

    private void HandleTowerDestroyed(Tower destroyedTower)
    {
        if (destroyedTower != _tower) return;
        AkAnaWallRegistry.Unregister(this);
        IsPaired = false;
    }
}
```

- [x] **Step 2: Registry'yi saf pairing sonucuna bağla**

Registry kesin akışı:

```csharp
public static void Register(AkAnaWallAnchor anchor)
{
    if (anchor == null || _anchors.Contains(anchor)) return;
    _anchors.Add(anchor);
    Recompute();
}

public static void Unregister(AkAnaWallAnchor anchor)
{
    if (!_anchors.Remove(anchor)) return;
    Recompute();
}
```

`Recompute` sırası:

1. Eski wall'ların `Deactivate()` metodunu çağır, listeyi temizle.
2. Unity-null anchor'ları sil.
3. Her anchor için `key=GetInstanceID`, X/Z, `Data.akAnaLinkRange`, `Tower.PlacementOrder` ile `AkAnaNode` kur.
4. `MutualNearestPairing.Compute` çağır.
5. Tüm anchor'ları `SetPaired(false)` yap.
6. Her sonuç çiftini key sözlüğünden bul; ikisini paired yap; A'nın `Data.akAnaWallPrefab` referansından bir wall instantiate et, `AkAnaWall.Configure(a,b)` çağır.
7. Prefab/referans/component eksikse açık `Debug.LogError` ver; yanlış GO'yu aktif bırakma.

Eski wall `Destroy` gecikmesini beklerken tick atmamalı: `Deactivate()` önce `gameObject.SetActive(false)`, sonra `Object.Destroy(gameObject)` çağırır. Registry herhangi bir `Update` içermez; çiftler frame-frame değişmez.

Registry'nin veri yapıları ve public doğrulama yüzeyi kesin olarak şöyledir:

```csharp
using System.Collections.Generic;
using UnityEngine;
using Shaman.FusionCore;

public static class AkAnaWallRegistry
{
    private static readonly List<AkAnaWallAnchor> _anchors = new();
    private static readonly List<AkAnaWall> _walls = new();
    private static readonly List<AkAnaNode> _nodes = new();
    private static readonly List<AkAnaPair> _pairs = new();
    private static readonly Dictionary<int, AkAnaWallAnchor> _byKey = new();
    private static readonly HashSet<int> _pairedKeys = new();

    public static int ActiveAnchorCount => _anchors.Count;
    public static int ActiveWallCount => _walls.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _anchors.Clear(); _walls.Clear(); _nodes.Clear(); _pairs.Clear();
        _byKey.Clear(); _pairedKeys.Clear();
    }

    public static void Register(AkAnaWallAnchor anchor)
    {
        if (anchor == null || _anchors.Contains(anchor)) return;
        _anchors.Add(anchor);
        Recompute();
    }

    public static void Unregister(AkAnaWallAnchor anchor)
    {
        if (!_anchors.Remove(anchor)) return;
        Recompute();
    }

    public static void Recompute()
    {
        for (int i = 0; i < _walls.Count; i++)
            if (_walls[i] != null) _walls[i].Deactivate();
        _walls.Clear();
        _anchors.RemoveAll(a => a == null || !a.isActiveAndEnabled || a.Tower == null || a.Data == null);

        _nodes.Clear(); _byKey.Clear(); _pairedKeys.Clear();
        for (int i = 0; i < _anchors.Count; i++)
        {
            AkAnaWallAnchor anchor = _anchors[i];
            int key = anchor.GetInstanceID();
            Vector3 p = anchor.transform.position;
            _byKey[key] = anchor;
            _nodes.Add(new AkAnaNode(key, p.x, p.z,
                anchor.Data.akAnaLinkRange, anchor.Tower.PlacementOrder));
            anchor.SetPaired(false);
        }

        MutualNearestPairing.Compute(_nodes, _pairs);
        for (int i = 0; i < _pairs.Count; i++)
        {
            if (!_byKey.TryGetValue(_pairs[i].firstKey, out AkAnaWallAnchor first) ||
                !_byKey.TryGetValue(_pairs[i].secondKey, out AkAnaWallAnchor second)) continue;
            first.SetPaired(true); second.SetPaired(true);
            _pairedKeys.Add(_pairs[i].firstKey); _pairedKeys.Add(_pairs[i].secondKey);

            GameObject prefab = first.Data.akAnaWallPrefab;
            if (prefab == null) { Debug.LogError("Ak Ana wall prefabı atanmamış.", first); continue; }
            GameObject go = Object.Instantiate(prefab);
            AkAnaWall wall = go.GetComponent<AkAnaWall>();
            if (wall == null)
            {
                Debug.LogError("Ak Ana wall prefabında AkAnaWall component'i yok.", go);
                go.SetActive(false); Object.Destroy(go); continue;
            }
            wall.Configure(first, second);
            _walls.Add(wall);
        }
    }
}
```

Task 5 `AkAnaWall` yaşam döngüsü:

```csharp
using UnityEngine;

public sealed class AkAnaWall : MonoBehaviour
{
    [SerializeField] private Transform _visual;
    private AkAnaWallAnchor _first;
    private AkAnaWallAnchor _second;

    public void Configure(AkAnaWallAnchor first, AkAnaWallAnchor second)
    {
        _first = first;
        _second = second;
        Vector3 start = first.transform.position;
        Vector3 end = second.transform.position;
        Vector3 direction = end - start;
        direction.y = 0f;
        transform.SetPositionAndRotation((start + end) * 0.5f + Vector3.up * 1.5f,
            direction.sqrMagnitude > 0f ? Quaternion.LookRotation(direction) : Quaternion.identity);
        if (_visual != null)
            _visual.localScale = new Vector3(first.Data.akAnaWallHalfWidth * 2f, 3f, direction.magnitude);
    }

    public void Deactivate()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
```

- [x] **Step 3: Tower kimlik wiring'ini ekle**

`ConfigureIdentityComponents` sonuna:

```csharp
AkAnaWallAnchor wallAnchor = GetComponent<AkAnaWallAnchor>();
bool shouldEnableWall = effective != null && effective.akAnaLinkRange > 0f;
if (shouldEnableWall)
{
    if (wallAnchor == null)
    {
        wallAnchor = gameObject.AddComponent<AkAnaWallAnchor>();
        wallAnchor.enabled = false;
    }
    wallAnchor.Configure(this, effective);
    wallAnchor.enabled = true;
}
else if (wallAnchor != null)
{
    wallAnchor.enabled = false;
}
```

Bu yol AddLayer uyanışını, retroaktif `ResolveAllPlacedTowers`, identity kaybını ve Tower destroy/disable'ını kapsar; yeni static Tower event aboneliği gerekmez.

- [x] **Step 4: Olay-bazlı smoke matrisi**

Geçici prefab/data ve üç anchor oluştur:

- A(0), B(5), C(6): yalnız B-C wall; `ActiveWallCount == 1`.
- C disable: aynı olayda A-B wall; count yine 1.
- B disable: A unpaired; count 0 ve `A.IsPaired == false`.
- C tekrar enable: A-C menzil dışıysa count 0.
- Registry 120 update frame'i boyunca elle Recompute çağrısı almadan count değişmez.

Tüm geçici objeler temizlenir; SampleScene kaydedilmez.

- [x] **Step 5: Zorunlu doğrulama ve commit**

`refresh_unity` → `read_console` (0 error) → `run_tests(EditMode)`; Expected **108/108 PASS**.

```powershell
git add Assets/meuthings/Scripts/Building/AkAnaWallAnchor.cs `
        Assets/meuthings/Scripts/Building/AkAnaWallAnchor.cs.meta `
        Assets/meuthings/Scripts/Building/AkAnaWallRegistry.cs `
        Assets/meuthings/Scripts/Building/AkAnaWallRegistry.cs.meta `
        Assets/meuthings/Scripts/Building/AkAnaWall.cs `
        Assets/meuthings/Scripts/Building/AkAnaWall.cs.meta `
        Assets/meuthings/Scripts/Building/Tower.cs
git commit -m "faz7: add event driven Ak Ana wall network"
```

---

## Task 6: Duvar/solo cezası, projectile shield ve perde prefabı

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/AkAnaWall.cs`
- Modify: `Assets/meuthings/Scripts/Building/AkAnaWallAnchor.cs`
- Create: `Assets/meuthings/Materials/AkAnaWall.mat`
- Create: `Assets/meuthings/Prefabs/Building/AkAnaWall.prefab`
- Create: `Assets/meuthings/Prefabs/Building/AkAnaSoloField.prefab`
- Modify: `Assets/Resources/TowerData/AkAna.asset`

**Interfaces:**
- Wall `Update`: throttle'lı segment cezası.
- Wall `LateUpdate`: her frame swept enemy-projectile kesişimi + `AkAnaShieldState`.
- Unpaired anchor `Update`: throttle'lı solo halka cezası.

- [x] **Step 1: Segment cezasını uygula**

`AkAnaWall` Task 5 sınıfına `using System.Collections.Generic;` ve şu state eklenir; `Configure` `_data = first.Data` atamasını tick/shield kurulumundan önce yapar:

```csharp
private TowerData _data;
private float _nextLogicUpdateTime;
private readonly List<EnemyProxy> _gpuProxyBuffer = new(64);
private Shaman.FusionCore.AkAnaShieldState _shield;
public int ShieldRemaining => _shield.Remaining;
```

Wall orta noktası ve aday yarıçapı:

```csharp
Vector3 start = _first.transform.position;
Vector3 end = _second.transform.position;
Vector3 center = (start + end) * 0.5f;
float halfLength = Vector3.Distance(start, end) * 0.5f;
float queryRadius = Mathf.Sqrt(halfLength * halfLength +
                               _data.akAnaWallHalfWidth * _data.akAnaWallHalfWidth);
```

GPU adaylarını reusable `List<EnemyProxy>` ile sorgula. Her aday için `SegmentMath.PointToSegmentDistanceSquared(proxy.position.x, proxy.position.z, ...) <= halfWidth²` ise:

```csharp
EnemyDotSystem.ApplyDot(proxy, DotChannel.Burn,
    _data.akAnaWallBurnDps, _data.akAnaWallBurnDuration);
EnemySlowSystem.ApplySlow(proxy, SlowChannel.AkAnaWall,
    _data.akAnaWallSlowPercent, _data.akAnaWallSlowDuration);
```

CPU adayları `SpatialGrid.Instance.GetEnemiesInRadius(center, queryRadius)` ile alınır, aynı filtre uygulanır; yaşayan düşmana `TakeDamage(_data.akAnaWallBurnDps * _data.akAnaEffectTickInterval)` ve `ApplySlow(...)` çağrılır. Bu CPU yolu legacy düşmana tick hasarıyla aynı DPS'i verir; GPU Burn defterine dokunmaz.

- [x] **Step 2: Solo halka cezasını uygula**

`AkAnaWallAnchor.Update` yalnız `!IsPaired`, aktif/yaşayan tower ve `Time.time >= _nextLogicUpdateTime` iken çalışır. GPU/CPU radius sorgularında `akAnaSoloRadius`; GPU Burn `akAnaSoloBurnDps`, slow `akAnaSoloSlowPercent`; CPU tick hasarı aynı formülle uygulanır. Anchor paired olduğunda `_nextLogicUpdateTime = Time.time` resetlenir; wall kaldırıldığı olayda solo alan beklemeden devreye girer. Anchor ilk Configure'da `akAnaSoloFieldPrefab` entity'sini kendi child'ı olarak bir kez yaratır; `SetPaired` bunu `!paired` ile açıp kapatır, identity kaybında/OnDisable'da kapatır.

Anchor dosyasına `using System.Collections.Generic;` ve şu state eklenir:

```csharp
private float _nextLogicUpdateTime;
private readonly List<EnemyProxy> _gpuProxyBuffer = new(32);
private GameObject _soloVisual;
```

- [x] **Step 3: Swept projectile shield'i uygula**

Wall Configure'da:

```csharp
_shield.Reset(_data.akAnaShieldCapacity, _data.akAnaShieldRechargeDuration);
```

`LateUpdate` önce `_shield.Refresh(Time.time)` çağırır. `EnemyProjectile.ActiveProjectiles` listesini sondan başa dolaşır. `SegmentMath.SegmentToSegmentDistanceSquared` ile projectile `PreviousPosition → transform.position` hareket segmentinin wall `start → end` segmentine kare mesafesi `halfWidth²` veya altındaysa önce `_shield.IsAvailable` kontrol edilir. Mermi `DestroyByShield()` ile gerçekten pool'a dönerse `_shield.TryAbsorb(Time.time)` çağrılarak bir kapasite harcanır; stale/inactive mermi kapasite tüketmez. Kapasite 0 iken Burn/slow tick'i çalışmaya devam eder.

- [x] **Step 4: Collider'sız perde asset'lerini oluştur**

Unity Editor API ile:

1. `AkAnaWall.mat`: shader `Universal Render Pipeline/Unlit`, surface transparent, renk RGBA `(0.15, 0.9, 1, 0.38)`, emission cyan.
2. `AkAnaWall.prefab`: root `AkAnaWall`, component `AkAnaWall`; child `Visual` primitive Cube. BoxCollider silinir. Child renderer materyali `AkAnaWall.mat`; shadow casting off, receive shadows false.
3. `AkAnaSoloField.prefab`: root + child `Visual` primitive Cylinder; collider silinir, aynı materyal kullanılır, shadow off. Child local scale `(5, 0.02, 5)` ile v1 yarıçapı 2.5 olan ince disk telegraph'ı verir.
4. Wall root/component serialized `_visual` alanı child transform'a bağlanır.
5. `AkAna.asset.akAnaWallPrefab` ve `akAnaSoloFieldPrefab` yeni prefab'lara bağlanır.

`AkAnaWall.Configure` visual'i midpoint + `(0, 1.5, 0)` konumuna, segment yönüne ve local scale `(halfWidth*2, 3, length)` değerine getirir. Root veya child üzerinde collider/tag/obstacle component'i bulunmaz.

- [x] **Step 5: Mekanik PlayMode smoke'u**

Geçici iki anchor + wall ile şunları doğrula:

- Duvarın içindeki GPU düşmanda Burn ve `SlowChannel.AkAnaWall` kayıtları oluşur; dışarıdaki düşmanda oluşmaz.
- Eşsiz anchor yalnız `akAnaSoloRadius` içini etkiler ve wall değerinden düşük değer yazar.
- Altı EnemyProjectile duvarı aynı karede süpürür: ilk 5 pool'a döner, 6. aktif kalır; `Remaining == 0`.
- Pure testte 4 sn dolum kanıtlıdır; MCP `Time.time` donarsa runtime cooldown geçti iddiası yazılmaz.
- Player/tower projectile tipleri `EnemyProjectile.ActiveProjectiles` listesinde olmadığı için etkilenmez.
- `EnemyObstacleProvider`/compute obstacle sayısı wall öncesi ve sonrası aynıdır.

- [x] **Step 6: 200 düşman + 100 mermi soak**

200 GPU düşmanı duvar/solo sınırında dolaştır; despawn sonrası `EnemyDotSystem.ActiveDotCount == 0` ve `EnemySlowSystem.ActiveSlowCount == 0`. 20 shield döngüsünü saf state kontrollü/manuel zaman girdisiyle simüle et; 100 merminin her biri en fazla bir kez pool'a dönmeli, `EnemyProjectile.ActiveProjectiles` başlangıç sayısına dönmeli, double-release exception olmamalı.

- [x] **Step 7: Zorunlu doğrulama ve commit**

`refresh_unity` → `read_console` (0 compile error, 0 missing reference) → `run_tests(EditMode)`; Expected **108/108 PASS**.

```powershell
git add Assets/meuthings/Scripts/Building/AkAnaWall.cs `
        Assets/meuthings/Scripts/Building/AkAnaWallAnchor.cs `
        Assets/meuthings/Materials/AkAnaWall.mat `
        Assets/meuthings/Materials/AkAnaWall.mat.meta `
        Assets/meuthings/Prefabs/Building/AkAnaWall.prefab `
        Assets/meuthings/Prefabs/Building/AkAnaWall.prefab.meta `
        Assets/meuthings/Prefabs/Building/AkAnaSoloField.prefab `
        Assets/meuthings/Prefabs/Building/AkAnaSoloField.prefab.meta `
        Assets/Resources/TowerData/AkAna.asset
git commit -m "faz7: activate Ak Ana wall penalties and shield"
```

---

## Task 7: Uçtan uca doğrulama ve Faz 7 kapanışı

**Files:**
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`
- Modify: `docs/superpowers/plans/2026-07-20-fusion-07-akana-duvari.md`
- Modify: `.superpowers/sdd/progress.md`

- [x] **Step 1: Fresh Unity doğrulama zinciri**

`refresh_unity(scope=all, mode=force, compile=request, wait_for_ready=true)` → `read_console` → `run_tests(EditMode)`.

Expected: 0 compile error, **108/108 PASS**. Unity PerformanceTesting'in mevcut pre/postbuild uyarıları ayrı raporlanır; test failure gibi sunulmaz.

- [x] **Step 2: 8 senaryolu olay matrisi**

Play Mode transient setup ile logla:

1. iki Ak Ana ↔ 1 wall;
2. tek-yön yakınlık ↔ 0 wall;
3. A→B, B→C, C→B ↔ yalnız B-C;
4. eşit mesafe ↔ düşük PlacementOrder kazanır;
5. paired kule identity kaybı/yıkım ↔ wall aynı olayda inactive, sağ kalan yeniden eşleşir;
6. retroaktif recipe unlock ↔ aynı Tower/GridCell üzerinde anchor ve wall oluşur;
7. save/load ↔ PlacementOrder ve pair seti aynı;
8. 120 frame boyunca placement/destroy/identity olayı yok ↔ pair seti değişmez.

- [x] **Step 3: 6 mekanik kabul kontrolü**

- wall içi: Burn 24 DPS + %55 slow;
- solo: Burn 8 DPS + %25 slow;
- ilk 5 enemy projectile yok, 6. geçer;
- kalkan kapalıyken wall Burn/slow sürer;
- dost projectile etkilenmez;
- obstacle/provider state değişmez, wall collider'sızdır.

Görsel insan kontrolü: iki Ak Ana arasında cyan perde hizası, yıkımda anlık kaybolma, yeni eşe geçiş ve solo halka okunabilirliği. İnsan turu yapılmazsa Faz 7 DONE yazılmaz; açık spot-check olarak bırakılır.

- [x] **Step 4: Roadmap ve ledger kapanışı**

Yalnız tüm otomatik kriterler ve insan görsel turu geçince:

- roadmap satırı `Faz 7 ... | DONE | ... | [x]`;
- Omurga Kararı #24: anchor + static event registry, no singleton/scene wiring;
- Omurga Kararı #25: `PlacementOrder` save/load kalıcı tie-break;
- Omurga Kararı #26: `SlowChannel.AkAnaWall` ve pooled enemy projectile registry;
- durum günlüğüne commit aralığı, 108/108, event matrisi, 200 düşman/100 mermi soak ve görsel tur sonucu;
- bu planın Task 1-7 checkbox'ları gerçek duruma göre işaretlenir;
- `.superpowers/sdd/progress.md` aynı kanıtı kısa ledger olarak taşır.

- [x] **Step 5: Kapanış commit'i**

Önce `git status --short`; SampleScene ve kullanıcıya ait `LiberationSans SDF - Fallback.asset` stage dışı kalır.

```powershell
git add docs/superpowers/plans/2026-07-20-fusion-roadmap.md `
        docs/superpowers/plans/2026-07-20-fusion-07-akana-duvari.md
git add -f .superpowers/sdd/progress.md
git commit -m "faz7: verify Ak Ana wall and close phase"
```

---

## Kabul Kriterleri

1. Pairing FUSION_DESIGN §7 ile birebir: karşılıklı-en-yakın, kule başına en fazla bir wall, eşit mesafede önce yerleştirilen, olay-bazlı recompute.
2. PlacementOrder save/load sonrasında korunur; eski save `0` alanıyla geriye uyumludur.
3. Retroaktif Ak Ana uyanışı aynı Tower/GridCell üzerinde wall kurar; kimlik kaybı veya destroy wall'ı aynı olayda etkisizleştirir.
4. Wall GPU/CPU düşmana ağır Burn+slow, eşsiz Ak Ana hafif halka cezası uygular.
5. Kalkan yalnız pooled `EnemyProjectile` nesnelerini etkiler; 5 kapasite, 4 sn tam dolum; dost mermiler geçer.
6. Kalkan tükenmesi ceza alanını kapatmaz.
7. Wall collider/tag/obstacle/compute kullanmaz; düşman rotası değişmez.
8. Static registry/listeler teardown ve pool dönüşlerinde temizdir; soak sonunda DoT/slow/projectile sayaçları baseline'a döner.
9. Fresh Unity zinciri 0 compile error ve en az 108/108 EditMode PASS verir.
10. SampleScene ve kullanıcı dosyaları değiştirilmez/stage edilmez.

## Riskler ve Sınırlar

- MCP Play Mode'da `Time.time` donabilir. 4 sn recharge doğruluğunun kaynağı saf `AkAnaShieldState` testidir; runtime'da zaman ilerlemediyse geçti denmez.
- CPU legacy düşman için merkezi CPU DoT defteri yoktur; wall/solo aynı DPS'i throttle tick başına doğrudan `Enemy.TakeDamage` ile uygular. GPU ana yol `DotChannel.Burn` kullanır.
- Wall pair recompute olay başına eşleşme sonucunu yeniden hesaplar; fakat `AkAnaPairDelta` yalnız değişen çiftlerin wall entity'lerini kaldırır/kurar. Aynı kalan çiftin GameObject'i ve kalkan doluluk/recharge durumu korunur.
- Persistent gameplay wall prefabı pool'lanmaz; mermi ve kısa ömürlü efekt değildir. Pair değişiminde önce inactive yapıldığı için gecikmiş `Destroy` frame'inde hasar/kalkan işlemez.
- Boss/özel mermi istisnası ve kalkan UI göstergesi Faz 9/v2 kapsamındadır.

## Kapanış Sonrası Review Düzeltmesi — 2026-07-26

- Aynı kalan çiftler artık yeniden instantiate edilmez; uzak bir Ak Ana register/unregister olduğunda mevcut wall görseli ve `AkAnaShieldState` korunur.
- Pasif veya ölü endpoint varken wall Burn/slow ve projectile shield çalışmaz; eşsiz anchor da solo etki üretmez.
- `OnDisable` teardown'da hiçbir zaman yeniden eşleşme/instantiate yapmaz; identity kaybı `Tower.ConfigureIdentityComponents`, kule ölümü `OnTowerDestroyed` üzerinden açıkça recompute eder.
- Solo field prefabı TowerData değişiminde yenilenir; farklı Ak Ana `TowerData` referansları sessizce ilk endpoint balansını kullanmak yerine eşleşme hatası verir.
- Tengri zinciri en az bir hedefe hasar verdiyse saldırı başına bir kez `NotifyAttackDamageDealt()` bildirir.
- Semrük ve legacy splash upgrade'in ana hedefe splash'i ikinci kez uygulaması plan veya `FUSION_DESIGN` içinde bilinçli karar olarak kayıtlı değildir. Oynanış balansını değiştireceği için bu review düzeltmesinde korunmuş, Faz 9 balans kararı olarak bırakılmıştır.
- TDD kanıtı: yeni delta/activity testleri önce eksik tiplerde RED verdi; GREEN sonrası Ak Ana hedefli suite 20/20, fresh tam EditMode suite 114/114 geçti. Transient smoke aynı wall instance'ı + `ShieldRemaining=3`, pasif endpoint engeli, teardown temizliği ve solo prefab yenilenmesini doğruladı.
