# FUSION_DESIGN.md — Totem Stack Fusion Tasarımı

> **Durum**: Tasarım onaylandı (2026-07-14). Bu doküman kaynak gerçektir (source of truth) — kod implementasyonu ayrı bir çalışmada, bu dokümana referansla yapılacak.
> **Kapsam**: Yalnızca game design. Balans sayıları **placeholder** olarak işaretlidir; playtest ile ayarlanır.

---

## Vizyon

Mevcut ikili fusion (2 kule birleşir → ikisi de yok olur → yeni kule doğar) yerini **üst üste binen küpler** sistemine bırakıyor: kuleler 3 kata kadar fiziksel olarak yükselen **totem stackleri**. Kimlik **temel köke (taban küpe)** bağlıdır; tema **Orta Asya Türk/Moğol mitolojisi**.

**Alınan temel kararlar:**

1. **Hibrit model** — taban kimliği belirler, üst küpler modifier ekler, seçili dizilimler el yapımı "yıldız kule"
2. **Akış** — mevcut yerleştirme akışı korunur: inşa modunda dolu hücreye küp yerleştir = kat ekle
3. **Kadro** — 3 totem küpü: **Kartal, Kurt, Umay**; eski Water/Magma konsepti yıldız reçetelere devrolur
4. **Kilit zinciri** — taban totemler tek tek → hepsi açılınca 2. Kat İzni → 2-kat yıldızları → 3. Kat İzni → 3-kat yıldızları (mevcut tower upgrade / skill tree altyapısı)

---

## 1. Çekirdek Kural ve Matematik

**Kule = 3 kata kadar küp stack'i.** Sıra kuralı:

- **Taban pozisyonu anlamlıdır** — kimliği taban belirler: Kartal-taban+Kurt ≠ Kurt-taban+Kartal
- **Yalnızca üst iki küpün kendi arasındaki sırası önemsizdir** — 2. kata Kurt + 3. kata Umay = 2. kata Umay + 3. kata Kurt

| Kat | Formül (N=3) | Kimlik sayısı |
|-----|-------------|---------------|
| 1 kat | N | 3 |
| 2 kat | N × N | 9 |
| 3 kat | N × C(N+1,2) | 18 |
| **Toplam** | | **30** |

Karşılaştırma: tam permütasyon 39 (sıra karmaşası + içerik yükü), saf kombinasyon 19 (taban kimliği kaybolur). Yeni totem eklenirse N=4 → 60 kimlik (ölçeklenme bilinçli).

## 2. Veri Modeli (runtime kompozisyon)

`TowerData.stackLevel` / `towerHeight` asset üzerinde **statik** alanlardır — aynı Kartal asset'i sahada 1/2/3 katlı olabileceği için runtime stack durumunu **temsil edemezler**. Hazır çözüm değiller; en fazla yıldız asset'lerinde görsel ipucu olarak kalırlar.

