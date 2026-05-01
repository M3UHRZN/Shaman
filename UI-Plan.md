# Shaman HUD — Mana Flask, Stats, Inventory, Tower Hotbar

## Context

Oyunda henüz runtime HUD yok. `PlayerStats`, `PlayerInventory`, `BuildingManager` zaten event-driven — UI'nin tek yapması gereken dinleyip görsel güncellemek. Bu plan dört parçayı tek bir HUD canvas'ı altında toplar ve mevcut event pattern'leri bozmaz.

## Mana matarası yaklaşımı — değerlendirme

Senin önerin (arkada dönen sıvı sprite animasyonu + mask + yüzde oranında Y ekseninde kaydırma) **doğru yaklaşım**, Hollow Knight'ın yaptığı da budur. Unity'de en temiz yolu:

- `Image` ile dışarıda çerçeve/matara sprite'ı
- İçine `RectMask2D` taşıyan bir "inside" rect (matara cam alanını tanımlar)
- Onun altında dalgalı sıvı sprite'ı `SpriteAnimationEntity` loop ile (halihazırda projede var — `Animation/Sprite Animation Data` SO'larıyla besleniyor) VEYA basit `Animator`/scroll ile UV kaydırma
- Sıvı child'ının `anchoredPosition.y` = `Mathf.Lerp(fullBottom, fullTop, manaPercent)` şeklinde her frame (veya `OnManaChanged`'de) güncellenir

Daha iyi alternatif **shader tabanlı** yaklaşım (SDF mask + vertex wave), ama proje URP Unlit + sprite pipeline üzerinde duruyor ve ek shader yazmak bu iş için fazla mühendislik. **Senin yöntemin yeterli.**

Tek ek öneri: `anchoredPosition.y`'yi `Mathf.SmoothDamp` ile interpolate et — anlık değer değişiminde (mana harcandığında) yumuşak akışkan his verir. Kod tarafı bunu destekleyecek.

## Genel şekil

```
Canvas (HUD, Screen Space - Overlay)
├── TopLeft/
│   ├── HealthBar          ← PlayerStatsUI (Image.type=Filled)
│   ├── ManaFlask          ← ManaFlaskUI
│   ├── GoldLabel          ← PlayerStatsUI
│   └── SoulLabel          ← PlayerStatsUI
├── BottomRight/
│   └── InventoryPanel     ← InventoryUI (grid of InventorySlotUI)
└── BottomCenter/
    └── TowerHotbar        ← TowerHotbarUI (row of TowerHotbarSlotUI)
```

Event akışı:

```
PlayerStats.OnHealthChanged ─► PlayerStatsUI.healthFill.fillAmount
PlayerStats.OnManaChanged   ─► ManaFlaskUI._targetPercent ─► liquid.anchoredPosition.y (SmoothDamp)
PlayerStats.OnGoldChanged   ─► PlayerStatsUI.goldText.text
PlayerStats.OnSoulChanged   ─► PlayerStatsUI.soulText.text
PlayerInventory.OnItemChanged ─► InventoryUI.RefreshSlots()
BuildingManager.OnTowerIndexChanged (YENİ) ─► TowerHotbarUI.HighlightSlot(idx)
BuildingManager.AvailableTowers (YENİ getter) ─► TowerHotbarUI.BuildSlots()
```

## Yeni C# dosyaları

Hepsi `Assets/meuthings/Scripts/UI/` altında. Turkish comments, `_camelCase` private, event unsubscribe `OnDestroy`'da (static event'ler için `OnDisable`).

