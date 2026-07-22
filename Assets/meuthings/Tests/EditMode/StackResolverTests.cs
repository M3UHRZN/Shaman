using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class StackResolverTests
{
    private static List<RecipeDef> Recipes() => new List<RecipeDef>
    {
        R("Recipe_Semruk",    "Kartal", new[] { "Kartal" },           "Semruk"),
        R("Recipe_Tulpar",    "Kartal", new[] { "Kurt" },             "Tulpar"),
        R("Recipe_Bozkurt",   "Kurt",   new[] { "Kurt" },             "Bozkurt"),
        R("Recipe_Asena",     "Kurt",   new[] { "Umay" },             "Asena"),
        R("Recipe_Huma",      "Umay",   new[] { "Kartal" },           "Huma"),
        R("Recipe_AkAna",     "Umay",   new[] { "Umay" },             "AkAna"),
        R("Recipe_Tengri",    "Kartal", new[] { "Kartal", "Kartal" }, "Tengri"),
        R("Recipe_KokBori",   "Kurt",   new[] { "Kurt", "Kurt" },     "KokBori"),
        R("Recipe_Kam",       "Umay",   new[] { "Kartal", "Kurt" },   "Kam"),
        R("Recipe_OtukenAna", "Umay",   new[] { "Umay", "Umay" },     "OtukenAna")
    };

    private static RecipeDef R(string recipeKey, string baseKey, string[] uppers, string resultKey)
        => new RecipeDef { recipeKey = recipeKey, baseKey = baseKey, upperKeys = uppers, resultKey = resultKey };

    private static TestCaseData C(string baseKey, string[] uppers, string expectedKey,
        ResolveKind expectedKind, params string[] leftovers)
        => new TestCaseData(baseKey, uppers, expectedKey, expectedKind, leftovers);

    private static HashSet<string> AllUnlocked()
        => new HashSet<string>(Recipes().ConvertAll(r => r.recipeKey));

    private static readonly object[] TableCases =
    {
        C("Kartal", new[]{"Kartal"}, "Semruk", ResolveKind.FullStar),
        C("Kartal", new[]{"Kurt"},   "Tulpar", ResolveKind.FullStar),
        C("Kartal", new[]{"Umay"},   "Kartal", ResolveKind.Derived, "Umay"),
        C("Kurt",   new[]{"Kartal"}, "Kurt",   ResolveKind.Derived, "Kartal"),
        C("Kurt",   new[]{"Kurt"},   "Bozkurt",ResolveKind.FullStar),
        C("Kurt",   new[]{"Umay"},   "Asena",  ResolveKind.FullStar),
        C("Umay",   new[]{"Kartal"}, "Huma",   ResolveKind.FullStar),
        C("Umay",   new[]{"Kurt"},   "Umay",   ResolveKind.Derived, "Kurt"),
        C("Umay",   new[]{"Umay"},   "AkAna",  ResolveKind.FullStar),

        C("Kartal", new[]{"Kartal","Kartal"}, "Tengri",    ResolveKind.FullStar),
        C("Kartal", new[]{"Kartal","Kurt"},   "Semruk",    ResolveKind.SubPairStar, "Kurt"),
        C("Kartal", new[]{"Kartal","Umay"},   "Semruk",    ResolveKind.SubPairStar, "Umay"),
        C("Kartal", new[]{"Kurt","Kurt"},     "Tulpar",    ResolveKind.SubPairStar, "Kurt"),
        C("Kartal", new[]{"Kurt","Umay"},     "Tulpar",    ResolveKind.SubPairStar, "Umay"),
        C("Kartal", new[]{"Umay","Umay"},     "Kartal",    ResolveKind.Derived, "Umay", "Umay"),
        C("Kurt",   new[]{"Kartal","Kartal"}, "Kurt",      ResolveKind.Derived, "Kartal", "Kartal"),
        C("Kurt",   new[]{"Kartal","Kurt"},   "Bozkurt",   ResolveKind.SubPairStar, "Kartal"),
        C("Kurt",   new[]{"Kartal","Umay"},   "Asena",     ResolveKind.SubPairStar, "Kartal"),
        C("Kurt",   new[]{"Kurt","Kurt"},     "KokBori",   ResolveKind.FullStar),
        C("Kurt",   new[]{"Kurt","Umay"},     "Bozkurt",   ResolveKind.SubPairStar, "Umay"),
        C("Kurt",   new[]{"Umay","Umay"},     "Asena",     ResolveKind.SubPairStar, "Umay"),
        C("Umay",   new[]{"Kartal","Kartal"}, "Huma",      ResolveKind.SubPairStar, "Kartal"),
        C("Umay",   new[]{"Kartal","Kurt"},   "Kam",       ResolveKind.FullStar),
        C("Umay",   new[]{"Kartal","Umay"},   "AkAna",     ResolveKind.SubPairStar, "Kartal"),
        C("Umay",   new[]{"Kurt","Kurt"},     "Umay",      ResolveKind.Derived, "Kurt", "Kurt"),
        C("Umay",   new[]{"Kurt","Umay"},     "AkAna",     ResolveKind.SubPairStar, "Kurt"),
        C("Umay",   new[]{"Umay","Umay"},     "OtukenAna", ResolveKind.FullStar)
    };

    [TestCaseSource(nameof(TableCases))]
    public void Resolve_DesignTableRows_BirebirCozulur(string baseKey, string[] uppers,
        string expectedKey, ResolveKind expectedKind, string[] expectedLeftovers)
    {
        ResolveResult result = StackResolver.Resolve(baseKey, uppers, Recipes(), AllUnlocked());

        Assert.AreEqual(expectedKey, result.effectiveKey);
        Assert.AreEqual(expectedKind, result.kind);
        CollectionAssert.AreEqual(expectedLeftovers, result.leftoverUpperKeys);

        if (expectedKind == ResolveKind.Derived) Assert.IsNull(result.matchedRecipeKey);
        else Assert.IsNotNull(result.matchedRecipeKey);
    }

    [Test]
    public void Resolve_UstKupuSirasiTersken_AyniSonuc()
    {
        ResolveResult ileri = StackResolver.Resolve("Umay", new[] { "Kartal", "Kurt" }, Recipes(), AllUnlocked());
        ResolveResult ters = StackResolver.Resolve("Umay", new[] { "Kurt", "Kartal" }, Recipes(), AllUnlocked());

        Assert.AreEqual(ileri.effectiveKey, ters.effectiveKey);
        Assert.AreEqual(ileri.kind, ters.kind);
        Assert.AreEqual(ileri.matchedRecipeKey, ters.matchedRecipeKey);
        CollectionAssert.AreEqual(ileri.leftoverUpperKeys, ters.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_SemrukVeTulparAcikken_AyniTotemOnceliklidir()
    {
        ResolveResult result = StackResolver.Resolve("Kartal", new[] { "Kartal", "Kurt" }, Recipes(), AllUnlocked());

        Assert.AreEqual("Semruk", result.effectiveKey);
        Assert.AreEqual(ResolveKind.SubPairStar, result.kind);
        Assert.AreEqual("Recipe_Semruk", result.matchedRecipeKey);
        CollectionAssert.AreEqual(new[] { "Kurt" }, result.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_SemrukKilitliTulparAcikken_DigerTarifSecilir()
    {
        var unlocked = new HashSet<string> { "Recipe_Tulpar" };
        ResolveResult result = StackResolver.Resolve("Kartal", new[] { "Kartal", "Kurt" }, Recipes(), unlocked);

        Assert.AreEqual("Tulpar", result.effectiveKey);
        Assert.AreEqual(ResolveKind.SubPairStar, result.kind);
        Assert.AreEqual("Recipe_Tulpar", result.matchedRecipeKey);
        CollectionAssert.AreEqual(new[] { "Kartal" }, result.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_TumTariflerKilitliyken_DerivedDoner()
    {
        ResolveResult result = StackResolver.Resolve("Umay", new[] { "Kartal", "Kurt" }, Recipes(), new HashSet<string>());

        Assert.AreEqual("Umay", result.effectiveKey);
        Assert.AreEqual(ResolveKind.Derived, result.kind);
        Assert.IsNull(result.matchedRecipeKey);
        CollectionAssert.AreEqual(new[] { "Kartal", "Kurt" }, result.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_FullStarAcken_SubPairiEzer()
    {
        var unlocked = new HashSet<string> { "Recipe_Tengri", "Recipe_Semruk" };
        ResolveResult result = StackResolver.Resolve("Kartal", new[] { "Kartal", "Kartal" }, Recipes(), unlocked);

        Assert.AreEqual("Tengri", result.effectiveKey);
        Assert.AreEqual(ResolveKind.FullStar, result.kind);
        Assert.AreEqual("Recipe_Tengri", result.matchedRecipeKey);
        CollectionAssert.AreEqual(System.Array.Empty<string>(), result.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_FullStarKilitliyken_SubPaireDuser()
    {
        var unlocked = new HashSet<string> { "Recipe_Semruk" };
        ResolveResult result = StackResolver.Resolve("Kartal", new[] { "Kartal", "Kartal" }, Recipes(), unlocked);

        Assert.AreEqual("Semruk", result.effectiveKey);
        Assert.AreEqual(ResolveKind.SubPairStar, result.kind);
        Assert.AreEqual("Recipe_Semruk", result.matchedRecipeKey);
        CollectionAssert.AreEqual(new[] { "Kartal" }, result.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_NullGirdiler_ExceptionUretmedenDerivedDoner()
    {
        ResolveResult nullUstler = StackResolver.Resolve("Kartal", null, Recipes(), AllUnlocked());
        ResolveResult nullTarifler = StackResolver.Resolve("Kartal", new[] { "Kartal" }, null, AllUnlocked());
        ResolveResult nullAciklar = StackResolver.Resolve("Kartal", new[] { "Kartal" }, Recipes(), null);

        Assert.AreEqual("Kartal", nullUstler.effectiveKey);
        Assert.AreEqual(ResolveKind.Derived, nullUstler.kind);
        CollectionAssert.AreEqual(System.Array.Empty<string>(), nullUstler.leftoverUpperKeys);

        Assert.AreEqual("Kartal", nullTarifler.effectiveKey);
        Assert.AreEqual(ResolveKind.Derived, nullTarifler.kind);
        CollectionAssert.AreEqual(new[] { "Kartal" }, nullTarifler.leftoverUpperKeys);

        Assert.AreEqual("Kartal", nullAciklar.effectiveKey);
        Assert.AreEqual(ResolveKind.Derived, nullAciklar.kind);
        CollectionAssert.AreEqual(new[] { "Kartal" }, nullAciklar.leftoverUpperKeys);
    }

    [Test]
    public void Resolve_AyniOncelikteDuplicateRecipe_VarsaOrdinalTieBreakDeterministiktir()
    {
        List<RecipeDef> recipes = Recipes();
        recipes.Add(R("Recipe_A", "Kartal", new[] { "Kurt" }, "A_Sonuc"));
        recipes.Add(R("Recipe_Z", "Kartal", new[] { "Kurt" }, "Z_Sonuc"));

        var unlocked = new HashSet<string> { "Recipe_A", "Recipe_Z" };
        ResolveResult result = StackResolver.Resolve("Kartal", new[] { "Kurt" }, recipes, unlocked);

        Assert.AreEqual("A_Sonuc", result.effectiveKey);
        Assert.AreEqual(ResolveKind.FullStar, result.kind);
        Assert.AreEqual("Recipe_A", result.matchedRecipeKey);
        CollectionAssert.AreEqual(System.Array.Empty<string>(), result.leftoverUpperKeys);
    }
}
