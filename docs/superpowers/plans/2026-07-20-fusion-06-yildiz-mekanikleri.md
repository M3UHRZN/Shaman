# Faz 6 — Yıldız Özel Mekanikleri — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce `superpowers:writing-plans` ile güncel koda karşı detaylandırılır, `READY` işaretlenir. Detaylandırmada bu faz gerekirse 2'ye bölünebilir (6a: DoT + basit yıldızlar, 6b: Tengri/Kök Böri/Kam).

**Hedef:** Faz 4'te v0 statlarla gelen yıldızlara gerçek kimlik mekaniklerini ver (FUSION_DESIGN §7-§8): Semrük AoE patlama, Tulpar hız+menzil, Bozkurt çılgınlık yığması, Asena kanama+slow, Hüma öldürünce mana iadesi, Tengri periyodik zincir yıldırım, Kök Böri çok hedefli parçalama, Kam üç-totem karması + Ritual sırasında güçlenme. (Ak Ana Faz 7, Ötüken Ana Faz 8.)

**Önkoşul:** Faz 4 (yıldız kimlik/attack-set altyapısı). Asena/Kam slow kullanır → Faz 3.

> **ZORUNLU ÖNKOŞUL (Faz 3 final review, kullanıcı onaylı — Omurga #14):** Bu faz slow yolunu yükleyen ilk faz. Başlamadan ÖNCE `PassiveAoEAttackBehaviour` (oyuncu slow-aura'sı, `Combat/Attacks/PassiveAoE`, satır ~121/~162) düzeltilmeli: GPU'ya doğrudan `SetSpeedMultiplier` yazıp SlowTable'ı baypas ediyor → oyuncu aura'sı + totem-slow aynı düşmanda birbirini eziyor (CANLI bug; `Aura.asset` slowPercentage 0.25 dağıtılmış). Sürekli-aura GPU slow yolunu `EnemySlowSystem.ApplySlow`'a birleştir (sürekli aurayı tick-başına kısa-süreli apply modeline çevir) ki SlowTable gerçek tek yazıcı olsun. Ayrıca: SlowTable kaynak-agnostik (merge eder) → Asena DoT'u KENDİ timer'ını tutmalı, SlowTable entry'sine binmemeli. Bu düzeltme Faz 6 writing-plans detaylandırmasının ilk task'ı olmalı.

## Kapsam

- IN: merkezi **EnemyDotSystem** (GPU düşmana süreli hasar — `proxy.TakeDamage` tick'leri, CLAUDE.md kuralı: HP'ye dokunma), yeni `TowerAttackData` türevleri + davranışları, kill-attribution (Hüma), Bozkurt frenzy state'i, Tengri zinciri (`GetEnemiesInRadius` ile sıçrama), Kam'ın `GameStateManager.OnGameStateChanged` Ritual buff'ı, her yıldızın attack SO asset'leri.
- OUT: Ak Ana/Ötüken (kendi fazları), balans ince ayarı (placeholder değerler + Faz 9).

## Dosya Haritası (öngörü)

- Create: `Assets/meuthings/Scripts/Enemy/EnemyDotSystem.cs` (merkezi ticker; kaynak başına stack kuralları detaylandırmada — v1 öneri: kaynak-bağımsız, süre yenileyen tek DoT kanalı "kanama" + "yanma")
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerAoEProjectileData.cs` + davranışı (Semrük — vuruş noktasında `GetEnemiesInRadius` patlaması) — VEYA mevcut splash upgrade altyapısının attack-data'ya taşınması; detaylandırmada karar
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerChainLightningData.cs` + davranışı (Tengri — periyodik, N sıçrama, sıçrama başına hasar azalması)
- Create: `Assets/meuthings/Scripts/Building/Attacks/TowerMultiShardData.cs` + davranışı (Kök Böri — aynı anda M hedefe parçalama; mevcut multi-target altyapısına bakılır)
- Modify: `TowerProjectileAttack`/behaviour'lar — on-hit hook'ları (DoT, slow zaten Faz 3'te), on-kill hook (Hüma mana iadesi; kill attribution: `proxy.TakeDamage` sonrası ölüm kontrolü — detaylandırmada `EnemyGPUManager.OnEnemyGPUDeath` + son-vuran kaydı incelenir; mevcut `_hasManaSiphon` altyapısı emsal)
- Create: `Assets/meuthings/Scripts/Building/BozkurtFrenzy.cs` (her vuruşta kısa süreli saldırı hızı yığması — cap `ModifierMath.ATTACK_SPEED_CAP` ile paylaşımlı mı ayrı mı: detaylandırma kararı, öneri: ayrı iç cap)
- Create: `Assets/meuthings/Scripts/Building/KamRitualBuff.cs` (`OnGameStateChanged` dinler; Ritual_Wave'de çarpan; `OnDestroy` unsubscribe zorunlu)
- Asset: 8 yıldızın attack SO'ları + stat girişleri

## Interface Sözleşmeleri

```csharp
public static class EnemyDotSystem
{
    public enum DotChannel { Bleed, Burn }   // Asena=Bleed; Ak Ana/Ötüken (Faz 7-8) Burn'ü yeniden kullanır
    public static void ApplyDot(EnemyProxy proxy, DotChannel channel, float dps, float duration);
}
```

- DoT hasarı YALNIZ `proxy.TakeDamage` ile yazılır; despawn/ölüm temizliği `OnEnemyGPUDeath` aboneliğiyle.
- Faz 7-8 bu sistemin `Burn` kanalını tüketecek — API burada sabitlenir.
- Yeni attack tipleri `ConfigureAttackBehaviours`'taki tip eşlemesine eklenir (if-zinciri 3+ tipe çıkınca küçük bir tip→component kayıt tablosuna çevirme refactor'ı bu faza dahil edilebilir — detaylandırma kararı).

## Görevler (kaba)

- [ ] EnemyDotSystem + ölüm/despawn temizliği + (mümkünse saf kısmına EditMode testi)
- [ ] Hüma: on-kill mana iadesi (tam sayı kuralları — `AddMana` floor)
- [ ] Semrük AoE + Tulpar stat seti
- [ ] Bozkurt frenzy + Asena kanama
- [ ] Tengri zincir yıldırım + Kök Böri parçalama
- [ ] Kam: karma set + Ritual_Wave buff
- [ ] Her yıldız için playmode duman testi (kimlik hissediliyor mu) + `read_console` temiz

## Kabul Kriterleri

1. 8 yıldızın her biri tabloda yazan davranışı sahnede gösteriyor (§7-§8 kimlik sütunu).
2. DoT/slow/frenzy süreleri düşman despawn'ında sızıntı bırakmıyor (5 dk soak testinde tablo boyutu sabit).
3. Hüma yalnız SON VURUŞU kendisinin yaptığı ölümde mana alıyor; Kam buff'ı Ritual bitince kalkıyor.
4. Artık-modifier'lı formlar (ör. "Semrük + saldırı hızı", §8 satır 2) yıldız mekaniği + modifier'ı birlikte taşıyor.

## Keşif Notları / Riskler

- GPU düşman ölüm attribution'ı hassas: `TakeDamage` çağrısı ölümü tetiklediyse çağıran kule bellidir (senkron yol var mı `EnemyProxy.TakeDamage` içinde bakılacak); asenkron olan tek yol readback — detaylandırmada doğrula.
- Tengri "periyodik" — saldırı cooldown döngüsünün dışında kendi zamanlayıcısı olabilir; `_nextLogicUpdateTime` throttle deseni kullanılmalı.
- Kök Böri "en yüksek DPS" — TowerDamageCoordinator claim sistemiyle çoklu hedef etkileşimi gözden geçirilmeli (aşırı claim düşmanları diğer kulelerden çalmasın).
