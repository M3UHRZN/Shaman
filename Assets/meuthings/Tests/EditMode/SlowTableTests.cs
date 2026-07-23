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

    // ==========================================================
    // Kanal testleri (Faz 6) — kaynak basina bagimsiz sure
    // ==========================================================

    [Test]
    public void Apply_VarsayilanAsiriYukleme_TowerKanalinaYazar()
    {
        var t = new SlowTable();
        t.Apply(5, 0.3f, 2f, 0f);

        Assert.AreEqual(1, t.Count);
        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.3f, pct, 1e-5f);

        // Ayni kanala yazmak yeni kayit ACMAZ
        t.Apply(5, SlowChannel.Tower, 0.4f, 2f, 0f);
        Assert.AreEqual(1, t.Count);
    }

    [Test]
    public void Apply_IkiKanal_EtkinYuzdeMaksimumdur()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 5f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 0.75f, 0f);

        Assert.AreEqual(2, t.Count, "Iki kanal ayri kayit tutmali");
        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.5f, pct, 1e-5f);
    }

    /// <summary>
    /// Codex re-review bulgusunun regresyon testi: zayif ama surekli yeniden
    /// uygulanan aura, guclu totem slow'unun suresini UZATMAMALI.
    /// </summary>
    [Test]
    public void Apply_ZayifAuraKanali_GucluTotemSlowununSuresiniUZATMAZ()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 5f, 0f);          // bitis 5.0

        // Aura t=4.8'de yeniden uygular (bitis 5.55) — AYRI kanal
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 0.75f, 4.8f);

        var changed = new List<int>();
        t.Tick(5.1f, changed);                                  // totem kanali doldu

        Assert.IsTrue(t.TryGetSlow(5, out float pct));
        Assert.AreEqual(0.25f, pct, 1e-5f,
            "Totem slow'u zamaninda dusmeli, geriye yalniz aura kalmali");
    }

    [Test]
    public void Tick_GucluKanalDolunca_DegisenAnahtarBildirilir()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 1f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 10f, 0f);

        var changed = new List<int>();
        t.Tick(2f, changed);

        Assert.AreEqual(1, changed.Count);
        Assert.AreEqual(5, changed[0]);
        Assert.AreEqual(1, t.Count, "Aura kanali yasamaya devam etmeli");
    }

    [Test]
    public void Tick_TumKanallarDolunca_KayitKalmaz()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 1f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 1f, 0f);

        var changed = new List<int>();
        t.Tick(2f, changed);

        Assert.AreEqual(1, changed.Count);
        Assert.AreEqual(0, t.Count);
        Assert.IsFalse(t.TryGetSlow(5, out _));
    }

    [Test]
    public void Tick_DegismeyenAnahtar_Bildirilmez()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 10f, 0f);

        var changed = new List<int>();
        t.Tick(1f, changed);

        Assert.AreEqual(0, changed.Count, "Hicbir kanal dolmadi, degisim yok");
    }

    [Test]
    public void Remove_TumKanallariSiler()
    {
        var t = new SlowTable();
        t.Apply(5, SlowChannel.Tower, 0.5f, 5f, 0f);
        t.Apply(5, SlowChannel.PlayerAura, 0.25f, 5f, 0f);
        t.Apply(6, SlowChannel.Tower, 0.5f, 5f, 0f);

        t.Remove(5);

        Assert.AreEqual(1, t.Count);
        Assert.IsFalse(t.TryGetSlow(5, out _));
        Assert.IsTrue(t.TryGetSlow(6, out _));
    }

    [Test]
    public void Apply_AkAnaWallKanali_TowerSuresiniUzatmaz()
    {
        var table = new SlowTable();
        table.Apply(4, SlowChannel.Tower, 0.45f, 1f, 0f);
        table.Apply(4, SlowChannel.AkAnaWall, 0.55f, 0.75f, 0.8f);

        var changed = new List<int>();
        table.Tick(1.1f, changed);

        Assert.IsTrue(table.TryGetSlow(4, out float percent));
        Assert.AreEqual(0.55f, percent, 1e-5f);
        Assert.AreEqual(1, table.Count, "Tower kaydı dolmalı; duvar kanalı tek başına kalmalı");
    }
}
