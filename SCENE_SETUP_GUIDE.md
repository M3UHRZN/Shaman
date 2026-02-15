# Shaman - Sahne Kurulum Rehberi

Bu rehber, yeni bir Shaman sahnesi oluşturmak veya mevcut sahneyi doğru yapılandırmak için gerekli tüm adımları kapsar.

---

## Hızlı Kontrol Listesi

Sahnenizde aşağıdaki tüm öğelerin bulunduğundan emin olun:

- [ ] Main Camera (Isometric bakış açısı)
- [ ] Directional Light
- [ ] Player GameObject (Shaman karakteri)
- [ ] Ground/Zemin (Raycast için)
- [ ] Manager GameObjects (aşağıda detaylı)

---

## 0. Proje Kurulum Bilgisi

### 0.1 Gereksinimler

- Unity Editor: **6000.3.5f1**
- Universal Render Pipeline (paket, proje ile gelir)
- Input System (paket, proje ile gelir)

### 0.2 Projeyi Açma

1. Unity Hub üzerinden `Add` ile proje klasörünü (`/workspace/Shaman`) ekleyin.
2. Editör sürümü olarak `6000.3.5f1` seçin.
3. Proje açıldıktan sonra `Assets/Scenes/SampleScene.unity` sahnesini açın.
4. İlk açılışta paket import/asset refresh tamamlanana kadar bekleyin.

### 0.3 Hızlı Çalıştırma

- Editor içinden `Play` ile test.
- Windows build test için repodaki `DevBuild/Shaman.exe` doğrudan çalıştırılabilir.

---

## 1. Temel Sahne Öğeleri

### 1.1 Kamera Kurulumu

```
GameObject: "Main Camera"
├── Camera (component)
│   └── Projection: Orthographic veya Perspective
├── IsometricCameraFollow (script)
│   ├── Target: Player referansı
│   ├── Offset: (10, 15, -10) veya benzeri
│   └── Smooth Speed: 5
└── Audio Listener
```

**Inspector Ayarları:**
- Clear Flags: Solid Color veya Skybox
- Tag: `MainCamera` (zorunlu)

### 1.2 Aydınlatma

```
GameObject: "Directional Light"
├── Light (component)
│   ├── Type: Directional
│   ├── Intensity: 1
│   └── Shadow Type: Soft Shadows
└── Rotation: (50, -30, 0) - İzometrik açı için
```

### 1.3 Zemin

```
GameObject: "Ground"
├── Mesh Renderer (Plane veya Custom Mesh)
├── Mesh Collider veya Box Collider
└── Layer: "Ground" (BuildingManager raycast için)
```

> **Önemli:** Ground Layer'ı oluşturun ve zemin objesine atayın. BuildingManager bu layer'ı kullanarak kule yerleştirme pozisyonunu belirler.

---

## 2. Player Kurulumu

### 2.1 Player GameObject Yapısı

```
GameObject: "Player"
├── Mesh/Sprite (görsel)
├── Rigidbody (isteğe bağlı)
├── Collider (CapsuleCollider önerilir)
├── PlayerInput (component) ─── ShamanInput.inputactions
├── IsometricCharacterController (script)
├── PlayerStats (script) ─── PlayerData referansı
├── PlayerAttackManager (script) ─── Initial Attacks listesi
└── [Opsiyonel] ShamanManaTransfer (script)
```

**Gerekli Scriptler:**

| Script | Açıklama | Data Referansı |
|--------|----------|----------------|
| `PlayerStats` | HP, Mana, Gold, XP yönetimi | `PlayerData` ScriptableObject |
| `PlayerAttackManager` | Oyuncu saldırıları yönetimi | `AttackData` listesi |
| `IsometricCharacterController` | Hareket ve input | - |

### 2.2 PlayerInput Kurulumu

1. Player objesine `PlayerInput` component ekleyin
2. Actions: `ShamanInput` (Assets/meuthings klasöründe)
3. Default Map: `Player`
4. Behavior: `Invoke Unity Events` veya `Send Messages`

### 2.3 PlayerData Oluşturma

`Assets > Create > Shaman > Player Data` ile yeni PlayerData oluşturun.

