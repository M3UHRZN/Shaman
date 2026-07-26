# Faz 8 — Ötüken Ana Kubbesi — Implementation Plan

> **Durum: DONE** (2026-07-26). Uygulama, EditMode (122/122) ve playmode doğrulaması tamamlandı. Güncel koda (`ca6406c`, Faz 7 kapanışı) karşı detaylandırıldı.
>
> **Uygulama notu:** Plan "prefab Task 3, ref Task 4" sırasını öngördü; Unity MCP bir süre kopuk olduğu için kod (Task 1/2/4/5) `f6c22fe`'de önce yazıldı, prefab/materyal/ref/tag ve tüm playmode doğrulaması MCP dönünce yapıldı. Keşif düzeltmesi: `Wall` tag'i projede YOKTU (obstacle provider'ın tag yolu ölüdü) — Faz 8'de eklendi (yalnız tag).
>
> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 3 Umay füzyonuyla oluşan Ötüken Ana kulesinin etrafında, düşmanı fiziksel olarak dışarıda tutan **yıkılabilir bir enerji kubbesi** kur; kubbeye yaslanan düşmanlar canını götürsün ve hafif yanma alsın, can bitince kubbe yıkılsın, bir süre sonra tam canla geri gelsin.

**Architecture:** Kubbe, `Tower.ConfigureIdentityComponents`'in Ötüken kimliğinde enable ettiği tek, kendi-yeten bir `OtukenDome` MonoBehaviour'ıdır (registry YOK, pathfinding YOK — Ak Ana'dan farklı olarak eşleşme yok). Kubbe HP/yıkım/respawn durumu `Shaman.FusionCore.OtukenDomeState` içinde Unity'den bağımsız test edilir. Kubbe görseli + `Wall`-tag'li **TRIGGER** `SphereCollider` taşıyan bir child prefab olarak instantiate edilir; mevcut `EnemyObstacleProvider` bu collider'ı otomatik obstacle buffer'a alır (trigger olduğu için oyuncu içeri girer, GPU düşman obstacle buffer'ıyla dışarıda tutulur). Kuşatma hasarı ve yanma CPU tarafında, kubbenin dış temas kabuğundaki düşmanlar sayılarak uygulanır — **compute shader'a dokunulmaz**.

**Tech Stack:** Unity 6000.3.9f1 (URP), C#, NUnit EditMode (`Shaman.FusionCore.Tests`), UnityMCP (`refresh_unity`, `read_console`, `run_tests`, `execute_code`, `manage_editor`).

## Global Constraints

Bu bölüm HER görevin gereksinimlerine dahildir.

- **KAPSAM DIŞI (kullanıcı kararı 2026-07-26):** rota-geçerlilik kontrolü, ghost yerleştirme reddi, soft-lock engeli, pathfinding/flow-field/A*, spawn koridorları, sabit savunulan hedef. Açık-arena rastgele spawn haritasında (`EnemySpawner` 100×100 rastgele spawn + hareketli oyuncu hedefi) kubbe **yerel bir baloncuktur**, tüm düşman rotalarını mühürlemez — bu yüzden rota kontrolü hiç tetiklenmez ve yazılmaz.
- `SampleScene.unity` kullanıcıya aittir: açılabilir/Play Mode'da kullanılabilir ama **kaydedilmez, stage edilmez, değiştirilmez**. Faz 8 sahne wiring'i istemez.
- Yeni singleton yoktur. Kubbe kuleye ait bir component'tir; global state tutmaz.
- `Shaman.FusionCore` saf kalır: `using UnityEngine` yok; zaman `now` olarak, süreler `float` olarak verilir. (asmdef bunu mekanik zorlamaz — disiplin.)
- Compute shader (`CS_EnemyMovement.compute`) DEĞİŞTİRİLMEZ. Yeni GPU hedef tipi (`targetType=4`), yeni kernel, yeni buffer alanı YOK. Kubbe hasarı tamamen CPU tarafında proximity ile hesaplanır.
- GPU proximity yalnız `EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, listBuffer)`; CPU proximity yalnız `SpatialGrid.Instance.GetEnemiesInRadius(center, radius)`. `Physics.OverlapSphere` yasaktır.
- GPU düşmana yanma yalnız `EnemyDotSystem.ApplyDot(proxy, DotChannel.Burn, dps, duration)`; CPU düşmana hasar yalnız `enemy.TakeDamage`.
- Kubbe collider'ı **TRIGGER** olmak ZORUNDA (`isTrigger = true`). Aksi halde oyuncu kubbeye giremez. GPU düşman fizik collider kullanmaz — collider yalnız `EnemyObstacleProvider`'a veri kaynağıdır.
- Kubbe yıkımı = collider'ı taşıyan `Wall`-tag'li child GO `SetActive(false)`. **Collider component'ini disable etmek YETMEZ** — `EnemyObstacleProvider.AddFromColliderOrDefault` disable edilmiş collider'ı da `GetComponent<SphereCollider>()` ile bulur; yalnız GO inactive olursa `FindGameObjectsWithTag("Wall")` onu döndürmez. Obstacle listesi 0.5s içinde güncellenir (gecikme kabul).
- Kule pasif veya ölü iken kubbe görünmez ve etkisizdir (obstacle da düşer). HP durumu korunur — pasiflikten dönünce kubbe bedava full HP'ye RESETLENMEZ.
- Kısa ömürlü VFX/mermi yaratılmaz; kubbe kalıcı bir gameplay entity'sidir, kimlik yaşam döngüsüyle instantiate/destroy edilir.
- Update maliyetleri `_nextTickTime` ile throttle edilir; mesafe karşılaştırmaları kare mesafe ile yapılır.
- Yorumlar Türkçe; `_camelCase` private, `PascalCase` public, `UPPER_SNAKE_CASE` sabit.
- Faz 8 v1 balans değerleri (Faz 9 tune eder; **sıfır/değersiz alan bırakılmaz**): kubbe HP 300, yarıçap 4, temas kabuğu 1, respawn gecikmesi 8 sn, tick 0.5 sn, temas eden düşman başına tick hasarı 2, yanma 6 DPS / 0.75 sn.
- Her görev sonunda: `refresh_unity` → `read_console` (0 compile error, 0 missing script/reference) → `run_tests` (EditMode) → yalnız görev dosyalarını `git add <paths>` → commit. `git add -A` yasaktır.
- Başlangıç doğrulama tabanı Faz 7 kapanışındaki **114/114 PASS**'tir. Task 1 sonunda **122** test beklenir; sonraki görevlerde 122'nin altına düşmek başarısızlıktır.
- Kullanıcı kararı (2026-07-23, hâlâ geçerli): **her görev bitince adversarial Codex review** (yalnız okuma; controller uygular), sonra sonraki göreve geç.

## Kapsam

- **IN:** saf kubbe HP/yıkım/respawn state machine (testli), `TowerData` kubbe alanları, `OtukenAna.asset` v1 değerleri, kubbe prefabı (yarı saydam görsel + `Wall`-tag'li TRIGGER `SphereCollider` child), `OtukenDome` component (obstacle blocking mevcut sistemden gelir, CPU kuşatma hasarı + yanma + yıkım/respawn + görsel/collider toggle), `Tower.ConfigureIdentityComponents` Ötüken dalı, playmode doğrulaması.
- **OUT:** Global Constraints'te sayılan her şey (rota kontrolü, pathfinding, koridor, ghost reddi, compute shader değişikliği, GPU targetType=4). Kubbe içi buff detay balansı (alan kontrolü/yakın kule güçlendirme Faz 4 v0 + Faz 6 desenleriyle zaten geliyor). Kubbe yıkılırken içeride kalan düşmanların dışarı itilmesi (v1'de kabul: içeride kalırlar).

## Kesin Kurallar (FUSION_DESIGN §8, kubbe kısmı)

1. Kubbe yıkılabilir: kendi HP'si var (v1: 300 placeholder), düşman kuşatmasıyla kırılır.
2. Düşman kubbeye giremez (fiziksel engel); oyuncu içeri girip sığınabilir (trigger collider).
3. Kubbeye yaslanan (dış temas kabuğundaki) düşman kubbenin canını götürür.
4. Yıkım sonrası respawn gecikmesi (v1: 8 sn) sonunda kubbe tam canla geri gelir. Kule kimliği (saldırı seti, aura) kubbe yokken de sürer.
5. Kubbeye yaslanan/vuran düşman hafif yanma alır.

## Dosya Haritası

| Dosya | Sorumluluk |
|---|---|
| `Assets/meuthings/Scripts/FusionCore/OtukenDomeState.cs` | Create — saf HP/yıkım/respawn durumu (Unity'siz, testli) |
| `Assets/meuthings/Tests/EditMode/OtukenDomeTests.cs` | Create — state machine testleri |
| `Assets/meuthings/Scripts/Building/TowerData.cs` | Modify — Ötüken kubbe alanları |
| `Assets/Resources/TowerData/OtukenAna.asset` | Modify — v1 kubbe değerleri + prefab referansı |
| `Assets/meuthings/Materials/OtukenDome.mat` | Create — URP yarı saydam amber kubbe materyali |
| `Assets/meuthings/Prefabs/Building/OtukenDome.prefab` | Create — görsel + `Wall`-tag'li TRIGGER `SphereCollider` child |
| `Assets/meuthings/Scripts/Building/OtukenDome.cs` | Create — kimlik yaşam döngüsü, CPU kuşatma tick'i, yanma, yıkım/respawn, collider/görsel toggle |
| `Assets/meuthings/Scripts/Building/Tower.cs` | Modify — `ConfigureIdentityComponents` Ötüken dalı |
| `docs/superpowers/plans/2026-07-20-fusion-roadmap.md` | Modify — Faz 8 DONE yalnız final doğrulamadan sonra + Omurga #27 |
| `.superpowers/sdd/progress.md` | Modify — görev commit/test ledger'i; ignore ise yalnız bu dosya `git add -f` |

---

## Task 1: Saf kubbe durumu (FusionCore) + EditMode testleri

**Files:**
- Create: `Assets/meuthings/Scripts/FusionCore/OtukenDomeState.cs`
- Create: `Assets/meuthings/Tests/EditMode/OtukenDomeTests.cs`

**Interfaces:**
- Produces: `Shaman.FusionCore.OtukenDomeState` struct.
  - `void Reset(float maxHP)`
  - `bool TakeDamage(float amount, float now, float respawnDelay)` — kubbe ayaktayken hasar uygular; bu vuruşla YIKILDIYSA `true`.
  - `bool Tick(float now)` — yıkık kubbenin respawn zamanı geldiyse tam HP ile kaldırır; bu tick'te DOĞDUYSA `true`.
  - `float CurrentHP { get; }`, `float MaxHP { get; }`, `bool IsUp { get; }`
- Desen: `AkAnaShieldState` (Faz 7) ile birebir aynı stil — saf struct, MonoBehaviour yalnız görsel/collider'ı sürer.

- [ ] **Step 1: Sekiz RED testi yaz**

`OtukenDomeTests.cs` içine:

```csharp
using NUnit.Framework;
using Shaman.FusionCore;

public class OtukenDomeTests
{
    [Test]
    public void Reset_PozitifHP_KubbeAyagaKalkar()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        Assert.IsTrue(dome.IsUp);
        Assert.AreEqual(300f, dome.CurrentHP, 1e-5f);
        Assert.AreEqual(300f, dome.MaxHP, 1e-5f);
    }

    [Test]
    public void Reset_SifirHP_KubbeYok()
    {
        var dome = new OtukenDomeState();
        dome.Reset(0f);
        Assert.IsFalse(dome.IsUp);
        Assert.AreEqual(0f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_KismiHasar_AyaktaKalir_FalseDoner()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        Assert.IsFalse(dome.TakeDamage(100f, 0f, 8f));
        Assert.IsTrue(dome.IsUp);
        Assert.AreEqual(200f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_HPSifirlanir_Yikilir_TrueDoner()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(250f, 0f, 8f);
        Assert.IsTrue(dome.TakeDamage(60f, 1f, 8f), "HP 0'a inince bu vuruş yıkımı bildirmeli");
        Assert.IsFalse(dome.IsUp);
        Assert.AreEqual(0f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_YikikKubbe_HasarYoksayilir()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(300f, 0f, 8f);        // yıkıldı
        Assert.IsFalse(dome.TakeDamage(100f, 1f, 8f), "Yıkık kubbe hasar almaz");
        Assert.AreEqual(0f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_SifirHasar_Yoksayilir()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        Assert.IsFalse(dome.TakeDamage(0f, 0f, 8f));
        Assert.AreEqual(300f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void Tick_RespawnOncesi_Kalkmaz()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(300f, 10f, 8f);       // t=10'da yıkıldı, respawn t=18
        Assert.IsFalse(dome.Tick(17.99f));
        Assert.IsFalse(dome.IsUp);
    }

    [Test]
    public void Tick_RespawnSonrasi_TamHPileKalkar_TrueDoner()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(300f, 10f, 8f);       // respawn t=18
        Assert.IsTrue(dome.Tick(18f), "Respawn anında bu tick doğuşu bildirmeli");
        Assert.IsTrue(dome.IsUp);
        Assert.AreEqual(300f, dome.CurrentHP, 1e-5f);
        Assert.IsFalse(dome.Tick(19f), "İkinci tick tekrar doğuş bildirmez");
    }
}
```

- [ ] **Step 2: Testleri çalıştır, FAIL doğrula**

MCP: `run_tests` (EditMode) → `get_test_job`. Beklenen: derleme hatası "OtukenDomeState bulunamadı" veya 8 test FAIL.

- [ ] **Step 3: `OtukenDomeState` implementasyonu**

`OtukenDomeState.cs`:

```csharp
namespace Shaman.FusionCore
{
    /// <summary>
    /// Ötüken kubbesinin saf HP / yıkım / respawn durumu (Unity'den bağımsız, testli).
    /// AkAnaShieldState ile aynı desen: MonoBehaviour yalnız görsel/collider'ı sürer,
    /// karar mantığı burada.
    /// </summary>
    public struct OtukenDomeState
    {
        private float _maxHP;
        private float _currentHP;
        private bool _isUp;
        private float _respawnAt;

        public float CurrentHP => _currentHP;
        public float MaxHP => _maxHP;
        public bool IsUp => _isUp;

        public void Reset(float maxHP)
        {
            _maxHP = maxHP > 0f ? maxHP : 0f;
            _currentHP = _maxHP;
            _isUp = _maxHP > 0f;
            _respawnAt = float.PositiveInfinity;
        }

        /// <summary>Kubbe ayaktayken hasar uygular. Bu vuruşla YIKILDIYSA true döner.</summary>
        public bool TakeDamage(float amount, float now, float respawnDelay)
        {
            if (!_isUp || amount <= 0f) return false;
            _currentHP -= amount;
            if (_currentHP > 0f) return false;

            _currentHP = 0f;
            _isUp = false;
            _respawnAt = now + (respawnDelay > 0f ? respawnDelay : 0f);
            return true;
        }

        /// <summary>Yıkık kubbenin respawn zamanı geldiyse tam HP ile kaldırır. Bu tick'te DOĞDUYSA true döner.</summary>
        public bool Tick(float now)
        {
            if (_isUp || _maxHP <= 0f || now < _respawnAt) return false;
            _currentHP = _maxHP;
            _isUp = true;
            _respawnAt = float.PositiveInfinity;
            return true;
        }
    }
}
```

- [ ] **Step 4: Testleri çalıştır, GREEN doğrula**

MCP: `run_tests` (EditMode). Beklenen: **122/122 PASS** (114 taban + 8 yeni).

- [ ] **Step 5: Commit**

```bash
git add Assets/meuthings/Scripts/FusionCore/OtukenDomeState.cs \
        Assets/meuthings/Scripts/FusionCore/OtukenDomeState.cs.meta \
        Assets/meuthings/Tests/EditMode/OtukenDomeTests.cs \
        Assets/meuthings/Tests/EditMode/OtukenDomeTests.cs.meta
git commit -m "faz8: add pure OtukenDomeState with 8 EditMode tests"
```

---

## Task 2: TowerData kubbe alanları + OtukenAna.asset v1 değerleri

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs`
- Modify: `Assets/Resources/TowerData/OtukenAna.asset`

**Interfaces:**
- Produces: `TowerData` üzerinde yeni public alanlar — Task 5 gate'i `otukenDomeMaxHP > 0f`, Task 4 tüm alanları okur.
- Consumes: yok.
- NOT: Bu görevde `otukenDomePrefab` referansı ATANMAZ (prefab Task 3'te oluşur). Yalnız skaler alanlar set edilir.

- [ ] **Step 1: `TowerData.cs`'e kubbe alanlarını ekle**

Ak Ana bloğundan (`akAnaSoloSlowPercent` satırından) SONRA, `[Header("Kule Boyutu")]` satırından ÖNCE ekle:

```csharp
    [Header("Ötüken Ana — Kubbe (FUSION_DESIGN §8)")]
    [Tooltip("Kubbe görsel + Wall-tag'li TRIGGER SphereCollider child'ı olan prefab. isTrigger ZORUNLU — oyuncu geçer, GPU düşman obstacle buffer'ıyla itilir.")]
    public GameObject otukenDomePrefab;

    [Tooltip("Kubbe canı. 0 = kubbe yok (kimlik gate'i).")]
    public float otukenDomeMaxHP = 0f;

    [Tooltip("Kubbe yarıçapı (dünya birimi). Oyuncunun sığacağı kadar.")]
    public float otukenDomeRadius = 4f;

    [Tooltip("Kubbenin dış yüzeyindeki temas kabuğu kalınlığı — [yarıçap, yarıçap+bant] aralığındaki düşman kubbeye vurur.")]
    public float otukenDomeContactBand = 1f;

    [Tooltip("Yıkımdan sonra kubbenin yeniden doğması için beklenen süre (saniye).")]
    public float otukenDomeRespawnDelay = 8f;

    [Tooltip("Kubbe kuşatma/yanma tick aralığı (saniye).")]
    public float otukenDomeTickInterval = 0.5f;

    [Tooltip("Temas kabuğundaki düşman başına tick'te kubbenin kaybettiği can.")]
    public float otukenDomeSiegeDamagePerEnemy = 2f;

    [Tooltip("Kubbeye yaslanan düşmana uygulanan yanma (saniye başına). 0 = yanma yok.")]
    public float otukenDomeBurnDps = 6f;

    [Tooltip("Yanma süresi (saniye). Yeni temas süreyi yeniler, yığmaz.")]
    public float otukenDomeBurnDuration = 0.75f;
```

- [ ] **Step 2: Derlemeyi doğrula**

MCP: `refresh_unity` → `read_console`. Beklenen: 0 error. (`OtukenAna.asset` eski serileştirmede bu alanları taşımaz; Unity eksik alanları default'la yükler → `otukenDomeMaxHP = 0` → kubbe yok. Diğer 9 tower asset'i etkilenmez.)

- [ ] **Step 3: OtukenAna.asset v1 skaler değerlerini yaz**

MCP `execute_code` ile `SerializedObject` üzerinden (YAML'a elle dokunma — Faz 6/7 pratiği). Fully-qualified, `using` yok:

```csharp
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Resources/TowerData/OtukenAna.asset");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("otukenDomeMaxHP").floatValue = 300f;
s.FindProperty("otukenDomeRadius").floatValue = 4f;
s.FindProperty("otukenDomeContactBand").floatValue = 1f;
s.FindProperty("otukenDomeRespawnDelay").floatValue = 8f;
s.FindProperty("otukenDomeTickInterval").floatValue = 0.5f;
s.FindProperty("otukenDomeSiegeDamagePerEnemy").floatValue = 2f;
s.FindProperty("otukenDomeBurnDps").floatValue = 6f;
s.FindProperty("otukenDomeBurnDuration").floatValue = 0.75f;
s.ApplyModifiedProperties();
UnityEditor.AssetDatabase.SaveAssets();
UnityEngine.Debug.Log("OtukenAna kubbe skalerleri yazildi: HP=" + so.otukenDomeMaxHP);
```

- [ ] **Step 4: Değerleri geri oku, doğrula**

MCP `execute_code`:

```csharp
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Resources/TowerData/OtukenAna.asset");
UnityEngine.Debug.Log($"HP={so.otukenDomeMaxHP} R={so.otukenDomeRadius} band={so.otukenDomeContactBand} respawn={so.otukenDomeRespawnDelay} tick={so.otukenDomeTickInterval} siege={so.otukenDomeSiegeDamagePerEnemy} burn={so.otukenDomeBurnDps}/{so.otukenDomeBurnDuration}");
```

Beklenen log: `HP=300 R=4 band=1 respawn=8 tick=0.5 siege=2 burn=6/0.75`.

- [ ] **Step 5: EditMode testleri (regresyon) + commit**

MCP: `run_tests` → **122/122 PASS** (yeni test yok, taban korunmalı).

```bash
git add Assets/meuthings/Scripts/Building/TowerData.cs \
        Assets/Resources/TowerData/OtukenAna.asset
git commit -m "faz8: add Otuken dome fields to TowerData and set OtukenAna values"
```

---

## Task 3: Kubbe materyali + prefabı

**Files:**
- Create: `Assets/meuthings/Materials/OtukenDome.mat`
- Create: `Assets/meuthings/Prefabs/Building/OtukenDome.prefab`

**Interfaces:**
- Produces: `OtukenDome.prefab` — kök GO'da yarı saydam görsel; child GO "DomeCollider" tag=`Wall`, `SphereCollider(radius=1, isTrigger=true)`. Prefab UNIT ölçekli kurulur (collider radius=1, görsel unit) — Task 4 component'i kök `transform.localScale`'i `otukenDomeRadius` ile ölçekler; böylece obstacle yarıçapı = `1 * localScale = otukenDomeRadius`, çift ölçekleme olmaz.
- Consumes: `Wall` tag (projede mevcut — `EnemyObstacleProvider._wallTag`).

- [ ] **Step 1: URP yarı saydam amber materyal oluştur**

MCP `execute_code` (fully-qualified, `using` yok):

```csharp
var shader = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
var mat = new UnityEngine.Material(shader);
mat.SetFloat("_Surface", 1f);                 // 0=Opaque, 1=Transparent
mat.SetFloat("_Blend", 0f);                   // Alpha
mat.SetColor("_BaseColor", new UnityEngine.Color(1f, 0.78f, 0.25f, 0.28f)); // amber, düşük alpha
mat.SetColor("_EmissionColor", new UnityEngine.Color(1f, 0.6f, 0.1f) * 0.6f);
mat.EnableKeyword("_EMISSION");
mat.renderQueue = 3000;                        // Transparent
UnityEditor.AssetDatabase.CreateAsset(mat, "Assets/meuthings/Materials/OtukenDome.mat");
UnityEditor.AssetDatabase.SaveAssets();
UnityEngine.Debug.Log("OtukenDome.mat olusturuldu");
```

- [ ] **Step 2: Prefab hiyerarşisini kur ve kaydet**

MCP `execute_code`. Kök = yarı saydam küre görsel (unit); child "DomeCollider" = `Wall` tag + trigger `SphereCollider(radius=1)`. Görsel collider'ı Unity'nin built-in Sphere mesh'i taşır; kök MeshRenderer'a materyal atanır. (Yarım-küre görsel cilası Faz 9.)

```csharp
// --- Kök: gorsel kure ---
var root = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Sphere);
root.name = "OtukenDome";
// Primitive'in kendi collider'ini kaldir (obstacle yalnizca DomeCollider child'indan gelmeli)
var rootCol = root.GetComponent<UnityEngine.SphereCollider>();
if (rootCol != null) UnityEngine.Object.DestroyImmediate(rootCol);
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/meuthings/Materials/OtukenDome.mat");
root.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = mat;
root.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode =
    UnityEngine.Rendering.ShadowCastingMode.Off;

// --- Child: Wall-tag'li TRIGGER collider ---
var colGO = new UnityEngine.GameObject("DomeCollider");
colGO.tag = "Wall";
colGO.transform.SetParent(root.transform, false);
var sc = colGO.AddComponent<UnityEngine.SphereCollider>();
sc.radius = 1f;
sc.isTrigger = true;   // oyuncu iceri girsin; GPU dusman obstacle buffer'iyla itilir

// --- Prefab olarak kaydet ---
if (!System.IO.Directory.Exists("Assets/meuthings/Prefabs/Building"))
    System.IO.Directory.CreateDirectory("Assets/meuthings/Prefabs/Building");
var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(
    root, "Assets/meuthings/Prefabs/Building/OtukenDome.prefab");
UnityEngine.Object.DestroyImmediate(root);
UnityEditor.AssetDatabase.SaveAssets();
UnityEngine.Debug.Log("OtukenDome.prefab kaydedildi: " + (prefab != null));
```

- [ ] **Step 3: Prefab bütünlüğünü doğrula**

MCP `execute_code` — collider TRIGGER mı, tag `Wall` mı, kökte fazla collider var mı:

```csharp
var p = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/meuthings/Prefabs/Building/OtukenDome.prefab");
var sc = p.GetComponentInChildren<UnityEngine.SphereCollider>(true);
int colCount = p.GetComponentsInChildren<UnityEngine.Collider>(true).Length;
UnityEngine.Debug.Log($"collider={colCount} isTrigger={sc.isTrigger} radius={sc.radius} tag={sc.gameObject.tag} rootHasCollider={(p.GetComponent<UnityEngine.Collider>()!=null)}");
```

Beklenen: `collider=1 isTrigger=True radius=1 tag=Wall rootHasCollider=False`.

- [ ] **Step 4: Commit**

```bash
git add Assets/meuthings/Materials/OtukenDome.mat \
        Assets/meuthings/Materials/OtukenDome.mat.meta \
        Assets/meuthings/Prefabs/Building/OtukenDome.prefab \
        Assets/meuthings/Prefabs/Building/OtukenDome.prefab.meta
git commit -m "faz8: add Otuken dome prefab with trigger Wall collider"
```

---

## Task 4: OtukenDome component + prefab referansı

**Files:**
- Create: `Assets/meuthings/Scripts/Building/OtukenDome.cs`
- Modify: `Assets/Resources/TowerData/OtukenAna.asset` (yalnız `otukenDomePrefab` referansı)

**Interfaces:**
- Consumes: `OtukenDomeState` (Task 1); `TowerData` kubbe alanları (Task 2); `OtukenDome.prefab` (Task 3); `EnemyGPUManager.Instance.GetEnemiesInRadius`, `EnemyDotSystem.ApplyDot`, `SpatialGrid.Instance.GetEnemiesInRadius`, `Enemy.TakeDamage`, `Tower.IsDead`, `Tower.IsPassive`.
- Produces: `OtukenDome` MonoBehaviour — `void Configure(Tower, TowerData)`, `bool IsDomeUp`, `float DomeHP`. Task 5 bunu `RequireComponent`/`AddComponent` ile kullanır.

- [ ] **Step 1: `OtukenDome.cs` implementasyonu**

```csharp
using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

/// <summary>
/// Ötüken Ana kubbesi (FUSION_DESIGN §8): kulenin etrafında yıkılabilir enerji kubbesi.
/// GPU düşmanı mevcut obstacle sistemiyle dışarıda tutar (collider TRIGGER — oyuncu içeri
/// girer, GPU düşman fizik collider kullanmaz). Dış temas kabuğundaki düşmanlar kubbenin
/// canını götürür ve hafif yanma alır; can bitince kubbe yıkılır (collider child inactive
/// → obstacle düşer), respawnDelay sonra tam HP ile geri gelir.
///
/// Tower'a YAZMAZ — kendi durumunu taşır. Registry YOK (Ak Ana'dan farklı: eşleşme yok).
/// Kule pasif/ölü iken kubbe görünmez ve etkisiz; HP durumu korunur (bedava reset yok).
/// </summary>
[RequireComponent(typeof(Tower))]
public sealed class OtukenDome : MonoBehaviour
{
    private Tower _tower;
    private TowerData _data;
    private OtukenDomeState _state;
    private float _nextTickTime;

    private GameObject _domeInstance;   // instantiate edilen prefab (görsel + collider child)
    private GameObject _prefabRef;      // hangi prefabtan kuruldu (data değişince yenile)

    private readonly List<EnemyProxy> _gpuProxyBuffer = new(64);

    public bool IsDomeUp => _state.IsUp;
    public float DomeHP => _state.CurrentHP;

    public void Configure(Tower tower, TowerData data)
    {
        _tower = tower;
        _data = data;
        EnsureDomeInstance();
        _state.Reset(_data != null ? _data.otukenDomeMaxHP : 0f);
        _nextTickTime = Time.time;
        ApplyDomeVisibility(_state.IsUp && IsTowerOperational());
    }

    private void OnDisable()
    {
        // Kimlik kaybı / pasiflik / destroy: kubbeyi kapat (collider child da düşer → obstacle kalkar)
        ApplyDomeVisibility(false);
    }

    private bool IsTowerOperational()
        => _tower != null && !_tower.IsDead && !_tower.IsPassive;

    private void Update()
    {
        if (_data == null || _data.otukenDomeMaxHP <= 0f) return;

        // Kule pasif/ölü → kubbe görünmez ve etkisiz. HP durumu KORUNUR.
        if (!IsTowerOperational())
        {
            ApplyDomeVisibility(false);
            return;
        }

        if (Time.time < _nextTickTime) return;
        _nextTickTime = Time.time + Mathf.Max(0.05f, _data.otukenDomeTickInterval);

        if (!_state.IsUp)
        {
            // Yıkık: respawn zamanı geldiyse kalk, yoksa gizli kal (kuşatma yok)
            if (!_state.Tick(Time.time))
            {
                ApplyDomeVisibility(false);
                return;
            }
            ApplyDomeVisibility(true);
        }
        else
        {
            ApplyDomeVisibility(true);
        }

        ApplySiege();
    }

    /// <summary>Dış temas kabuğundaki düşmanları say: kubbeye kuşatma hasarı + düşmana yanma.</summary>
    private void ApplySiege()
    {
        Vector3 center = transform.position;
        float inner = _data.otukenDomeRadius;
        float outer = _data.otukenDomeRadius + Mathf.Max(0f, _data.otukenDomeContactBand);
        float innerSq = inner * inner;
        float outerSq = outer * outer;

        int siegeCount = 0;

        // GPU düşmanlar
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, outer, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                EnemyProxy proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                float distSq = (proxy.position - center).sqrMagnitude;
                if (distSq < innerSq || distSq > outerSq) continue; // yalnız temas kabuğu
                siegeCount++;
                if (_data.otukenDomeBurnDps > 0f && _data.otukenDomeBurnDuration > 0f)
                    EnemyDotSystem.ApplyDot(proxy, DotChannel.Burn,
                        _data.otukenDomeBurnDps, _data.otukenDomeBurnDuration);
            }
        }

        // CPU düşmanlar (pratikte spawner GPU-only — Faz 6 sınırı; tamlık için)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, outer);
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;
                float distSq = (enemy.transform.position - center).sqrMagnitude;
                if (distSq < innerSq || distSq > outerSq) continue;
                siegeCount++;
                enemy.TakeDamage(_data.otukenDomeBurnDps * _data.otukenDomeTickInterval);
            }
        }

        if (siegeCount <= 0) return;

        float siege = siegeCount * _data.otukenDomeSiegeDamagePerEnemy;
        if (_state.TakeDamage(siege, Time.time, _data.otukenDomeRespawnDelay))
            ApplyDomeVisibility(false); // bu tick'te yıkıldı → collider düşer
    }

    private void EnsureDomeInstance()
    {
        GameObject desired = _data != null ? _data.otukenDomePrefab : null;
        if (_domeInstance != null && _prefabRef == desired) return;

        if (_domeInstance != null)
        {
            if (Application.isPlaying) Destroy(_domeInstance);
            else DestroyImmediate(_domeInstance);
            _domeInstance = null;
        }

        _prefabRef = desired;
        if (desired == null) return;

        _domeInstance = Instantiate(desired, transform);
        _domeInstance.name = desired.name;
        _domeInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        // Prefab UNIT ölçekli (collider radius=1). Kökü yarıçapla ölçekle → obstacle yarıçapı =
        // 1 * localScale = otukenDomeRadius. Collider radius'una DOKUNMA (çift ölçekleme olmasın).
        _domeInstance.transform.localScale = Vector3.one * _data.otukenDomeRadius;
    }

    private void ApplyDomeVisibility(bool up)
    {
        if (_domeInstance == null) return;
        if (_domeInstance.activeSelf != up)
            _domeInstance.SetActive(up);
    }
}
```

- [ ] **Step 2: Derlemeyi doğrula**

MCP: `refresh_unity` → `read_console`. Beklenen: 0 error. (Component henüz hiçbir kule tarafından eklenmiyor — Task 5'te wire edilir; bu görev bağımsız derlenir.)

- [ ] **Step 3: OtukenAna.asset'e prefab referansını ata**

MCP `execute_code` — `SerializedObject.objectReferenceValue` (GUID güvenli):

```csharp
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<TowerData>("Assets/Resources/TowerData/OtukenAna.asset");
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/meuthings/Prefabs/Building/OtukenDome.prefab");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("otukenDomePrefab").objectReferenceValue = prefab;
s.ApplyModifiedProperties();
UnityEditor.AssetDatabase.SaveAssets();
UnityEngine.Debug.Log("otukenDomePrefab atandi: " + (so.otukenDomePrefab != null ? so.otukenDomePrefab.name : "NULL"));
```

Beklenen log: `otukenDomePrefab atandi: OtukenDome`.

- [ ] **Step 4: EditMode testleri (regresyon) + commit**

MCP: `run_tests` → **122/122 PASS**.

```bash
git add Assets/meuthings/Scripts/Building/OtukenDome.cs \
        Assets/meuthings/Scripts/Building/OtukenDome.cs.meta \
        Assets/Resources/TowerData/OtukenAna.asset
