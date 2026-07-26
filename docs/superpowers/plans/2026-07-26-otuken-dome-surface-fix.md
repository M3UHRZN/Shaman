# Ötüken Dome Surface Fix Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ötüken Ana kubbesinin görseli, GPU fizik sınırı ve kuşatma temasını aynı XZ yarıçapında birleştir; düşman doğal hareketle görünür yüzeyde dursun, kubbeye hasar versin ve Burn alsın.

**Architecture:** `Wall` tag'li sphere obstacle'lar GPU buffer'da `HardSphere` (`shapeType=2`) olarak işaretlenir. Yeni compute kernel'i normal hareket ve knockback sonrasında içeri geçmiş aktif düşmanı XZ düzleminde sphere yüzeyine projeler; `OtukenDome` temas filtresi Unity'siz saf geometri yardımcısını kullanır. Prefab görseli ayrı `Visual` child ile unit yarıçapa getirilir.

**Tech Stack:** Unity 6000.3.9f1, C#, HLSL compute shader, NUnit EditMode, UnityMCP.

## Global Constraints

- `SampleScene.unity` değiştirilmez veya kaydedilmez.
- GPU düşman pozisyonu CPU'dan yazılmaz; constraint compute shader içinde uygulanır.
- GPU proximity `EnemyGPUManager.GetEnemiesInRadius`, CPU proximity `SpatialGrid.GetEnemiesInRadius` üzerinden kalır.
- GPU hasarı/DoT mevcut `EnemyDotSystem` yolunda kalır.
- Normal sphere, box, SafeZone, oyuncu ve kule obstacle davranışları değişmez.
- Mesafe hesabı XZ ve kare mesafe kullanır.
- Yorumlar Türkçe; private `_camelCase`, public `PascalCase`, constants `UPPER_SNAKE_CASE`.
- Mevcut kullanıcı worktree değişikliklerine dokunulmaz.

---

### Task 1: XZ temas geometrisi

**Files:**
- Modify: `Assets/meuthings/Tests/EditMode/OtukenDomeTests.cs`
- Modify: `Assets/meuthings/Scripts/FusionCore/OtukenDomeState.cs`
- Modify: `Assets/meuthings/Scripts/Building/OtukenDome.cs`

**Interfaces:**
- Produces: `OtukenDomeGeometry.IsInContactShellXZ(float deltaX, float deltaZ, float innerRadius, float outerRadius) : bool`
- Consumes: `OtukenDome.ApplySiege` GPU ve CPU pozisyon farkları.

- [ ] **Step 1: Temas geometrisi için RED testleri yaz**

`OtukenDomeTests.cs` sonuna ekle:

```csharp
    [TestCase(4f, 0f, 4f, 5f, true)]
    [TestCase(5f, 0f, 4f, 5f, true)]
    [TestCase(3.99f, 0f, 4f, 5f, false)]
    [TestCase(5.01f, 0f, 4f, 5f, false)]
    [TestCase(3f, 4f, 4f, 5f, true)]
    public void IsInContactShellXZ_SinirlariDogruUygular(
        float deltaX, float deltaZ, float inner, float outer, bool expected)
    {
        Assert.AreEqual(expected,
            OtukenDomeGeometry.IsInContactShellXZ(deltaX, deltaZ, inner, outer));
    }

    [Test]
    public void IsInContactShellXZ_NegatifYaricaplariSifiraClampEder()
    {
        Assert.IsTrue(OtukenDomeGeometry.IsInContactShellXZ(0f, 0f, -1f, -2f));
        Assert.IsFalse(OtukenDomeGeometry.IsInContactShellXZ(0.01f, 0f, -1f, -2f));
    }
```

- [ ] **Step 2: Hedef testi çalıştır ve doğru nedenle FAIL olduğunu doğrula**

UnityMCP EditMode filter: `OtukenDomeTests`.

Beklenen: `OtukenDomeGeometry` bulunamadığı için compile/test failure.

- [ ] **Step 3: Minimal saf geometri yardımcısını ekle**

`OtukenDomeState.cs` namespace'i içinde, state struct'ından önce:

