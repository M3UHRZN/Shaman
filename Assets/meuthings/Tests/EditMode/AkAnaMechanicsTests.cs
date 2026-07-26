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

    [Test]
    public void PairDelta_UzakAnchorEkleninceAyniCiftKorunur()
    {
        var current = new[] { new AkAnaPair(1, 2) };
        var desired = new[] { new AkAnaPair(1, 2) };
        var removed = new List<AkAnaPair>();
        var added = new List<AkAnaPair>();

        AkAnaPairDelta.Compute(current, desired, removed, added);

        Assert.AreEqual(0, removed.Count);
        Assert.AreEqual(0, added.Count);
    }

    [Test]
    public void PairDelta_EsDegisinceYalnizDegisenCiftlerDoner()
    {
        var current = new[] { new AkAnaPair(1, 2), new AkAnaPair(3, 4) };
        var desired = new[] { new AkAnaPair(1, 2), new AkAnaPair(3, 5) };
        var removed = new List<AkAnaPair>();
        var added = new List<AkAnaPair>();

        AkAnaPairDelta.Compute(current, desired, removed, added);

        CollectionAssert.AreEqual(new[] { new AkAnaPair(3, 4) }, removed);
        CollectionAssert.AreEqual(new[] { new AkAnaPair(3, 5) }, added);
    }

    [TestCase(false, false, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(true, true, false)]
    public void Activity_OluVeyaPasifKuleEtkiUretemez(
        bool isDead, bool isPassive, bool expected)
        => Assert.AreEqual(expected, AkAnaActivity.IsOperational(isDead, isPassive));

    [Test]
    public void PointDistance_NoktaSegmentUzerinde_Sifirdir()
        => Assert.AreEqual(0f, SegmentMath.PointToSegmentDistanceSquared(2f, 0f, 0f, 0f, 4f, 0f), 1e-5f);

    [Test]
    public void PointDistance_UcunDisinda_EnYakinUcuKullanir()
        => Assert.AreEqual(4f, SegmentMath.PointToSegmentDistanceSquared(6f, 0f, 0f, 0f, 4f, 0f), 1e-5f);

    [Test]
    public void SegmentDistance_KesisenSegmentler_Sifirdir()
        => Assert.AreEqual(0f, SegmentMath.SegmentToSegmentDistanceSquared(
            0f, 0f, 4f, 0f, 2f, -2f, 2f, 2f), 1e-5f);

    [Test]
    public void SegmentDistance_ParalelSegmentler_DogruKareMesafeyiDoner()
        => Assert.AreEqual(9f, SegmentMath.SegmentToSegmentDistanceSquared(
            0f, 0f, 4f, 0f, 0f, 3f, 4f, 3f), 1e-5f);

    [Test]
    public void Shield_BesMermiyiYutar_AltincidaKapali()
    {
        var shield = new AkAnaShieldState();
        shield.Reset(5, 4f);
        for (int i = 0; i < 5; i++) Assert.IsTrue(shield.TryAbsorb(0f));
        Assert.IsFalse(shield.TryAbsorb(0f));
        Assert.AreEqual(0, shield.Remaining);
    }

    [Test]
    public void Shield_CooldownOncesiDolmaz()
    {
        var shield = new AkAnaShieldState();
        shield.Reset(1, 4f);
        Assert.IsTrue(shield.TryAbsorb(10f));
        shield.Refresh(13.99f);
        Assert.IsFalse(shield.IsAvailable);
    }

    [Test]
    public void Shield_CooldownSonundaTamDolar()
    {
        var shield = new AkAnaShieldState();
        shield.Reset(2, 4f);
        shield.TryAbsorb(10f);
        shield.TryAbsorb(10f);
        shield.Refresh(14f);
        Assert.AreEqual(2, shield.Remaining);
    }

    [Test]
    public void Shield_Reset_YeniKapasiteyiUygular()
    {
        var shield = new AkAnaShieldState();
        shield.Reset(5, 4f);
        shield.TryAbsorb(0f);
        shield.Reset(3, 2f);
        Assert.AreEqual(3, shield.Remaining);
    }
}
