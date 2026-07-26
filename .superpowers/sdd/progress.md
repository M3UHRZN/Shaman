# Fusion SDD progress ledger

## Faz 9 — Dilim 1b: Editor Content Validation

Branch: tower-combination | Commit: `a6de273` | BASE: `873e28a`

- [x] Saf `FusionContentValidator` (RecipeInput/SkillNodeInput DTO) + 10 EditMode testi — reçete boş-alan/sıra/çakışma, node boş-id/duplike/hedefsiz/dangling-self önkoşul.
- [x] `FusionContentValidatorMenu` — `Shaman/Fusion/Doğrula (Reçete + Skill Tree)` menü komutu; AssetDatabase'den tüm `TowerFusionData` + `TowerSkillTreeData` yükler, saf validator'ı çağırır, console'a yazar.
- **Doğrulama:** EditMode **150/150 PASS**; gerçek içerikte (10 reçete + 1 skill tree) **0 yapısal sorun** — araç çalışıyor, içerik temiz.
- **Kapsam notu:** `SkillTreeEditorWindow` TowerUnlock/StackPermission renkleri zaten mevcuttu (COLOR_TOWER_UNLOCK/COLOR_STACK_PERMISSION); layout cilası estetik → Dilim 2. Bu dilim yalnız yapısal validation.

---

## Faz 9 — Dilim 1: Mekanik Okunurluk

Plan: docs/superpowers/plans/2026-07-26-fusion-09a-okunurluk.md
Branch: tower-combination
Plan hazırlığı: `b6b1d37`
BASE (uygulama öncesi HEAD): `ad63507`

### Görevler

- [x] Task 1: Saf `FusionTooltip` builder + 8 EditMode testi — `53b661f`; 140/140 PASS
- [x] Task 2: `TowerInteractable.PromptText` zengin stack zinciri — `d70c394`; playmode doğrulandı; 140/140
- [x] Task 3: CLAUDE.md + DEVELOPER_GUIDE §20.13 fusion dokümantasyonu — `d9e126b`
- [x] Task 4: Okunurluk regresyonu + dilim kapanışı — kapanış commit'i; 140/140

### Doğrulama kanıtı

- Fresh Unity zinciri: 0 compile error, EditMode **140/140 PASS** (132 taban + 8 yeni).
- `FusionTooltip` builder: taban-only, taban+kup (oksuz), tam yıldız (sonuç açık), uyanmamış yıldız (`?`), boş taban/kup, modifier suffix (sıfır / çoklu / mana indirimi) — 8 test.
- Playmode wiring: Kartal+Kurt stack, mana %50 → prompt `Kartal ▸ +Kurt → ? (+hız)`. **Uyanmamış yıldız reçete adını SIZDIRMADI** (kritik §10 kuralı). Aktif-yıldız (sonuç adı görünür) ve kupsuz-taban yolları builder unit testleriyle tam kapsandı; wiring `resultName` yalnız `!hidden && IsStar` iken besliyor.
- Per-frame GC yok: `PromptText` scratch list'lerle çalışıyor.

### Faz 9 dilim yapısı (kullanıcı kararı 2026-07-26)

