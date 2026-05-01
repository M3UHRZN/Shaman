# Shaman — Cila Content Brainstorm

**Tarih:** 2026-04-28
**Bağlam:** Gameloop "sıkıcı" tanısı: A (FreeRoam boş) + C (geçişler düz) + G (kısa hedef yok). Çekirdek fantezi: **C (build crafting)** + **F (aksiyon kaosu)**. Yön: faz duvarını yıkıp sürekli akışa çevir, sinerji odaklı.

Bu döküman 4 paralel sonnet agent'ının ürettiği içerik dökümünü tutar — kule arketipleri, oyuncu saldırı upgrade'leri, kule upgrade'leri, meta progression. Henüz bir tasarım spec'i değil — havuz. Üzerinden kürasyon yapılacak.

---

## 1. Yeni Kule Arketipleri (18 adet)

Mevcut kule listesi: Fire, Magma, Water, Basic, Ice. Aşağıdakiler bu boşlukları doldurur.

### Ancestor's Totem
- **Element/Rol:** Soul / Support-Buff
- **Mekanik:** Yakın kulelere "Atalar'ın Nefesi" buff'ı yayar (mana verimi). Stack 3 kata kadar. Yıkıldığında çevre kuleler 5sn boyunca +%20 hasar (ölüm patlaması).
- **Sinerji:** Fire Tower (mana verimi) / Mana Surge oyuncu saldırısı (yarıçap 2x)
- **Mana:** Sıfır upkeep
- **Tier:** Early-Mid
- **Kimlik:** *The multiplier anchor*

### Grave Caller
- **Element/Rol:** Shadow / Summon-DPS
- **Mekanik:** Yakındaki her ölen düşman için Ruh Hayaleti çağırır (max 8). 8 dolunca en eski Hayalet patlar (AoE).
- **Sinerji:** Bone Nova oyuncu AoE (toplu ölüm zinciri) / Ancestor's Totem (ölüm patlaması Hayalet sayısı artırır)
- **Mana:** Sıfır
- **Tier:** Mid
- **Kimlik:** *The death-harvester*

### Thornwall
- **Element/Rol:** Nature / Tank-Area Denial
- **Mekanik:** Diken kök ağı; düşmanlar yavaşlar+hasar alır. Yüksek HP fiziksel barikat. Mana feed = 2sn tam immobilize.
- **Sinerji:** Ice Tower (frost+thorn donmuş hedeflere +%50) / Flame Whip (kökler alev alır, "Burning Thorn" proc)
- **Mana:** Pasif ücretsiz
- **Tier:** Early
- **Kimlik:** *The living wall*

### Storm Caller
- **Element/Rol:** Lightning / DPS-Chain
- **Mekanik:** Statik biriktirir, en yakın düşmana yıldırım atar. 6 sıçrama, her sıçramada -%15. "İletken" düşmanlar (ıslak) sayacı sıfırlar.
- **Sinerji:** **Water Tower (sınırsız zincir)** / Thunder Step (3sn süper-iletken hedef)
- **Mana:** Pasif şarj. Mana feed = şarj hızı 2x
- **Tier:** Mid
- **Kimlik:** *The chain-router*

### Bog Shaman
- **Element/Rol:** Nature-Shadow / Debuff-CC
- **Mekanik:** Kalıcı bataklık; -%40 hız, zırh düşürme (3 stack), 2sn'de bir poison tick. Thornwall ile mutually exclusive.
- **Sinerji:** Grave Caller (anında Hayalet) / Spear Throw (zırh bypass +%60)
- **Mana:** Sıfır upkeep. Feed = poison tick 2x
- **Tier:** Early-Mid
- **Kimlik:** *The armor-stripper*

### Mirror Idol
- **Element/Rol:** Soul / Support-Reflect
- **Mekanik:** Bağlı kulenin saldırısının kopyasını 0.3sn gecikmeyle atar. Mana ile çalışır.
- **Sinerji:** Storm Caller (çift zincir) / Mana feed (quad-echo)
- **Mana:** Tamamen mana-bağımlı, yüksek upkeep
- **Tier:** Mid-Late
- **Kimlik:** *The echo chamber*

