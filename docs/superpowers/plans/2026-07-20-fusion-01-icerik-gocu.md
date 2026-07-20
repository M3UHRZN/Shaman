# Faz 1 — İçerik Göçü: 3 Totem Kadrosu Implementation Plan

> **Durum: READY**
> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kule kadrosunu Kartal/Kurt/Umay üçlüsüne dönüştür ve eski ikili fusion içeriğini oyundan söküp sistemi Faz 2'nin (stack çekirdeği) üstüne kurulacağı temiz duruma getir.

**Architecture:** Yalnız içerik/inspector göçü — kod değişikliği yok. Asset yeniden adlandırma GUID koruduğu için prefab/inspector referansları kırılmaz; yalnız `Resources.Load` string path'leri (save anahtarları) değişir. Eski fusion kuralları listeden çıkınca ikili fusion akışı kendiliğinden inert olur (dolu hücreye yerleştirme Faz 2'ye kadar reddedilir — bilinçli ara durum).

**Tech Stack:** Unity 6000.3 editor işlemleri; UnityMCP (`manage_asset`, `manage_scriptable_object`, `manage_gameobject`, `read_console`) tercih edilir, olmuyorsa elle editor.

## Global Constraints

- `FUSION_DESIGN.md` kaynak gerçek; totem adları ve arketipler §6'dan aynen: **Kartal** (Gök Avcısı), **Kurt** (Sürek Avı), **Umay** (Ana Koruyucu).
- Asset adı = save anahtarı (CLAUDE.md gotcha; `Resources.Load<TowerData>("TowerData/{name}")`).
- Roadmap Omurga Kararı #11: eski ikili fusion emekli ediliyor.
- Asset SİLME yok — eski asset'ler yerinde kalır, yalnız listelerden/düğümlerden çıkarılır (referans güvenliği).

---

### Task 1: TowerData asset'lerini yeniden adlandır ve retheme et

**Files:**
- Modify (rename): `Assets/Resources/TowerData/BasicTower.asset` → `Kartal.asset`
- Modify (rename): `Assets/Resources/TowerData/FireTower.asset` → `Kurt.asset`
- Modify (rename): `Assets/Resources/TowerData/IceTower.asset` → `Umay.asset`
- Untouched: `WaterTower.asset`, `MagmaTower.asset` (emekli — yerinde kalır, hiçbir listede kullanılmaz)

**Interfaces:**
- Produces: `Resources.Load<TowerData>("TowerData/Kartal|Kurt|Umay")` çalışır durumda; sonraki tüm fazlar bu üç asset adını anahtar kabul eder.

- [ ] **Step 1: Asset'leri yeniden adlandır**

Unity Project penceresinde (veya UnityMCP `manage_asset` rename desteğiyle) sırasıyla: `BasicTower` → `Kartal`, `FireTower` → `Kurt`, `IceTower` → `Umay`. Rename GUID'i korur; `.meta` dosyaları Unity tarafından otomatik taşınır.

- [ ] **Step 2: towerName alanlarını güncelle**

Her asset'in inspector'ında (veya `manage_scriptable_object` ile):
- `Kartal.asset` → `towerName = "Kartal"`
- `Kurt.asset` → `towerName = "Kurt"`
- `Umay.asset` → `towerName = "Umay"`

Stat/attack alanlarına DOKUNMA — arketip statları Faz 3'ün işi.

- [ ] **Step 3: Doğrula**

UnityMCP `execute_code` ile:
```csharp
var k = Resources.Load<TowerData>("TowerData/Kartal");
var u = Resources.Load<TowerData>("TowerData/Umay");
var w = Resources.Load<TowerData>("TowerData/Kurt");
Debug.Log($"Kartal:{k != null} Kurt:{w != null} Umay:{u != null}");
```
Beklenen: `Kartal:True Kurt:True Umay:True`. `read_console` ile compile hatası olmadığını da doğrula.

- [ ] **Step 4: Commit**

```powershell
git add -A
git commit -m "faz1: totem kadrosu - TowerData asset'leri Kartal/Kurt/Umay olarak yeniden adlandirildi"
```

### Task 2: BuildingManager sahne konfigürasyonu — hotbar 3 totem, fusion kuralları boş

**Files:**
- Modify (scene): aktif oyun sahnesindeki `BuildingManager` GameObject'inin inspector'ı

