# Totem Stack Fusion — Master Roadmap (Çalışma Zinciri)

> **Kaynak gerçek**: `FUSION_DESIGN.md` (onaylı tasarım, 2026-07-14). Bu roadmap tasarımı **fazlara böler** ve oturumlar arası çalışma zincirini tanımlar.
> **Bu dosya canlıdır**: her faz bitiminde durum çizelgesi ve günlük güncellenir.

---

## Oturum Protokolü (her çalışma oturumunda izle)

1. Bu dosyayı oku → Durum Çizelgesi'nden sıradaki `[ ]` fazı bul.
2. Fazın plan dosyasının başındaki **Durum** etiketine bak:
   - `READY` → doğrudan uygula: `superpowers:subagent-driven-development` (önerilen) veya `superpowers:executing-plans`.
   - `TASLAK` → önce `superpowers:writing-plans` ile **güncel koda karşı** detaylandır (taslaktaki kapsam/interface sözleşmeleri bağlayıcıdır), `READY` işaretle, sonra uygula.
3. Doğrulama olmadan faz kapanmaz: derleme temiz (`read_console`), EditMode testleri geçiyor (`run_tests`), plandaki playmode senaryoları elle/UnityMCP ile doğrulandı (`superpowers:verification-before-completion`).
4. Bu dosyada fazı `[x]` işaretle, Durum Günlüğü'ne bir satır ekle, commit at.
5. Faz sırasında alınan **yeni mimari karar** varsa aşağıdaki "Omurga Kararları"na ekle — sonraki fazlar oradan okur.

Branch: tüm fazlar `tower-combination` branch'inde ilerler; faz bitişleri ayrı commit'ler.

---

## Durum Çizelgesi (progress)

| Faz | Plan dosyası | Durum | Bağımlılık | Bitti |
|-----|--------------|-------|------------|-------|
| 1. İçerik göçü (3 totem kadrosu) | `2026-07-20-fusion-01-icerik-gocu.md` | DONE | — | [x] |
| 2. Stack çekirdeği (kat ekleme + modifier + kayıt) | `2026-07-20-fusion-02-stack-cekirdegi.md` | DONE | Faz 1 | [x] |
| 3. Totem taban kimlikleri (slow sistemi + Umay aurası) | `2026-07-20-fusion-03-totem-kimlikleri.md` | DONE | Faz 2 | [x] |
| 4. Kimlik çözümleme + yıldız dönüşümü + retroaktif | `2026-07-20-fusion-04-yildiz-cozumleme.md` | DONE | Faz 2 (Faz 3 önerilir) | [x] |
| 5. Progression + kilit zinciri (14 düğüm) | `2026-07-20-fusion-05-progression.md` | DONE | Faz 4 | [x] |
| 6. Yıldız özel mekanikleri (Bozkurt, Asena, Tengri, Kök Böri, Hüma, Kam) | `2026-07-20-fusion-06-yildiz-mekanikleri.md` | DONE | Faz 4 (Kam/Asena için Faz 3) | [x] |
| 7. Ak Ana güç duvarı | `2026-07-20-fusion-07-akana-duvari.md` | DONE | Faz 4, 6 (DoT/slow altyapısı) | [x] |
| 8. Ötüken Ana kubbesi | `2026-07-20-fusion-08-otuken-kubbesi.md` | TASLAK | Faz 4 (obstacle/rota işleri bağımsız) | [ ] |
| 9. UI/UX cilası + balans passı | `2026-07-20-fusion-09-uiux-balans.md` | TASLAK | Tüm fazlar | [ ] |

Sıra önerisi: 1 → 2 → 3 → 4 → 5 → 6 → 7 → 8 → 9. (7 ve 8 birbirinden bağımsız, paralel yapılabilir.)

---

## Omurga Kararları (tüm fazları bağlayan sözleşmeler)

Kod taraması (2026-07-20) sonucunda sabitlenen mimari kararlar. Fazlar bunlara uymak zorunda; değiştirmek gerekirse önce burada güncelle.