### Bone Siege
- **Element/Rol:** Shadow / Glass Cannon
- **Mekanik:** Yavaş, ama mermi öldürürse hasar düşmeden başka düşmana sıçrar. Zırhlı/büyük düşmana +%100. Düşük HP.
- **Sinerji:** Bog Shaman (zırh debuff'la herkese bonus) / Ancestor's Totem (özel "Kemik Bombası" ölüm patlaması)
- **Mana:** Sıfır
- **Tier:** Mid
- **Kimlik:** *The glass ballista*

### Cyclone Post
- **Element/Rol:** Air / CC-Displacement
- **Mekanik:** Sürekli vortex; düşmanları merkeze çeker. Ateşi söndürür (Fire sinerjisi keser, intentional).
- **Sinerji:** Storm Caller (kümelenme = anında 6 zincir) / Bone Siege (hizalı tek mermi zinciri)
- **Mana:** Pasif. Feed = çekim daha güçlü
- **Tier:** Mid
- **Kimlik:** *The funnel*

### Plague Idol
- **Element/Rol:** Shadow-Nature / Debuff-Spread
- **Mekanik:** Hastalık Damgası — enfekte düşmanlar tick alır + 3 jenerasyon bulaşma.
- **Sinerji:** Cyclone Post (küme = anında bulaşma) / Leech Strike (player vurursa +1 jenerasyon)
- **Mana:** Pasif. Feed = "virülent" mod
- **Tier:** Mid-Late
- **Kimlik:** *The spreader*

### Rune Forge
- **Element/Rol:** Earth-Soul / Support-Economy
- **Mekanik:** Saldırmaz. Yakın kulelerin verdiği hasarın %5'ini shaman mana'sına çevirir. Her 20sn rastgele kuleyi "Forge Rune" damgalar (saldırı hızı 2x, 6sn).
- **Sinerji:** High-DPS kuleler (mana motoru) / Mirror Idol (Forge Rune ile yansıtma 2x süre)
- **Mana:** Mana üreten tek kule
- **Tier:** Mid-Late
- **Kimlik:** *The mana engine*

### Beast Shrine
- **Element/Rol:** Nature / Summon-Tank
- **Mekanik:** Her 15sn Totem Hayvanı çağırır (CPU entity, yüksek HP, aggro çeker).
- **Sinerji:** Plague Idol (enfekte hayvan = AoE bulaşma fedakarlığı) / Grave Caller (1 garantili Hayalet slotu)
- **Mana:** Pasif. Feed = anında diriltme
- **Tier:** Early-Mid
- **Kimlik:** *The meat shield factory*

### Echo Cairn
- **Element/Rol:** Soul / Anti-Air
- **Mekanik:** Sadece hızlı/uçan düşmana ses yankı mermisi (proximity detonation). Yavaşlara karşı işe yaramaz.
- **Sinerji:** Bog/Thornwall (yavaşlatılanlar Echo radarından çıkar — planlama gerekir) / Cyclone Post (yavaşlatma "yavaş mod" tetikler — gizli sinerji)
- **Mana:** Pasif. Feed = 10sn herkese ateşler
- **Tier:** Mid
- **Kimlik:** *The fast-response interceptor*

### Ley Pillar
- **Element/Rol:** Soul-Earth / Support-Conduit
- **Mekanik:** İki Ley Pillar arasında enerji hattı. Hat üzerinden geçenler hasar alır + diğer kulelerin atışları hat üzerinden iletilir (menzil extension).
- **Sinerji:** Storm Caller (zincir hat boyunca, menzil sıfır) / Mirror Idol (T-junction çift yönlü)
- **Mana:** Orta upkeep. İki pillar = commitment
- **Tier:** Mid-Late
- **Kimlik:** *The line-extender*

### Ash Warden
- **Element/Rol:** Fire-Earth / Tank-Debuff
- **Mekanik:** Hep yanan tank kule. Pasif kor hasarı. Hasar aldıkça 3sn "Scorch Zone" yayar.
- **Sinerji:** Water Tower (Frost) → Steam Cloud (görüş engel) / Ember Shield (aura 2x)
- **Mana:** Pasif. Feed = Scorch süresi 2x
- **Tier:** Early-Mid
- **Kimlik:** *The living furnace*

### Marrow Pump
- **Element/Rol:** Shadow / Mana-Economy + Drain
- **Mekanik:** Düşmanları öldürmez, %1 HP'de bırakır. HP drain'in %30'unu shaman mana'sına çevirir.
- **Sinerji:** Bone Siege (%1 düşmanlar = öldürme zinciri misketleri) / Grave Caller (toplu ölüm = 8 Hayalet)
- **Mana:** Mana üreten ikinci kule
- **Tier:** Mid-Late
- **Kimlik:** *The life-tap conduit*

### Vortex Idol
- **Element/Rol:** Shadow-Air / Death-Proc + Area Denial
- **Mekanik:** Ölüm enerjisi soğurur. Eşiğe gelince muazzam Shadow patlaması.
- **Sinerji:** Plague Idol (kitlesel ölüm → hızlı dolum) / Cyclone Post (patlama merkezine itme)
- **Mana:** Pasif. Feed = sık ama zayıf patlama
- **Tier:** Late
- **Kimlik:** *The death-capacitor*

### Serpent Post
- **Element/Rol:** Nature-Shadow / Summon-Assassin
- **Mekanik:** 1 büyük Zehir Yılanı tutar. Yılan otonom; en düşük HP'li eliti hedefler, ısırır, geri çekilir.
- **Sinerji:** Bog Shaman (zehir izi 5→15sn) / Hunter's Mark (öncelik + Bleed +%100)
- **Mana:** Pasif. Feed = "Adrenalin" cooldown reset
- **Tier:** Mid
- **Kimlik:** *The elite-killer*

### Rift Stone
- **Element/Rol:** Soul / Utility-Chaos
- **Mekanik:** Her 8sn bir düşman "yanlış tarafta" spawnlanır — friendly fire tetikler. Mana feed = rift büyür, çoklu spawn.
- **Sinerji:** Grave Caller (rift düşmanı ölünce Hayalet kazanılır) / Ancestor's Totem (buff'lı müttefik etkisi)
- **Mana:** Pasif. Feed = sürekli rift
- **Tier:** Late
- **Kimlik:** *The chaos injector*

