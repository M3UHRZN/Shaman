# Fusion SDD progress ledger

## Faz 7 — Ak Ana Güç Duvarı

Plan: docs/superpowers/plans/2026-07-20-fusion-07-akana-duvari.md
Branch: tower-combination
Plan hazırlığı: `735927d`

### Görevler

- [x] Task 1: Deterministik karşılıklı-en-yakın pairing core — `d7e76ff`; RED/GREEN; 99/99
- [x] Task 2: Segment geometrisi, kalkan state'i ve ayrı slow kanalı — `1c1d2b2`; RED/GREEN; 108/108
- [x] Task 3: Kalıcı PlacementOrder + Ak Ana veri alanları — `d6da439`; save/load smoke; 108/108
- [x] Task 4: Pooled EnemyProjectile aktif registry ve shield dönüşü — `e3f2e04`; yaşam döngüsü smoke; 108/108
- [x] Task 5: Event-driven anchor/registry/wall ağı — `a9a4fb0`; olay matrisi + 120 gerçek frame; 108/108
- [x] Task 6: Duvar/solo Burn+slow, 5 mermi kalkanı ve collider'sız cyan prefablar — `40effaa`; soak; 108/108
- [x] Task 7: Uçtan uca doğrulama, kullanıcı görsel onayı ve Faz 7 kapanışı — kapanış commit'i; 108/108

### Faz 7 doğrulama kanıtı

- Fresh Unity zinciri: 0 compile error, EditMode **108/108 PASS**.
- Pairing matrisi: iki yönlü/tek yönlü/B-C seçimi/eşit mesafe PlacementOrder; destroy ve identity kaybında aynı olayda duvar kapanıp yeniden eşleşti.
- Retroaktif unlock aynı Tower/GridCell üzerinde anchor kurdu; save/load `PlacementOrder` ve pair setini korudu.
- Mekanik smoke: wall Burn 24 DPS + %55 slow; solo Burn 8 DPS + %25 slow; ilk 5 enemy projectile yok, 6. geçti; dost projectile etkilenmedi.
- 200 GPU düşman soak sonrası DoT/slow sayaçları `0/0`; 100 mermi/20 shield döngüsü sonrası aktif projectile sayısı baseline'a döndü, double-release olmadı.
- Wall/solo prefablarında collider, `Wall` tag'i ve obstacle component'i yok; obstacle/provider sayısı değişmedi.
- Final review: açık Critical/Important bulgu yok.
- Kullanıcı 2026-07-26'da cyan perde hizası, yıkım/re-pair ve solo halka görsel turunu onayladı.
- `SampleScene.unity` Faz 7 değişikliklerine alınmadı.

---


## Faz 6 — Yıldız Özel Mekanikleri (geçmiş ledger)
Plan: docs/superpowers/plans/2026-07-20-fusion-06-yildiz-mekanikleri.md
Branch: tower-combination
BASE (uygulama öncesi HEAD): aae453e

> Faz 5 ledger'ı git geçmişinde `790d300..f36fdbb` aralığındadır.
> `650633f Update SampleScene.unity` kullanıcıya ait ayrı sahne commit'idir; Faz 6 görev kanıtına dahil değildir.

## Görevler

- [x] Task 1: SlowTable kaynak kanalları + oyuncu aurasını tek slow yazıcısına bağlama — commit `b9bc465`; RED/GREEN; 74/74
- [x] Task 2: Saf DotTable + 19 EditMode testi — commit `fb5799c`; RED/GREEN; 93/93
- [x] Task 3: EnemyDotSystem + GPU spawn/despawn/tick kancaları — commit `fec93df`; sayaç temizliği; 93/93
- [x] Task 4: Veri-güdümlü Semrük/Asena/Hüma/Kök Böri efektleri + Tulpar statları — commit `c97e71c`; split matrisi `1.00/0.75/0.60/0.60`; 93/93
- [x] Task 5: ITowerIdentityModifier katkı kaydı + Bozkurt frenzy — commit `aa763ec`; canlı çarpan birleşimi ve bağımsız modifier removal; 93/93
- [x] Task 6: Kam ritual buff — commit `1f49b6a`; `Ritual_Wave` `1.4/0.7692`, stack recalculation sonrası korunuyor; 93/93
- [x] Task 7: Tengri zincir yıldırım tipi + pooled VFX auto-return — commit `1eff795`; tower/player attack ayrımı ve upgrade istisnası; 93/93
- [x] Task 8: Tengri attack asset tip göçü + GUID/referans bütünlüğü — commit `e9b2f95`; 10/10 yıldız attack referansı geçerli; 93/93
- [x] Task 9: Yıldız smoke matrisi + soak + roadmap kapanışı — kapanış commit'i; 93/93

