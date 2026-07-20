using System;
using System.Collections.Generic;

namespace Shaman.FusionCore
{
    /// <summary>
    /// Tek bir üst küpün stack'e kattığı modifier değerleri (FUSION_DESIGN §6).
    /// TowerData üzerinde serialize edilir; oranlar 0.15 = +%15 biçimindedir.
    /// </summary>
    [Serializable]
    public struct ModifierContribution
    {
        public float damageBonus;
        public float rangeBonus;
        public float attackSpeedBonus;
        public float slowBonus;
        public float slowDuration;
        public float manaCostReduction;
    }

    /// <summary>
    /// Üst küp katkılarının HAM toplamı. Cap'ler burada değil,
    /// tüketim noktasındaki çarpan fonksiyonlarında uygulanır (Omurga #4).
    /// </summary>
    public struct ResolvedModifiers
    {
        public float damageBonus;
        public float rangeBonus;
        public float attackSpeedBonus;
        public float slowBonus;
        public float slowDuration;
        public float manaCostReduction;
    }

    /// <summary>
    /// Modifier birleşim matematiği (FUSION_DESIGN §5).
    /// Toplamsal birleşim: final = baz × (1 + Σbonus). Saf mantık — Unity bağımlılığı yok.
    /// </summary>
    public static class ModifierMath
    {
        // Placeholder cap'ler (§5) — playtest ile ayarlanır
        public const float ATTACK_SPEED_CAP = 0.60f;
        public const float SLOW_CAP = 0.60f;
        public const float MANA_REDUCTION_CAP = 0.30f;

        /// <summary>Katkıları toplar; slow süresi max alınır, cap uygulanmaz.</summary>
        public static ResolvedModifiers Accumulate(IReadOnlyList<ModifierContribution> contributions)
        {
            var r = new ResolvedModifiers();
            if (contributions == null) return r;

            for (int i = 0; i < contributions.Count; i++)
            {
                var c = contributions[i];
                r.damageBonus += c.damageBonus;
                r.rangeBonus += c.rangeBonus;
                r.attackSpeedBonus += c.attackSpeedBonus;
                r.slowBonus += c.slowBonus;
                r.manaCostReduction += c.manaCostReduction;
                if (c.slowDuration > r.slowDuration) r.slowDuration = c.slowDuration;
            }
            return r;
        }

        /// <summary>Kat çarpanı × (1 + hasar bonusu). heightMultiplier: FusionBalance'tan gelir.</summary>
        public static float DamageMultiplier(ResolvedModifiers m, float heightMultiplier)
            => heightMultiplier * (1f + m.damageBonus);

        /// <summary>Saldırı hızı bonusu cap'lenir; cooldown çarpanı = 1 / (1 + hız).</summary>
        public static float CooldownMultiplier(ResolvedModifiers m)
            => 1f / (1f + Math.Min(m.attackSpeedBonus, ATTACK_SPEED_CAP));

        public static float RangeMultiplier(ResolvedModifiers m)
            => 1f + m.rangeBonus;

        /// <summary>Mana indirimi cap'lenir; maliyet çarpanı = 1 - indirim.</summary>
        public static float ManaCostMultiplier(ResolvedModifiers m)
            => 1f - Math.Min(m.manaCostReduction, MANA_REDUCTION_CAP);

        /// <summary>Taban slow + küp slow toplamı, tek noktada cap'lenir (§5).</summary>
        public static float EffectiveSlow(float baseSlow, ResolvedModifiers m)
            => Math.Min(baseSlow + m.slowBonus, SLOW_CAP);
    }
}