git commit -m "faz8: add OtukenDome component and wire dome prefab reference"
```

---

## Task 5: Tower kimliğine kubbe dalını bağla

**Files:**
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`ConfigureIdentityComponents`)

**Interfaces:**
- Consumes: `OtukenDome.Configure` (Task 4); `TowerData.otukenDomeMaxHP` (Task 2).
- Produces: yok (davranış bağlama). Desen: aynı metottaki `AkAnaWallAnchor` dalıyla birebir — ama registry unregister YOK (kubbe kendi-yeten).

- [ ] **Step 1: `ConfigureIdentityComponents`'e Ötüken dalını ekle**

`Tower.cs` içindeki `ConfigureIdentityComponents` metodunda, `AkAnaWallAnchor` bloğunun (`// Ak Ana güç duvarı anchor'ı ...` ile başlayan `else if (wallAnchor != null) { ... }` bloğu) HEMEN ARDINDAN, metodun kapanış `}`'inden ÖNCE ekle:

```csharp

        // Ötüken Ana kubbesi
        OtukenDome dome = GetComponent<OtukenDome>();
        bool shouldEnableDome = effective != null && effective.otukenDomeMaxHP > 0f;
        if (shouldEnableDome)
        {
            if (dome == null)
            {
                dome = gameObject.AddComponent<OtukenDome>();
                dome.enabled = false;
            }

            dome.Configure(this, effective);
            dome.enabled = true;
        }
        else if (dome != null)
        {
            // Kimlik kaybı: kubbe component'i disable → OnDisable kubbeyi gizler ve
            // collider child inactive olur → obstacle düşer. Registry yok, unregister yok.
            dome.enabled = false;
        }
```