- **Dilim 1 (bu):** mekanik okunurluk — tooltip + docs. TAMAMLANDI.
- **Dilim 1b:** editor reçete/skill asset validation (boş `baseTotem`/`resultTower`, dangling ref uyarıları). Mekanik ama `TowerFusionData`/skill asset şemasının kendi keşfini ister → ertelendi.
- **Dilim 2:** dönüşüm VFX/SFX cilası, ghost kat maliyeti, hotbar padlock + kat-izni rozetleri, uyanmamış yıldız silüet ikonu. Estetik → `unity-ui-artist`/`frontend-design`, kullanıcı gözüyle.
- **Dilim 3:** balans passı (roadmap placeholder tablosu). Kullanıcı sürücü; `OtukenAna.asset` radius 10 + `OtukenDome.mat` mavi ile başladı (commit'siz WIP).

### Açık minor / bilinçli sınırlar

1. Aktif-yıldız ve kupsuz-taban prompt yolları playmode'da ayrıca kurulmadı (builder unit testleri + net wiring mantığı kapsıyor); yalnız kritik reçete-sızdırma yolu canlı doğrulandı.
2. Editor validation, görsel cila ve balans bilinçli olarak ayrı dilimlere bırakıldı.

---

## Faz 8 — Ötüken Ana Kubbesi

Plan: docs/superpowers/plans/2026-07-20-fusion-08-otuken-kubbesi.md
Branch: tower-combination
Plan hazırlığı: `0f4a531`
BASE (uygulama öncesi HEAD): `ca6406c`

### Faz 8 review düzeltmesi — görsel yüzey

- [x] Temas filtresi 3B mesafeden XZ düzlemine taşındı; yüksek `groundYOffset` değerleri artık kuşatmayı kaçırmıyor — `45da639`; 6 sınır vakası eklendi.
- [x] `Wall`-tag'li kubbe için yumuşak kaçınmadan ayrı `HardSphere` compute geçişi eklendi; düşman kubbenin görünür yüzeyine tam projekte ediliyor — `f4b2025`; gerçek compute shader ile 3 test.
- [x] Prefab görseli ayrı `Visual` child'ına alındı; görsel ve trigger collider unit yarıçapı ikisi de `1`, runtime ölçeğinde ikisi de `4`; prefab bütünlük testi eklendi — kapanış commit'i.
- Fresh Unity doğrulaması: 0 C# compile error, EditMode **132/132 PASS**.
- Canlı Play Mode: dışarıdan doğal hareket eden GPU düşman `XZ=4.000` yüzeyinde durdu (`Y=2.100`, mutlak yarıçap hatası `0.000`); düşman HP'si `10000→9643`, kubbe HP'si `300→228` düşerek yanma + kuşatma akışı doğrulandı.
- Yıkım entegrasyonu: kubbe `HP=0`, instance inactive; provider rebuild sonrası aynı merkezde `HardSphere` obstacle kalmadı.

### Görevler

- [x] Task 1: Saf `OtukenDomeState` + 8 EditMode testi — `f6c22fe` (kod bloğu); RED yerine doğrudan yazıldı, GREEN 122/122
- [x] Task 2: `TowerData` kubbe alanları + `OtukenAna.asset` v1 skaler değerleri — `f6c22fe` (kod) + MCP SerializedObject; 122/122
- [x] Task 3: Kubbe materyali + `Wall`-tag'li TRIGGER collider'lı prefab — MCP `execute_code`; prefab bütünlüğü doğrulandı
- [x] Task 4: `OtukenDome` component (CPU kuşatma + yanma + yıkım/respawn) + prefab ref ataması — `f6c22fe` (kod) + MCP ref; 122/122
- [x] Task 5: `Tower.ConfigureIdentityComponents` Ötüken dalı — `f6c22fe` (kod); playmode wiring doğrulandı
- [x] Task 6: Playmode doğrulama + roadmap/ledger kapanışı — kapanış commit'i; 122/122

### Faz 8 doğrulama kanıtı

- Fresh Unity zinciri: 0 compile error, EditMode **122/122 PASS** (114 taban + 8 yeni).
- Wiring (playmode, izole kule): `domeUp=True HP=300`, collider `isTrigger=True tag=Wall radius=1`, `lossyScale=4` → obstacle yarıçapı = `1×4 = 4` (çift-ölçekleme yok), child aktif.
- Obstacle entegrasyonu: `EnemyObstacleProvider.RebuildObstacleList` → `EnemyGPUManager._obstacles` içinde kubbe pozisyonunda r≈4 sphere (1 adet).
- Kuşatma: temas kabuğuna (r 4..5) 4 düşman → tek `ApplySiege` sonrası HP `300→292` (`delta=8 = 4×2`), `domeUp=True`.
- Yanma: aynı tick'te `EnemyDotSystem.ActiveDotCount 0→4` (her kabuk düşmanı Burn aldı).
- Yıkım: tekrarlı `ApplySiege` ile HP→0 (37 iterasyon), kubbe instance + `Wall` collider child `SetActive(false)` → obstacle listesinden düşer.
- Respawn/reset: `Configure` çağrısı kubbeyi tam HP ile ayağa kaldırdı, collider child tekrar aktif.
- Respawn zamanlaması MCP `Time.time`'ı dondurduğu için EditMode `Tick_RespawnSonrasi_TamHPileKalkar` testiyle kanıtlandı (Faz 3/6/7 stratejisi).

### Faz 8 keşif düzeltmeleri

- **`Wall` tag'i projede YOKTU.** `EnemyObstacleProvider._wallTag = "Wall"` tanımsız bir tag'e bakıyordu (kod `try/catch(UnityException)` ile sarılı → tag-tabanlı obstacle yolu ölüydü; AkAna kasıtlı olarak Wall tag kullanmaz). Faz 8'de tag eklendi (yalnız tag; `AddTag`'in yanlışlıkla açtığı `Wall` layer'ı `remove_layer` ile geri alındı → yalnız `+  - Wall` tag diff'i). Yalnız `Wall`-tag'li objeleri etkiler; şu an tek böyle obje kubbe → regresyon yok.
- Plan "prefab Task 3 → ref Task 4" sırasını öngördü; MCP bir süre kopuk olduğu için kod önce `f6c22fe`'de yazıldı, Unity-tarafı (prefab/materyal/ref/tag/playmode) MCP dönünce yapıldı.

### Açık minor / bilinçli sınırlar

1. Rota-geçerlilik / soft-lock / lane-koridor / sabit-hedef **kapsam dışı** (kullanıcı kararı 2026-07-26): açık-arena rastgele spawn haritasında kubbe yerel baloncuktur.
2. CPU `Enemy` yolu pratikte erişilmez (spawner GPU-only); tamlık için kuşatma/yanma CPU dalı yine de yazıldı.
3. `HardSphere` kubbe ayaktayken içeride doğan/teleport olan GPU düşmanları da en yakın XZ yüzeyine iter; kubbe yıkılınca sınır aynı provider rebuild'inde kalkar.
4. Doğal GPU hareketi ve gerçek zamanlı DoT/kuşatma tick'i Play Mode'da doğrulandı; 8 saniyelik respawn zamanlaması EditMode state testiyle kapsanıyor. Sanatsal görsel onay Faz 9 spot-check listesinde kalır.
5. Balans değerleri (HP 300, kuşatma 2/düşman, respawn 8 sn, yanma 6/0.75) placeholder — Faz 9 tune eder.

---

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
