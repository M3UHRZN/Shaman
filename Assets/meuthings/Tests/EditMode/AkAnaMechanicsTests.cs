using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

public class AkAnaMechanicsTests
{
    private static AkAnaNode N(int key, float x, float z, long order, float range = 8f)
        => new AkAnaNode(key, x, z, range, order);

    [Test]
    public void Pairing_IkiMenzilIciDugum_TekCiftKurulur()
    {
        var nodes = new[] { N(1, 0f, 0f, 1), N(2, 5f, 0f, 2) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(1, 2) }, pairs);
    }

    [Test]
    public void Pairing_TekYonluMenzil_CiftKurulmaz()
    {
        var nodes = new[] { N(1, 0f, 0f, 1, 8f), N(2, 6f, 0f, 2, 4f) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        Assert.AreEqual(0, pairs.Count);
    }

    [Test]
    public void Pairing_A_B_Gorur_B_CyiSecer_YalnizBCKurulur()
    {
        var nodes = new[] { N(1, 0f, 0f, 1), N(2, 5f, 0f, 2), N(3, 6f, 0f, 3) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(2, 3) }, pairs);
    }

    [Test]
    public void Pairing_EsitMesafe_ErkenYerlesenKazanir()
    {
        var nodes = new[] { N(1, 0f, 0f, 30), N(2, -2f, 0f, 20), N(3, 2f, 0f, 10) };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(1, 3) }, pairs);
    }

    [Test]
    public void Pairing_DortDugum_HerDugumEnFazlaBirCifteGirer()
    {
        var nodes = new[]
        {
            N(1, 0f, 0f, 1), N(2, 1f, 0f, 2),
            N(3, 10f, 0f, 3), N(4, 11f, 0f, 4)
        };
        var pairs = new List<AkAnaPair>();
        MutualNearestPairing.Compute(nodes, pairs);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(1, 2), new AkAnaPair(3, 4) }, pairs);
    }

    [Test]
    public void Pairing_InputSirasiDegisseDeAyniKeyCiftleriDoner()
    {
        var first = new[] { N(1, 0f, 0f, 1), N(2, 1f, 0f, 2), N(3, 10f, 0f, 3), N(4, 11f, 0f, 4) };
        var reversed = new[] { first[3], first[2], first[1], first[0] };
        var a = new List<AkAnaPair>();
        var b = new List<AkAnaPair>();
        MutualNearestPairing.Compute(first, a);
        MutualNearestPairing.Compute(reversed, b);
        CollectionAssert.AreEqual(a, b);
    }
}
