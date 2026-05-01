# Shaman — Cila v1 Tasarım Spec'i

**Tarih:** 2026-04-28
**Bağlam:** Gameloop "sıkıcı" tanısı — A (FreeRoam boş) + C (geçişler düz) + G (kısa hedef yok). Çekirdek fantezi: build crafting + aksiyon kaosu. Yön: faz duvarını yıkıp sürekli akışa, sinerji odaklı.
**Bu spec:** Curated content paketi — 4 kule, 3 player attack tier seti, 6 kule upgrade'i, 5 hidden synergy, 6 run unlock, 2 sigil. Hepsi birbirini besler.
**Havuz referansı:** [`2026-04-28-cila-content-brainstorm.md`](./2026-04-28-cila-content-brainstorm.md)

---

## 1. Hedefler & Sınırlar

### Çözmek istediğimiz
- **Build crafting:** Oyuncu farklı kule + saldırı kombinasyonlarıyla "aha bu deli güçlüymüş" anları yaşamalı
- **Discovery:** Her run bir şey öğretmeli; tüm sinerjiler tooltip'te yazmamalı
- **Aksiyon yoğunluğu:** Yeni kuleler + upgrade'ler ekrandaki olay sayısını çoğaltmalı (zincir, küme, patlama)

### Kapsam dışı (bu spec yapmıyor)
- Faz mantığını (FreeRoam ↔ Ritual) tamamen yıkma — bu sonraki bir gameloop spec'i
- Yeni player attack arketipi yaratma (Beast Call hariç) — sadece mevcut attack'lara tier ekleme
- UI overhaul — mevcut TowerUpgrade UI + skill tree UI kullanılacak

### Başarı kriteri
- Oyuncu en az 3 farklı **kimliği olan** build kurabiliyor (örn. "burn meta", "chain meta", "cluster meta")
- En az 2 hidden synergy oyuncu tarafından kazara keşfediliyor (run 3-5 civarı)
- 6 run unlock 20 run'lık bir progression yarattı

---

## 2. Yeni Kuleler (4)

Her kule mevcut `TowerData` SO yapısına uyar. Yeni `TowerAttackBehaviour` subclass'ı veya parametre değişikliği gerektiren her durum aşağıda işaretlendi.

### 2.1 Storm Caller — Lightning Chain DPS

