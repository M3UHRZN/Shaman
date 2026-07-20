# Faz 5 — Progression + Kilit Zinciri (14 Düğüm) — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce `superpowers:writing-plans` ile güncel koda karşı detaylandırılır, `READY` işaretlenir.

**Hedef:** FUSION_DESIGN §9 kilit zincirini skill tree'ye kur: taban totemler tek tek → 2. Kat İzni → 2-kat yıldız düğümleri (6) → 3. Kat İzni → 3-kat yıldız düğümleri (4). Hat devamlılığı önkoşulları (Tengri←Semrük, Kök Böri←Bozkurt, Ötüken Ana←Ak Ana) + Kam istisnası (yalnız 3. Kat İzni). Faz 2'deki debug kat izinleri gerçek düğümlere bağlanır.

**Önkoşul:** Faz 4 (reçeteler + retroaktif akış canlı olmalı — düğüm açınca `UnlockFusion` zinciri çalışır).

## Kapsam

- IN: `SkillNodeType`'a `TowerUnlock` (taban totem açma) + `StackPermission` (kat izni) tipleri; `FusionUnlockManager`'a totem kilidi + kat izni state'i ve save'i; hotbar'da kilitli totem gri/seçilemez; `SkillTreeUI` + `SkillTreeEditorWindow` yeni tip destekleri; MainSkillTree'ye 14 düğümün kurulması; Kartal'ın baştan açık olması.
- OUT: düğüm maliyet balansı (placeholder gold/soul değerleri girilir, Faz 9'da ayar), pacing hafifletmesi (risk notu olarak kalır — playtest kararı).

## Dosya Haritası (öngörü)

- Modify: `Assets/meuthings/Scripts/Building/TowerSkillTreeData.cs` (`SkillNodeType.TowerUnlock`, `SkillNodeType.StackPermission`; node'a `targetUnlockTower` (TowerData) ve `stackPermissionHeight` (int 2/3) alanları)
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockManager.cs` (totem kilit seti `IsTowerUnlocked(TowerData)` / `UnlockTower`; `IsStackHeightUnlocked` debug bool'ların yerine gerçek state; `OnTowerUnlocked` + `OnStackPermissionUnlocked` event'leri)
- Modify: `Assets/meuthings/Scripts/Building/FusionUnlockSaveData.cs` (+`unlockedTowerNames`, `stackHeight2Unlocked`, `stackHeight3Unlocked`)
- Modify: `Assets/meuthings/Scripts/UI/SkillTreeUI.cs` (`OnNodeClicked` switch'ine 2 yeni dal + `GetNodeState` satın-alınmışlık kontrolleri)
- Modify: `Assets/meuthings/Scripts/Editor/SkillTreeEditorWindow.cs` (yeni tipler için alan çizimi + renkler)
- Modify: `Assets/meuthings/Scripts/Building/BuildingManager.cs` (`StartBuilding`/`OnSelectTower`/`OnBuildPressed`: kilitli totem seçilemez; `availableTowers` tam liste kalır)
- Modify: `Assets/meuthings/Scripts/UI/TowerHotbarUI.cs` + `TowerHotbarSlotUI.cs` (kilitli slot görseli; `OnTowerUnlocked` dinle)
- Asset: `MainSkillTree.asset` — 14 düğüm (aşağıdaki tablo)

## Düğüm Tablosu (MainSkillTree içeriği — §9 birebir)

| nodeId | Tip | Hedef | Önkoşullar |
|--------|-----|-------|------------|
| totem_kartal | TowerUnlock | Kartal | — (oyun başında otomatik açık — detaylandırmada karar: düğüm hiç yok VEYA bedava-açık düğüm) |
| totem_kurt | TowerUnlock | Kurt | totem_kartal |
| totem_umay | TowerUnlock | Umay | totem_kurt |
| izin_kat2 | StackPermission | height=2 | totem_kartal, totem_kurt, totem_umay |
| yildiz_semruk | FusionUnlock | Semrük reçetesi | izin_kat2 |
| yildiz_tulpar | FusionUnlock | Tulpar | izin_kat2 |
| yildiz_bozkurt | FusionUnlock | Bozkurt | izin_kat2 |
| yildiz_asena | FusionUnlock | Asena | izin_kat2 |
| yildiz_huma | FusionUnlock | Hüma | izin_kat2 |
| yildiz_akana | FusionUnlock | Ak Ana | izin_kat2 |
| izin_kat3 | StackPermission | height=3 | izin_kat2 |
| yildiz_tengri | FusionUnlock | Tengri | izin_kat3, yildiz_semruk |
| yildiz_kokbori | FusionUnlock | Kök Böri | izin_kat3, yildiz_bozkurt |
| yildiz_otuken | FusionUnlock | Ötüken Ana | izin_kat3, yildiz_akana |
| yildiz_kam | FusionUnlock | Kam | izin_kat3 (İSTİSNA — başka önkoşul yok, §9) |

(15 satır göründüğüne aldanma: totem_kartal başlangıçta açık sayılırsa v1 düğüm sayısı tasarımdaki 14'e iner — detaylandırmada tek karar.)

## Interface Sözleşmeleri

```csharp
// FusionUnlockManager genişlemesi
public bool IsTowerUnlocked(TowerData totem);
public void UnlockTower(TowerData totem);            // SkillTreeUI maliyeti ödedikten sonra çağırır
public void UnlockStackHeight(int height);           // 2 veya 3
public static event Action<TowerData> OnTowerUnlocked;
public static event Action<int> OnStackPermissionUnlocked;
// IsStackHeightUnlocked(int) İMZASI AYNI KALIR (Faz 2 stub'ının gövdesi değişir — BuildingManager'a dokunulmaz)
```

- Kartal başlangıç kilidi: `FusionUnlockManager.Awake`'te default-açık (save yoksa).
- Hotbar: kilitli slot gri + tıklanamaz; `BuildingManager.OnSelectTower` kilitliyse sessiz ret.

## Görevler (kaba)

- [ ] Enum + node alanları + editor window desteği
- [ ] FusionUnlockManager totem/kat state + save/load + event'ler (debug bool'lar silinir)
- [ ] SkillTreeUI yeni düğüm tipleri (maliyet akışı `TryPayNodeCost` ortak metodu zaten var — yeniden kullan)
- [ ] BuildingManager + hotbar kilit entegrasyonu
- [ ] MainSkillTree 14 düğümün kurulması (editor window ile; uiPosition yerleşimi §9 akış şemasına göre)
- [ ] Playmode: tam ilerleme turu — sıfır kayıtla başla → Kurt/Umay aç → kat izinleri → yıldız düğümü aç → sahadaki stack retroaktif yükseliyor (Faz 4 akışı) → save/load state korunuyor

## Kabul Kriterleri

1. Zincir §9'daki sırayla ilerliyor; önkoşulsuz yıldız düğümü açılamıyor; Kam yalnız 3. Kat İzni istiyor.
2. Kilitli totem hotbar'da gri, 1/2/3 kısayolu ve tıklama işlemiyor; açılınca anında kullanılabilir.
3. Kat izni yokken dolu hücre ghost'u kırmızı (Faz 2 `IsStackHeightUnlocked` yolu — imza değişmediği için otomatik).
4. Save→Load: totem kilitleri, kat izinleri, reçete kilitleri, satın alınmış düğüm durumları eksiksiz dönüyor.

## Keşif Notları / Riskler

- `SkillTreeUI._purchasedNodeIds` runtime HashSet — satın alınmışlık `GetNodeState` içinde manager state'lerinden türetiliyor; yeni tipler için aynı desen (TowerUnlock → `IsTowerUnlocked`, StackPermission → `IsStackHeightUnlocked`) uygulanmalı, yoksa panel yeniden açılınca düğümler "açılmamış" görünür.
- Pacing riski (§9) bilinçli — playtest sonrası `izin_kat2` önkoşulunu "2 taban"a düşürme alternatifi roadmap'te.
