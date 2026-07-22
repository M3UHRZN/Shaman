using NUnit.Framework;
using System.Collections.Generic;
using Shaman.FusionCore;

public class SlowTableTests
{
    [Test]
    public void Apply_YeniKayit_SlowKaydedilir()
    {
        var t = new SlowTable();
        Assert.IsTrue(t.Apply(5, 0.15f, 1.5f, 0f));
        Assert.AreEqual(1, t.Count);
        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.15f, pct, 1e-5f);
    }

    [Test]
    public void Apply_DahaGucluSlow_EnGucluKazanir()
    {
        var t = new SlowTable();
        t.Apply(5, 0.15f, 1.5f, 0f);
        Assert.IsTrue(t.Apply(5, 0.40f, 1.5f, 0.5f)); // yüzde değişti → true
        t.TryGetSlow(5, out float pct);
        Assert.AreEqual(0.40f, pct, 1e-5f);
    }

    [Test]
    public void Apply_DahaZayifSlow_YuzdeDegismez()
    {
        var t = new SlowTable();
        t.Apply(5, 0.40f, 1.5f, 0f);
        Assert.IsFalse(t.Apply(5, 0.15f, 1.5f, 0.5f)); // yüzde aynı kaldı → false
        t.TryGetSlow(5, out float pct);
        Assert.AreEqual(0.40f, pct, 1e-5f);
    }

    [Test]
    public void Apply_TekrarVurus_SureYenilenir()
    {
        var t = new SlowTable();
        var expired = new List<int>();
        t.Apply(5, 0.15f, 1.5f, 0f);      // bitiş = 1.5
        t.Apply(5, 0.15f, 1.5f, 1.0f);    // bitiş = 2.5'e yenilendi

        t.Tick(2.0f, expired);
        Assert.AreEqual(0, expired.Count, "2.0'da hâlâ yavaş olmalı");
        Assert.AreEqual(1, t.Count);

        t.Tick(2.6f, expired);
        Assert.AreEqual(1, expired.Count);
        Assert.AreEqual(5, expired[0]);
        Assert.AreEqual(0, t.Count);
    }

    [Test]
    public void Apply_ZayifAmaUzunSlow_SureyiUzatirYuzdeyiDusurmez()
    {
        var t = new SlowTable();
        var expired = new List<int>();
        t.Apply(5, 0.40f, 1.0f, 0f);      // güçlü, kısa
        t.Apply(5, 0.10f, 5.0f, 0f);      // zayıf, uzun

        t.TryGetSlow(5, out float pct);
        Assert.AreEqual(0.40f, pct, 1e-5f, "yüzde düşmemeli");
        t.Tick(2.0f, expired);
        Assert.AreEqual(0, expired.Count, "süre uzatılmış olmalı");
    }

    [Test]
    public void Remove_KayitSilinir()
    {
        var t = new SlowTable();
        t.Apply(5, 0.15f, 1.5f, 0f);
        t.Remove(5);
        Assert.AreEqual(0, t.Count);
        Assert.IsFalse(t.TryGetSlow(5, out _));
    }

    [Test]
    public void Apply_GecersizDeger_KayitOlusmaz()
    {
        var t = new SlowTable();
        Assert.IsFalse(t.Apply(5, 0f, 1.5f, 0f));
        Assert.IsFalse(t.Apply(5, 0.15f, 0f, 0f));
        Assert.AreEqual(0, t.Count);
    }
}