### Sinerji Özet Haritası

| Kombo | Etki |
|---|---|
| **Water + Storm Caller** | Sınırsız zincir yıldırım |
| **Cyclone + Bone Siege** | Hizalanmış tek mermi zinciri |
| **Plague + Vortex Idol** | Kitlesel ölüm → dev patlama döngüsü |
| **Marrow Pump + Grave Caller** | Drain → toplu ölüm → 8 Hayalet |
| **Bog + Serpent Post** | Kalıcı zehir izi |
| **Mirror Idol + Storm Caller** | Çift yıldırım zinciri |
| **Ley Pillar + Storm Caller** | Sınırsız menzil yıldırım |
| **Ancestor's Totem + Fire Tower** | Mana verimli ateş |
| **Thornwall + Ice Tower** | Dondur + katlı hasar |
| **Beast Shrine + Plague Idol** | Fedakarlık enfeksiyonu |

---

## 2. Oyuncu Saldırı Upgrade Ağaçları (8 arketip × 5 tier)

### Fireball — *The burn stacker*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +%25 hasar, +0.5 menzil | — |
| T2 | +%50 hasar, 1sn burn DoT | — |
| T3 | Burn'lü düşman Fire Tower'dan +%40, burn 2 stack | **Fire Tower** |
| T4 | İmpaktta 3 spark, en yakın non-burning'e | — |
| T5 | **DETONATION:** 2 stack burn = patlama (3m AoE), Fire Tower yakınında 3x | **Fire Tower** |

**Build:** *Burn Wall* (Fireball T5 + 2 Fire Tower) / *Spark Carpet* (T4 + Fire patches)

### Ice Lance — *The crowd locker*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +%15 hasar, slow süresi +0.2sn | — |
| T2 | +%35, pierce 1, slow %40 | — |
| T3 | **Frost Mark:** marked'a herhangi kule +%35 | **Any Tower** |
| T4 | **Shatter:** marked ölümde 4m freeze burst | — |
| T5 | **Blizzard Shard:** her 4. atış homing shard, passive tower yanında cooldown reset | **Passive Tower** |