```csharp
    public static class OtukenDomeGeometry
    {
        public static bool IsInContactShellXZ(
            float deltaX, float deltaZ, float innerRadius, float outerRadius)
        {
            float inner = innerRadius > 0f ? innerRadius : 0f;
            float outer = outerRadius > inner ? outerRadius : inner;
            float distanceSq = deltaX * deltaX + deltaZ * deltaZ;
            return distanceSq >= inner * inner && distanceSq <= outer * outer;
        }
    }
```

- [ ] **Step 4: `OtukenDome.ApplySiege` kesin filtrelerini XZ yardımcısına geçir**

`innerSq`/`outerSq` yerellerini kaldır. GPU dalındaki üç boyutlu hesabı değiştir:

```csharp
                float deltaX = proxy.position.x - center.x;
                float deltaZ = proxy.position.z - center.z;
                if (!OtukenDomeGeometry.IsInContactShellXZ(deltaX, deltaZ, inner, outer))
                    continue;
```

CPU dalını aynı sözleşmeyle değiştir:

```csharp
                Vector3 position = enemy.transform.position;
                float deltaX = position.x - center.x;
                float deltaZ = position.z - center.z;
                if (!OtukenDomeGeometry.IsInContactShellXZ(deltaX, deltaZ, inner, outer))
                    continue;
```

- [ ] **Step 5: Derleme ve hedef testleri GREEN doğrula**

UnityMCP: compile bitene kadar editor state poll; console error kontrolü; `OtukenDomeTests`.

Beklenen: test sınıfının tamamı PASS, compile error yok.

- [ ] **Step 6: Task 1 commit'i**

```powershell
git add -- Assets/meuthings/Tests/EditMode/OtukenDomeTests.cs Assets/meuthings/Scripts/FusionCore/OtukenDomeState.cs Assets/meuthings/Scripts/Building/OtukenDome.cs
git commit -m "fix: use XZ geometry for Otuken dome contact"
```

---

### Task 2: GPU HardSphere constraint

**Files:**
- Create: `Assets/meuthings/Tests/EditMode/HardSphereObstacleTests.cs`
- Modify: `Assets/meuthings/Shaders/CS_EnemyMovement.compute`
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs`
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyObstacleProvider.cs`

**Interfaces:**
- Produces: `EnemyGPUManager.OBSTACLE_SHAPE_HARD_SPHERE = 2u`; compute kernel `HardObstacleConstraint`.
- Consumes: mevcut `_EnemyBuffer`, `_ObstacleBuffer`, `_EnemyCount`, `_ObstacleCount`.

- [ ] **Step 1: Compute constraint için RED EditMode testi yaz**

Yeni test dosyası Unity test assembly içinde production `Assembly-CSharp` tiplerine bağlanmaz. HLSL buffer layout'u için test-local mirror struct kullanır:

```csharp
using System.Runtime.InteropServices;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class HardSphereObstacleTests
{
    [StructLayout(LayoutKind.Sequential)]
    private struct EnemyData
    {
        public Vector3 position;
        public Vector3 velocity;
        public Vector3 separationForce;
        public Vector3 avoidanceForce;
        public Vector3 knockbackVelocity;
        public float speed;
        public float currentHP;
        public float maxHP;
        public float attackRange;
        public float attackSpeed;
        public float separationRadius;
        public float separationStrength;
        public float lastAttackTime;
        public uint state;
        public uint targetType;
        public uint enemyTypeIndex;
        public float towerDetectionRange;
        public float speedMultiplier;
        public uint behaviorType;
        public float groundYOffset;
        public float aggroRange;
        public uint isAggroed;
        public Vector3 wanderTarget;
        public float wanderTimer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ObstacleData
    {
        public Vector3 position;
        public float radius;
        public Vector3 halfExtents;
        public uint shapeType;
    }

    [Test]
    public void HardObstacleConstraint_IctekiDusmaniYuzeyeProjeler_DisariyiDegistirmez()
    {
        Assert.IsTrue(SystemInfo.supportsComputeShaders, "Compute shader desteği gerekli.");
        ComputeShader shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(
            "Assets/meuthings/Shaders/CS_EnemyMovement.compute");
        Assert.IsNotNull(shader);
        Assert.IsTrue(shader.HasKernel("HardObstacleConstraint"));

        int kernel = shader.FindKernel("HardObstacleConstraint");
        var enemies = new[]
        {
            new EnemyData { position = new Vector3(1f, 7f, 0f), state = 1u },
            new EnemyData { position = new Vector3(5f, 9f, 0f), state = 1u }
        };
        var obstacles = new[]
        {
            new ObstacleData
            {
                position = Vector3.zero,
                radius = 4f,
                halfExtents = Vector3.zero,
                shapeType = 2u
            }
        };

        using var enemyBuffer = new ComputeBuffer(enemies.Length, Marshal.SizeOf<EnemyData>());
        using var obstacleBuffer = new ComputeBuffer(obstacles.Length, Marshal.SizeOf<ObstacleData>());
        enemyBuffer.SetData(enemies);
        obstacleBuffer.SetData(obstacles);
        shader.SetBuffer(kernel, "_EnemyBuffer", enemyBuffer);
        shader.SetBuffer(kernel, "_ObstacleBuffer", obstacleBuffer);
        shader.SetInt("_EnemyCount", enemies.Length);
        shader.SetInt("_ObstacleCount", obstacles.Length);
        shader.Dispatch(kernel, 1, 1, 1);
        enemyBuffer.GetData(enemies);

        Assert.AreEqual(4f, enemies[0].position.x, 1e-4f);
        Assert.AreEqual(7f, enemies[0].position.y, 1e-4f);
        Assert.AreEqual(0f, enemies[0].position.z, 1e-4f);
        Assert.AreEqual(new Vector3(5f, 9f, 0f), enemies[1].position);
    }
}
```

- [ ] **Step 2: Hedef testi çalıştır ve RED doğrula**

UnityMCP EditMode filter: `HardSphereObstacleTests`.

Beklenen: `HardObstacleConstraint` kernel'i olmadığı için `HasKernel` assertion FAIL.

- [ ] **Step 3: Shape sabitlerini ve provider üretimini ekle**

`EnemyGPUManager` sınıfına:

```csharp
    public const uint OBSTACLE_SHAPE_SPHERE = 0u;
    public const uint OBSTACLE_SHAPE_BOX = 1u;
    public const uint OBSTACLE_SHAPE_HARD_SPHERE = 2u;
```

`EnemyObstacleProvider.AddFromColliderOrDefault` üçüncü optional parametreyi alır:

```csharp
    private void AddFromColliderOrDefault(
        GameObject go,
        float defaultRadius,
        uint sphereShapeType = EnemyGPUManager.OBSTACLE_SHAPE_SPHERE)
```

Wall çağrısı:

```csharp
                AddFromColliderOrDefault(
                    walls[i],
                    _defaultWallRadius,
                    EnemyGPUManager.OBSTACLE_SHAPE_HARD_SPHERE);
```

`MakeSphere` shape parametresi alır ve sphere/capsule/default yolları bunu geçirir:

```csharp
    private static EnemyGPUManager.ObstacleData MakeSphere(
        Vector3 pos, float radius, uint shapeType = EnemyGPUManager.OBSTACLE_SHAPE_SPHERE)
    {
        return new EnemyGPUManager.ObstacleData
        {
            position = pos,
            radius = radius,
            halfExtents = Vector3.zero,
            shapeType = shapeType
        };
    }
```

Box yolu `OBSTACLE_SHAPE_BOX` kullanır. `ObstacleData` yorumunu `0=Sphere, 1=Box, 2=HardSphere` yap.

- [ ] **Step 4: `HardObstacleConstraint` kernel'ini ekle**

Shader pragma listesine:

```hlsl
#pragma kernel HardObstacleConstraint
```

`ObstacleAvoidance` branch'ini `if sphere / else if box` yap; `shapeType=2` yumuşak kuvvet üretmez. Dosyanın sonuna:

```hlsl
// ===================================================================
// KERNEL 6: HardObstacleConstraint — sert sphere siniri
// ===================================================================
[numthreads(256, 1, 1)]
void HardObstacleConstraint(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= _EnemyCount) return;

    EnemyGPUData enemy = _EnemyBuffer[id.x];
    if (enemy.state == 0) return;

    for (uint i = 0; i < _ObstacleCount; i++)
    {
        Obstacle obs = _ObstacleBuffer[i];
        if (obs.shapeType != 2 || obs.radius <= 0.0f) continue;

        float2 diff = enemy.position.xz - obs.position.xz;
        float distSqr = dot(diff, diff);
        float radiusSqr = obs.radius * obs.radius;
        if (distSqr >= radiusSqr) continue;

        float2 direction = float2(1.0f, 0.0f);
        if (distSqr > 0.001f)
            direction = diff * rsqrt(distSqr);

        enemy.position.xz = obs.position.xz + direction * obs.radius;
    }

    _EnemyBuffer[id.x] = enemy;
}
```

- [ ] **Step 5: Kernel lifecycle ve yalnız gerektiğinde dispatch ekle**

`EnemyGPUManager` içine `_kernelHardObstacleConstraint` ve `_hardObstacleCount` ekle. Kernel'i `FindKernel` ile bul; `_EnemyBuffer` ve `_ObstacleBuffer` bağla. Obstacle buffer resize edildiğinde iki obstacle kernel'ine de yeniden bağla.

`SetObstacles` sonunda hard obstacle sayısını hesapla:

```csharp
        _hardObstacleCount = 0;
        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].shapeType == OBSTACLE_SHAPE_HARD_SPHERE)
                _hardObstacleCount++;
        }
```

`RemoveObstacle` sonrasında aynı küçük sayım yardımcısını çağır. `TargetAndMove` dispatch'inden sonra:

```csharp
        if (_hardObstacleCount > 0)
            _computeShader.Dispatch(_kernelHardObstacleConstraint, threadGroups, 1, 1);
```

- [ ] **Step 6: Compute hedef testini GREEN doğrula**

UnityMCP: compile/console; EditMode filter `HardSphereObstacleTests`.

Beklenen: iç nokta `(4,7,0)`, dış nokta değişmez, test PASS.

- [ ] **Step 7: Task 2 commit'i**

```powershell
git add -- Assets/meuthings/Tests/EditMode/HardSphereObstacleTests.cs Assets/meuthings/Tests/EditMode/HardSphereObstacleTests.cs.meta Assets/meuthings/Shaders/CS_EnemyMovement.compute Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs Assets/meuthings/Scripts/Enemy/EnemyObstacleProvider.cs
git commit -m "fix: constrain dome enemies to visible surface"
```

---

### Task 3: Prefab yarıçap sözleşmesi ve entegrasyon doğrulaması

**Files:**
- Create: `Assets/meuthings/Tests/EditMode/OtukenDomePrefabTests.cs`
- Modify: `Assets/meuthings/Prefabs/Building/OtukenDome.prefab`
- Modify: `.superpowers/sdd/progress.md`

**Interfaces:**
- Consumes: `OtukenDome.prefab`, `Wall` tag, `SphereCollider`, `HardSphere` provider yolu.
- Produces: `Visual` child; mesh/collider unit radius eşitliği.

- [ ] **Step 1: Prefab contract RED testi yaz**

```csharp
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class OtukenDomePrefabTests
{
    [Test]
    public void Prefab_GorselVeColliderUnitYaricaplariEsittir()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/meuthings/Prefabs/Building/OtukenDome.prefab");
        Assert.IsNotNull(prefab);

        Transform visual = prefab.transform.Find("Visual");
        Transform colliderTransform = prefab.transform.Find("DomeCollider");
        Assert.IsNotNull(visual);
        Assert.IsNotNull(colliderTransform);

        MeshFilter meshFilter = visual.GetComponent<MeshFilter>();
        SphereCollider sphere = colliderTransform.GetComponent<SphereCollider>();
        Assert.IsNotNull(meshFilter);
        Assert.IsNotNull(sphere);

        float visualRadius = meshFilter.sharedMesh.bounds.extents.x * visual.localScale.x;
        float colliderRadius = sphere.radius * colliderTransform.localScale.x;
        Assert.AreEqual(colliderRadius, visualRadius, 1e-4f);
        Assert.AreEqual(1f, colliderRadius, 1e-4f);
        Assert.IsTrue(sphere.isTrigger);
        Assert.AreEqual("Wall", colliderTransform.gameObject.tag);
    }
}
```

