# Sprite Sheet Animasyon Sistemi — Implementation Plan

1000+ düşman için optimize, merkezi sprite sheet animasyon sistemi.
Unity Animator YOK — tek manager, tek Update/LateUpdate loop.

---

## Adımlar

- [x] **Adım 1** — `SpriteAnimationData.cs` ScriptableObject (clip tanımları) ✓
- [x] **Adım 2** — `SpriteAnimationEntity.cs` Per-entity bileşen (Update/LateUpdate yok) ✓
- [x] **Adım 3** — `SpriteAnimationManager.cs` Singleton manager (LOD, frustum cull, billboard) ✓
- [x] **Adım 4** — `EnemyData.cs` + `Enemy.cs` animasyon entegrasyonu ✓
- [x] **Adım 5** — `IsometricCharacterController.cs` oyuncu animasyon entegrasyonu ✓
- [ ] **Adım 6** — Unity sahne kurulumu (SpriteAnimationManager GO ekle, prefab güncelle)
- [ ] **Adım 7** — Sprite Atlas + SO kurulumu (kullanıcı yapacak)

---

## Mimari Özet

```
SpriteAnimationData (SO)       → Her karakter türü için 1 adet
SpriteAnimationEntity (MB)     → Her entity'nin sprite child'ına eklenir
SpriteAnimationManager (MB)    → Sahnede 1 adet, ExecOrder: -50
```

**Performans kazanımları:**
- 1000x LateUpdate → 1x LateUpdate (billboard)
- 1000x animator SM → 0 (tamamen kaldırıldı)
- 1000 draw call → 2-4 draw call (Sprite Atlas ile)
- LOD: uzak düşmanlar %25 frame rate
- Frustum cull: ekran dışı entity'ler atlanır

---

## LOD Tier'ları

| Tier | sqrMag | Frame Rate |
|------|--------|-----------|
| Near | <625 (<25m) | 1.0x |
| Mid | <2500 (<50m) | 0.5x |
| Far | <5625 (<75m) | 0.25x |
| Frozen | >5625 | 0x (statik) |
| Culled | Ekran dışı | Atla |

---

## Kullanıcı Yapacaklar (Adım 7)

1. **Sprite sheet hazırlama:** Frame PNG'lerini tek texture'a yerleştir → Sprite Editor ile slice et
2. **SpriteAnimationData SO oluştur:** `Assets > Create > Animation > Sprite Animation Data`
3. **EnemyData SO'larına** `Animation Data` alanını doldur
4. **Prefab güncelle:** Enemy sprite child'a `SpriteAnimationEntity` ekle, `AdvancedBillboard` kaldır
5. **Player GO:** `SpriteVisual` child ekle, SpriteRenderer + SpriteAnimationEntity
6. **Sprite Atlas:** `Assets/meuthings/Animations/SpriteAtlases/` klasörü aç, atlas oluştur
