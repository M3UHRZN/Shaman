# Faz 9 — UI/UX Cilası + Balans Passı — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce `superpowers:writing-plans` ile güncel koda karşı detaylandırılır, `READY` işaretlenir.

**Hedef:** Zinciri oyunculuğa hazır hale getir: stack/kimlik bilgisinin okunurluğu, retroaktif dönüşüm UX'inin tamamlanması (FUSION_DESIGN §10 zorunlulukları), tüm placeholder balans değerlerinin tek geçişte gözden geçirilmesi, dokümantasyon güncellemesi ve tam regresyon.

**Önkoşul:** Faz 1-8 (kısmi erken çekilebilir maddeler işaretli).

## Kapsam

- IN: tooltip/prompt metinleri, uyanmamış yıldız göstergesinin tam hali (silüet ikon + "?"), dönüşüm bildirim/VFX/SFX cilası, hotbar son hali, `SkillTreeEditorWindow` alan cilası, balans passı, CLAUDE.md + DEVELOPER_GUIDE güncellemesi, tam regresyon checklist'i.
- OUT: v2 maddeleri (oyun içi fusion table görünümü, satış/söküm — FUSION_DESIGN son bölüm).

## Görevler (kaba)

- [ ] **Prompt/tooltip**: `TowerInteractable.PromptText` stack detayı — "Kartal ▸ +Kurt +Umay → Tulpar (+slow)" formatı; kat ekleme maliyeti ghost/hotbar'da görünür (`BuildingManager.GetLayerCost` zaten public — Faz 2)
- [ ] **Uyanmamış yıldız (§10 madde 1)**: ghost yerleştirmede ve tooltip'te silüet ikon + reçete adı gizli "?" — Faz 4'teki minimum gösterge görsel dile bağlanır
- [ ] **Dönüşüm geri bildirimi (§10 madde 2)**: VFX + ses + kısa bildirim ("Semrük uyandı!") — Faz 4 iskeletinin ses/animasyon cilası
- [ ] **Hotbar**: kilit/açık durum ikonları, kat izni rozetleri (Faz 5 state'lerinden)
- [ ] **Editor tooling**: `SkillTreeEditorWindow`'da TowerUnlock/StackPermission renk + alan düzeni; reçete asset'leri için doğrulama (baseTotem boş, resultTower boş vb. uyarıları)
- [ ] **Balans passı**: roadmap'teki "Balans Placeholder Kayıtları" tablosundaki HER satır playtest edilip karara bağlanır (`FusionBalance`, `ModifierMath` cap'leri, totem `upperModifier`'ları, aura/slow, kalkan X/Y, kubbe HP/Z, yıldız baz statları — §4: yıldız statları kat çarpanı hesaba katılarak)
- [ ] **Doküman güncellemesi**: CLAUDE.md (yeni singleton'lar + event'ler + gotcha'lar: stack tek kule kuralı, `EffectiveData`, obstacle-tag kuralı, slow/DoT sistemleri), DEVELOPER_GUIDE §20'ye fusion bölümü, FUSION_DESIGN'a "implementasyon tamam" durum notu
- [ ] **Tam regresyon checklist'i**: sıfır kayıt → tam progression → 30 kimlikten örneklem (her çözümleme türünden en az 1: tam yıldız, aynı-totem alt-çift, çapraz alt-çift, saf türetilmiş, artık-modifier'lı), save/load turu, Ritual dalgası performans duman testi (8192 düşman senaryosunda slow/DoT tablo boyutları)

## Kabul Kriterleri

1. §10'un iki ZORUNLU eşlikçisi eksiksiz (önizleme + dönüşüm geri bildirimi).
2. Oyuncu hiçbir stack'in ne olduğunu koddan/dokümandan bakmadan anlayabiliyor (tooltip yeterliliği).
3. Placeholder tablosunda "karar verilmedi" satır kalmıyor (değer aynı kalsa bile "playtest edildi" işareti).
4. CLAUDE.md gelecek oturumlar için yeni sistemleri doğru anlatıyor.

## Notlar

- Bu faz boyunca bulunan balans dışı BUG'lar bu faza sıkıştırılmaz — ilgili faz planına regresyon maddesi olarak işlenir ve ayrı ele alınır.
- UI görsel dili için `unity-ui-artist` / `frontend-design` skill'leri detaylandırmada değerlendirilebilir.
