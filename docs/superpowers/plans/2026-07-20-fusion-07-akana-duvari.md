# Faz 7 — Ak Ana Güç Duvarı — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce `superpowers:writing-plans` ile güncel koda karşı detaylandırılır, `READY` işaretlenir.

**Hedef:** İki Ak Ana arasında içinden geçilebilen enerji perdesi (FUSION_DESIGN §7 Ak Ana kuralları — kesin): geçen düşmana ağır yanma DoT + ağır slow; düşman mermilerini sınırlı kalkan enerjisiyle yok etme; fiziksel yol kapatma DEĞİL. Eşleşme karşılıklı-en-yakın kuralıyla, yalnız yerleştirme/yıkım olaylarında hesaplanır.

**Önkoşul:** Faz 4 (Ak Ana kimliği sahada var olabilmeli), Faz 6 (`EnemyDotSystem.Burn` + Faz 3 slow sistemi).

## Kapsam

- IN: `AkAnaWallManager` (eşleşme grafı), `WallSegment` runtime entity'si (ceza bölgesi + kalkan), `EnemyProjectile` aktif kayıt listesi + kesişim/yok etme, tek kalan Ak Ana halka cezası, perde VFX (placeholder), yerleştirme zamanı damgası.
- OUT: boss/özel mermi istisnaları (v2 — tasarım notu), fiziksel engelleme (bilinçli olarak YOK — düşman rotası etkilenmez, obstacle EKLENMEZ).

## Kesin Kurallar (tasarımdan — uygulama bunlara test yazar)

1. Eşleşme karşılıklı: A↔B yalnız ikisi de birbirinin menzil-içi en yakın Ak Ana'sıysa. Kule başına en fazla 1 duvar.
2. Tie-break: eşit mesafede önce yerleştirilen kazanır (timestamp deterministik).
3. Yeniden hesap YALNIZ Ak Ana yerleştirme/yıkım/dönüşüm olaylarında — frame-frame zıplama yok.
4. Yıkımda duvar anında kalkar; sağ kalan aynı olay içinde yeni eş arar.
5. Kalkan enerjisi X mermi (placeholder); tükenince Y sn yalnız mermi-yok-etme kapalı (yanma+slow işler); sonra dolar. Dost mermiler etkilenmez.
6. Eşsiz Ak Ana: küçük halka ceza alanı (hafif yanma + slow).

## Dosya Haritası (öngörü)

- Create: `Assets/meuthings/Scripts/Building/AkAnaWallManager.cs` (singleton exec order 0 — CLAUDE.md singleton tablosuna eklenecek; `Tower.OnTowerDestroyed` + yeni yerleştirme/kimlik-değişim sinyalleri dinler, `OnDestroy` unsubscribe)
- Create: `Assets/meuthings/Scripts/Building/AkAnaWall.cs` (segment: uç kuleler, ceza tick'i, kalkan enerjisi, VFX)
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (`PlacedAtTime` damgası — `Time.time` Initialize'da; kimlik değişim sinyali Faz 4'ün `RecalculateStack`'ine bağlanır: Ak Ana olan/olmaktan çıkan kule manager'a bildirir)
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyProjectile.cs` (static `ActiveProjectiles` listesi — `OnSpawnFromPool` ekle / `OnReturnToPool` çıkar; `DestroyByShield()` public metodu)
- Asset: perde VFX prefabı (SimpleObjectPool'a girmez — duvar başına 1 instance, kule ömrüyle sınırlı; pool anahtar kuralına takılmaz)

## Interface Sözleşmeleri

```csharp
public class AkAnaWallManager : MonoBehaviour   // Instance singleton
{
    public void NotifyAkAnaPlaced(Tower tower);     // Faz 4 kimlik değişiminde de çağrılır
    public void NotifyAkAnaRemoved(Tower tower);    // yıkım/kimlik kaybı
    // İç mantık: RecomputePairs() — karşılıklı-en-yakın + tie-break; sonuç: aktif AkAnaWall listesi
}
```

- Ceza uygulama: her tick (throttle `_nextLogicUpdateTime`) segment çevresinde `EnemyGPUManager.GetEnemiesInRadius` (segment orta noktası + yarı-uzunluk yarıçapı) → nokta-doğru-parçası mesafe filtresi ≤ perde kalınlığı → `EnemyDotSystem.ApplyDot(Burn)` + `EnemySlowSystem.ApplySlow` (ağır placeholder değerler).
- Mermi yok etme: tick'te `EnemyProjectile.ActiveProjectiles` üzerinde segment-mesafe testi; kalkan enerjisi düş, 0'da Y sn cooldown.
- Menzil kavramı: "birbirinin menzil içindeki" — duvar kurulum menzili ayrı serialized alan (attack menziliyle karıştırma).

## Görevler (kaba)

- [ ] Eşleşme grafı + tie-break + olay-bazlı yeniden hesap (saf eşleşme fonksiyonu FusionCore'a alınıp EditMode testi yazılabilir — öneri: `MutualNearestPairing.Compute(positions, ranges, timestamps)`)
- [ ] WallSegment ceza tick'i (DoT+slow) + perde VFX
- [ ] EnemyProjectile kayıt listesi + kalkan yok etme + enerji/cooldown/dolum
- [ ] Tek kalan halka cezası
- [ ] Playmode senaryoları: A-B-C üçgeninde tek yönlü yakınlık bağ kurmuyor; yıkımda sağ kalan aynı olayda yeni eş buluyor; kalkan X mermide tükeniyor, Y sn sonra doluyor; dost mermiler geçiyor

## Kabul Kriterleri

1. §7'deki 6 kural birebir (yukarıdaki Kesin Kurallar) playmode'da gözlenebilir; eşleşme fonksiyonu testli.
2. Duvar düşman rotasını DEĞİŞTİRMİYOR (obstacle buffer'a hiçbir şey yazılmıyor — koridor cezalandırma).
3. 2'den fazla Ak Ana çiftlerde deterministik: aynı kurulum sırası → aynı duvarlar.
4. Kimlik retroaktif değişince (Ak Ana uyanınca) duvarlar aynı olay içinde kuruluyor.

## Keşif Notları / Riskler

- Kule-kule eşleşme kavramı projede İLK — `Tower.OnTowerDestroyed` static event'i var (hazır); "yerleştirildi" sinyali yok: `BuildingManager` sonrası veya `Tower.Initialize` sonu; Faz 4 kimlik-değişim bildirimi net değilse detaylandırmada `Tower.OnStackChanged` + EffectiveData kontrolüyle çözülür.
- Segment sorgusu için `GetEnemiesInRadius` listBuffer overload'ı kullanılmalı (GC yok).
- Perde "içinden geçilebilir" — düşman GPU hareketine hiçbir müdahale yok; yalnız ceza. Bu, obstacle sistemine dokunmadığı için Ötüken'den (Faz 8) çok daha güvenli bir faz.
