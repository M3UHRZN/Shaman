# Faz 3 — Totem Taban Kimlikleri (Slow Sistemi + Umay Aurası) — Plan Taslağı

> **Durum: TASLAK** — Uygulamadan önce bu dosya `superpowers:writing-plans` ile **güncel koda karşı** task/adım/kod seviyesinde detaylandırılır ve `READY` işaretlenir. Buradaki kapsam ve interface sözleşmeleri bağlayıcıdır.

**Hedef:** Üç totemin arketiplerini gerçek kimliklere dönüştür (FUSION_DESIGN §6): Kartal = uzun menzil/yüksek tek-hedef/yavaş; Kurt = kısa-orta menzil/çok hızlı/düşük hasar; Umay = orta + vuruşta slow + yakın kulelere mana rejeni aurası. Bunun için iki yeni mekanik altyapısı kurulur: **GPU düşman slow sistemi** ve **kule aurası**.

**Önkoşul:** Faz 2 (stack çarpanları + `ModifierMath.EffectiveSlow` hazır ve boşta bekliyor).

## Kapsam

- IN: EnemySlowSystem (GPU düşman, süre yenileyen slow), attack pipeline'ına on-hit slow hook'u, Umay mana rejeni aurası (kendine değil — §5), üç totemin attack SO setlerinin/statlarının arketiplere göre kurulması (placeholder balans).
- OUT: yıldız kimlikleri (Faz 4+), DoT/kanama (Faz 6 — Asena ile gelir), CPU `Enemy` slow desteği (legacy; detaylandırmada `Enemy.SetSpeedMultiplier` benzeri API var mı bakılır, yoksa v1 GPU-only + not).

## Dosya Haritası (öngörü — detaylandırmada doğrulanır)

- Create: `Assets/meuthings/Scripts/Enemy/EnemySlowSystem.cs` (merkezi; `EnemyProxy.SetSpeedMultiplier` + süre takibi)
- Create: `Assets/meuthings/Scripts/Building/TowerManaAura.cs` (Umay aurası — throttled tick)
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerAttackData.cs` (`baseSlowOnHit`, `baseSlowDuration` alanları) VEYA `TowerData` — karar: saldırıya ait olduğundan `TowerAttackData`
- Modify: `Assets/meuthings/Scripts/Building/Attacks/TowerProjectileAttack.cs` (hasar uygulanan noktada slow uygula)
- Modify: `Assets/meuthings/Scripts/Building/TowerData.cs` (`manaAuraRegenPerSecond`, `manaAuraRadius` — Umay > 0)
- Modify: `Assets/meuthings/Scripts/Building/Tower.cs` (Initialize'da aura component'i koşullu ekle)
- Asset: Kartal/Kurt/Umay attack SO'ları (`Resources`? — TowerAttackData asset'lerinin mevcut konumu detaylandırmada bulunur) + stat girişleri

## Interface Sözleşmeleri

```csharp
// Merkezi slow sistemi — vuruş süreyi YENİLER, yığmaz (§5).
// Kule ARASI birleşim v1 kararı (roadmap risk notu): en güçlü slow kazanır.
public static class EnemySlowSystem
{
    // slowPercent: 0.40 = %40 yavaşlama (cap'lenmiş nihai değer — çağıran ModifierMath.EffectiveSlow kullanır)
    public static void ApplySlow(EnemyProxy proxy, float slowPercent, float duration);
    public static void Tick();               // EnemyGPUManager veya kendi runner'ı çağırır — süresi bitenleri 1.0'a döndürür
}

// Attack tarafı (TowerAttackBehaviour'a eklenir):
protected float GetEffectiveSlowOnHit()   // ModifierMath.EffectiveSlow(BaseData.baseSlowOnHit, ownerTower.StackModifiers)
protected float GetEffectiveSlowDuration() // max(BaseData.baseSlowDuration, StackModifiers.slowDuration)
```

- `TowerManaAura`: 1 sn'lik tick; `GridSystem.Instance.GetAllTowers()` üzerinden menzil filtresi (`sqrMagnitude`), **kendisi hariç** (§5); `tower.AddMana(int)` tam sayı kuralına uyar (birikim accumulator).
- Slow'un GPU'ya yazımı YALNIZ `proxy.SetSpeedMultiplier` üzerinden (CLAUDE.md gotcha 5a — komut buffer'ı zaten bunu yapıyor; yeni GPU alanı GEREKMEZ).

## Görevler (kaba — detaylandırmada task/step'e açılır)

- [ ] EnemySlowSystem + süre yenileme/en-güçlü-kazanır kuralı + ölüm/despawn temizliği (`OnEnemyGPUDeath` aboneliği, `OnDestroy` unsubscribe)
- [ ] TowerAttackData slow alanları + TowerAttackBehaviour GetEffectiveSlow* + TowerProjectileAttack hit noktasına bağlama
- [ ] TowerManaAura + TowerData aura alanları + Umay'a bağlama
- [ ] Üç totem attack SO/stat seti (arketip placeholder balansı; Kartal cooldown uzun/menzil yüksek, Kurt tersi, Umay orta + slow değerleri §6: %15/1.5sn öneri)
- [ ] Playmode doğrulama: Umay vuruşu düşmanı görünür yavaşlatıyor, süre doluncа normale dönüyor, ikinci vuruş süreyi tazeliyor; Umay yanındaki kule mana kazanıyor, Umay kendisi kazanmıyor; Kurt küpü eklenen Umay daha hızlı atıyor

## Kabul Kriterleri

1. Slow: tek Umay vuruşu %15 slow (taban) uygular; Umay+Umay küplü stack `EffectiveSlow` ile cap'e kadar çıkar; süre biten düşman tam hıza döner; despawn edilen proxy slow tablosunda sızıntı bırakmaz.
2. Aura: yalnız menzildeki DİĞER kulelere, tam sayı mana, pasif kuleyi uyandırabilir (`AddMana` mevcut davranışı).
3. Üç totem hissedilir biçimde farklı oynanıyor (menzil/tempo/hasar profilleri).
4. EditMode testleri: slow birleşim/süre kuralı saf kısmı FusionCore'a taşınabiliyorsa testli (detaylandırmada karar).

## Keşif Notları / Riskler

- `EnemyProxy.SetSpeedMultiplier` çağrısının komut buffer'ında SET semantiği mi ADD mi — detaylandırmada `EnemyGPUManager.ApplyCommands` kernel'inden doğrulanmalı (üst üste slow yazımı çifte yavaşlatma yaratmamalı).
- Aura mana tam sayı ekonomisi (`AddMana` floor) — 1sn tick + accumulator ile kayıpsız.
- `TowerDamageCoordinator` claim sistemi slow'lu hedeflerde davranış değiştirmez (slow hasar değil) — dokunma.