1. **`Tower._data` HER ZAMAN taban totemdir, asla değişmez.** Yıldız dönüşümü `_data`'yı değiştirmez; efektif kimlik ayrı bir `EffectiveData` property'sidir (Faz 4). Bu sayede `TowerTypeUpgradeManager`'ın `Dictionary<TowerData,...>` + `tower.Data == type` mantığı OLDUĞU GİBİ çalışır ve tasarımın "tip upgrade'i taban totem anahtarıyla" kuralı (§4) bedavaya gelir.
2. **Stack tek mantıksal kuledir**: tek `Tower` instance, tek `GridCell`, tek `TowerInteractable`. Üst katmanlar `Tower` içinde `List<TowerData> _upperLayers` (yerleştirme sırasıyla; index 0 = 2. kat). Kimlik çözümlemesi multiset üzerinden yapılır, sıra yalnız kayıt/görsel içindir (§2).
3. **Saf mantık `Shaman.FusionCore` asmdef'ine gider** (`Assets/meuthings/Scripts/FusionCore/`): `ModifierMath` (Faz 2), `StackResolver` (Faz 4). String anahtar = TowerData asset adı (save key ile aynı). EditMode testleri `Shaman.FusionCore.Tests` asmdef'inde; UnityMCP `run_tests` ile koşulur. MonoBehaviour entegrasyonu Assembly-CSharp'ta kalır (Assembly-CSharp, custom asmdef'leri otomatik referanslar).
4. **Modifier cap'leri tüketim noktasında uygulanır** (birikimde değil): saldırı hızı cap'i cooldown çarpanı hesaplanırken, slow cap'i slow uygulanırken (taban slow + küp slow toplamına), mana indirimi cap'i maliyet hesaplanırken. `ResolvedModifiers` ham toplamları taşır.
5. **Stack çarpanları upgrade çarpanlarından AYRI tutulur**: `Tower`'daki mevcut `_damageMultiplier` vb. upgrade cache'ine dokunulmaz; stack için ayrı `StackDamageMultiplier/StackCooldownMultiplier/StackRangeMultiplier/StackManaCostMultiplier` property'leri eklenir ve `TowerAttackBehaviour.GetEffective*` her ikisini de çarpar. `ResetUpgradeState()` stack state'ini SIFIRLAMAZ.
6. **Kayıt formatı**: `TowerSaveData`'ya `List<string> layerDataNames` (yalnız üst katmanlar; taban `towerDataName`). Yükleme: taban kule kur → `AddLayer` ile katları ekle → efektif kimlik yeniden çözümlenir (Faz 4'ten itibaren otomatik, `RecalculateStack` içinde). Eski kayıtlarda `layerDataNames` null gelir → tek katlı yüklenir (geri uyumlu).
7. **Kat ekleme maliyeti** eklenen küpün `placementManaCost` × kat çarpanı; Umay mana indirimi BUNA UYGULANMAZ (§5, §11). Kat eklemek MaxHP/MaxMana'yı değiştirmez (v1 kararı — tasarımda kat çarpanı yalnız hasar için tanımlı; balans passında revize edilebilir).
8. **Balans placeholder'ları tek dosyada**: `FusionBalance` static class (Assembly-CSharp). Tüm placeholder sayılar (kat çarpanları, cap'ler FusionCore'da const, aura/slow değerleri SO alanlarında) Faz 9 balans passında buradan taranır.
9. **Görsel kural (§4)**: katman küpleri her zaman görünür (her `TowerData`'ya `stackSegmentPrefab`); yıldız kimliği yalnız saldırı seti + tepe VFX işaretidir, küp görünümünü kaplamaz.
10. **Retroaktif dönüşüm** `FusionUnlockManager.OnFusionUnlocked` → sahadaki tüm kulelerde `RecalculateStack()`; kimliği değişenlere VFX + "X uyandı!" bildirimi (§10).
11. **Eski ikili fusion sistemi tamamen emekli edilir**: `BuildingManager.PlaceTower`'ın swap+destroy dalı, `CanFuse`/`GetFusionResult`/`fusionRules` Faz 2'de silinir. `TowerFusionData` Faz 4'te `{taban, üst-multiset (2'ye kadar), sonuç}` şekline evrilir; `FusionUnlockManager` reçete kilidi + kat izni yöneticisi olur.
12. **Ötüken kubbesi obstacle'ı `AddObstacle` API'siyle EKLENEMEZ** — `EnemyObstacleProvider.RebuildObstacleList` her 0.5s'de `SetObstacles` ile tam listeyi ezer. Kubbe GO'suna collider + `Wall` tag'i verilerek provider'ın mevcut tarama yoluna entegre edilir (Faz 8).
13. **GPU düşman hedef tipleri**: mevcut `targetType` — 1=Player, 2=aktif Tower, 3=RitualNPC (`EnemyGPUManager.UpdateTargets`). Kubbe için 4=Dome eklenmesi compute shader + readback dispatch değişikliği demektir (Faz 8'in en riskli parçası).
14. **Slow tek merkezden yönetilir** (Faz 3): `EnemySlowSystem` (GPU) + `Enemy.ApplySlow` (CPU). Kural: yüzde = max(mevcut, yeni), bitiş = max(mevcut, now+süre) — en güçlü kazanır, vuruş süreyi yeniler (yığmaz). `EnemyGPUManager.SetSpeedMultiplier` SET semantiğidir, bu yüzden `SlowTable`'daki etkin değer tek doğruluk kaynağıdır; kuleler doğrudan `SetSpeedMultiplier` ÇAĞIRMAZ, hep `EnemySlowSystem.ApplySlow` üzerinden. `gpuIndex` free-list'ten geri dönüştüğü için `DespawnEnemy` içinde `EnemySlowSystem.OnEnemyDespawned` çağrısı ZORUNLUDUR (yeni düşman eski slow'u miras almasın). Slow yalnız DOĞRUDAN isabette uygulanır (splash/pierce hariç, v1). Saf defter mantığı `Shaman.FusionCore.SlowTable`, EditMode testli.
    **⚠️ Bilinen istisna (Faz 3 final review):** Bu "tek doğruluk kaynağı" invariant'ı şu an KULE SALDIRI slow'u için geçerli; `PassiveAoEAttackBehaviour` (oyuncu slow-aura'sı, `Combat/Attacks/PassiveAoE`, satır ~121/~162) GPU'ya DOĞRUDAN `SetSpeedMultiplier` yazıp SlowTable'ı baypas ediyor — slow yazımı `slowPercentage > 0`'a bağlı (`Resources/PlayerAttacks/Aura.asset` = 0.25, dağıtılmış → CANLI). Oyuncu aura'sı + totem-slow aynı düşmanda birbirini ezebilir (aura çıkışında `1f` yazımı aktif totem-slow'u SlowTable expiry'sine dek siler). **Faz 6 ÖNKOŞULU**: PassiveAoE'nin sürekli-aura GPU slow yolunu `EnemySlowSystem`'e birleştir (sürekli aurayı tick-başına kısa-süreli `ApplySlow` modeline çevir) — böylece SlowTable gerçekten tek yazıcı olur. Faz 6 (Asena DoT+slow) ve Faz 7 (Ak Ana ağır slow) bu birleşmeye güvenir.
15. **Aura deseni** (Faz 3): `TowerData.manaAuraRegenPerSecond/manaAuraRadius > 0` ise `Tower.Initialize` `TowerManaAura` ekler/enable eder, değilse disable. Aura kendine uygulanmaz (§5), verirken kaynak kulenin manasından harcamaz (v1), pasif/ölü kule aura vermez. Tam-sayı mana ekonomisi için accumulator + `Mathf.FloorToInt`. Yeni aura tipleri (Faz 6 Kam, Faz 8 Ötüken) bu deseni izler: TowerData alanı + ayrı MonoBehaviour + Initialize'de koşullu ekleme.
16. **Kimlik anahtarları ASCII ve stabildir; oyuncuya görünen ad lokalize edilebilir.** Resolver/save/catalog anahtarı `TowerData` ve `TowerFusionData` asset adıdır (`Semruk`, `KokBori`, `Recipe_Semruk`); `towerName` gibi display alanları `Semrük`, `Kök Böri` biçiminde kalabilir. Kod ve kayıt display metnine bağlanmaz.
17. **Yıldız kimliğinde baz HP/mana `EffectiveData`'dan gelir; dönüşüm bedava heal/refill vermez.** Kimlik değişiminde mevcut HP/mana yalnız yeni maksimuma clamp edilir. Stack yüksekliği hasar çarpanıdır; HP/mana kat çarpanı değildir. Upgrade cache'i korunur ve yeni attack behaviour'lara bir kez replay edilir.
18. **Catalog, ghost preview, canlı çözümleme ve retroaktif unlock aynı resolver yolunu kullanır.** `FusionUnlockManager` gerçek recipe kataloğunu bir kez `RecipeDef` listesine çevirir; `ResolveStack` hem açık hem tüm-reçeteler görünümü için tek doğruluk kaynağıdır. Unlock sahadaki aynı `Tower`/`GridCell` üzerinde `RecalculateStack` çağırır; nesne değişimi yapılmaz.
19. **Tüm progression kilitleri tek kaynakta: `Shaman.FusionCore.ProgressionState`** (Faz 5). Totem / kat izni / reçete kilidi **string anahtar** (asset adı) ile tutulur, asset referansı ile DEĞİL — Faz 4'ün `HashSet<TowerFusionData>` + isim-anahtarlı çözümleme ikiliği böyle kapandı. `FusionUnlockManager` yalnız köprüdür: TowerData/TowerFusionData'yı anahtara çevirir, save/load yapar, event yayar. Yeni bir kilit türü eklenecekse `ProgressionState`'e alan + `FusionUnlockSaveData`'ya alan + `LoadFrom` parametresi eklenir; MonoBehaviour tarafında İKİNCİ BİR KİLİT SETİ TUTULMAZ. Başlangıç totemi (Kartal) ctor'da verilir ve `Reset`/`LoadFrom` sonrası da hep açık kalır — bu yüzden skill tree'de Kartal düğümü yoktur (ağaç 14 düğüm).
20. **Süreli hasar tek merkezden yönetilir** (Faz 6): `EnemyDotSystem` + saf `DotTable`. Kanal başına en güçlü DPS kazanır, süre yenilenir ve aynı kanal yığılmaz; kule kendi DoT coroutine'ini tutmaz. GPU slot'u despawn olduğunda DoT kaydı aynı işlemde temizlenir.
21. **GPU düşman hızını yazan tek yer `EnemySlowSystem`'dir** (Faz 6 genişletmesi). Sürekli auralar kalıcı `SET`/elle `1f` reseti yapmaz; tick başına kısa süreli ve kaynak-kanallı slow uygular. Böylece oyuncu aurası güçlü kule slow'unun büyüklüğünü veya ömrünü devralamaz.
22. **Durumlu yıldız kimlikleri `Tower`'a yazmaz** (Faz 6): `ITowerIdentityModifier` olarak salt-okunur katkı sunar, `Tower` canlı katkıları çarpar. Bu sözleşme Bozkurt frenzy ve Kam ritual buff'ının birbirini ezmesini ve stack yeniden hesaplamasında kaybolmasını önler.
23. **Kule attack tipleri oyuncu `AttackFactoryRegistry`'sini kullanmaz** (Faz 6): `Tower.ConfigureAttackBehaviours` açık tip eşlemesiyle bağlar. Zincir yıldırım doğası gereği çok hedefli olduğundan splash/pierce/multi-target upgrade'lerini kasıtlı olarak tüketmez; mana siphon ve çarpan tabanlı upgrade'ler uygulanır.
24. **Ak Ana ağı anchor + static event registry'dir; yeni singleton veya sahne wiring'i yoktur** (Faz 7). `AkAnaWallAnchor` kimlik yaşam döngüsünü taşır; `AkAnaWallRegistry` yalnız register/unregister olaylarında karşılıklı-en-yakın çiftleri yeniden hesaplar. Duvar kalıcı gameplay entity'sidir, eşleşme değişirken önce inactive edilir.
25. **Ak Ana eşit-mesafe tie-break'i kalıcı `PlacementOrder`'dır** (Faz 7). Monoton `long` sıra `TowerSaveData` ile save/load edilir; eski kayıttaki `0` değer yükleme sırasında yeni sıra alır. `Time.time` veya instance sırası gameplay kararı değildir.
26. **Ak Ana alan slow'u ve düşman mermisi kalkanı ayrı kaynaklarda izlenir** (Faz 7). Sürekli duvar/solo etkisi `SlowChannel.AkAnaWall` kullanır; pooled `EnemyProjectile` aktif registry + swept segment testiyle yakalanır ve yalnız `DestroyByShield` üzerinden pool'a döner.

## Kod Taraması Bulguları (fazların dayandığı gerçekler)

- `BuildingManager.UpdateGhostPosition:374-385` dolu hücrede `CanFuse` ile ghost onayı; `PlaceTower:427-492` swap+destroy + upgrade transferi + `TrySwapTower` atomik takas. Kat ekleme bu iki noktayı değiştirir.
- `Tower.Initialize:181-203` upgrade reset + `ConfigureAttackBehaviours` (`_data.attacks` üzerinden, `TowerProjectileData` → `TowerProjectileAttack`); `TowerTypeUpgradeManager.ApplyTypeUpgradesToTower` burada çağrılıyor; `TowerInteractable` otomatik ekleniyor.
- `TowerAttackBehaviour.GetEffectiveDamage/Cooldown/ManaCost/Range:68-123` çarpan altyapısı hazır — stack çarpanları buraya eklenir.
- `SaveManager.LoadBuildingData:129-162` tek `Resources.Load<TowerData>` + `Instantiate` + `Initialize` + `LoadSaveData` varsayıyor.
- `MainSkillTree.asset` içinde 4 adet FusionUnlock düğümü eski `Fire_Fire_Magma`/`Fire_Ice_Water` asset'lerine bağlı — Faz 1'de temizlenir.
- `SkillTreeUI.HandleFusionUnlockNode:307-318` maliyet ödeyip `UnlockFusion` çağırıyor; `SkillTreeEditorWindow:476-479` fusionData alanını çiziyor — Faz 5'te yeni düğüm tipleri eklenir.
- `EnemyProjectile` oyuncuya doğru CPU'da hareket eden pooled mermi; Ak Ana kalkanı için spawn/return'de static aktif-liste tutulması yeterli (Faz 7).
- Test altyapısı YOK (gameplay kodu Assembly-CSharp'ta, asmdef'siz) — Faz 2 Task 1 kurar.
- `TowerData.stackLevel/isFusionResult/towerHeight` statik alanlar — runtime stack temsil edemez (§2); `towerHeight` segment yüksekliği olarak görselde kullanılır, diğer ikisi Faz 4'te gözden geçirilir.

---

## Balans Placeholder Kayıtları (Faz 9'da taranacak)

| Değer | Tasarım (§) | Kodda yaşayacağı yer |
|-------|-------------|----------------------|
| Kat hasar çarpanı ×1.2 / ×1.4 | §4 | `FusionBalance.HEIGHT2/3_DAMAGE_MULT` |
| Kat maliyet çarpanı ×1.5 / ×2 | §11 | `FusionBalance.HEIGHT2/3_COST_MULT` |
| Saldırı hızı cap +%60, slow cap %60, mana indirimi cap %30 | §5 | `ModifierMath.*_CAP` |
| Totem modifier'ları (Kartal +%25 menzil +%15 hasar; Kurt +%30 hız; Umay %25 slow 1.5sn, -%15 mana) | §6 | TowerData `upperModifier` alanları |
| Umay taban slow %15 / 1.5sn | §6 | `Umay_Nefes.asset` baseSlowOnHit/baseSlowDuration |
| Umay aura 2 mana/sn, yarıçap 6 | §6 | `Umay.asset` manaAuraRegenPerSecond/manaAuraRadius |
| Üç totem arketip statları (menzil 18/9/12, cd 1.4/0.28/0.7, hasar 28/6/12, DPS 20/21.4/17.1) | §6 | `Kartal_Ok`/`Kurt_Isirik`/`Umay_Nefes` |
| Totem HP/mana/yerleştirme (120-100-140 / 250 / 30-20-25) | §11 | `Resources/TowerData/*.asset` |
| Ak Ana kalkan kapasitesi 5, tam dolum süresi 4 sn | §7 | `AkAna.asset` + `AkAnaShieldState` |
| Kubbe HP, respawn Z sn | §8 | Faz 8 SO/sabitler |
| Yıldız baz statları (kat çarpanı hesaba katılmış) | §4 | 10 yıldız TowerData/attack SO |

## Bilinen Riskler

- **Pacing (tasarım kararı, §9)**: stackleme 3 taban açılmadan denenemiyor — playtest hafifletmesi: 2. Kat İzni önkoşulunu "2 taban"a düşürmek.
- **Save uyumluluğu**: Faz 1'deki asset yeniden adlandırması eski kayıtlardaki kule adlarını kırar (kule atlanır, warning). Geliştirme aşaması kabulü; gerekirse `SaveManager.DeleteSave`.
- **Compute shader değişikliği (Faz 8)**: kubbe hedef tipi GPU tarafına dokunur — CLAUDE.md gotcha 5a'daki komut-buffer desenine sadık kalınmalı.
- ~~**Kule arası slow birleşimi** tasarımda tanımsız~~ — ÇÖZÜLDÜ (Faz 3, Omurga #14): en güçlü slow kazanır + süre yenilenir; `SlowTable` tek doğruluk kaynağı.
- **MCP playmode zamanı dondurur** (Faz 3 keşfi): odaksız MCP-güdümlü playmode kare pompalamaz (`Time.time` ~0.02'de takılır), bu yüzden zamana bağlı emergent davranış (slow doğal decay, aura periyodik tick) playmode'da gözlemlenemez. Doğrulama stratejisi: zamana bağlı olmayan entegrasyon (ApplySlow sayaç, despawn temizliği, wiring, statlar) playmode'da; zaman-kapılı mantık EditMode testi + review ile. Faz 6/7/8'in zaman-bağlı mekanikleri (DoT, respawn) için de bu geçerli.

## Durum Günlüğü
- 2026-07-26 — **Faz 7 TAMAMLANDI** (uygulama commits `d7e76ff..40effaa`; kapanış commit'i bu girdiyi içerir; plan hazırlığı `735927d`). Karşılıklı-en-yakın Ak Ana eşleşmesi, save/load kalıcı `PlacementOrder`, olay-bazlı anchor/registry, duvar ve solo Burn+slow alanları ile 5 mermi/4 sn kalkan tamamlandı. Fresh EditMode **108/108 PASS**; 8 senaryolu olay matrisi ve retroaktif unlock/save-load geçti; 200 düşman soak sonrası DoT/slow sayaçları `0/0`, 100 mermi soak sonrası aktif projectile sayısı baseline'a döndü. Collider/Wall tag/obstacle değişimi yok. Kod review'unda açık Critical/Important bulgu kalmadı; cyan perde hizası, yıkım/re-pair ve solo halka kullanıcı tarafından görsel olarak onaylandı. SampleScene Faz 7 kapsamına alınmadı.

- 2026-07-23 — **Faz 7 planı READY**: Faz 6'nın güncel 93/93 tabanına karşı 7 göreve detaylandırıldı. Yeni singleton/sahne wiring'i yerine kimlikle enable edilen `AkAnaWallAnchor` + olay-bazlı static registry seçildi; karşılıklı-en-yakın eşleşme, XZ segment geometrisi ve kalkan state'i FusionCore'da testli olacak. Eşit mesafe için `Time.time` değil save/load kalıcı `PlacementOrder`; sürekli alan için ayrı `SlowChannel.AkAnaWall`; pooled `EnemyProjectile` için swept-segment shield yolu planlandı. SampleScene kapsam dışı ve kullanıcıya ait kalır. Uygulama henüz başlamadı.
- 2026-07-23 — **Faz 6 TAMAMLANDI** (uygulama commits `b9bc465..e9b2f95`; kapanış commit'i bu girdiyi içerir; BASE `aae453e`). Slow kaynakları `Tower`/`PlayerAura` kanallarına ayrıldı; `DotTable` + `EnemyDotSystem`, veri-güdümlü Semrük/Asena/Hüma/Kök Böri efektleri, Bozkurt frenzy, Kam ritual buff'ı ve ayrı Tengri zincir yıldırım tipi tamamlandı. EditMode **93/93 PASS**; yıldız smoke matrisi geçti; 200 düşman DoT/slow soak sonrası sayaçlar **0/0**; Tengri 20 periyot VFX soak sonunda aktif havuz sayısı başlangıçla aynı kaldı. Adversarial review'larda Critical/Important açık bulgu kalmadı. MCP'de donan `Time.time` nedeniyle gerçek zamanlı/görsel insan turu yapılmış sayılmadı; kullanıcı Faz 6 kapanışını onayladı ve bu spot-check Faz 9 görsel/balans turuna devredildi.
- 2026-07-23 — **Faz 5 TAMAMLANDI** (commits `790d300..` kapanış; başlangıç `42097d3`). Saf `ProgressionState` (17 EditMode testi, toplam **67/67 PASS**) kilit durumunun tek kaynağı oldu; `_debugUnlockAllRecipes`/`_debugAllowHeight2`/`_debugAllowHeight3` silindi ve reçete kilidi asset-referansından string anahtara indi (Faz 4 review Minor #4 ve #5 kapandı). `SkillNodeType`'a `TowerUnlock` + `StackPermission`, `FusionUnlockManager`'a totem/kat-izni API'si + `OnTotemUnlocked`/`OnStackPermissionUnlocked`, save şemasına 3 alan eklendi. Kilitli totem `StartBuilding` tek guard'ıyla reddediliyor; hotbar'da kilit görseli affordable'dan bağımsız bayrakta. `MainSkillTreeSeeder` ile **14 düğüm** kuruldu ve önkoşul zinciri §9 ile birebir doğrulandı (Kam istisnası dahil; 14/14 asset referansı geçerli). `_startingTotem = Kartal` sahnede atandı — Kartal başlangıçta açık olduğu için ağaçta düğümü yok. **Devreden:** 13 maddelik uçtan uca ilerleme turu insan spot-check bekliyor (MCP playmode'da `Time.time` donduğu için elle oynanmalı); düğüm maliyetleri placeholder, Faz 9 balans passında ayarlanacak.
- 2026-07-22 — **Faz 4 TAMAMLANDI** (commits `2d562ec..0906558` + kapanış commit'i; başlangıç `87c63c3`). `StackResolver` 27 satırlık data-driven tabloyla kuruldu; v2 recipe catalog/preview/retro unlock, 10 yıldız TowerData+attack+recipe içeriği, `Tower.EffectiveData`, duplicate-aware leftover modifier, attack rebuild/upgrade replay, crown + pooled uyanış feedback'i ve dormant ghost/panel akışı bağlandı. EditMode **50/50 PASS**. Playmode matrisi **8/8 PASS**: locked/dormant, retro Semruk, same>cross, cross fallback, full>subpair, upper-order, upgrade korunumu ve aynı Tower/GridCell/segment; save/load sessiz yeniden çözümleme de geçti. Eski `SpawnTower*`/`TrySwapTower`/`GetAppliedUpgrades` yardımcıları çağrısız oldukları kanıtlanarak silindi. **Devreden:** Faz 6-8 özel yıldız mekanikleri kasıtlı olarak yok; Faz 5 progression/kilit zinciri sıradaki TASLAK plandır.
- 2026-07-22 — **Faz 4 planı READY**: güncel Faz 3 koduna karşı 6 task'a detaylandırıldı. Saf `StackResolver` (27 tablo satırı + 8 edge-case), v2 recipe catalog/save sırası, GUID-korumalı 10 yıldız içerik göçü, `Tower.EffectiveData` + leftover modifier/attack rebuild, §10 crown/uyanış/dormant UX ve final entegrasyon/ölü-kod temizliği. Uygulama henüz başlamadı. Güncel sahne drift'i plana alındı: `BuildingManager.availableTowers` 5 entry'den exact `[Kartal,Kurt,Umay]`a geri indirilecek.
- 2026-07-20 — Kod taraması yapıldı, roadmap + 9 faz planı oluşturuldu (Faz 1-2 READY, 3-9 TASLAK). Henüz implementasyon yok.
- 2026-07-20 — **Faz 1 TAMAMLANDI** (subagent-driven; commits `73fde71..8977543`). TowerData → Kartal/Kurt/Umay (GUID korundu), hotbar 3 totem + fusionRules boş, MainSkillTree tamamen boşaltıldı (kullanıcı onaylı — 4 düğüm de emekli Fire/Magma/Water içeriğine bağlıydı, Faz 5 sıfırdan kurar). 3 task + final whole-phase review temiz; runtime doğrulandı (eski path'ler null, hotbar=[Kartal,Kurt,Umay], tree=0, playmode hatasız). **Açık işler (bloklamaz):** (a) interaktif fare yerleştirme + boş skill-tree paneli görünümü insan spot-check bekliyor; (b) tower prefab'ları hâlâ eski isimli (BasicTower/FireTower/IceTower + stray " 1" kopyaları) — GUID ile çözüldüğü için inert, prefab'a dokunan faz (Faz 2 segment prefab / Faz 9 polish) isim hijyeni yapsın.
- 2026-07-21 — **Faz 3 TAMAMLANDI** (subagent-driven; implementer = Codex CLI [Task 1-4 saf C#], Claude subagent [Task 5 asset]; commit+Unity-doğrulama controller; her task spec+quality review'ı temiz; commit'ler `cc2910a..1ef2f1c`). Slow altyapısı: `SlowTable` (FusionCore, 7 EditMode testi, toplam 15/15) → `EnemySlowSystem` (GPU köprüsü, `SetSpeedMultiplier` SET semantiği için tek doğruluk kaynağı, `DespawnEnemy`'de slot temizliği, `Update` başında Tick) → `TowerAttackData.baseSlowOnHit/Duration` + `GetEffectiveSlowOnHit/Duration` + GPU/CPU isabet kancaları (splash/pierce hariç). Umay aurası: `TowerManaAura` (1sn tick, accumulator, kendisi hariç, pasif/ölü vermez) + TowerData aura alanları + `Tower.Initialize` koşullu ekleme. Arketipler: `Kartal_Ok`/`Kurt_Isirik`/`Umay_Nefes` SO'ları + debug statlarının normalizasyonu (maxMana 1000000→250 vb.). Playmode doğrulandı (ApplySlow strongest-wins count=1, despawn sızıntı yok 2→1, aura wiring Umay=var/Kartal=yok, arketip DPS 20/21.4/17.1, 0 exception). **Codex tooling notu:** `[windows] sandbox = elevated`→`unelevated` (1312 oturum hatası fix); Codex `.git`'e yazamıyor (workspace-write ACL) → commit hep controller'da. **Açık işler (bloklamaz):** (a) slow görsel geri bildirimi (mavi tint/VFX) → Faz 9; (b) splash/pierce slow uygulamaz (v1); (c) yerleştirme maliyetleri 30/20/25 placeholder → Faz 9; (d) `GetAllTowers` aura tick'inde List alloc (1/sn) → Faz 9 gerekirse cache; (e) MCP playmode zaman-donması (bkz. Bilinen Riskler) — zaman-bağlı davranış EditMode+review ile kapsandı.
- 2026-07-20 — **Faz 2 TAMAMLANDI** (subagent-driven, 6 task + final whole-phase review; commits `08f9ae2..c04def4`). Kat ekleme akışı canlı: `Shaman.FusionCore` asmdef (ModifierMath, toplamsal+cap, EditMode 8/8) → TowerData upperModifier/stackSegmentPrefab → Tower stack state (AddLayer/StackHeight/4 çarpan, Omurga #5 ayrı) → attack efektif statlar → TowerStackVisual (küp segment, OnStackChanged) → BuildingManager kat-ekleme + GetLayerCost/CanAddLayerTo + FusionUnlockManager kat-izni stub + SaveManager AddLayer-restore. Eski ikili fusion (CanFuse/GetFusionResult/fusionRules) söküldü. Playmode doğrulandı (çarpan 1.20/0.769, maliyet 75/100, height-3 limit, save/load round-trip, segment GameObject oluşuyor). **Açık işler (bloklamaz):** (a) hotbar kat-maliyetini göstermiyor → Faz 9 (planlı); (b) ölü kod `GetAppliedUpgrades`/`TrySwapTower`/`SpawnTower`/`SpawnTowerWithUpgrades` → Faz 4 temizliği; (c) stale `fusionRules:` yalnız `_Recovery/0.unity` snapshot'ında (gerçek sahne temiz). **İnteraktif fare-yerleştirme + segment görsel hizası** hâlâ insan spot-check bekliyor.

## V2 (kapsam DIŞI — plana alma)

Erlik/Aybars/Alp Kara Aslan yıldızları, küp sökme/satış-iade, Ak Ana boss mermisi istisnaları, oyun içi fusion table görünümü, 4. totem. (`FUSION_DESIGN.md` son bölüm.)