Seçilen model: **taban verisi + runtime stack bileşimi + çözümlenmiş efektler** (30 ayrı sonuç asset'i DEĞİL):

- **13 TowerData asset**: 3 totem küpü + 10 yıldız. Türetilmiş 17 kimlik asset gerektirmez.
- **Runtime durum (kule instance'ında)**: katman listesi (yerleştirme sırasıyla küp tipleri — kayıt/görsel için sıra saklanır, kimlik çözümlemesi multiset üzerinden) + çözümlenmiş **efektif kimlik** (taban VEYA yıldız TowerData referansı) + **artık modifier listesi** + kat çarpanı.
- **Kayıt formatı**: katman listesi serileştirilir; efektif kimlik yükleme sırasında **yeniden çözümlenir** (kilit durumu değişmiş olabilir — retroaktif kuralla tutarlı).

## 3. Kimlik Çözümleme Algoritması

Girdi: taban + üst multiset + **açık reçeteler kümesi**. Adımlar:

1. **Kilitli adaylar filtrelenir** — kilitli yıldızlar aday havuzuna hiç girmez
2. Kalan adaylar öncelik sırasıyla değerlendirilir:
   - a. **Tam yıldız eşleşmesi** — stack reçeteye birebir uyuyor
   - b. **Alt-çift yıldızı + artık küp modifier'ı** — iki alt-çift de açık yıldızsa: **aynı-totem > çapraz** önceliği
   - c. **Saf türetilmiş** — taban arketipi + tüm üst modifier'lar
3. Reçete sonradan açılınca sahadaki stackler **yeniden çözümlenir** (retroaktif yükselme, bkz. §10)

Örnek: Kartal+{Kartal,Kurt} — Semrük kilitli, Tulpar açık → **Tulpar + Kartal modifier'ı**. İkisi de kilitli → saf türetilmiş. İkisi de açık → Semrük (aynı-totem) + Kurt modifier'ı.

## 4. Yıldız Stat Mirası

- Yıldız = **tam kimlik değişimi**: kendi saldırı seti ve baz statlarıyla gelir (kendi TowerData'sı). Reçetede **kullanılan** küplerin modifier'ları yıldızın içine **pişirilmiştir** — ayrıca uygulanmaz.
- Yalnızca reçetede **kullanılmayan (artık) küpün** modifier'ı yıldızın üstüne eklenir (3-kat tablodaki "Semrük + saldırı hızı" satırlarının anlamı budur).
- **Kat çarpanı evrenseldir**: kimlikten bağımsız, stack yüksekliğine göre uygulanır (2 kat ×1.2, 3 kat ×1.4 hasar — placeholder). Yıldız baz statları bu çarpan hesaba katılarak ayarlanır.
- **Görsel kural**: yıldız asset'i yalnızca **saldırı/VFX kimliğidir** — sahnedeki katman görünümü her zaman runtime katman listesinden gelir (üç totem küpü görünür kalır); yıldız kendini VFX/tepe işaretiyle (aura, alev, totem başlığı) belli eder. Yıldız prefabı küp görünümünü değiştirmez/kaplamaz.
- **Tip upgrade kapsamı**: tabanı X totemi olan **her form** — türetilmiş VE yıldız (Semrük, Tulpar dahil) — X tip upgrade'lerini alır; upgrade yıldızın baz statlarına da uygulanır.
- Per-instance kule upgrade'leri (TowerUpgradeManager) kat ekleme ve yıldız dönüşümünde **korunur** (mevcut fusion'daki upgrade transferi davranışı sürer).

## 5. Modifier Matematiği

- **Birleşim toplamsal**: aynı stat'a gelen yüzdeler toplanır, tek çarpan uygulanır — `final = baz × (1 + Σbonus)`. 2× Kartal küpü = +%30 hasar, +%50 menzil.
- **Cap'ler** (placeholder): saldırı hızı bonusu ≤ +%60, slow ≤ %60, mana indirimi ≤ %30.
- **Slow birleşimi**: kaynaklar toplanır (Umay taban %15 + Umay küp %25 = %40), cap %60; yeni vuruş **süreyi yeniler**, yığılmaz.
- **Umay mana indirimi kapsamı**: yalnızca kulenin **saldırı mana maliyetlerine** uygulanır. Yerleştirme/kat ekleme maliyetine **uygulanmaz** — Umay tabanlı stack kendi büyümesini ucuzlatamaz.
- **Umay aurası**: mana rejeni yalnızca **diğer** kulelere; kendine uygulanmaz (kendi kendini besleme döngüsü kapalı).

## 6. Totem Kimlikleri

| Totem | Taban arketipi | Üst küp modifier'ı |
|-------|---------------|--------------------|
| **Kartal** | *Gök Avcısı* — uzun menzil, yüksek tek-hedef hasar, yavaş atış | +%25 menzil, +%15 hasar |
| **Kurt** | *Sürek Avı* — kısa/orta menzil, çok hızlı atış, düşük hasar | +%30 saldırı hızı |
| **Umay** | *Ana Koruyucu* — orta menzil/hasar; vuruşta %15 slow + yakın kulelere mana rejeni aurası | vuruşta %25 slow (1.5sn), saldırı mana maliyeti -%15 |

Üst küp hangi tabanda olursa olsun aynı modifier'ı verir (tekdüze kural). Tüm sayılar **balans placeholder'ı**.

## 7. Fusion Table — 2 Kat (9 slot: 6 yıldız + 3 türetilmiş)

| # | Taban + Üst | Sonuç | Kimlik |
|---|------------|-------|--------|
| 1 | Kartal + Kartal | ⭐ **Semrük** | Alev kuşu — vuruşlar küçük AoE patlama |
| 2 | Kartal + Kurt | ⭐ **Tulpar** | Kanatlı at — yüksek hız VE menzil |
| 3 | Kartal + Umay | türetilmiş | Kartal arketipi + slow/mana modifier'ı |
| 4 | Kurt + Kartal | türetilmiş | Kurt arketipi + menzil/hasar modifier'ı |
| 5 | Kurt + Kurt | ⭐ **Bozkurt** | Çılgınlık — her vuruş saldırı hızını kısa süre yığar |
| 6 | Kurt + Umay | ⭐ **Asena** | Kurt ana — vuruşlar kanatır (DoT) + yavaşlatır |
| 7 | Umay + Kartal | ⭐ **Hüma** | Kut kuşu — öldüren vuruşta mana iadesi |
| 8 | Umay + Kurt | türetilmiş | Umay arketipi + saldırı hızı modifier'ı |
| 9 | Umay + Umay | ⭐ **Ak Ana** | **Güç duvarı** — iki Ak Ana arasında içinden geçilebilen enerji perdesi: geçen düşman ağır yanma DoT + ağır slow yer; düşman mermilerini sınırlı kalkan enerjisiyle yok eder. Fiziksel yol kapatma DEĞİL — koridor cezalandırma. Kurallar aşağıda |

Çapraz çiftlerin bir yönü yıldız, ters yönü türetilmiş — taban-kök asimetrisini oyuncuya öğreten yapı.

### Ak Ana duvar kuralları (kesin)

- **Eşleşme karşılıklıdır**: A↔B duvarı yalnızca ikisi de birbirinin menzil içindeki en yakın Ak Ana'sı ise kurulur — tek yönlü yakınlık bağ kurmaz (A→B ama B→C ise bağ yok). Kule başına en fazla 1 duvar.
- **Tie-break**: eşit mesafede önce yerleştirilen kule kazanır (yerleştirme zamanı damgası — deterministik).
- **Hesaplama anları**: bağlar yalnızca Ak Ana yerleştirme/yıkım olaylarında yeniden hesaplanır — duvarlar frame-frame zıplamaz.
- **Yıkımda**: duvar anında kalkar; sağ kalan Ak Ana aynı olay içinde yeni karşılıklı eş arar.
- **Mermi kalkanı sınırlıdır**: duvarın kalkan enerjisi vardır (X mermi kapasitesi — placeholder); tükenince mermi yok etme Y sn devre dışı kalır (yanma+slow cezası işlemeye devam eder), sonra yeniden dolar. **Dost kule/oyuncu mermileri etkilenmez.** Boss/özel mermi istisnaları balans aşamasına (v2 notu).
- Tek/eşsiz kalan Ak Ana: çevresinde küçük halka ceza alanı (hafif yanma + slow).

## 8. Fusion Table — 3 Kat (18 slot: 4 yıldız + 11 yıldız-üstü + 3 saf türetilmiş)

| # | Taban + {Üstler} | Sonuç | Çözümleme |
|---|-----------------|-------|-----------|
| 1 | Kartal + {Kartal, Kartal} | ⭐ **Tengri** | Tam eşleşme — periyodik zincir yıldırım |
| 2 | Kartal + {Kartal, Kurt} | Semrük + saldırı hızı | Aynı-totem (Semrük) > çapraz (Tulpar) |
| 3 | Kartal + {Kartal, Umay} | Semrük + slow/mana | Alt-çift yıldızı |
| 4 | Kartal + {Kurt, Kurt} | Tulpar + saldırı hızı | Alt-çift yıldızı |
| 5 | Kartal + {Kurt, Umay} | Tulpar + slow/mana | Çapraz yıldız > türetilmiş çift |
| 6 | Kartal + {Umay, Umay} | Kartal + 2× Umay modifier | Saf türetilmiş |
| 7 | Kurt + {Kartal, Kartal} | Kurt + 2× Kartal modifier | Saf türetilmiş |
| 8 | Kurt + {Kartal, Kurt} | Bozkurt + menzil/hasar | Aynı-totem alt-çifti |
| 9 | Kurt + {Kartal, Umay} | Asena + menzil/hasar | Çapraz yıldız (Asena) |
| 10 | Kurt + {Kurt, Kurt} | ⭐ **Kök Böri** | Tam eşleşme — çok hedefli parçalama, en yüksek DPS |
| 11 | Kurt + {Kurt, Umay} | Bozkurt + slow/mana | Aynı-totem (Bozkurt) > çapraz (Asena) |
| 12 | Kurt + {Umay, Umay} | Asena + slow/mana | Alt-çift yıldızı |
| 13 | Umay + {Kartal, Kartal} | Hüma + menzil/hasar | Alt-çift yıldızı |
| 14 | Umay + {Kartal, Kurt} | ⭐ **Kam** | Tam eşleşme — Şaman: üç totemin karması, Ritual sırasında güçlenir |
| 15 | Umay + {Kartal, Umay} | Ak Ana + menzil/hasar | Aynı-totem (Ak Ana) > çapraz (Hüma) |
| 16 | Umay + {Kurt, Kurt} | Umay + 2× Kurt modifier | Saf türetilmiş |
| 17 | Umay + {Kurt, Umay} | Ak Ana + saldırı hızı | Aynı-totem alt-çifti |
| 18 | Umay + {Umay, Umay} | ⭐ **Ötüken Ana** | Tam eşleşme — **kutsal toprak + kubbe**: alan kontrolü ve yakın kule güçlendirme korunur; ek olarak çevresinde **yıkılabilir fiziksel kubbe bariyeri** (gerçek choke point). Ak Ana cezalandırır, Ötüken Ana yolu keser. Kurallar aşağıda |

Simetri: 3 saf-türetilmiş satır (#6, #7, #16) = 2-kat tablosundaki 3 türetilmiş yönün çiftlenmiş halleri.

### Ötüken Ana kubbe kuralları (v1 kesin karar — yıkılabilir kubbe + rota kontrolü + bekleme)

- Kubbe **yıkılabilirdir**: kendi HP'si vardır (placeholder); düşman saldırılarıyla kırılır.
- **Hedef önceliği**: rotası kubbeyle kapanan düşmanlar kubbeye saldırır — rota bulamayan düşman asla boş beklemez.
- **Geçerli rota kontrolü**: Ötüken dönüşümünü tamamlayacak 3. Umay küpü yerleştirilirken kubbe tüm düşman rotalarını kapatacaksa **yerleştirme reddedilir** (ghost geçersiz rengi) — soft-lock engeli.
- **Yıkım sonrası**: kubbe Z sn bekleme süresinin ardından yeniden doğar (placeholder). Kulenin kimliği (saldırı seti, aura, alan kontrolü) kubbe yokken de sürer.
- Kubbeye **saldıran/çarpan** düşman hafif yanma alır.

## 9. Progression

```
Kartal açık (başlangıç) → Kurt açılır → Umay açılır
        ↓ (3 taban da açılınca önkoşul sağlanır)
   [2. Kat İzni] → 2-kat stackleme serbest (türetilmiş) + 2-kat yıldız düğümleri (6)
        ↓ (2. Kat İzni önkoşul)
   [3. Kat İzni] → 3-kat stackleme + 3-kat yıldız düğümleri (4)
```

- **Üçlü yıldız önkoşulları (kesin)**: hat devamlılığı zorunlu — **Tengri düğümü Semrük'ü, Kök Böri Bozkurt'u, Ötüken Ana Ak Ana'yı gerektirir**. Tek istisna **Kam**: önkoşulsuz "gizli bilgi" reçetesi (yalnızca 3. Kat İzni gerekir) — Şaman temasına uygun keşif anı.
- v1 düğüm sayısı: 2 taban + 2 kat izni + 10 yıldız = **14 düğüm**.
- **Pacing riski (bilinçli tercih + risk notu)**: stackleme ancak 3 taban da açılınca deneniyor — çekirdek mekaniğin geç açılması tempoyu düşürebilir. Kasıtlı tasarım tercihi olarak işaretlenir; playtest hafifletme alternatifi: 2. Kat İzni önkoşulunu "2 taban açık"a düşürmek.

## 10. Retroaktif Dönüşüm — UX Gereksinimleri

Bilinçli özellik: kilitli yıldız açılınca sahadaki uyan stackler otomatik yükselir. Sürpriz etkisini yönetmek için ZORUNLU eşlikçiler:

1. **Önizleme**: ghost yerleştirmede ve kule tooltip'inde kilitli yıldız potansiyeli **"uyanmamış yıldız"** göstergesiyle görünür (silüet ikon + reçete adı gizli "?")
2. **Dönüşüm geri bildirimi**: belirgin VFX + ses + kısa bildirim ("Semrük uyandı!") — oyuncu neyin neden değiştiğini anlar

## 11. Ekonomi

- **Kat ekleme maliyeti**: eklenen küpün yerleştirme maliyeti × kat çarpanı (2. kat ×1.5, 3. kat ×2 — placeholder). Umay indirimi buna **uygulanmaz** (bkz. §5).
- **Stack geri alınamaz** (v1). Satış/yıkım sistemi bugün mevcut değil; eklenirse stack değeri = katların toplam yerleştirme maliyeti × iade oranı (%50 öneri) — v2 notu.
- **Yıldız dönüşümü ücretsizdir** (reçete düğümünün skill tree maliyeti zaten ödendi).

---

## Uygulama Öncesi Taranacak Alanlar

> Keşifte tespit edilen **başlıca kırılma noktaları** + uygulama öncesi tam tarama gerektiren dolaylı alanlar. Bu bir **keşif listesidir, kesin liste DEĞİLDİR** — implementasyon planı yazılırken tam tarama yapılmalı.
>
> Tasarım kararı etkiyi azaltır: **stack tek mantıksal kule kalır** (tek `Tower` instance, tek grid hücresi; efektif kimlik + modifier listesi runtime'da).

### Keşifle doğrulanmış kırılma noktaları

| # | Sistem | Dosya | Not |
|---|--------|-------|-----|
| 1 | Kayıt: `TowerSaveData.towerDataName` tek string | `Scripts/Building/TowerSaveData.cs`, `Utils/SaveManager.cs` | Katman listesi alanı gerekli; restore tek `Resources.Load`+`Instantiate` varsayıyor; efektif kimlik yüklemede yeniden çözümlenmeli |
| 2 | Tip upgrade: `Dictionary<TowerData,...>` + `tower.Data == type` | `Scripts/Building/TowerTypeUpgradeManager.cs` | Tasarım kararı: tip upgrade'leri **taban totem** anahtarıyla çalışır |
| 3 | Saldırı hattı: tek `_data.attacks` | `Scripts/Building/Tower.cs` (ConfigureAttackBehaviours) | Efektif kimliğin seti + modifier çarpanları; `GetEffective*` altyapısı çarpan destekli |
| 4 | Reçete verisi: ikili `TowerFusionData` + `Matches(a,b)` | `Scripts/Building/TowerFusionData.cs`, `Resources/FusionData/` | `{taban, üst-multiset, sonuç}` şekline evrilir |
| 5 | Tetikleme: `BuildingManager.PlaceTower` dolu-hücre dalı | `Scripts/Building/BuildingManager.cs` | "Swap+destroy" → "kat ekle"; `GridCell.tower` tek-slot değişmez |
| 6 | Kilit: `FusionUnlockManager` + `SkillNodeType.FusionUnlock` | `FusionUnlockManager.cs`, `TowerSkillTreeData.cs`, `UI/SkillTreeUI.cs` | Kat izni + yıldız düğümleri; ölü `OnFusionUnlocked` retroaktif için dirilir |

### Uygulama öncesi taranacak dolaylı alanlar

- **Görsel/prefab**: katman mesh'lerinin fiziksel stacklenmesi; **obje havuzu anahtarı = prefab.name** bağları; ghost material akışı
- **Yeni mekanikler**: Ak Ana **duvar** (kule-kule karşılıklı eşleşme kavramı yeni — yerleştirme/yıkım olaylarına bağlanır; düşman mermisi yok etme = `EnemyProjectile` etkileşimi) ve Ötüken Ana **kubbe** (GPU düşman obstacle sistemi — `EnemyObstacleProvider`/`AddObstacle` API'si aday; **geçerli rota kontrolü** yerleştirme doğrulamasına yeni bir adım ekler; kubbe HP'si = düşmanların kubbeyi hedefleyebilmesi, GPU düşman hedefleme sistemine yeni hedef tipi demek)
- **UI dolaylıları**: `TowerHotbarUI` (3 toteme iner), seçim paneli, tooltip/prompt metinleri (`TowerInteractable.PromptText`), skill tree editörü (`SkillTreeEditorWindow` FusionUnlock renk/alanları)
- **Hedefleme/kayıt**: `SpatialGrid` kule kayıtları, `TowerDamageCoordinator`, `TowerUpgradeManager` raycast seçimi
- **İçerik göçü**: `Resources/TowerData/` 5 asset (Basic/Fire/Ice → Kartal/Kurt/Umay yeniden temalanır; Water/Magma yıldıza devrolur veya emekli edilir), `Resources/FusionData/` 2 asset yeniden yazılır
- **Mana ekonomisi etkileşimi**: Umay aurası + Hüma mana iadesi, kule mana tamsayı kurallarıyla (`AddMana` floor / `TryUseMana` ceil) etkileşir

---

## V2 Adayları (toplu)

- Yeni yıldızlar: **Erlik, Aybars, Alp Kara Aslan**
- Küp sökme / stack geri alma + satış-iade sistemi (%50 iade önerisi)
- Ak Ana duvarına boss/özel mermi istisnaları
- Oyun içi fusion table görünümü (E menüsünde stack detayı + olası füzyon önizlemesi)
- 4. totem eklenmesi (→ 60 kimlik; tablo yapısı hazır)