**Element/Rol:** Lightning / DPS-Chain
**Tier:** Mid (early-mid'da unlock olabilir Skill Tree node ile — bkz. §6)

**Mekanik:**
- Statik şarj biriktirir (pasif, görsel: artan elektrik partikülleri)
- Eşik dolduğunda en yakın düşmana yıldırım atar; **6 hedefe sıçrar**, her sıçramada hasar -%15
- "İletken" tag'li düşmanlar (ıslak — bkz. §5 sinerji 2/3) sıçrama sayacını sıfırlar

**Implementation notu:**
- Yeni `TowerAttackBehaviour`: `TowerChainLightningAttack`. Mevcut `Building/Attacks/` altında bir varyantı varsa (Tower'da Chain Lightning UPGRADE'ı var, yeni kule değil — kontrol et) extend et.
- "İletken" tag'i: GPU enemy'lerde geçici tag → `EnemyCommand` üzerinden yazılır (mevcut pattern, bkz. CLAUDE.md §5a). Yeni `EnemyCommand` tipi: `SetWetTag(durationSeconds)`.
- Mevcut Water Tower **otomatik olarak** "ıslat" tag'i uygulamalı (sinerji enabler).

**Mana economy:** Pasif şarj, atış başına ücretsiz. Mana feed → şarj hızı 2x.

**Sinerji hook'ları:**
- Water Tower → ıslak düşman → Storm Caller zinciri sıfırlanır → sınırsız zincir reaksiyon (Hidden Synergy: yok, açıkça tooltip'te yaz; bu **signature combo**, gizleme)
- Chain Lightning T3 (player) → Conductor tag'li düşman zinciri sıfırlar (kule + player ayrı kaynak, etkileri eklemeli stack)

---

### 2.2 Cyclone Post — Air CC Funnel

**Element/Rol:** Air / CC-Displacement
**Tier:** Mid

**Mekanik:**
- 4m yarıçaplı sürekli vortex aurası
- İçindeki düşmanlar 0.3 m/sn merkeze sürüklenir (pathfinding'in ÜSTÜNE eklenir, override etmez)
- Maksimum 8 düşman aynı anda etkilenir (perf sınırı)
- Saldırı yapmaz — pure utility

**Implementation notu:**
- Yeni `TowerAttackBehaviour`: `TowerVortexAura` (no-attack variant). Tick'te `EnemyGPUManager.GetEnemiesInRadius()` → her birine merkez yönünde küçük velocity kick.
- GPU enemy pozisyonu authoritative (CLAUDE.md §4) — pozisyonu CPU'dan yazma, **velocity kick** olarak `EnemyCommand` ile yaz: `AddVelocityImpulse(Vector3 dir, float magnitude)`.
- Yeni `EnemyCommand` tipi gerekli.

**Mana economy:** Pasif ücretsiz. Mana feed → çekim gücü 2x (10sn).

**Sinerji hook'ları:**
- Storm Caller → küme → 6 zincir anında dolar (tooltip'te yaz)
- Plague Idol → küme → bulaşma 3 jenerasyon yerine instant cluster (Hidden — kazara keşif)
- Gravity Well upgrade'iyle çakışır mı? Test et — additive olabilir (intentional)

---

### 2.3 Plague Idol — Shadow Contagion

**Element/Rol:** Shadow-Nature / Debuff-Spread
**Tier:** Mid-Late (Skill Tree gate)

**Mekanik:**
- Hedeflenmiş düşmana "Plague" damgası (DoT 4 dmg/sn)
- Plague'lı düşman ölümünde damga 5m içindeki **2 düşmana** yayılır
- Yayılma 3 jenerasyon devam eder (orijinal + 2 yayılma)
- Plague kendiliğinden iyileşmez; düşman ölümü veya kule yıkımı ile biter

**Implementation notu:**
- Yeni `TowerAttackBehaviour`: `TowerPlagueIdol`. Idol kendi başına saldırmaz, sadece "Plague" damgası uygular.
- Plague tag'i + DoT timer'ı GPU enemy'de tutulur — yeni `EnemyCommand`: `ApplyPlague(genCount, dmgPerSec, durationSec)`.
- Ölüm event'inde (`EnemyGPUManager.OnEnemyGPUDeath`) plague'lı düşman ölürse manager 5m içindeki en yakın 2 düşmana yayar.

**Mana economy:** Pasif ücretsiz. Mana feed → "virülent" mod, yayılma yarıçapı +%100 (10sn).

**Sinerji hook'ları:**
- Cyclone Post → küme → kitle kontaminasyon (tooltip)
- Vortex Idol (havuzda var, bu spec'e dahil değil ama planla — sonraki paket için kapı açık)

---

### 2.4 Rune Forge — Soul Economy

**Element/Rol:** Earth-Soul / Support-Economy
**Tier:** Mid-Late (yüksek gold cost)

**Mekanik:**
- Kendi başına saldırmaz
- 6m içindeki kuleler hasar verdiğinde, verilen hasarın **%5'ini** shaman mana havuzuna döndürür
- Her 20 saniyede bir rastgele bir adjacent kuleyi "Forge Rune" damgalar — o kule 6sn boyunca saldırı hızı 2x

**Implementation notu:**
- Yeni `TowerAttackBehaviour`: `TowerRuneForge`. Tick'te 6m kuleleri spatial grid'den çek, hasar event'lerine subscribe.
- Mevcut `TowerAttackBehaviour` `OnDamageDealt` event'i var mı? Yoksa ekle (event-driven pattern, CLAUDE.md). Hasar verdiğinde `Tower.OnDamageDealt?.Invoke(amount)`.
- "Forge Rune" damgası → `Tower._cooldownMultiplier *= 0.5f` 6sn boyunca, sonra geri al. `Tower`'da geçici buff sistemi yoksa ekle (basit timer + multiplier stack).

**Mana economy:** Saldırı yok, ama yerleşim maliyeti yüksek (300 gold).

**Sinerji hook'ları:**
- High-DPS kuleler (Storm Caller, Bone Siege [havuzda]) → DPS yüksekse mana akışı yüksek
- Mirror Idol [havuzda] → Forge Rune Mirror'ı damgalarsa yansıtma süresi 2x (sonraki paket için kapı)

---

## 3. Player Attack Tier Setleri (3 ultimate yolu)

Her set 3 tier ekler: T3 (sinerji hook), T4 (mekanik twist), T5 (ultimate). T1 ve T2 zaten Claudework.md'de mevcut format.

### 3.1 Fireball Yolu — *The Burn Stacker*

| Tier | Cost | Effect | Sinerji |
|------|------|--------|---------|
| T3 | 450g + 8s | Burning enemies take +%40 from Fire-element towers. Burn now stacks 2. | Fire Tower |
| T4 | 900g + 20s | İmpaktta 3 spark, en yakın non-burning'e seyirir, fresh burn uygular | — |
| T5 | 1800g + 45s | **DETONATION:** 2 stack burn = 3m AoE patlama (%80 birikmiş burn dmg). Fire Tower 3m içindeyse 3x. | Fire Tower (3x amp) |

**Implementation notu:**
- `PlayerAttackUpgradeData` SO'larına bu 3 tier eklenir
- "Burn stack" mevcut Burn DoT sisteminde 2 stack desteklemeli — yoksa ekle (Enemy/EnemyProxy stack count alanı)
- Detonation: stack 2'ye ulaşan düşman ölümünde değil, 2 olur olmaz patlar (anlık trigger)
- Fire Tower amp: patlama anında `EnemyGPUManager.GetEnemiesInRadius` + 3m'de Fire Tower var mı (`SpatialGrid.GetTowersInRadius`) → varsa damage * 3

### 3.2 Chain Lightning Yolu — *The Arc Weaver*

| Tier | Cost | Effect | Sinerji |
|------|------|--------|---------|
| T3 | 500g + 10s | **Conductor:** vurulan düşman 3sn iletken. Lightning Tower mermisi iletken hedefe çarparsa zincir limiti yok (max 5 hop) | Lightning Tower / Storm Caller |
| T4 | 950g + 22s | Sıçramalar uzayda 1.5sn "Arc Point" bırakır; 4m'de auto-bağlanır, geçenlere %20 chain dmg | — |
| T5 | 1900g + 48s | **STORM MATRIX:** 6sn boyunca tüm player + Lightning Tower projektil arc'a döner; 3+ iletken adjacent = %100 crit. Cooldown 20sn. | Storm Caller (massive) |

**Implementation notu:**
- "Conductor" tag = "wet" tag'iyle paralel implementasyon (yeni `EnemyCommand`)
- Storm Matrix global state — `PlayerAttackManager` flag'i, `TowerProjectileAttack` her frame check eder
- Arc Point: yeni hafif GameObject (pooled), 1.5sn lifetime, area trigger

### 3.3 Nova Pulse Yolu — *The Radius Punisher*

| Tier | Cost | Effect | Sinerji |
|------|------|--------|---------|
| T3 | 450g + 8s | **Safe Zone Echo:** Safe Zone içinde veya 4m passive (mana-feed'li) tower yakınında nova pulse rate 2x | Passive Tower / SafeZone |
| T4 | 900g + 20s | **Repulsion Wave:** 3. nova knockback + 2sn shockwave ring, düşman pathfinding bypass | — |
| T5 | 1800g + 45s | **SINGULARITY:** 12m'deki düşmanları 1.5sn merkeze çeker (3x merkez hasar). Safe Zone Echo aktifse pull duvarları geçer. | Tower ring builds |

**Implementation notu:**
- "Passive tower yakınında" → `Tower.IsPassive` flag'i mevcut (varsa kontrol; yoksa ekle)
- Singularity: GPU enemy'leri merkeze çekme — yeni `EnemyCommand`: `MagnetTo(Vector3 center, float strength, float duration)`
- Repulsion Wave shockwave ring: temporary collider veya pathfinding obstacle (mevcut `EnemyObstacleProvider` kullanılabilir, 2sn lifetime)

---

## 4. Kule Upgrade'leri (6)

Mevcut `TowerUpgradeData` SO'larına eklenir. `TowerUpgradeManager` ile aktive olur (Claudework.md altyapısı zaten var).

| Upgrade | Cost | Etki | Implementation Notu |
|---------|------|------|---------------------|
| **Resonance Mark** | T2: 120g+10s | Player vurduğu düşman 2.5sn marked → kule +%40 hasar. Kule crit'inde mark tüketilir, yeniden uygulanır. | Mark = enemy tag (`EnemyCommand.ApplyResonance`). Kule attack'ında check. |
| **Coven Bond** | T2: 130g+15s | Aynı element adjacent kule başına +%18 (max 3). Yerleşim/yıkımda recalc. | `Tower._damageMultiplier` += rebase. `BuildingManager`'da place/destroy event'inde recalc tetikle. |
| **Symbiosis** | T3: 200g+22s | Player feed'in %25'i en yakın adjacent kuleye bedava aktarılır. | `Tower.AddMana()` çağrısında upgrade varsa adjacent'a da bleed et. |
| **Gravity Well** | T3: 220g+30s | 4m içindeki 8 düşman 0.3m/sn merkeze çekilir. | Cyclone Post'la AYNI mekanik — paylaşılan helper component (`VortexField`). Stack mı? Intentional: stack et, daha güçlü çekim. |
| **Soul Flare** | T2: 150g+15s | Kule kill'inde 0.4sn sonra 1.5m alev burst (15 hasar). | Tower kill event'inde delayed pooled VFX + AoE damage call. |
| **Martyrdom** | T4: 350g+50s | 45sn sonra patla — 5m 300 hasar + survivor adjacent kuleler kalıcı +%25 aura. Cancel edilemez. | Timer + visible countdown UI. Patlamada `Tower.PermanentDamageAura += 0.25f` adjacent'a yaz. |

---

## 5. Hidden Synergies (5)

**Tooltip'te YAZMA.** Oyuncu keşfeder. Implementation = special-case kod, ayrı bir "synergy tag" sistemi gerek değil — direkt tetikleyiciler:

| Sinerji | Trigger | Etki |
|---------|---------|------|
| **Thunder Mesh** | 3 Lightning kule birbirine 5m'de + Chain Lightning player attack | Player CL'i bir kuleye çarparsa kule pozisyonundan ikinci zincir başlar (limitler kule'ninkiyle yenilenir) |
| **Steam Cloud** | Frost Tower (Water Tower) son 2sn'de Fire vurulan tile'a 3m'de | 3m duration 4sn "Blind" cloud spawn — düşmanlar random gezinir |
| **Frozen Thunder** | Slow stat'i %30+ olan düşman + Lightning hit | "Shatter" proc: +%50 hasar + 0.5sn full stop stun |
| **Mana Siphon Loop** | Mana Siphon upgrade'li kule full mana iken adjacent totem var | Overflow → adjacent totem'e 1 mana/sn bleed |
| **Overcharge Cascade** | Overcharge upgrade'li kule + Storm Caller adjacent | Storm Caller'ın "Forge Rune" damgaları multiplicative bonus = ~3x effective |

**Implementation notu:**
- Bu sinerjilerin her biri ya manager'da ya da ilgili upgrade/tower attack'ında if-block. Pure additive kod, sistem değişikliği yok.
- "Discovery" hissi için: oyuncu tetiklediğinde ekranda farklı bir VFX (özel altın parlama, ses cue) tetikle — "bir şey oldu" hissi
- Codex sistemi yok henüz — keşfedilen sinerji loglarda kalsın, ileride Codex eklenince oraya yansır (TODO işareti bırak)

---

## 6. Run-Earned Unlocks (6)

Yeni `MetaProgressData` ScriptableObject (DontDestroyOnLoad SaveManager altında) — her run sonu/anlık trigger'da güncellenir.

| Unlock | Trigger | Açar | Implementation Notu |
|--------|---------|------|---------------------|
| **Iron Survivor** | Tek run'da 10dk hayatta kal | Beast Call player attack (yeni AttackData SO) | Timer trigger, `RitualManager` veya yeni `RunTimer` — current run süresi |
| **Element Devotion** | Tek run'da 5 aynı element kule yerleştir | O elementin Tier 2 Totem (yeni `TowerData`) | `BuildingManager.OnTowerPlaced` saymak |
| **Flawless Shaman** | İlk boss damage almadan öldür | Loadout Slot 2 — şu an oyuncu 1 starter attack seçiyor (var mı? yoksa bu unlock'ı tetiklemeden önce sistem ekle) | Boss event'i + player damage flag |
| **Fusion Chain** | Tek run'da 3 fusion gerçekleştir | Fusion Mastery I skill tree node görünür | `FusionUnlockManager.OnFusionUnlocked` say |
| **Tower Hoarder** | Tek anda 10 kule active | +1 Grid Expansion slot kalıcı | `BuildingManager` simultaneous count |
| **Bloodthirst** | Tek run'da 1000 kill | Bloodthirst perk + Blood Pact skill tree dalı görünür | Kill counter — `EnemyGPUManager.OnEnemyGPUDeath` |

**Implementation notu:**
- `MetaProgressData` SO: counter'lar (lifetime kill, lifetime fusion, peak simultaneous towers, run wins, etc.)
- `SaveManager.GameSaveData`'ya `MetaProgressSaveData` ekle (CLAUDE.md §10)
- Run sonu/anlık trigger'da `MetaProgressManager.CheckUnlocks()` — yeni unlock varsa UI flash

---

## 7. Run Modifiers / Sigils (2)

Run başlangıcında oyuncu opsiyonel olarak seçer. Yeni `RunModifierData` SO + `RunModifierManager`.

### 7.1 Monolith
- **Etki:** Tek element seçersin; shop sadece o elementin kulelerini gösterir
- **Ödül:** Run'ı tamamlarsan o elementin Tier 2 Totem unlock (yoksa)
- **Implementation:** `BuildingManager`'da shop filtresi — modifier aktifse `_availableTowers.Where(t => t.element == selected)`

### 7.2 Primal Rite
- **Etki:** Hiç kule yerleştiremezsin. Mana 2x regen.
- **Ödül:** Primal Sigil cosmetic + max soul +50 kalıcı
- **Implementation:** `BuildingManager.CanPlace()` modifier check; `PlayerStats` mana regen multiplier

**UI notu:** Run başında 2 sigil seçim ekranı (yoksa "Hiçbiri" default). Mevcut Ritual veya skill tree UI pattern'lerini reuse et.

---

## 8. Cross-System Bağımlılıklar

### 8.1 Yeni `EnemyCommand` Tipleri
- `SetWetTag(duration)` — Storm Caller, Steam Cloud
- `ApplyResonance(duration)` — Resonance Mark
- `ApplyPlague(genCount, dmg, duration)` — Plague Idol
- `AddVelocityImpulse(dir, magnitude)` — Cyclone Post, Gravity Well, Singularity
- `MagnetTo(center, strength, duration)` — Singularity (alt versiyon)

CLAUDE.md §5a uyarısı: tam-struct `SetData` yerine `_CommandBuffer` üzerinden yaz, sentinel-gated SET/ADD.

### 8.2 Yeni Event'ler
- `Tower.OnDamageDealt(float amount)` — Rune Forge, Coven Bond recalc
- `Tower.OnTowerKilledEnemy()` — Soul Flare delayed burst
- `Tower.OnPassiveModeChanged(bool)` — Nova Pulse T3 Echo

### 8.3 Save Data
`GameSaveData` extension:
- `MetaProgressSaveData` (lifetime counters, unlocked content list)
- `RunModifierSaveData` (active sigil + completion tracking)

### 8.4 UI
- Tower upgrade UI'ye 6 yeni upgrade ekle (mevcut `TowerUpgradeButton` reuse)
- Skill tree'ye yeni node tipi: `TowerUnlock` (eklenmesi gerekli — `PlayerSkillTreeManager.ApplyNode()` switch)
- Run başında sigil seç UI (yeni panel, basit)
- Run-end unlock notification (yeni panel, basit)

---

## 9. Implementation Sıralaması (Önerilen)

Her aşama bağımsız test edilebilir. Tek tek merge edilebilir.

**Phase 1 — Yeni `EnemyCommand` Tipleri** (1-2 saat)
- 5 yeni komut + ApplyCommands kernel uzantısı + helper API'ler
- Test: her komutu tetiklediğinde davranış doğru mu

**Phase 2 — Storm Caller + Cyclone Post** (3-4 saat)
- 2 yeni `TowerAttackBehaviour` + `TowerData` SO + prefab
- Sinerji hook: Water Tower otomatik wet tag uygulasın
- Test: Storm + Water sinerjisi gözle, Cyclone küme oluşumu gözle

**Phase 3 — Plague Idol + Rune Forge** (2-3 saat)
- 2 yeni `TowerAttackBehaviour` + SO + prefab
- `Tower.OnDamageDealt` event ekle
- Test: Plague yayılma 3 jenerasyon, Rune Forge mana akışı

**Phase 4 — 6 Tower Upgrade** (3-4 saat)
- `TowerUpgradeData` SO'ları + `Tower.ApplyUpgrade` extension'ları
- Resonance Mark + Coven Bond + Symbiosis + Gravity Well + Soul Flare + Martyrdom
- Test: her birini bağımsız + 2-3 kombinasyon

**Phase 5 — 3 Player Attack Tier Set** (3-4 saat)
- 9 yeni `PlayerAttackUpgradeData` SO (T3+T4+T5 × 3)
- Detonation, Storm Matrix, Singularity custom logic
- Test: ultimate'lar tetiklenir, sinerji multiplier'ları doğru

**Phase 6 — 5 Hidden Synergy** (2-3 saat)
- Special-case if-block'lar (Thunder Mesh, Steam Cloud, Frozen Thunder, Mana Siphon Loop, Overcharge Cascade)
- Discovery VFX + ses cue
- Test: her birini manuel tetikle

**Phase 7 — Meta Progression** (3-4 saat)
- `MetaProgressData` SO + manager + save/load extension
- 6 unlock trigger + UI notification
- Test: her unlock trigger'ı + save/load round-trip

**Phase 8 — 2 Sigil Modifier** (2-3 saat)
- `RunModifierData` SO + manager
- Run başı seçim UI + ödül flow
- Test: Monolith filtre, Primal Rite block + ödül

**Toplam tahmini: 19-27 saat** (puro implementation, balance + iyon ayrı)

---

## 10. Açık Sorular / Kararlar

Implementation öncesi netleştirilmesi gereken noktalar:

1. **Phase 1 sıkıntısı:** Mevcut `_CommandBuffer` ne kadar slot ayırıyor? 5 yeni komut ekleme kapasitesi var mı? — `EnemyGPUManager.cs` review gerek.
2. **"Boss" tanımı (Flawless Shaman unlock):** Şu anda boss enemy var mı? Yoksa bu unlock'ı sonraki spec'e ertele.
3. **"Loadout Slot" (Flawless ödülü):** Şu an oyuncu run başında attack seçiyor mu? Yoksa sistem yok ve önce o eklenmeli mi?
4. **Beast Call attack:** Yeni player attack arketipi — bu spec'in dışındaydı ama Iron Survivor unlock'ı buna referans veriyor. Beast Call için ayrı mini-design gerek mi yoksa basit gap-closer dash mı yeterli?
5. **Codex UI:** Hidden synergies discovery sonrası kaydedilsin mi? Bu spec'te değil ama "TODO işareti" bırakacağım — onaylar mısın?
6. **Element tag standardization:** TowerData'da element tag formatı (enum mu string mi) — Coven Bond + Element Devotion ikisi de element karşılaştırması yapacak. Mevcut format yeterli mi review gerek.

---

## 11. Test & Doğrulama

### Manuel Test Senaryoları
1. **Burn Meta build:** Fireball T5 + 2 Fire Tower → cluster yakınında detonation 3x patlamayı gör
2. **Chain Meta build:** Storm Matrix + Storm Caller cluster + Water Tower → Thunder Mesh hidden synergy keşfi
3. **Cluster Meta build:** Coven Bond + Gravity Well + Soul Flare + Martyrdom → ekonomik sacrifice + survivor empower
4. **Discovery flow:** Fresh save → 3 run boyunca en az 1 hidden synergy + 2 unlock tetiklenir mi
5. **Sigil flow:** Monolith Fire seç → 5 fire kule placement → Element Devotion + Monolith ödülü çakışmıyor mu

### Performans Kontrolü
- Cyclone Post + Gravity Well stack: max 16 düşman simultane çekim, perf hit gözle
- Storm Matrix 6sn süresince all-projectile-as-arc, frame rate düşüşü ölç
- Plague 3 jenerasyon yayılma 50+ düşmanlı clusterda crash etmez (recursion guard)

---

## 12. Sonraki Spec'ler (Bu Paket Bittikten Sonra)

Havuzdaki diğer içerikten:
- **Cila v2:** Mirror Idol, Vortex Idol, Marrow Pump (sinerji genişlemesi)
- **Cila v3:** Beast Shrine, Serpent Post, Bog Shaman, Thornwall (CC/summon ekosistemi)
- **Wild Towers:** Berserker Pact, Doppelganger, Nexus, Phantom Twin, Ritual Anchor
- **Discovery v2:** kalan hidden synergyler + Codex UI + 5 daha sigil
- **Gameloop refactor:** "Tek Gece" sürekli akış (faz duvarını yık)
