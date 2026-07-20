# Faz 8 — Ötüken Ana Kubbesi — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce `superpowers:writing-plans` ile güncel koda karşı detaylandırılır, `READY` işaretlenir. **Zincirin teknik olarak en riskli fazı** (GPU hedefleme + compute shader değişikliği + rota doğrulama).

**Hedef:** FUSION_DESIGN §8 Ötüken Ana kubbe kuralları (v1 kesin): kutsal toprak + çevresinde **yıkılabilir fiziksel kubbe bariyeri** (gerçek choke point). Kubbenin HP'si var; rotası kapanan düşman kubbeye saldırır; 3. Umay küpü tüm rotaları kapatacaksa yerleştirme reddedilir (soft-lock engeli); yıkımda Z sn sonra yeniden doğar; çarpan düşman hafif yanma alır.

**Önkoşul:** Faz 4 (Ötüken kimliği), Faz 6 (`EnemyDotSystem.Burn`). Ak Ana'dan (Faz 7) bağımsız.

## Kapsam

- IN: `OtukenDome` entity (HP, hasar alma, yıkım/respawn döngüsü), GPU hedef sistemi genişletmesi (dome hedef tipi — compute shader + readback saldırı dispatch'i), obstacle entegrasyonu (collider+tag yolu — Omurga #12), yerleştirme öncesi **rota geçerlilik kontrolü** (grid flood-fill) + ghost reddi, kubbe VFX.
- OUT: kubbe içi buff detay balansı (alan kontrolü/yakın kule güçlendirme Faz 4 v0 + Faz 6 desenleriyle gelir; kubbe bariyeri bu fazın işi).

## Kesin Kurallar (tasarımdan)

1. Kubbe yıkılabilir: kendi HP'si (placeholder), düşman saldırısıyla kırılır.
2. Hedef önceliği: rotası kubbeyle kapanan düşman kubbeye saldırır — rota bulamayan düşman ASLA boş beklemez.
3. Geçerli rota kontrolü: dönüşümü tamamlayacak yerleştirme tüm düşman rotalarını kapatacaksa reddedilir (ghost geçersiz).
4. Yıkım sonrası Z sn bekleme → kubbe yeniden doğar; kule kimliği kubbesiz de sürer.
5. Kubbeye saldıran/çarpan düşman hafif yanma alır.

## Dosya Haritası (öngörü)

- Create: `Assets/meuthings/Scripts/Building/OtukenDome.cs` (HP, `TakeDamage`, respawn timer, `Wall` tag'li + `SphereCollider`'lı çocuk GO — obstacle'a otomatik girer)
- Modify: `Assets/meuthings/Scripts/Enemy/EnemyGPUManager.cs` (`UpdateTargets`'a dome kaydı `targetType = 4` + readback saldırı dispatch'inde dome'a hasar yönlendirme)
- Modify: `Assets/Resources`/compute shader (düşman hedef seçiminde targetType 4 — "rotam kapalıysa en yakın kubbeye yönel/saldır" davranışı; MEVCUT shader dosya yolu detaylandırmada bulunur)
- Create: `Assets/meuthings/Scripts/Building/PathValidityChecker.cs` (grid flood-fill: spawn noktaları → hedefler; kubbe yarıçapına giren hücreler bloke; saf kısmı FusionCore'a — EditMode testli)
- Modify: `Assets/meuthings/Scripts/Building/BuildingManager.cs` (dolu-hücre ghost onayında: eklenecek küp Ötüken dönüşümünü tamamlıyorsa `PathValidityChecker` çağrısı)
- Asset: kubbe görsel prefabı (yarı saydam yarım küre), yanma VFX

## Interface Sözleşmeleri

```csharp
public class OtukenDome : MonoBehaviour
{
    public float CurrentHP { get; }
    public bool IsUp { get; }
    public void TakeDamage(float amount);        // GPU saldırı dispatch'i çağırır
    public event System.Action<OtukenDome> OnDomeBroken;
    public event System.Action<OtukenDome> OnDomeRespawned;
}

// FusionCore (saf, testli):
public static class PathValidity
{
    // grid: geçilebilirlik matrisi; sources: spawn hücreleri; targets: hedef hücreler
    // dönüş: EN AZ BİR source→target rotası açık mı
    public static bool AnyPathExists(bool[,] passable, IReadOnlyList<(int x, int y)> sources,
                                     IReadOnlyList<(int x, int y)> targets);
}
```

- Obstacle: **`AddObstacle` KULLANMA** — `EnemyObstacleProvider.RebuildObstacleList` 0.5s'de `SetObstacles` ile tam listeyi ezer (Omurga #12). Kubbe GO'suna `Wall` tag + collider → provider'ın mevcut tag taraması otomatik alır. Kubbe kırıkken collider disable → obstacle kendiliğinden düşer (0.5s gecikme kabul edilir).
- GPU dispatch: mevcut desen `state=2` (attacking) readback'inde `attackType`'a göre CPU dispatch — dome saldırısı bu callback'te dome referansına `TakeDamage` yönlendirir + `EnemyDotSystem.ApplyDot(Burn, hafif)` (kural 5).

## Görevler (kaba)

- [ ] PathValidity flood-fill + EditMode testleri (kapalı/açık labirent senaryoları)
- [ ] OtukenDome entity (HP/respawn/collider+tag/VFX)
- [ ] BuildingManager yerleştirme reddi (yalnız Ötüken'i tamamlayacak yerleştirmede kontrol — ucuz tutulur)
- [ ] GPU hedef tipi 4: compute shader hedef seçimi + `UpdateTargets` + readback dispatch (CLAUDE.md gotcha 5a desenine sadık — komut buffer'ı, full-struct SetData YASAK)
- [ ] Playmode: kubbe rotayı gerçekten kesiyor (düşmanlar dolaşıyor); tek koridorlu haritada Ötüken tamamlama reddediliyor; kubbe kırılınca düşmanlar içeri akıyor + Z sn sonra kubbe dönüyor; çarpan düşman yanıyor

## Kabul Kriterleri

1. §8'in 5 kesin kuralı sahnede gözlemleniyor; PathValidity testli.
2. Kubbe yokken kule kimliği (saldırı seti/aura) sürüyor (kural 4).
3. Obstacle listesi kubbe kırık/ayaktayken 0.5s içinde doğru duruma geliyor; başka obstacle'lar (kuleler, duvarlar) bozulmuyor.
4. Compute shader değişikliği mevcut davranışları (player/tower/NPC hedefleme) regresyona uğratmıyor — Ritual dalgası duman testi.

## Keşif Notları / Riskler

- targetType=4 zinciri: compute shader kaynak dosyasının bulunması, `TargetData.hp` alanının dome HP'siyle beslenmesi (Tower'lar `hp=1f` sabit gidiyor — dome gerçek HP göndermeli ki GPU tarafı kırık kubbeyi hedeflemesin) — detaylandırmada shader okunarak karara bağlanır.
- "Rotası kubbeyle kapanan düşman kubbeye saldırır" GPU'da tam rota bilgisi olmadan yaklaşıklanır: pratik v1 — kubbe yarıçapı içinde/temasında engellenen düşman kubbeyi hedefler (obstacle itmesi + yakınlık); tam path-aware hedefleme v2.
- Flood-fill grid çözünürlüğü = `GridSystem` hücreleri; spawn noktaları `EnemySpawner`'dan okunur (detaylandırmada API bakılır).
