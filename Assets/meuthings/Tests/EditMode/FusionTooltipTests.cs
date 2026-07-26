using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class FusionTooltipTests
{
    [Test]
    public void BuildStackLine_YalnizTaban_SadeceAdiDoner()
    {
        Assert.AreEqual("Kartal",
            FusionTooltip.BuildStackLine("Kartal", null, null, false));
    }

    [Test]
    public void BuildStackLine_TabanArtiKuplerSonucsuz_OkYok()
    {
        var cubes = new List<string> { "Kurt" };
        Assert.AreEqual("Kartal ▸ +Kurt",
            FusionTooltip.BuildStackLine("Kartal", cubes, null, false));
    }

    [Test]
    public void BuildStackLine_TamYildiz_SonucGosterilir()
    {
        var cubes = new List<string> { "Kurt", "Umay" };
        Assert.AreEqual("Kartal ▸ +Kurt +Umay → Tulpar",
            FusionTooltip.BuildStackLine("Kartal", cubes, "Tulpar", false));
    }

    [Test]
    public void BuildStackLine_UyanmamisYildiz_SonucGizli()
    {
        var cubes = new List<string> { "Kurt", "Umay" };
        Assert.AreEqual("Kartal ▸ +Kurt +Umay → ?",
            FusionTooltip.BuildStackLine("Kartal", cubes, "Tulpar", true),
            "Uyanmamis yildiz recete adini sizdirmamali");
    }

    [Test]
    public void BuildStackLine_BosTabanVeKup_SoruIsareti()
    {
        var cubes = new List<string> { null };
        Assert.AreEqual("? ▸ +?",
            FusionTooltip.BuildStackLine(null, cubes, null, false));
    }

    [Test]
    public void ModifierSuffix_HepsiSifir_BosDoner()
    {
        Assert.AreEqual("", FusionTooltip.ModifierSuffix(new ResolvedModifiers()));
    }

    [Test]
    public void ModifierSuffix_SifirOlmayanAlanlar_Listelenir()
    {
        var m = new ResolvedModifiers { damageBonus = 0.2f, slowBonus = 0.3f };
        Assert.AreEqual(" (+hasar +yavaşlatma)", FusionTooltip.ModifierSuffix(m));
    }

    [Test]
    public void ModifierSuffix_ManaIndirimi_NegatifIsaretle()
    {
        var m = new ResolvedModifiers { manaCostReduction = 0.1f };
        Assert.AreEqual(" (-mana)", FusionTooltip.ModifierSuffix(m));
    }
}