### 1. `ManaFlaskUI.cs`
- `[SerializeField] RectTransform _liquidRect` — maskelenmiş sıvı child'ı
- `[SerializeField] float _bottomY, _topY` — sıvı anchoredPosition.y uç değerleri (inspector'dan kalibre)
- `[SerializeField] float _smoothTime = 0.15f`
- `[SerializeField] TMP_Text _valueText` — opsiyonel "42 / 100" label
- `OnEnable`: `PlayerStats.Instance.OnManaChanged += HandleMana` (instance event, PlayerStats -100'de hazır olur ama yine de null-check)
- `HandleMana(current, max)` → `_targetPercent = current / max; _cachedCurrent = current; _cachedMax = max;`
- `Update`: `Mathf.SmoothDamp` ile `_currentPercent`'i hedefe yaklaştır, `_liquidRect.anchoredPosition = new Vector2(x, Mathf.Lerp(_bottomY, _topY, _currentPercent))`
- `OnDestroy`: unsubscribe

Sıvı animasyonu (dalgalanma) için `_liquidRect` altındaki Image'a projede zaten mevcut `SpriteAnimationEntity` takılacak (kod yok — sahne kurulumu). `SpriteAnimationData` SO manuel oluşturulur (`Animation/Sprite Anim Config` menusu üzerinden).

### 2. `PlayerStatsUI.cs` (tek component, 3 alan birden)
- `[SerializeField] Image _healthFill` (Image.type=Filled, Vertical/Horizontal)
- `[SerializeField] TMP_Text _healthText, _goldText, _soulText`
- `OnEnable`: instance event'lere subscribe + `PlayerStats.Instance` null değilse initial push (event miss etmemek için current değerle manuel çağır)
- Handlers `HandleHealth`, `HandleGold`, `HandleSoul`
- `OnDestroy`: unsubscribe

### 3. `InventoryUI.cs`
- `[SerializeField] Transform _slotContainer` (GridLayoutGroup)
- `[SerializeField] InventorySlotUI _slotPrefab`
- `Dictionary<ItemData, InventorySlotUI> _activeSlots`
- `OnEnable`: `PlayerInventory.OnItemChanged += HandleItemChanged` (static event)
- `Start`: `PlayerInventory.Instance.GetAllItems()` ile initial populate
- `HandleItemChanged(item, count)`:
  - count == 0 → slot'u destroy et, dict'ten çıkar
  - yeni item → `Instantiate(_slotPrefab, _slotContainer)`, `Setup(item, count)`, dict'e ekle
  - mevcut → `_activeSlots[item].UpdateCount(count)`
- `OnDisable`: unsubscribe (static event — LEAK!)

### 4. `InventorySlotUI.cs`
- `[SerializeField] Image _iconImage, _rarityBorder`
- `[SerializeField] TMP_Text _countText, _nameText`
- `Setup(ItemData item, int count)` → icon + border rengi (`ItemRarity` enum → renk sabitleri)
- `UpdateCount(int count)` → `count > 1 || !stackable_throwaway` kontrolü; `_countText.text = count.ToString()`, count==1 iken metin gizlenir (opsiyonel)

### 5. `TowerHotbarUI.cs`
- `[SerializeField] Transform _slotContainer` (HorizontalLayoutGroup)
- `[SerializeField] TowerHotbarSlotUI _slotPrefab`
- `List<TowerHotbarSlotUI> _spawnedSlots`
- `Start`:
  - `BuildingManager.Instance.AvailableTowers` üzerinden slot instantiate et (hotkey = index+1)
  - `HighlightSlot(BuildingManager.Instance.CurrentTowerIndex)`
- `OnEnable`: `BuildingManager.OnTowerIndexChanged += HighlightSlot` (YENİ static/instance event — aşağıda)
- `PlayerStats.Instance.OnManaChanged` dinleyip her slot'un `SetAffordable(currentMana >= cost)` çağırması → mana yetersizse slot griye düşer (ghost kırmızı ile paralel)

### 6. `TowerHotbarSlotUI.cs`
- `[SerializeField] Image _iconImage, _highlightFrame`
- `[SerializeField] TMP_Text _hotkeyText, _costText`
- `[SerializeField] Color _affordableColor, _unaffordableColor`
- `Setup(TowerData data, int hotkey)` → ikon, maliyet, hotkey numarası
- `SetSelected(bool)` → `_highlightFrame.enabled`
- `SetAffordable(bool)` → `_costText.color`

## Düzenlenecek dosyalar

### `Assets/meuthings/Scripts/Building/BuildingManager.cs`

Hotbar UI'nin seçili index'i ve liste içeriğini okuyabilmesi için:

1. `availableTowers`'ı UI'ye read-only aç:
   ```csharp
   public System.Collections.Generic.IReadOnlyList<TowerData> AvailableTowers => availableTowers;
   public int CurrentTowerIndex => _currentTowerIndex;
   ```
2. Index değişince olay yay — yeni event:
   ```csharp
   public static event System.Action<int> OnTowerIndexChanged;
   ```
   `OnSelectTower` (satır 199-217) içinde `_currentTowerIndex = index;` satırından hemen sonra `OnTowerIndexChanged?.Invoke(_currentTowerIndex);` çağrısı. `SelectTower(int)` (satır 250-257) içinde de aynısı.
3. `OnBuildPressed` içinde `StartBuilding(availableTowers[_currentTowerIndex])` sonrası da yay — build mode'a girince UI highlight'ı taze tutulur.

Static event seçildi (projedeki `Tower.OnTowerDestroyed`, `PlayerInventory.OnItemChanged` ile tutarlı). Subscriber'lar `OnDisable`'da unsubscribe etmek zorunda — CLAUDE.md kuralı.

## Sahne/Prefab kurulumu (kod DIŞI, ama plan kapsamında)

Bu Unity editör işi, implementer elle yapacak:

1. `SampleScene.unity` içinde `HUDCanvas` root GO oluştur (Screen Space - Overlay, `CanvasScaler` → "Scale With Screen Size", 1920x1080 reference).
2. `HUDCanvas/TopLeft/` altına `ManaFlask`, `HealthBar`, `GoldLabel`, `SoulLabel` layout'u.
3. `ManaFlask` hiyerarşisi:
   ```
   ManaFlask (RectTransform)
   ├── FlaskFrame (Image, matara dış çizim sprite'ı)
   ├── LiquidMask (RectTransform + RectMask2D, matara cam alanı)
   │   └── Liquid (Image/RawImage, dalgalı sıvı sprite loop'u, SpriteAnimationEntity)
   └── ValueText (TMP_Text, opsiyonel "42 / 100")
   ```
   `ManaFlaskUI` component'i `ManaFlask` root'una. `_bottomY` = Liquid tamamen aşağı (mana=0 → sıvı cam dışında); `_topY` = Liquid tamamen yukarı (mana=max → cam dolu).
4. `InventoryPanel` → `GridLayoutGroup` + `InventorySlot.prefab`. Slot hiyerarşisi: IconImage (tam alan), CountText (alt-sağ), NameText (opsiyonel tooltip), RarityBorder (arka plan Image).
5. `TowerHotbar` → `HorizontalLayoutGroup` + `TowerHotbarSlot.prefab`. Slot: IconImage, HotkeyText ("1"/"2"/"3"...), CostText ("20"), HighlightFrame (seçiliyken enable).

Not: CLAUDE.md gotcha #12 — `Awake`'de `panel.SetActive(false)` ÇAĞIRMA. HUD root her zaman aktif; iç paneller inspector'da aktif bırakılır.

## Neden yeni prefab'lar (existing'leri tekrar kullanmak yerine)

- `SkillTreeNodeUI.prefab` skill tree'ye özel (farklı component tipi, gotcha #18).
- `PlayerSkillTreeNodeUI.prefab` aynı şekilde.
- `RewardCard.prefab` büyük kart, HUD slot'u için uygun değil.

Ortak "slot" pattern'i yok, dolayısıyla `InventorySlot` ve `TowerHotbarSlot` sıfırdan gerekli. Kod tarafında ise `LevelRewardCardUI.cs:24-46` kalıbı (Setup metodu, nullable icon, TMP_Text, button wiring) birebir örnek — tutarlılık için onu takip et.

## Execution order

Yeni `UI/*` component'leri default (0) order'da. `PlayerStats` (-100), `PlayerInventory` (-100), `BuildingManager` (-50) hepsi önce init olur, dolayısıyla UI `OnEnable`'da `Instance` null olmaz. `Start`'ta ilk değerleri manuel pull et (event miss guard).

## Uygulama sırası

1. `BuildingManager.cs` değişikliği (event + getter) — UI bu API'ye bağlı.
2. Altı UI script'ini yaz, derlet (`read_console` ile compile temiz mi doğrula).
3. `SampleScene.unity`'de Canvas + child'ları kur, component'leri ata, inspector referanslarını doldur.
4. `InventorySlot.prefab` + `TowerHotbarSlot.prefab` oluştur.
5. `Liquid` için `SpriteAnimationData` SO (dalga frame'leri) + `SpriteAnimationDataConfig` kurulumu.
6. Sahneyi kaydet, playmode'a gir.

## Doğrulama (playmode)

- **Mana matarası**: Playmode'a gir. `B` tuşu → kule seç → sol tık ile yerleştir. Mana harcandıkça sıvı seviyesi yumuşak iner. `_smoothTime`'ı inspector'dan değiştirip hissi ayarla.
- **Stats**: Console'da `PlayerStats.Instance.AddGold(100)` — goldText anında "100" oldu mu? Aynısı `AddSoul` için. `TakeDamage(10)` → health bar daralır.
- **Inventory**: `PlayerInventory.Instance.AddItem(Resources.Load<ItemData>("Items/AtesKristali"), 3)` — HUD'da yeni slot, count "3". Tekrar çağır count "4" olur. `RemoveItem` ile count 0 → slot kaybolur.
- **Hotbar**: `B` ile build aç, `1`/`2`/`3` tuşları — highlight doğru slot'a atlar. Mana `availableTowers[i].placementManaCost` altına düşünce ilgili slot'un cost text'i kırmızıya döner.
- **Save/Load**: `SaveManager` üzerinden kaydet-yükle — inventory + stats doğru restore olurken UI event'leri tetiklendiğinden HUD senkron (CLAUDE.md gotcha #10).

## Kritik dosyalar

- Düzenle: `Assets/meuthings/Scripts/Building/BuildingManager.cs`
- Oluştur: `Assets/meuthings/Scripts/UI/ManaFlaskUI.cs`
- Oluştur: `Assets/meuthings/Scripts/UI/PlayerStatsUI.cs`
- Oluştur: `Assets/meuthings/Scripts/UI/InventoryUI.cs`
- Oluştur: `Assets/meuthings/Scripts/UI/InventorySlotUI.cs`
- Oluştur: `Assets/meuthings/Scripts/UI/TowerHotbarUI.cs`
- Oluştur: `Assets/meuthings/Scripts/UI/TowerHotbarSlotUI.cs`
- Sahne: `Assets/Scenes/SampleScene.unity` (HUDCanvas hiyerarşisi)
- Prefab: `Assets/meuthings/Prefabs/UI/InventorySlot.prefab`
- Prefab: `Assets/meuthings/Prefabs/UI/TowerHotbarSlot.prefab`

## Kapsam dışı (açıkça istenmeyen)

- Health için ayrı flask (istek sadece mana içindi). İstenirse `ManaFlaskUI` generic'e çekilir.
- XP bar — `OnXPChanged` event var ama istek listesinde yok.
- Inventory hover/tooltip — şimdilik sadece ikon + adet.
- Tower hotbar'a tıklamayla seçim — sadece 1/2/3 klavye kısayolu (zaten var), UI pasif gösterge.