**Interfaces:**
- Consumes: Task 1'in Kartal/Kurt/Umay asset'leri
- Produces: `BuildingManager.AvailableTowers` = [Kartal, Kurt, Umay] (TowerHotbarUI otomatik 3 slot üretir); `fusionRules` boş liste (CanFuse her zaman false → dolu hücre yerleştirmesi Faz 2'ye kadar reddedilir)

- [ ] **Step 1: Sahnede BuildingManager'ı bul ve düzenle**

UnityMCP `manage_gameobject` (veya elle): `availableTowers` listesini [Kartal, Kurt, Umay] yap (bu sırada — hotkey 1/2/3). `fusionRules` listesini tamamen boşalt.

- [ ] **Step 2: Playmode doğrulaması**

Play'e gir (UnityMCP `manage_editor` play). Kontroller:
1. Hotbar'da 3 slot görünüyor (Kartal/Kurt/Umay ikonlarıyla).
2. B → build modu; 1/2/3 ile üç totem de seçilip boş hücreye yerleştirilebiliyor.
3. Dolu hücreye yerleştirme ghost'u kırmızı (invalid) — yerleştirme reddediliyor.
4. `read_console`: hata yok.

- [ ] **Step 3: Sahneyi kaydet + commit**

```powershell
git add -A
git commit -m "faz1: hotbar 3 totem, eski fusion kurallari devre disi"
```

### Task 3: MainSkillTree'den eski FusionUnlock düğümlerini temizle

**Files:**
- Modify: `Assets/Resources/MainSkillTree.asset` (içinde `Fire_Fire_Magma` — guid `b418924...` — ve `Fire_Ice_Water` — guid `872ca61...` — referanslı 4 adet FusionUnlock düğümü var)

**Interfaces:**
- Produces: skill tree'de FusionUnlock tipi düğüm kalmaz; Faz 5 yeni düğüm setini (14 düğüm) sıfırdan kurar. Diğer düğümlerin `prerequisiteNodeIds` zincirleri kırılmayacak şekilde düzeltilir.

- [ ] **Step 1: Silinecek düğümleri ve bağımlılıklarını tespit et**

`SkillTreeEditorWindow`'u aç (Unity menüsünden) veya asset'i Read ile incele: `type = 1` (FusionUnlock) olan 4 düğümün `nodeId`'lerini not al. Diğer düğümlerin `prerequisiteNodeIds` listelerinde bu id'ler geçiyorsa listele.

- [ ] **Step 2: Düğümleri kaldır**

Editor window'dan 4 FusionUnlock düğümünü sil. Adım 1'de bulunan prerequisite referanslarını da temizle (silinen düğümü önkoşul gösteren düğümlerden id'yi çıkar; gerekiyorsa silinenin kendi önkoşulunu miras bırak).

- [ ] **Step 3: Doğrula**

Playmode: safe zone'da skill tree panelini aç — FusionUnlock düğümü görünmüyor, kalan upgrade düğümleri tıklanıp satın alınabiliyor, `read_console` temiz.

- [ ] **Step 4: Commit**

```powershell
git add -A
git commit -m "faz1: MainSkillTree eski fusion dugumleri temizlendi"
```

### Task 4: Faz kapanış doğrulaması

- [ ] **Step 1: Tam regresyon kontrolü**

Playmode senaryosu: yerleştir → mana harcandı → kule saldırıyor → E ile mana transferi çalışıyor → Save → Load → kuleler geri geldi (yeni adlarla). `read_console` temiz.
Not: ESKİ kayıtlardaki `BasicTower/FireTower/IceTower` adlı kuleler yüklenemez ("TowerData bulunamadı" warning) — beklenen davranış; gerekirse `SaveManager.DeleteSave()`.

- [ ] **Step 2: Roadmap'i güncelle + commit**

`2026-07-20-fusion-roadmap.md`: Faz 1 `[x]`, Durum Günlüğü'ne satır. Commit: `faz1: icerik gocu tamamlandi`.

## Self-Review Notları

- Kod değişikliği yok → test yazılacak yüzey yok; doğrulama playmode + console.
- `WaterTower/MagmaTower` bilinçli olarak dokunulmadan bırakıldı (tasarım: "yıldıza devrolur veya emekli edilir" — konseptleri Faz 4'te yıldız reçetelerinde yeniden doğar, asset'ler kullanılmaz).
- Eski `FusionData` asset'leri (`Fire_Fire_Magma`, `Fire_Ice_Water`) yerinde kalır; hiçbir liste/düğüm referans etmediği için inert. Faz 4 `TowerFusionData`'yı yeni şemaya evirirken bunlar silinir ya da dönüştürülür.