- [ ] **Step 2: Prefab hedef testini RED doğrula**

UnityMCP EditMode filter: `OtukenDomePrefabTests`.

Beklenen: `Visual` child bulunamadığı için FAIL.

- [ ] **Step 3: Prefabı UnityMCP ile düzenle**

`PrefabUtility.LoadPrefabContents` tabanlı `execute_code` ile:

1. `Visual` child oluştur; local position/rotation sıfır, local scale `(2,2,2)`.
2. Root `MeshFilter.sharedMesh` ve `MeshRenderer.sharedMaterials` değerlerini child component'lerine taşı.
3. Root `MeshFilter` ve `MeshRenderer` component'lerini kaldır.
4. `DomeCollider` local scale `(1,1,1)`, `SphereCollider.radius=1`, `isTrigger=true`, tag `Wall` olarak koru.
5. `PrefabUtility.SaveAsPrefabAsset` ve `UnloadPrefabContents` çağır.

- [ ] **Step 4: Prefab testini GREEN ve tüm EditMode suite'i doğrula**

UnityMCP: compile/console; `OtukenDomePrefabTests`; ardından full EditMode suite.

Beklenen: prefab testi PASS; tüm suite 0 failure.

- [ ] **Step 5: PlayMode entegrasyonunu doğal hareketle doğrula**

İzole Ötüken kulesi ve dışarıda bir GPU düşman kullan:

- obstacle listesinde kubbe girdisi `shapeType=2`, radius `4`;
- düşman proxy XZ mesafesi doğal hareket/readback sonunda `4 ± 0.05`;
- düşman konumu reflection ile temas bandına taşınmadan kubbe HP `300` altına iner;
- `EnemyDotSystem.ActiveDotCount > 0`;
- kubbe görsel dünya yarıçapı ve collider dünya yarıçapı `4`;
- kubbe yıkıldığında child inactive ve provider yenilemesinden sonra HardSphere girdisi yok.

MCP zamanı ilerlemiyorsa doğal hareket kanıtı için yeni kernel'i gerçek compute asset/buffer üzerinde dispatch eden EditMode testi birincil kanıt olur; playmode'da wiring, obstacle tipi ve kuşatma çağrısı ayrıca ölçülür. Bu sınır ledger'a açıkça yazılır.

- [ ] **Step 6: Ledger'ı güncelle**

`.superpowers/sdd/progress.md` Faz 8 bölümüne review düzeltmesi ekle: XZ temas, HardSphere yüzey constraint'i, prefab yarıçap eşliği, yeni test sayısı ve PlayMode kanıtı.

- [ ] **Step 7: Final doğrulama ve commit**

```powershell
git diff --check
git add -- Assets/meuthings/Tests/EditMode/OtukenDomePrefabTests.cs Assets/meuthings/Tests/EditMode/OtukenDomePrefabTests.cs.meta Assets/meuthings/Prefabs/Building/OtukenDome.prefab
git add -f -- .superpowers/sdd/progress.md
git commit -m "fix: align Otuken dome visual and gameplay radius"
```

Final kanıt: console'da compile error yok, full EditMode suite 0 failure, prefab ve live obstacle kontratı eşleşiyor.

---

## Self-Review

- Spec coverage: doğal temas, XZ geometri, sert GPU yüzeyi, prefab yarıçap eşliği ve SafeZone izolasyonu Task 1-3 içinde karşılandı.
- TDD: Her production davranışından önce onu yakalayan hedef test ve RED adımı var.
- Type consistency: `shapeType=2u`, `OBSTACLE_SHAPE_HARD_SPHERE`, `HardObstacleConstraint` ve `OtukenDomeGeometry.IsInContactShellXZ` isimleri tüm görevlerde aynı.
- Scope: pathfinding, target type, SafeZone refactor ve balans değişikliği eklenmedi.