**Build:** *Freeze Lane* (T5 + Shotgun + Frost Tower) / *Shard Loop* (T5 + passive tower mana feed)

### Chain Lightning — *The arc weaver*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +1 sıçrama, +%20 hasar | — |
| T2 | +1 sıçrama, %10 stun şansı | — |
| T3 | **Conductor:** vurulan düşman 3sn iletken; Lightning Tower zincir limiti yok | **Lightning Tower** |
| T4 | **Arc Points:** sıçramalar uzayda Arc Point bırakır (4m'de auto-bağlanır) | — |
| T5 | **STORM MATRIX:** 6sn boyunca tüm projektil arc'a döner, 3+ iletken adjacent = %100 crit | **Lightning Tower** |

**Build:** *Arc Grid* (T5 + Lightning Tower) / *Mass Conductor* (T3 + heavy Lightning investment)

### Nova Pulse — *The radius punisher*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +1m radius, +%20 | — |
| T2 | -0.5sn cooldown, iç %50 radius 1.5x hasar | — |
| T3 | **Safe Zone Echo:** Safe Zone veya passive tower yakınında pulse rate 2x | **Passive Tower** |
| T4 | **Repulsion Wave:** 3. nova knockback + 2sn shockwave ring (pathfinding blokeri) | — |
| T5 | **SINGULARITY:** 12m'de tüm düşmanları 1.5sn merkeze çeker, 3x merkez hasar | **Tower ring** |

**Build:** *Gravity Well* (T5 + ring towers) / *Pulse Fortress* (T3 + passive tower)

### Whirlwind Strike (Melee) — *The frontline thresher*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +0.5m radius, +%25 | — |
| T2 | %20 slow proc, +1 spin | — |
| T3 | **Mana Siphon:** her kill 3 mana → en yakın kuleye | **Passive Tower** |
| T4 | **Cyclone Step:** spin sırası %120 hız + gust knockback | — |
| T5 | **BERSERKER VORTEX:** 8sn permanent spin, hasar ramp; kule yakınında kill = anında ücretsiz tower atış | **Any Tower** |

**Build:** *Mana Engine* (T3-T5 + passive tower) / *Tower Trigger* (T5 + many low-mana towers)

### Curse Mark (Debuff) — *The force multiplier*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +1m menzil, +1sn süre | — |
| T2 | +%30 hasar amp, %15 slow | — |
| T3 | **Contagion:** mark transfer 2 düşmana | **Splash Tower** |
| T4 | **Hex Brand:** ground-cast mark zone, 3 stack = lane | — |
| T5 | **DEATH SENTENCE:** wave başına 1, ilk marked ölüm = tüm marked anında ölür | **Multi-target Tower** |

**Build:** *Execution Engine* (T5 + Contagion Splash) / *Cursed Lane* (T4 + Frost Tower)

### Spirit Orb (Orbiting) — *The tower-hugger*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +0.5m radius, +%20 | — |
| T2 | +1 orb (2 toplam), 0.2sn stagger | — |
| T3 | **Tower Resonance:** 3m kule yakınında orb element absorb (10sn) | **Every Tower** |
| T4 | **Astral Lock:** orb'ları kuleye anchor (12sn, 2 anchor max) | — |
| T5 | **CELESTIAL ARRAY:** 4 orb, homing düşman kümesine; Lightning Tower = %25 zincir şans | **Lightning Tower** |

**Build:** *Tower Shield* (T4 anchored) / *Lightning Pinball* (T5 + Lightning Tower)

### Totem Pulse (YENİ — Summon/Support) — *The synergist*
| Tier | Etki | Sinerji |
|------|------|---------|
| T1 | +2sn süre, +%50 HP | — |
| T2 | 2sn pulse: 15 hasar 3m | — |
| T3 | **Ley Line:** 6m kule -%20 cooldown, -%15 mana cost | **Any Tower** |
| T4 | **Ritual Circle:** 8m içinde 2 totem = +%50 hasar amp + %60 slow zone | — |
| T5 | **SPIRIT CONVERGENCE:** Ritual Circle aktifken tüm player saldırıları Circle merkezinden de ateşlenir | **Every Player Attack** |

**Build:** *Convergence Nuke* (T5 + Fireball T5 + Chain Lightning T5)

### Cross-Archetype Build Summary

| Hedef | Saldırı | Kule |
|-------|---------|------|
| Single-target burst | Curse Mark T5 + Fireball T4 | Fire + Splash |
| Horde wipe | Nova T5 + Totem T5 + Fireball | Ring of damage |
| Hareketsiz savunma | Spirit Orb T4 + Nova T3 | Passive tower |
| Tower machine-gun | Whirlwind T5 + many towers | Low-CD |
| Sonsuz zincir | Chain Lightning T5 + Ice Lance T3 | Lightning + Ice |

---

## 3. Kule Upgrade'leri (30 yeni, mevcut Claudework dışı)

### A. Player-Attack Synergies
- **Resonance Mark** (T2, 120g+10s): Player vurduğu düşman 2.5sn marked, kule +%40 hasar.
- **Bloodlink** (T2, 100g+8s): Player 5m kule yakınında hasar = sonraki atış +%15 stack (max 5).
- **Arcane Echo** (T3, 180g+20s): Player 6m'de spell cast = kule anında ücretsiz atış (%50 hasar).
- **Amplifier** (T2, 90g+12s): Slow/stun/debuff'lu hedeflere +%25.
- **Spell Leech** (T2, 110g+10s): Player 8m'de kill = kule +3 mana.

### B. Adjacent-Tower Synergies
- **Coven Bond** (T2, 130g+15s): Aynı element adjacent kule başına +%18 (max 3).
- **Aegis Link** (T3, 160g+18s): Adjacent kule %30 HP'nin altına = 5sn -%50 cooldown burst.
- **Conductor** (T2, 140g+12s): Adjacent kuleler +%10 menzil; bu kule per-neighbor +%5 hasar (max 4).
- **Runic Convergence** (T3, 200g+25s): Her 8sn adjacent kulelerin %20 mana'sını harcayıp 3m AoE patlama.
- **Ley Siphon** (T2, 120g+10s): Adjacent kule kill = bu kule +1 charge (max 10), atışta charge başına +%8.

### C. Death/Kill Procs
- **Soul Flare** (T2, 150g+15s): Kill = 0.4sn sonra 1.5m alev burst (15 hasar).
- **Death Pulse** (T3, 170g+20s): 5. kill = 15HP/8mana restore + player +%20 hız 2sn.
- **Haunting** (T3, 160g+22s): Kill noktasında 4sn echo, geçenler %35 slow + 10dmg/sn (max 3).
- **Carrion Burst** (T3, 140g+18s): %30 şans 2m zehir bulutu (6sn, 4dmg/sn).
- **Reaper's Toll** (T2, 110g+10s): Her 10 kill = +%2 kalıcı (max 20 stack, +%40).

### D. Mana-Feeding / Passive Mode
- **Overload Channel** (T2, 130g+15s): Player feed sırasında 2.5x ateş + %20 hasar; release sonrası 3sn exhaust.
- **Mana Storm** (T3, 175g+20s): 50+ mana feed sonrası 4m shockwave (knockback + 40 hasar).
- **Blood Price** (T3, 190g+28s): Feed sırasında 0.5HP/sn drain; sonra 5sn +%60 hasar.
- **Converter** (T1, 80g): Pasif modda 8sn'de 1 soul üretir (son 15sn feed varsa 2x).
- **Symbiosis** (T3, 200g+22s): Feed'in %25'i en yakın adjacent kuleye bedava aktarılır.

### E. Aura / Field
- **Scorch Field** (T2, 140g+15s): 3.5m pasif 6dmg/sn aura.
- **Warden's Aura** (T3, 160g+20s): Adjacent kuleler +%20 HP, 2HP/sn regen (kendine değil).
- **Gravity Well** (T3, 220g+30s): 4m içinde 0.3m/sn merkeze çekme (max 8 düşman).
- **Mana Tide** (T3, 180g+25s): 4m adjacent kuleler 1.5 mana/sn regen.

### F. Wild / Ultimate
- **Martyrdom** (T4, 350g+50s): 45sn sonra patla — 5m 300 hasar + survivor adjacent kuleler kalıcı +%25 aura.
- **Phantom Twin** (T4, 300g+45s): Her 7. atış 3m mesafede phantom kule kopyası farklı hedefe ateşler.
- **Berserker Pact** (T4, 400g+60s): 1HP, 3x hasar, 2x hız, sonsuz mana, ölünce gone.
- **Ritual Anchor** (T4, 280g+40s): Hareketsiz, fusable değil, 15sn'de bir adjacent kuleler bedava atış + enemy aggro magnet.
- **Doppelganger** (T4, 320g+50s): Player son atışını 6sn taklit (bouncing, AoE, vs.).
- **Nexus** (T4, 400g+60s): Hiç atmaz, adjacent kulelerin atışına +%30 + %20 hasar absorb; izole edilmedikçe ölmez.

### Örnek Build'ler
1. **Warfront** (Resonance Mark + Bloodlink + Overload Channel + Soul Flare): melee shaman + frontline kule
2. **Cluster Bomb** (Gravity Well + Scorch Field + Coven Bond + Soul Flare + Haunting): chokepoint AoE merkezi
3. **Soul Economy Farm** (Converter + Symbiosis + Mana Tide + Reaper's Toll): low-action lane
4. **Sacrifice Cluster** (3 kule, merkezde Martyrdom + survivor'larda Aegis+Warden+Coven): late-game gamble
5. **Mirror Mage** (Doppelganger + Arcane Echo + Spell Leech + Amplifier): central tower mirrors player

---

## 4. Meta Progression & Unlock Sistemi

### A. Skill Tree Yeni Node'lar (12 adet)

| Node | Cost | Prereq | Açar | Neden |
|------|------|--------|------|-------|
| Storm Totem Awakening | 300g+20s | 3 Lightning kule kullan | Storm Totem unlock | Yeni archetype, spatial düşünme |
| Lightning Brand T1 | 200g | — | "Lightning Brand" attack | İlk amplifier saldırı |
| Frost Mastery Root | 150g+10s | 1 Frost kule | Glacial Tower + sinerji ipucu | Steam dalına gate |
| Spirit Echo | 400g+35s | Lightning Brand | Totem yakınında Spirit Bolt = totem de ateşler | Hibrit playstyle |
| Blood Pact | 60s | Bloodthirst perk | +%15 dmg, -15 HP + Blood Tower fusion görünür | Anlamlı tradeoff |
| Ancient Formulae | 250g+20s | — | Tüm bilinen fusion'lar Codex'te | Yeni oyuncuya iletim |
| Shaman's Will | 500g+50s | 3 StatPerk | Kule başına +%2 player dmg (max %40) | Builder kimliği |
| Totem Conduit | 300g | Storm Totem | "Totem Pulse" attack | Pozisyonel skill expression |
| Fusion Mastery I | 200g+15s | 1 fusion yap | Fire+Frost = Steam Tower fusion | Cross-element ödül |
| Ritual Scar | 100s | — | Run başlangıçta +1 random kule | Snowball + run continuity |
| Beast Call Unlock | 350g+30s | Iron Survivor | "Beast Call" attack | Gap-closer/scatter |
| The Last Rite | 200s | 3 win | Triple fusion + tüm kule +%10 | Long-term chase |

### B. Run-Earned Unlocks (15 adet)

| Unlock | Trigger | Açar |
|--------|---------|------|
| Iron Survivor | 10dk hayatta kal | Beast Call görünür |
| Bloodthirst Perk | 1000 kill / run | Kill başına 0.3HP + Blood Pact dalı |
| Element Devotion | 5 aynı element kule | O elementin Tier 2 Totem |
| Flawless Shaman | İlk boss damage'siz | Loadout Slot 2 |
| Soul Glutton | 500 soul biriktir | Soul Overload perk (%10 refund) |
| Fusion Chain | 3 fusion / run | Fusion Mastery I görünür |
| The Long Game | İlk win | "Cursed Run" NG+ modu |
| Speed Killer | 5dk'da 500 kill | Frenzy Totem |
| Pacifist Builder | Player <%10 hasar ile win | Architect's Sigil (+150g start) |
| Close Call | <%10 HP'de bir wave atlat | Resilience perk (<%30 HP'de +%10 dmg) |
| Chain Reaction | Tek atışta 20+ düşmana hit | Chain Lightning T1 |
| Tower Hoarder | 10 simultaneous kule | Grid Expansion (kalıcı +1 slot) |
| Mana Overflow | Tek kule 5x full mana | Same-tower fusion (shared mana pool) |
| Elite Slayer | Elite spawn'dan 5sn'de öldür | First Blood perk (ilk elite 2x soul) |
| Completionist | 10 unlock | True Shaman + run başı random perk |

### C. Hidden Synergies (10 keşif anı)

1. **Thunder Mesh** — 3 Lightning kule + Chain Lightning = arc kuleyi kullanır, 2. zincir kule pozisyonundan
2. **Steam Cloud** — Frost Tower son 2sn'de Fire vurulan tile yanında = "Blinded" CC bulutu
3. **Totem Echo** — Spirit Bolt 6m totemde = totem kopya atar
4. **Blood Rain** — Bloodthirst + 5+ kill simultane = burst HP recovery
5. **Frozen Thunder** — Slow'lu hedef Lightning vurursa "Shatter" +%50 dmg + 0.5sn stun
6. **Mana Siphon Loop** — Mana Siphon kule full = overflow adjacent totem'e bleed
7. **Wolf Pack** — Beast Call + Shaman's Will + 6+ kule = ek hayalet kurt'lar
8. **Ritual Ground** — 4 farklı element 2x2 grid = merkezde 8sn'de pasif AoE
9. **Desperate Measure** — Player <%10 HP = 10m'deki totemler 2x atış hızı
10. **Overcharge Cascade** — Overcharge kule + Frenzy Totem yan yana = 3x effective rate

### D. Run Modifiers (7 sigil)

| Modifier | Etki | Ödül |
|----------|------|------|
| Primal Rite | Kule yok, mana 2x | Primal Sigil cosmetic + 50 max soul |
| Monolith | Tek element | O elementin Tier 2 Totem |
| Chaos Storm | 2dk'da bir random event | Garantili Epic LevelReward |
| Glass Cannon | %50 HP, 3x gold, +%25 enemy speed | Reckless Perk |
| Soul Tithe | Gold→Soul drop, sadece soul ekonomi | 1 prereq-bypass node |
| Ancient Grudge | +%50 enemy HP, +%25 hız, elite drop "Shard" | Elder Mark cosmetic + 50s |
| Mirror World | Map flip + son run kuleleri ghost | Mirrored Codex (visual sinerji ipuçları) |

### E. Discovery Pacing

- **Run 1:** 3 affordable node, Common cards. "Kills feed something."
- **Run 3:** 1-2 unlock tetiklendi, ilk hidden synergy organic, Rare cards.
- **Run 5:** 2-3 dal açık, Loadout Slot 2, daily challenges görünür, Monolith → Thunder Mesh keşfi.
- **Run 10:** %40 tree, Bloodthirst+Blood Pact, Fusion Mastery I, Grid Expansion → spatial feel değişir.
- **Run 20:** True Shaman görünür, Ascended Totem görüldü, Mirror World ghost layouts → meta-conversation.

### F. Existing System Bağlantıları
- `LevelRewardManager` `minLevel` + `rarity` ile gating
- `PlayerSkillTreeManager` `isHidden` bool eklemesi yeterli (single field)
- `FusionUnlockManager` zaten event-driven, hook hazır
- `MetaProgressData` SO veya `GameSaveData` extension

---

## Kürasyon Notları (Sıradaki Adım)

Bu döküman bir **havuz** — hepsini implement etmek hedefin değil. Sıradaki kararlar:
1. **Hangi yön ana ekseni:** Sinerji odaklı build crafting mi, yoksa keşif/discovery mi?
2. **Cila için minimum viable ekleme:** En çok hangi 5-7 öğe oyunu eğlenceli yapar?
3. **Implementation sıralaması:** Önce kuleler mi, önce upgrade'ler mi, önce meta mı?
4. **Mevcut sistem refactor'u gerekiyor mu?** (örn. `EnemyCommand` benzeri sinerji event sistemi)

Bu sorular yanıtlandıktan sonra kürasyon yapılır → tasarım spec'i yazılır → implementation plan'a geçilir.
