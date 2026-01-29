# Shaman - Mimari Analiz Raporu

**Tarih:** 2026-01-29
**Toplam Kod:** ~3351 satır C#

---

## 1. KRİTİK SORUNLAR (Oyunu Bozabilir)

### 1.1 GridSystem ↔ SpatialGrid Senkronizasyon Sorunu

**Dosya:** `Tower.cs`, `GridSystem.cs`, `SpatialGrid.cs`

**Problem:** Tower silindiğinde SpatialGrid'e haber verilmiyor.

```csharp
// Tower.cs OnDestroy
private void OnDestroy() {
    if (SpatialGrid.Instance != null) {
        SpatialGrid.Instance.RemoveTower(this);  // GridSystem.RemoveTower() çağrılmıyor!
    }
}
```

**Etki:**
- Harita görselinde kule silindi ama spatial grid'de hala var
- Enemy'ler "phantom towers"'a saldırabilir

**Çözüm:** Tower.OnDestroy içinde her iki sistemi de güncelle veya event-based sync kullan.

---

### 1.2 Object Pool Key Olarak prefab.name Kullanımı

**Dosya:** `SimpleObjectPool.cs`

**Problem:** Prefab clone edildiğinde isim değişebilir.

```csharp
// SimpleObjectPool.cs satır 71
string key = prefab.name;  // TEHLIKELI!
```

**Etki:**
- Clone edilen objeler havuza dönmez
- Memory leak oluşur

**Çözüm:** Prefab.name yerine GUID veya GetInstanceID() kullan.

---

### 1.3 Static Event'lerde Memory Leak

**Dosya:** `Tower.cs`

**Problem:** Static event'lere abone olanlar unsubscribe yapmıyor.

```csharp
// Tower.cs
public static event Action<Tower> OnTowerDestroyed;
public static event Action<Tower> OnTowerPassive;

// Hiçbir yerde unsubscribe yok!
```

**Etki:** Oyun oynandıkça memory sürekli artar.

**Çözüm:** OnDestroy/OnDisable'da tüm event subscription'ları temizle.

---

### 1.4 Singleton Race Condition

**Dosya:** Tüm Singleton sınıfları

**Problem:** Birden fazla instance varsa ve Awake sırası yanlışsa crash olabilir.

```csharp
// BuildingManager.cs
_playerStats = PlayerStats.Instance;  // PlayerStats henüz oluşmamış olabilir!
```

**Çözüm:** Lazy initialization veya [DefaultExecutionOrder] attribute kullan.

---

### 1.5 SpatialGrid Boş Cell Temizliği Yok

**Dosya:** `SpatialGrid.cs`

**Problem:** Tower/Enemy kaldırıldığında boş hücreler silinmiyor.

```csharp
public void RemoveTower(Tower tower) {
    if (_towerRows.TryGetValue(cell, out var list)) {
        list.Remove(tower);
        // Boş liste silinmiyor! Memory leak
    }
}
```

**Çözüm:** Liste boşsa dictionary'den sil.

---

## 2. ÖNEMLİ EKSİKLİKLER (İşlevsellik Sorunu)

### 2.1 Upgrade Sistemi Boş

**Dosya:** `PlayerAttackManager.cs`

```csharp
public void UpgradeAttack(string attackName) {
    Debug.Log($"Upgrade istendi: {attackName}");
    // BOOOŞ! Placeholder sadece
}
```

**Durum:** Sadece placeholder, implementasyon yok.

---

### 2.2 Save/Load Tamamlanmamış

**Dosya:** `PlayerStats.cs`, `PlayerSaveData.cs`

**Problem:** PlayerSaveData struct'ı var ama kullanılmıyor.

**Eksik:**
- Save metodu
- Load metodu
- PlayerPrefs veya dosya sistemi entegrasyonu

---

### 2.3 Debug.Log Fazlalığı

**Sayı:** 38 tane Debug.Log bulundu

**Etki:** Production build'de performance kaybı.

**Çözüm:**
- Conditional compilation kullan: `#if UNITY_EDITOR`
- Veya custom logger ile log level kontrolü

---

### 2.4 Magic Numbers

**Örnekler:**

| Dosya | Satır | Değer | Açıklama |
|-------|-------|-------|----------|
| Enemy.cs | 343 | `1.5f` | Melee range |
| Enemy.cs | 305 | `10f` | Y lerp speed |
| Tower.cs | 49 | `30f` | Passive death time |
| SpatialGrid.cs | 13 | `10` | Cell size |

**Çözüm:** SerializeField olarak ayarlanabilir yap.

