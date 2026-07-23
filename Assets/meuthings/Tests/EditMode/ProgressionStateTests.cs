using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class ProgressionStateTests
{
    private static ProgressionState New() => new ProgressionState("Kartal");

    [Test]
    public void Yeni_BaslangicTotemiAcik()
    {
        Assert.IsTrue(New().IsTotemUnlocked("Kartal"));
    }

    [Test]
    public void Yeni_DigerTotemlerKilitli()
    {
        ProgressionState state = New();
        Assert.IsFalse(state.IsTotemUnlocked("Kurt"));
        Assert.IsFalse(state.IsTotemUnlocked("Umay"));
    }

    [Test]
    public void Yeni_BaslangicTotemiYoksaHicbiriAcikDegil()
    {
        var state = new ProgressionState(null);
        Assert.IsFalse(state.IsTotemUnlocked("Kartal"));
        Assert.AreEqual(0, state.UnlockedTotems.Count);
    }

    [Test]
    public void Yeni_Kat1Acik_Kat2ve3Kilitli()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.IsStackHeightUnlocked(1));
        Assert.IsFalse(state.IsStackHeightUnlocked(2));
        Assert.IsFalse(state.IsStackHeightUnlocked(3));
    }

    [Test]
    public void IsStackHeightUnlocked_UcUstuHerZamanKapali()
    {
        ProgressionState state = New();
        state.UnlockStackHeight(2);
        state.UnlockStackHeight(3);
        Assert.IsFalse(state.IsStackHeightUnlocked(4));
        Assert.IsTrue(state.IsStackHeightUnlocked(0));
    }

    [Test]
    public void UnlockTotem_IlkCagriTrue_IkinciCagriFalse()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.UnlockTotem("Kurt"));
        Assert.IsFalse(state.UnlockTotem("Kurt"));
        Assert.IsTrue(state.IsTotemUnlocked("Kurt"));
    }

    [Test]
    public void UnlockTotem_BaslangicTotemiIcinFalse()
    {
        Assert.IsFalse(New().UnlockTotem("Kartal"));
    }

    [Test]
    public void UnlockTotem_BosAnahtarFalse()
    {
        ProgressionState state = New();
        Assert.IsFalse(state.UnlockTotem(null));
        Assert.IsFalse(state.UnlockTotem(""));
        Assert.IsFalse(state.IsTotemUnlocked(null));
    }

    [Test]
    public void UnlockRecipe_IlkCagriTrue_IkinciCagriFalse()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.UnlockRecipe("Recipe_Semruk"));
        Assert.IsFalse(state.UnlockRecipe("Recipe_Semruk"));
        Assert.IsTrue(state.IsRecipeUnlocked("Recipe_Semruk"));
    }

    [Test]
    public void IsRecipeUnlocked_AcilmamisRecete_False()
    {
        Assert.IsFalse(New().IsRecipeUnlocked("Recipe_Tengri"));
    }

    [Test]
    public void UnlockStackHeight_IkiVeUc_Calisir()
    {
        ProgressionState state = New();
        Assert.IsTrue(state.UnlockStackHeight(2));
        Assert.IsTrue(state.IsStackHeightUnlocked(2));
        Assert.IsTrue(state.UnlockStackHeight(3));
        Assert.IsTrue(state.IsStackHeightUnlocked(3));
    }

    [Test]
    public void UnlockStackHeight_TekrarCagriFalse()
    {
        ProgressionState state = New();
        state.UnlockStackHeight(2);
        Assert.IsFalse(state.UnlockStackHeight(2));
    }

    [Test]
    public void UnlockStackHeight_GecersizYukseklikFalse()
    {
        ProgressionState state = New();
        Assert.IsFalse(state.UnlockStackHeight(1));
        Assert.IsFalse(state.UnlockStackHeight(4));
        Assert.IsFalse(state.UnlockStackHeight(0));
    }

    [Test]
    public void Reset_BaslangicDisiniTemizler()
    {
        ProgressionState state = New();
        state.UnlockTotem("Kurt");
        state.UnlockRecipe("Recipe_Semruk");
        state.UnlockStackHeight(2);

        state.Reset();

        Assert.IsTrue(state.IsTotemUnlocked("Kartal"));
        Assert.IsFalse(state.IsTotemUnlocked("Kurt"));
        Assert.IsFalse(state.IsRecipeUnlocked("Recipe_Semruk"));
        Assert.IsFalse(state.IsStackHeightUnlocked(2));
    }

    [Test]
    public void LoadFrom_OncekiDurumuEzer()
    {
        ProgressionState state = New();
        state.UnlockTotem("Kurt");
        state.UnlockRecipe("Recipe_Semruk");

        state.LoadFrom(new List<string> { "Umay" },
                       new List<string> { "Recipe_AkAna" }, true, false);

        Assert.IsFalse(state.IsTotemUnlocked("Kurt"));
        Assert.IsFalse(state.IsRecipeUnlocked("Recipe_Semruk"));
        Assert.IsTrue(state.IsTotemUnlocked("Umay"));
        Assert.IsTrue(state.IsRecipeUnlocked("Recipe_AkAna"));
        Assert.IsTrue(state.IsStackHeightUnlocked(2));
        Assert.IsFalse(state.IsStackHeightUnlocked(3));
    }

    [Test]
    public void LoadFrom_BaslangicTotemiHepKorunur()
    {
        ProgressionState state = New();
        state.LoadFrom(new List<string> { "Kurt" }, null, false, false);
        Assert.IsTrue(state.IsTotemUnlocked("Kartal"));
        Assert.IsTrue(state.IsTotemUnlocked("Kurt"));
    }

    [Test]
    public void LoadFrom_NullListelerGuvenli()
    {
        ProgressionState state = New();
        Assert.DoesNotThrow(() => state.LoadFrom(null, null, false, false));
        Assert.IsTrue(state.IsTotemUnlocked("Kartal"));
    }
}
