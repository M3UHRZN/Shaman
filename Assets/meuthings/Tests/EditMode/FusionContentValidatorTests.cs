using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class FusionContentValidatorTests
{
    private static RecipeInput R(string key, string b, string a, string ub, string res)
        => new RecipeInput(key, b, a, ub, res);

    private static SkillNodeInput N(string id, string type, bool hasTarget, params string[] prereq)
        => new SkillNodeInput(id, type, hasTarget, new List<string>(prereq));

    // ---- Reçete ----

    [Test]
    public void Recipes_GecerliRecete_SorunYok()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateRecipes(
            new[] { R("Tulpar", "Kartal", "Kurt", "Umay", "Tulpar") }, issues);
        Assert.AreEqual(0, issues.Count);
    }

    [Test]
    public void Recipes_BosZorunluAlanlar_UcSorun()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateRecipes(
            new[] { R("Bozuk", null, null, null, null) }, issues);
        // baseTotem boş + upperA boş + resultTower boş
        Assert.AreEqual(3, issues.Count);
    }

    [Test]
    public void Recipes_UpperBDoluUpperABos_UyariVerir()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateRecipes(
            new[] { R("Ters", "Kartal", null, "Umay", "Tulpar") }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("upperB dolu ama upperA boş")));
    }

    [Test]
    public void Recipes_AyniGirdiFarkliRecete_CakismaTespit()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateRecipes(new[]
        {
            R("A", "Kartal", "Kurt", "Umay", "Tulpar"),
            R("B", "Kartal", "Umay", "Kurt", "Semruk")   // aynı girdi (sırasız), farklı sonuç
        }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("aynı girdiye sahip")));
    }

    // ---- Skill node ----

    [Test]
    public void Nodes_GecerliAgac_SorunYok()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateSkillNodes(new[]
        {
            N("kok", "TowerUnlock", true),
            N("tulpar", "FusionUnlock", true, "kok")
        }, issues);
        Assert.AreEqual(0, issues.Count);
    }

    [Test]
    public void Nodes_HedefsizNode_UyariVerir()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateSkillNodes(
            new[] { N("bos", "FusionUnlock", false) }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("hedef atanmamış")));
    }

    [Test]
    public void Nodes_DanglingOnkosul_UyariVerir()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateSkillNodes(
            new[] { N("a", "TowerUpgrade", true, "yok-boyle-node") }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("geçersiz önkoşul")));
    }

    [Test]
    public void Nodes_DuplikeId_UyariVerir()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateSkillNodes(new[]
        {
            N("ayni", "TowerUpgrade", true),
            N("ayni", "TowerUpgrade", true)
        }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("tekrar ediyor")));
    }

    [Test]
    public void Nodes_KendiniOnkosul_UyariVerir()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateSkillNodes(
            new[] { N("dongu", "TowerUpgrade", true, "dongu") }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("kendini önkoşul")));
    }

    [Test]
    public void Nodes_BosId_UyariVerir()
    {
        var issues = new List<string>();
        FusionContentValidator.ValidateSkillNodes(
            new[] { N("", "TowerUpgrade", true) }, issues);
        Assert.IsTrue(issues.Exists(s => s.Contains("nodeId boş")));
    }
}