```
PlayerData (ScriptableObject)
├── Max Health: 100
├── Max Mana: 100
├── Health Regen: 1
├── Mana Regen: 2
├── Starting Gold: 0
├── Starting Soul: 0
├── Starting Level: 1
├── Base Move Speed: 5
└── XP Scaling Curve
```

---

## 3. Manager GameObjects

Tüm manager'lar Singleton pattern kullanır. Sahnede tek bir instance olmalıdır.

### 3.1 Zorunlu Manager'lar

#### ObjectPool (Otomatik Oluşturulur)

```
GameObject: "ObjectPool"
└── SimpleObjectPool (script)
    └── Prewarm Items: [Enemy prefab x 50, Projectile prefab x 100]
```

> **Not:** `AutoSceneSetup.cs` editörde otomatik olarak ObjectPool oluşturur. Yine de manuel ekleme önerilir.

#### SpatialGrid

```
GameObject: "SpatialGrid"
└── SpatialGrid (script)
    └── Cell Size: 10 (düşman yoğunluğuna göre ayarlayın)
```

Bu sistem, 1000+ düşman için optimize edilmiş yakınlık sorgulama sağlar.

#### GridSystem

```
GameObject: "GridSystem"
└── GridSystem (script)
    ├── Grid Size: (20, 20)
    ├── Cell Size: 1
    ├── Grid Origin: (0, 0, 0)
    └── Show Gizmos: true (debug için)
```

Kule yerleştirme grid'ini yönetir.

#### CombatManager

```
GameObject: "CombatManager"
└── CombatManager (script)
    ├── Default Enemy Layer: "Enemy"
    ├── Validate Enemy Tag: true
    └── Enemy Tag: "Enemy"
```

### 3.2 Opsiyonel Manager'lar

#### BuildingManager

```
GameObject: "BuildingManager"
└── BuildingManager (script)
    ├── Ground Layer: "Ground"
    ├── Build Range: 4
    ├── Fusion Rules: [TowerFusionData listesi]
    ├── Available Towers: [TowerData listesi]
    └── Ghost Material: (yarı saydam material)
```

#### EnemySpawner

```
GameObject: "EnemySpawner"
└── EnemySpawner (script)
    ├── Enemy Types: [EnemyData array]
    ├── Map Center: (0, 0)
    ├── Map Size: (100, 100)
    ├── Spawn Interval: 3
    ├── Max Enemies At Once: 50
    ├── Use Waves: true/false
    └── Wave Settings (eğer aktifse)
        ├── Wave Interval: 10
        ├── Scaling Type: Linear/Polynomial/Exponential
        └── Base Enemies: 5
```

#### Ritual Dünya Olayı (World Event)

```
GameObject: "RitualWorldEvent"
├── RitualWorldEventManager (script)
│   ├── Ritual Npc Prefab: [yardıma muhtaç NPC prefab]
│   ├── Map Center / Map Size: NPC rastgele spawn alanı
│   ├── Interact Distance: 3 (önerilen)
│   ├── Arena Center / Arena Radius: ayin sınırı
│   ├── Arena Blocker Root: sınır duvarı/VFX root'u
│   ├── Preparation Duration: hazırlık süresi
│   ├── Channel Duration: NPC yanında sabit kalma süresi
│   └── Waves: dalga listesi (enemyCount + intermission)
├── [Opsiyonel] RitualBoundaryController
│   ├── Boundary Center
│   ├── Boundary Radius
│   └── Boundary Visual (duvar/VFX)
└── [Opsiyonel] RitualUIController
    └── Root (ritual UI canvas root)
```

**Akış özeti:**
1. NPC harita içinde rastgele tek noktada spawn olur.
2. Oyuncu NPC yanına gidip `E` (`Interact`) ile ayini başlatır.
3. Mevcut düşmanlar temizlenir, spawn pause edilir, arena sınırı aktif olur.
4. Hazırlık süresi başlar (UI mesaj + sayaç).
5. Oyuncu NPC yanına otomatik ilerler, kısa channel süresinde hareket kilitlenir.
6. Dalga planına göre düşmanlar spawn olur; dalga aralarında hazırlık penceresi açılır.
7. Son dalga bitince event tamamlanır ve sınır kapanır.