- [ ] **Step 2: Derlemeyi doğrula**

MCP: `refresh_unity` → `read_console`. Beklenen: 0 error, 0 missing reference.

- [ ] **Step 3: Kimlik wiring'ini playmode'da doğrula (kubbe var/yok)**

MCP: `manage_editor` play → `execute_code`. Bir Ötüken kulesi kur (3 Umay füzyonu ya da doğrudan `OtukenAna` TowerData ile `Tower.Initialize`) ve kubbe component'inin eklendiğini + kubbenin ayakta olduğunu doğrula. Sahne kurulumuna bağlı olmayan minimal kontrol — reflection ile:

```csharp
// Sahnedeki herhangi bir aktif Ötüken kulesini bul (EffectiveData.otukenDomeMaxHP > 0)
var towers = UnityEngine.Object.FindObjectsByType<Tower>(UnityEngine.FindObjectsSortMode.None);
foreach (var t in towers)
{
    var dome = t.GetComponent<OtukenDome>();
    if (dome == null) continue;
    UnityEngine.Debug.Log($"Otuken kule bulundu: domeUp={dome.IsDomeUp} domeHP={dome.DomeHP}");
    // Kubbe instance'i child olarak var mi + collider TRIGGER mi
    var sc = t.GetComponentInChildren<UnityEngine.SphereCollider>(true);
    UnityEngine.Debug.Log($"kubbe collider trigger={(sc!=null && sc.isTrigger)} tag={(sc!=null?sc.gameObject.tag:\"YOK\")}");
}
```