## Faz 6 doğrulama kanıtı

- Derleme: `read_console` error/missing-script/missing-reference sayısı 0.
- EditMode: **93/93 PASS**.
- Yıldız smoke: Semrük ikinci hedef HP azaldı; Asena DoT/slow `1/1`; Hüma öldüren vuruş mana `+6`; Kök Böri 3 hedef; Tulpar cooldown `0.55 < 1.40`, range `22 > 18`; Tengri 5'li kümede 4 hedef.
- Tengri upgrade matrisi: baseline/splash/pierce/multi-target kurban sayısı `4/4/4/4`; mana siphon zincir öldürmelerinde mana ödedi.
- 200 düşman soak: uygulama öncesi DoT/slow `200/200`; despawn sonrası `0/0`; manager başlangıç aktif sayısı `13 -> 13`.
- Tengri VFX soak: 20 periyot, aktif havuz sayısı `0 -> 0`, gözlenen peak 4.
- Task 4 split regresyonu: yıldız olmayan multi-target ek hedef katsayısı **0.75** olarak kaldı; yıldız varsayılanı sızmadı.
- Kimlik katkıları: Bozkurt ve Kam salt-okunur `ITowerIdentityModifier` yolunda; bir modifier'ın kaldırılması diğerinin katkısını silmiyor.

## Adversarial review izi

- Faz planı uygulamadan önce iki Codex adversarial review turundan geçti; toplam 1 Critical + 11 Important + 5 Minor plana işlendi (`84cbe19`, `aae453e`).
- Task 4-7 görev sonu review'ları Critical/Important bulgusuz kapandı.
- Task 8 review'ındaki tek Critical, planın staging örneğinde VFX prefabının atlanmasıydı; `ChainLighting.prefab` hedefli stage edilerek `e9b2f95` commit'ine alındı.
- Faz kapanışında açık Critical/Important yok.

## Açık Minor / bilinçli sınırlar

1. MCP playmode `Time.time` ilerletmediği için mermi uçuşu, frenzy'nin 3 saniyelik sönümü, DoT görsel tick ritmi ve zincir VFX görünümü deterministik impact/reflection yolu ile ölçüldü. Kullanıcı Faz 6 kapanışını onayladı; 10 maddelik gerçek zamanlı/görsel tur Faz 9 spot-check listesine devredildi ve yapılmış sayılmadı.
2. CPU `Enemy` yolu Asena DoT almaz; sahne spawner'ı GPU düşman ürettiği için kabul edildi.
3. GPU hedeflerde `TowerDamageCoordinator` aşırı-öldürme claim'i tutmaz; Faz 6 öncesi mevcut sınır.
4. Tengri splash/pierce/multi-target upgrade'lerini tasarım gereği tüketmez; mana siphon ve çarpanlar uygulanır (Omurga #23).
5. Ak Ana duvarı Faz 7, Ötüken Ana kubbesi Faz 8 kapsamındadır; Faz 6 bu iki yıldızın yalnız v0 attack referans bütünlüğünü korur.

## Kapanan review riskleri

- Oyuncu aurasının doğrudan GPU hız `SET` ederek kule slow'unu ezmesi kapandı.
- Zayıf ama sürekli aura kanalının güçlü kule slow'unun süresini sonsuza uzatması kaynak kanallarıyla kapandı.
- Yıldız `0.6` bonus hedef katsayısının yıldız olmayan multi-target `0.75` katsayısına sızması engellendi ve ölçüldü.
- Kimlik component'inin stack yeniden hesaplamasında canlı buff'ı kaybetmesi salt-okunur katkı kaydıyla kapandı.
- Tengri asset tip göçündeki GUID/meta kırılma riski commit içeriği üzerinden doğrulandı.
- Zincir VFX havuzdan çıkıp geri dönmeme riski `PooledVFXAutoReturn` ve 20 periyot soak ile kapandı.