---

## 4. Layer ve Tag Kurulumu

### 4.1 Gerekli Layer'lar

Unity > Edit > Project Settings > Tags and Layers:

| Layer | Kullanım |
|-------|----------|
| `Ground` | Zemin raycast (kule yerleştirme) |
| `Enemy` | Tüm düşmanlar |
| `Tower` | Yerleştirilmiş kuleler |
| `Player` | Oyuncu karakteri |
| `Projectile` | Mermiler (collision filtering) |

### 4.2 Gerekli Tag'lar

| Tag | Kullanım |
|-----|----------|
| `Player` | Oyuncu karakteri |
| `Enemy` | Düşman validasyonu |
| `Tower` | Kule tanıma |

---

## 5. Prefab Hazırlığı

### 5.1 Enemy Prefab Yapısı

```
Prefab: "EnemyPrefab"
├── Visual (child - mesh/sprite)
├── Collider (Capsule önerilir)
├── Rigidbody (Kinematic)
└── Enemy (script) ─── EnemyData ile Initialize edilir
    └── IPoolable interface'i implement eder
```

**EnemyData Oluşturma:** `Assets > Create > Enemy > Enemy Data`

### 5.2 Tower Prefab Yapısı

```
Prefab: "TowerPrefab"
├── Visual (child - mesh/sprite)
├── Collider (Box)
└── Tower (script) ─── TowerData ile Initialize edilir
```

**TowerData Oluşturma:** `Assets > Create > Building > Tower Data`

### 5.3 Projectile Prefab Yapısı

```
Prefab: "ProjectilePrefab"
├── Visual (child - mesh/sprite/particle)
├── Collider (Sphere, isTrigger=true)
└── [ProjectileController script - saldırı tipine göre]
```

---

## 6. Execution Order

Scriptlerin doğru sırada çalışması için `DefaultExecutionOrder` attribute'ları kullanılır:

| Sıra | Script | Açıklama |
|------|--------|----------|
| -100 | `PlayerStats` | Önce player state |
| -100 | `CombatManager` | Combat ayarları |
| -100 | `GridSystem` | Grid hazır olmalı |
| -100 | `SpatialGrid` | Spatial queries |
| -100 | `SimpleObjectPool` | Pool hazır olmalı |
| -50 | `BuildingManager` | Core sistemlerden sonra |
| 0 | Diğer tüm scriptler | Varsayılan |

---

## 7. Minimum Çalışan Sahne

En basit haliyle çalışan bir sahne için:

```
Hierarchy:
├── Main Camera
│   └── IsometricCameraFollow
├── Directional Light
├── Ground (Layer: Ground)
├── Player
│   ├── PlayerInput
│   ├── IsometricCharacterController
│   ├── PlayerStats ─ PlayerData
│   └── PlayerAttackManager
├── --- Managers ---
├── ObjectPool
│   └── SimpleObjectPool
├── SpatialGrid
│   └── SpatialGrid
├── GridSystem
│   └── GridSystem
├── CombatManager
│   └── CombatManager
├── EnemySpawner
│   └── EnemySpawner ─ EnemyData[]
└── BuildingManager (isteğe bağlı)
    └── BuildingManager ─ TowerData[]
```

---

## 8. Sorun Giderme

### "GridSystem.Instance null!" Hatası

GridSystem objesinin sahnede olduğundan emin olun. Execution order sorunu varsa GridSystem'i `-100` olarak ayarlayın.

### "PlayerStats bulunamadı!" Hatası

Player objesine `PlayerStats` script'i ekleyin ve `PlayerData` referansını atayın.

### "Enemy layer not found!" Uyarısı

Project Settings > Tags and Layers'dan "Enemy" layer'ını oluşturun.

### Kuleler yerleştirilemiyor

1. Ground layer'ının doğru ayarlandığından emin olun
2. GridSystem'in doğru boyut ve origin'e sahip olduğunu kontrol edin
3. BuildingManager'da `groundLayer` mask'ının ayarlı olduğunu kontrol edin