Beklenen: en az bir `domeUp=True domeHP=300`, `collider trigger=True tag=Wall`. (Ötüken kule yoksa test kurulumu eksiktir — Task 6'da tam senaryo kurulur; burada yalnız wiring derlemesi + component ekleme kanıtlanır. Kule kurulamıyorsa bu adımı Task 6'ya devret ve notu ledger'a yaz.)

- [ ] **Step 4: EditMode testleri (regresyon) + commit**

MCP: `manage_editor` stop → `run_tests` → **122/122 PASS**.

```bash
git add Assets/meuthings/Scripts/Building/Tower.cs
git commit -m "faz8: enable Otuken dome on identity resolution"
```

---

## Task 6: Playmode doğrulama + faz kapanışı

**Files:**
- Modify: `docs/superpowers/plans/2026-07-20-fusion-roadmap.md`
- Modify: `.superpowers/sdd/progress.md`

**Interfaces:**
- Consumes: Task 1-5'in tamamı.
- Produces: roadmap DONE + Omurga #27; ledger girdisi.
- NOT: MCP playmode `Time.time`'ı ilerletmez (Faz 3/6/7 keşfi) → respawn zamanlaması ve doğal DoT/kuşatma tick ritmi playmode'da gözlemlenemez. Strateji: zaman-kapılı mantık **EditMode + reflection** ile (Task 1 zaten kubbe state'ini kanıtladı); entegrasyon (obstacle blocking, collider toggle, kuşatma sayımı) playmode'da reflection ile impact yolunu doğrudan çağırarak.

- [ ] **Step 1: Obstacle blocking — kubbe düşmanı dışarıda tutuyor**

MCP: bir Ötüken kulesi kurulu sahnede play → düşman spawn et (`EnemySpawner.Instance.SpawnEnemy` birkaç kez) → `execute_code` ile `EnemyGPUManager`'ın obstacle listesinde kubbe pozisyonunda bir sphere obstacle olduğunu doğrula (0.5s obstacle rebuild sonrası). Reflection ile `_obstacles` özel listesini oku:

```csharp
var mgr = EnemyGPUManager.Instance;
var f = typeof(EnemyGPUManager).GetField("_obstacles",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var list = f.GetValue(mgr) as System.Collections.IList;
UnityEngine.Debug.Log("obstacle sayisi=" + (list != null ? list.Count : -1));
```

Beklenen: obstacle listesinde kule kubbesi mevcut (sayı ≥ kule sayısı). Görsel: düşmanların kubbe yüzeyinde durup içeri geçemediği (kullanıcı turu).

- [ ] **Step 2: Kuşatma hasarı — kubbe HP'si düşüyor (reflection ile ApplySiege)**

MCP playmode zamanı dondurduğu için doğal tick beklenmez. `ApplySiege`'i reflection ile doğrudan çağırıp temas kabuğundaki düşmanların HP'yi düşürdüğünü ölç. Önce kubbe merkezinin temas kabuğuna birkaç düşman spawn et (kule pozisyonu ± yarıçap), sonra:

```csharp
var t = System.Array.Find(
    UnityEngine.Object.FindObjectsByType<Tower>(UnityEngine.FindObjectsSortMode.None),
    x => x.GetComponent<OtukenDome>() != null);
var dome = t.GetComponent<OtukenDome>();
float before = dome.DomeHP;
var m = typeof(OtukenDome).GetMethod("ApplySiege",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
m.Invoke(dome, null);
UnityEngine.Debug.Log($"kubbe HP {before} -> {dome.DomeHP} (temas kabugundaki dusman kadar dusmeli)");
```

Beklenen: temas kabuğunda ≥1 düşman varsa `DomeHP` azalır (`azalma = dusmanSayisi * 2`). Kabukta düşman yoksa HP sabit kalır (negatif kontrol — merkeze uzak düşman kubbeyi etkilememeli).

- [ ] **Step 3: Yıkım → collider düşer (reflection ile HP boşalt)**

Kubbeyi reflection ile boşaltıp (`_state` private) veya yeterli düşmanla kırıp, yıkımda `Wall`-tag'li child GO'nun inactive olduğunu ve obstacle listesinden düştüğünü doğrula:

```csharp
// Kubbeyi tek büyük kuşatmayla kır: temas kabuğunu düşmanla doldur, ApplySiege'i HP<=0 olana dek çağır
var t = System.Array.Find(
    UnityEngine.Object.FindObjectsByType<Tower>(UnityEngine.FindObjectsSortMode.None),
    x => x.GetComponent<OtukenDome>() != null);
var dome = t.GetComponent<OtukenDome>();
var m = typeof(OtukenDome).GetMethod("ApplySiege",
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
int guard = 0;
while (dome.IsDomeUp && guard++ < 10000) m.Invoke(dome, null);
UnityEngine.Debug.Log($"kubbe yikildi mi: up={dome.IsDomeUp} hp={dome.DomeHP}");
var sc = t.GetComponentInChildren<UnityEngine.SphereCollider>(true);
UnityEngine.Debug.Log($"collider child aktif mi (yikikta false olmali): {(sc != null && sc.gameObject.activeInHierarchy)}");
```

Beklenen: `up=False hp=0`, `collider child aktif mi: False`. (Kabukta düşman yoksa döngü kırmaz — önce Step 2'deki gibi kabuğa düşman doldur.)

- [ ] **Step 4: Respawn (EditMode kanıtı yeterli) + yanma teyidi**

Respawn zaman-kapılı olduğu için Task 1'in `Tick_RespawnSonrasi_TamHPileKalkar` testi kanıttır — playmode'da ayrıca doğrulanmaz (MCP zamanı dondurur). Yanma: Step 2'den sonra temas kabuğundaki bir GPU proxy'sinin `EnemyDotSystem`'de aktif bir Burn kaydı olduğunu doğrula:

```csharp
UnityEngine.Debug.Log("aktif DoT kaydi=" + EnemyDotSystem.ActiveDotCount);
```

Beklenen: Step 2'de kabukta düşman varken `ActiveDotCount > 0`.

- [ ] **Step 5: Roadmap'i güncelle (DONE + Omurga #27)**

`docs/superpowers/plans/2026-07-20-fusion-roadmap.md`:

Faz tablosunda 8. satırı `TASLAK`/`[ ]` → `DONE`/`[x]` yap.

Omurga listesine ekle:

```markdown
27. **Ötüken kubbesi kuleye ait tek, kendi-yeten bir MonoBehaviour'dır** (Faz 8): registry, pathfinding ve compute shader değişikliği YOK. Kubbe collider'ı `Wall`-tag'li **TRIGGER** `SphereCollider`'dır — oyuncu içeri girer, GPU düşman mevcut `EnemyObstacleProvider` obstacle buffer'ıyla dışarıda tutulur (fizik collision değil). Yıkımda collider child `SetActive(false)` ile obstacle listesinden düşer (0.5s rebuild gecikmesi kabul). Kuşatma hasarı ve yanma CPU tarafında, dış temas kabuğundaki düşmanlar `GetEnemiesInRadius` ile sayılarak uygulanır. **Rota-geçerlilik / soft-lock kontrolü KAPSAM DIŞI** (kullanıcı kararı 2026-07-26): açık-arena rastgele spawn + hareketli oyuncu haritasında kubbe yerel bir baloncuktur, tüm rotaları mühürlemez; lane/koridor/sabit-hedef mimarisi gelirse ayrı bir faz olur.
```

Durum günlüğüne (en üste) yeni girdi ekle:

```markdown
- 2026-07-26 — **Faz 8 TAMAMLANDI** (uygulama commits Task 1-5; kapanış bu girdi). Ötüken Ana kubbesi: saf `OtukenDomeState` (8 EditMode testi), TRIGGER `Wall` collider'lı kubbe prefabı (oyuncu geçer / GPU düşman itilir), CPU kuşatma hasarı + yanma + yıkım/respawn, kimlikle enable edilen `OtukenDome` component'i. EditMode **122/122 PASS**. Obstacle blocking, kuşatma HP düşüşü, yıkımda collider düşüşü ve Burn kaydı playmode'da reflection ile doğrulandı; respawn zamanlaması EditMode'da kanıtlandı. Compute shader'a dokunulmadı. Rota-geçerlilik/pathfinding kullanıcı kararıyla kapsam dışı bırakıldı. SampleScene Faz 8 kapsamına alınmadı.
```

- [ ] **Step 6: Ledger + kapanış commit'i**

`.superpowers/sdd/progress.md`'ye Faz 8 bölümü ekle (Faz 7 bölümü stilinde): görev listesi (commit + test sayıları), doğrulama kanıtı, açık minor/bilinçli sınırlar (rota kontrolü kapsam dışı; CPU düşman yolu pratikte erişilmez; kubbe yıkılırken içeride kalan düşman v1'de dışarı itilmiyor; MCP zaman dondurduğu için respawn EditMode ile kanıtlandı; 10 maddelik gerçek zamanlı/görsel insan turu Faz 9'a devredildi).

```bash
git add docs/superpowers/plans/2026-07-20-fusion-roadmap.md \
        docs/superpowers/plans/2026-07-20-fusion-08-otuken-kubbesi.md
git add -f .superpowers/sdd/progress.md
git commit -m "faz8: verify Otuken dome in playmode and close phase"
```

---

## Self-Review (yazar kontrolü)

**Spec coverage** (FUSION_DESIGN §8 kubbe kuralları):
1. Yıkılabilir + HP → `OtukenDomeState` (T1), `otukenDomeMaxHP` (T2). ✅
2. Düşman giremez / oyuncu girer → TRIGGER `Wall` collider + mevcut obstacle sistemi (T3), gate (T5). ✅
3. Yaslanana kuşatma hasarı → `ApplySiege` temas kabuğu (T4). ✅
4. Respawn + kimlik kubbe yokken sürer → `OtukenDomeState.Tick` (T1), aura/attack Ötüken TowerData'da bağımsız (mevcut). ✅
5. Yaslanana hafif yanma → `EnemyDotSystem.ApplyDot(Burn)` (T4). ✅

**Placeholder taraması:** her kod adımı tam içerik taşıyor; "TODO/TBD/uygun şekilde" yok. Balans değerleri Global Constraints'te sabit (sıfır alan yok).

**Tip tutarlılığı:** `Configure(Tower, TowerData)`, `IsDomeUp`, `DomeHP`, `OtukenDomeState.{Reset,TakeDamage,Tick}` tüm görevlerde aynı imzayla kullanıldı. `otukenDome*` alan adları T2 tanımı ile T4/T5 kullanımı arasında birebir eşleşiyor.

**Ana risk kapandı:** collider TRIGGER olmadan oyuncu kubbeye giremezdi (Global Constraints + T3 doğrulaması). "Collider disable yetmez, GO SetActive(false) gerekir" tuzağı (obstacle provider `GetComponent` disable collider'ı da bulur) Global Constraints + T4 `ApplyDomeVisibility` ile ele alındı. Çift-ölçekleme (instance scale × collider radius) T3 unit-prefab + T4 `localScale` ile önlendi.

---

## Execution Handoff

Plan `docs/superpowers/plans/2026-07-20-fusion-08-otuken-kubbesi.md`'ye kaydedildi. İki uygulama seçeneği:

1. **Subagent-Driven (önerilen)** — görev başına taze subagent, aralarda review, hızlı iterasyon (`superpowers:subagent-driven-development`).
2. **Inline Execution** — bu oturumda checkpoint'lerle sıralı (`superpowers:executing-plans`).

Kullanıcı akışı (Faz 6-7): controller uygular, her görev sonunda Codex adversarial review (yalnız okuma).
