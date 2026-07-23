using System.Collections.Generic;
using NUnit.Framework;
using Shaman.FusionCore;

/// <summary>
/// DotTable saf mantık testleri (FUSION_DESIGN §7 — Asena kanaması, Faz 7-8 yanma).
/// Semantik SlowTable ile bilinçli olarak aynı: en güçlü kazanır, süre yenilenir.
/// </summary>
public class DotTableTests
{
    private DotTable _table;
    private List<DotHit> _hits;

    [SetUp]
    public void SetUp()
    {
        _table = new DotTable();
        _hits = new List<DotHit>();
    }

    [Test]
    public void Tick_EmptyTable_ProducesNoHits()
    {
        _table.Tick(1f, 0.5f, _hits);
        Assert.AreEqual(0, _hits.Count);
    }

    [Test]
    public void Apply_ThenTick_DamageEqualsDpsTimesDelta()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Tick(0.5f, 0.5f, _hits);

        Assert.AreEqual(1, _hits.Count);
        Assert.AreEqual(7, _hits[0].key);
        Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
    }

    [Test]
    public void Apply_WeakerDpsOnSameChannel_KeepsStrongerDps()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Apply(7, DotChannel.Bleed, 4f, 3f, 0f);
        _table.Tick(0.5f, 0.5f, _hits);

        Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
    }

    [Test]
    public void Apply_StrongerDpsOnSameChannel_ReplacesDps()
    {
        _table.Apply(7, DotChannel.Bleed, 4f, 3f, 0f);
        _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Tick(0.5f, 0.5f, _hits);

        Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
    }

    [Test]
    public void Apply_ShorterDurationOnSameChannel_KeepsLongerEnd()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
        _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
        _table.Tick(3f, 0.5f, _hits);

        Assert.AreEqual(1, _hits.Count, "Uzun süre korunmalıydı");
    }

    [Test]
    public void Apply_LongerDurationOnSameChannel_ExtendsEnd()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
        _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
        _table.Tick(3f, 0.5f, _hits);

        Assert.AreEqual(1, _hits.Count, "Süre uzatılmalıydı");
    }

    /// <summary>
    /// Asıl "yenileme" davranışı: ikinci vuruş SONRAKİ bir anda gelir ve
    /// bitişi ileri taşır. Yukarıdaki iki test ikisi de now=0 kullandığı için
    /// "ikinci çağrının now'ını yok sayan" bir implementasyonu yakalayamaz.
    /// </summary>
    [Test]
    public void Apply_LaterHit_RefreshesEndPastOriginalExpiry()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 2f, 0f);   // bitiş = 2
        _table.Apply(7, DotChannel.Bleed, 10f, 2f, 1.5f); // bitiş = 3.5

        _table.Tick(2.5f, 0.5f, _hits);                    // orijinal bitişten SONRA

        Assert.AreEqual(1, _hits.Count, "Sonraki vuruş süreyi yenilemeliydi");
        Assert.AreEqual(5f, _hits[0].damage, 0.0001f);
    }

    [Test]
    public void Apply_LaterHit_StillExpiresAtRefreshedEnd()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 2f, 0f);
        _table.Apply(7, DotChannel.Bleed, 10f, 2f, 1.5f); // bitiş = 3.5

        _table.Tick(4f, 0.5f, _hits);

        Assert.AreEqual(0, _hits.Count);
        Assert.AreEqual(0, _table.Count);
    }

    [Test]
    public void Apply_TwoChannelsSameEnemy_AggregatedIntoSingleHit()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Apply(7, DotChannel.Burn, 6f, 3f, 0f);
        _table.Tick(0.5f, 0.5f, _hits);

        Assert.AreEqual(1, _hits.Count, "Düşman başına tek DotHit olmalı");
        Assert.AreEqual(8f, _hits[0].damage, 0.0001f);
    }

    [Test]
    public void Apply_TwoChannelsSameEnemy_CountsAsTwoEntries()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Apply(7, DotChannel.Burn, 6f, 3f, 0f);

        Assert.AreEqual(2, _table.Count);
    }

    [Test]
    public void Apply_TwoEnemies_ProducesSeparateHits()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Apply(9, DotChannel.Bleed, 10f, 3f, 0f);
        _table.Tick(0.5f, 0.5f, _hits);

        Assert.AreEqual(2, _hits.Count);
    }

    [Test]
    public void Tick_AfterExpiry_ProducesNoHit()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
        _table.Tick(2f, 0.5f, _hits);

        Assert.AreEqual(0, _hits.Count);
    }

    [Test]
    public void Tick_AfterExpiry_RemovesEntry()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 1f, 0f);
        _table.Tick(2f, 0.5f, _hits);

        Assert.AreEqual(0, _table.Count);
    }

    [Test]
    public void RemoveEnemy_ClearsAllChannelsForThatEnemy()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
        _table.Apply(7, DotChannel.Burn, 10f, 5f, 0f);
        _table.RemoveEnemy(7);

        Assert.AreEqual(0, _table.Count);
    }

    [Test]
    public void RemoveEnemy_DoesNotAffectOtherEnemies()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
        _table.Apply(9, DotChannel.Bleed, 10f, 5f, 0f);
        _table.RemoveEnemy(7);

        Assert.AreEqual(1, _table.Count);
    }

    [Test]
    public void Apply_NonPositiveDpsOrDuration_Ignored()
    {
        _table.Apply(7, DotChannel.Bleed, 0f, 5f, 0f);
        _table.Apply(8, DotChannel.Bleed, -3f, 5f, 0f);
        _table.Apply(9, DotChannel.Bleed, 10f, 0f, 0f);
        _table.Apply(10, DotChannel.Bleed, 10f, -1f, 0f);

        Assert.AreEqual(0, _table.Count);
    }

    [Test]
    public void Clear_EmptiesTable()
    {
        _table.Apply(7, DotChannel.Bleed, 10f, 5f, 0f);
        _table.Apply(9, DotChannel.Burn, 10f, 5f, 0f);
        _table.Clear();

        Assert.AreEqual(0, _table.Count);
    }

    /// <summary>
    /// Anahtar birleştirme sınır durumu: gpuIndex 0 ve 8191 (GPU kapasitesinin
    /// alt/üst ucu) ile komşu indeksler çakışmamalı. key*2+channel şeması
    /// 8191/Burn = 16383 üretir; int taşması yok.
    /// </summary>
    [Test]
    public void Apply_BoundaryIndicesAndChannels_DoNotCollide()
    {
        _table.Apply(0, DotChannel.Bleed, 1f, 5f, 0f);
        _table.Apply(0, DotChannel.Burn, 2f, 5f, 0f);
        _table.Apply(1, DotChannel.Bleed, 4f, 5f, 0f);
        _table.Apply(8191, DotChannel.Burn, 8f, 5f, 0f);

        Assert.AreEqual(4, _table.Count, "Dört ayrı kayıt olmalıydı");

        _table.Tick(1f, 1f, _hits);
        _hits.Sort((a, b) => a.key.CompareTo(b.key));

        Assert.AreEqual(3, _hits.Count, "Üç ayrı düşman");
        Assert.AreEqual(0, _hits[0].key);
        Assert.AreEqual(3f, _hits[0].damage, 0.0001f, "0 numaralı düşman iki kanalı toplamalı");
        Assert.AreEqual(1, _hits[1].key);
        Assert.AreEqual(4f, _hits[1].damage, 0.0001f);
        Assert.AreEqual(8191, _hits[2].key);
        Assert.AreEqual(8f, _hits[2].damage, 0.0001f);
    }

    [Test]
    public void RemoveEnemy_BoundaryIndex_DoesNotTouchNeighbour()
    {
        _table.Apply(0, DotChannel.Bleed, 1f, 5f, 0f);
        _table.Apply(1, DotChannel.Bleed, 1f, 5f, 0f);
        _table.RemoveEnemy(0);

        Assert.AreEqual(1, _table.Count);
        _table.Tick(1f, 1f, _hits);
        Assert.AreEqual(1, _hits[0].key);
    }
}