### Düşmanlar spawn olmuyor

1. EnemySpawner'da `enemyTypes` array'inin dolu olduğunu kontrol edin
2. SimpleObjectPool'un sahnede olduğundan emin olun
3. EnemyData prefab referansının atandığını doğrulayın

### Saldırılar çalışmıyor

1. PlayerAttackManager'da `initialAttacks` listesinin dolu olduğunu kontrol edin
2. CombatManager'da enemy layer'ının doğru ayarlandığını kontrol edin
3. SpatialGrid'in sahnede olduğundan emin olun

---

## 9. Performans İpuçları

### Object Pool Prewarm

Başlangıçta yeterli sayıda obje oluşturun:

```csharp
// SimpleObjectPool Inspector'da
Prewarm Items:
- Enemy Prefab: 100
- Projectile Prefab: 200
- VFX Prefab: 50
```

### SpatialGrid Cell Size

- Küçük harita (50x50): Cell Size = 5
- Orta harita (100x100): Cell Size = 10
- Büyük harita (200x200): Cell Size = 15-20

### Max Enemies

`EnemySpawner.maxEnemiesAtOnce` değerini sistem performansına göre ayarlayın:
- Düşük: 50-100
- Orta: 100-500
- Yüksek: 500-2000 (SpatialGrid ile optimize)

---

## 10. Hızlı Başlangıç Şablonu

Yeni sahne için kopyala-yapıştır script:

```csharp
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class QuickSceneSetup : MonoBehaviour
{
    [MenuItem("Shaman/Quick Scene Setup")]
    static void Setup()
    {
        // Managers
        CreateManager<SimpleObjectPool>("ObjectPool");
        CreateManager<SpatialGrid>("SpatialGrid");
        CreateManager<GridSystem>("GridSystem");
        CreateManager<CombatManager>("CombatManager");
        CreateManager<EnemySpawner>("EnemySpawner");
        CreateManager<BuildingManager>("BuildingManager");

        Debug.Log("Shaman sahne kurulumu tamamlandı!");
    }

    static void CreateManager<T>(string name) where T : Component
    {
        if (FindFirstObjectByType<T>() == null)
        {
            GameObject go = new GameObject(name);
            go.AddComponent<T>();
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        }
    }
}
#endif
```

---

## Özet Diyagram

```
┌─────────────────────────────────────────────────────────────┐
│                      SHAMAN SAHNE YAPISI                    │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  ┌─────────────┐   ┌─────────────┐   ┌─────────────┐       │
│  │   Camera    │   │    Light    │   │   Ground    │       │
│  │ (Isometric) │   │(Directional)│   │(Layer:Ground)│       │
│  └─────────────┘   └─────────────┘   └─────────────┘       │
│                                                             │
│  ┌─────────────────────────────────────────────────────┐   │
│  │                      PLAYER                          │   │
│  │  ┌──────────────┐ ┌───────────────┐ ┌────────────┐  │   │
│  │  │ PlayerStats  │ │PlayerAttackMgr│ │PlayerInput │  │   │
│  │  │ (PlayerData) │ │(AttackData[]) │ │(ShamanInput)│  │   │
│  │  └──────────────┘ └───────────────┘ └────────────┘  │   │
│  └─────────────────────────────────────────────────────┘   │
│                                                             │
│  ┌─────────────────────────────────────────────────────┐   │
│  │                    MANAGERS                          │   │
│  │  ┌────────────┐ ┌───────────┐ ┌──────────────┐     │   │
│  │  │ ObjectPool │ │SpatialGrid│ │  GridSystem  │     │   │
│  │  └────────────┘ └───────────┘ └──────────────┘     │   │
│  │  ┌─────────────┐ ┌─────────────┐ ┌──────────────┐  │   │
│  │  │CombatManager│ │EnemySpawner │ │BuildingMgr  │  │   │
│  │  └─────────────┘ └─────────────┘ └──────────────┘  │   │
│  └─────────────────────────────────────────────────────┘   │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

---

*Bu rehber CLAUDE.md ile birlikte kullanılmalıdır. Detaylı API ve kod açıklamaları için CLAUDE.md dosyasına bakın.*
