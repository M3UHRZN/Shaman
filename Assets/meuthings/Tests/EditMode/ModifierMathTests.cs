using NUnit.Framework;
using System.Collections.Generic;
using Shaman.FusionCore;

public class ModifierMathTests
{
    // Kartal küpü: +%15 hasar, +%25 menzil (FUSION_DESIGN §6)
    private static ModifierContribution Kartal() => new ModifierContribution
    { damageBonus = 0.15f, rangeBonus = 0.25f };

    // Kurt küpü: +%30 saldırı hızı
    private static ModifierContribution Kurt() => new ModifierContribution
    { attackSpeedBonus = 0.30f };

    // Umay küpü: %25 slow (1.5sn), -%15 saldırı mana maliyeti
    private static ModifierContribution Umay() => new ModifierContribution
    { slowBonus = 0.25f, slowDuration = 1.5f, manaCostReduction = 0.15f };

    [Test]
    public void Accumulate_IkiKartal_HasarVeMenzilToplanir()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kartal(), Kartal() });
        Assert.AreEqual(0.30f, r.damageBonus, 1e-5f);   // §5: 2× Kartal = +%30 hasar
        Assert.AreEqual(0.50f, r.rangeBonus, 1e-5f);    // +%50 menzil
    }

    [Test]
    public void Accumulate_BosListe_SifirDoner()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution>());
        Assert.AreEqual(0f, r.damageBonus);
        Assert.AreEqual(0f, r.attackSpeedBonus);
    }

    [Test]
    public void Accumulate_SlowSuresi_MaksimumAlinir()
    {
        var uzun = new ModifierContribution { slowBonus = 0.1f, slowDuration = 2.5f };
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Umay(), uzun });
        Assert.AreEqual(0.35f, r.slowBonus, 1e-5f);     // ham toplam (cap'siz)
        Assert.AreEqual(2.5f, r.slowDuration, 1e-5f);
    }

    [Test]
    public void CooldownMultiplier_SaldiriHiziCapPlusYuzdeAltmis()
    {
        // 3× Kurt teorik +%90 ama cap +%60 → çarpan 1/1.6
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kurt(), Kurt(), Kurt() });
        Assert.AreEqual(1f / 1.6f, ModifierMath.CooldownMultiplier(r), 1e-5f);
    }

    [Test]
    public void EffectiveSlow_CapYuzdeAltmis()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Umay(), Umay() });
        // taban %15 + %50 küp = %65 → cap %60 (§5 örneği: %15+%25=%40 cap altı)
        Assert.AreEqual(0.60f, ModifierMath.EffectiveSlow(0.15f, r), 1e-5f);
        var tek = ModifierMath.Accumulate(new List<ModifierContribution> { Umay() });
        Assert.AreEqual(0.40f, ModifierMath.EffectiveSlow(0.15f, tek), 1e-5f);
    }

    [Test]
    public void ManaCostMultiplier_CapYuzdeOtuz()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Umay(), Umay(), Umay() });
        // -%45 teorik → cap -%30 → çarpan 0.70
        Assert.AreEqual(0.70f, ModifierMath.ManaCostMultiplier(r), 1e-5f);
    }

    [Test]
    public void DamageMultiplier_KatCarpaniIleBirlesir()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kartal(), Kartal() });
        // 3 katlı stack (×1.4) + %30 bonus → 1.4 × 1.30 = 1.82
        Assert.AreEqual(1.82f, ModifierMath.DamageMultiplier(r, 1.4f), 1e-5f);
    }

    [Test]
    public void RangeMultiplier_YuzdeArtis()
    {
        var r = ModifierMath.Accumulate(new List<ModifierContribution> { Kartal() });
        Assert.AreEqual(1.25f, ModifierMath.RangeMultiplier(r), 1e-5f);
    }
}