---

### 2.5 Mana Transfer Code Duplication

**Dosyalar:** `Tower.cs`, `ShamanManaTransfer.cs`

**Problem:** Passive mode exit logic iki yerde kodlanmış.

**Çözüm:** Tower.AddMana() içinde passive exit logic birleştir.

---

## 3. KOD KALİTESİ SORUNLARI

### 3.1 Singleton Pattern Tutarsızlığı

**Problem:** CombatManager farklı pattern kullanıyor.

```csharp
// CombatManager - farklı pattern
private static CombatManager _instance;
public static CombatManager Instance { get { ... } }

// Diğerleri - standart pattern
public static PlayerStats Instance { get; private set; }
```

**Çözüm:** Tüm Singleton'ları aynı pattern ile yaz.

---

### 3.2 Duplicate Assignment

**Dosya:** `Enemy.cs` satır 120-123

```csharp
_isDead = false;
_isDead = false;  // DUPLICATE!
```

---

### 3.3 Silent Failure in SpatialGrid

**Dosya:** `SpatialGrid.cs`

```csharp
public void Remove(Enemy enemy) {
    if (_rows.TryGetValue(cell, out var list)) {
        if (list.Remove(enemy)) return;
    }
    // Başarısız olursa hiçbir şey yapılmıyor!
}
```

**Çözüm:** Debug.LogWarning ekle.

---

### 3.4 Input System Null Check Eksikliği

**Dosya:** `BuildingManager.cs`

```csharp
// Start'da null check var ama yetersiz
if (buildMap != null) {
    _buildAction = buildMap.FindAction("Build");
    // _buildAction null olabilir!
}
```

---

### 3.5 Türkçe/İngilizce Yorum Karışıklığı

Kod içinde hem Türkçe hem İngilizce yorumlar var. Tutarlılık için birini seç.

---

## 4. EKSİK ÖZELLİKLER

| Özellik | Durum |
|---------|-------|
| Attack upgrade sistemi | ❌ Placeholder |
| Level up stat scaling | ❌ Yok |
| Audio system | ❌ Yok |
| Particle effects manager | ❌ Yok |
| UI manager | ❌ Yok |
| Save/Load | ❌ Yarım |
| Settings menu | ❌ Yok |
| Pause system | ❌ Yok |

---

## 5. PERFORMANS DEĞERLENDİRMESİ

### İyi Yapılanlar ✅

- Throttled updates (0.1s intervals)
- Squared distance comparisons (sqrt yok)
- Spatial grid kullanımı
- Object pooling
- NonAlloc physics queries

### Potansiyel Sorunlar ⚠️

```csharp
// ShamanManaTransfer.cs - Her frame çağrılıyor
private void UpdateTowersInRange() {
    List<Tower> allTowers = GridSystem.Instance.GetAllTowers();
    // O(gridSize²) complexity olabilir
}
```

---

## 6. ÖNCELİK SIRASI

### Hemen Düzelt 🔴
1. GridSystem-SpatialGrid sync
2. Object pool key mekanizması
3. Static event cleanup

### Yakında Düzelt 🟠
4. Upgrade sistemi implementasyonu
5. Save/Load tamamlama
6. Debug.Log temizliği
7. Magic numbers → SerializeField

### Zaman Buldukça 🟡
8. Singleton pattern tutarlılığı
9. Code cleanup (duplicate, silent failures)
10. Documentation tutarlılığı

---

## 7. ÇÖZÜM ÖNERİLERİ

### GridSystem ↔ SpatialGrid Sync İçin

```csharp
// Tower.cs - Güncellenmiş OnDestroy
private void OnDestroy() {
    // Her iki sistemi de güncelle
    GridSystem.Instance?.RemoveTower(_gridPosition);
    SpatialGrid.Instance?.RemoveTower(this);

    OnTowerDestroyed?.Invoke(this);
}
```

### Object Pool Key İçin

```csharp
// SimpleObjectPool.cs - Güvenli key
public GameObject SpawnFromPool(GameObject prefab, ...) {
    string key = prefab.GetInstanceID().ToString();
    // veya
    string key = prefab.name.Replace("(Clone)", "").Trim();
}
```

### Static Event Cleanup İçin

```csharp
// Her subscriber'da
private void OnEnable() {
    Tower.OnTowerDestroyed += HandleTowerDestroyed;
}

private void OnDisable() {
    Tower.OnTowerDestroyed -= HandleTowerDestroyed;
}
```

---

*Bu rapor Claude Code tarafından otomatik oluşturulmuştur.*
