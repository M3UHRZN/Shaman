using NUnit.Framework;
using Shaman.FusionCore;

public class OtukenDomeTests
{
    [Test]
    public void Reset_PozitifHP_KubbeAyagaKalkar()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        Assert.IsTrue(dome.IsUp);
        Assert.AreEqual(300f, dome.CurrentHP, 1e-5f);
        Assert.AreEqual(300f, dome.MaxHP, 1e-5f);
    }

    [Test]
    public void Reset_SifirHP_KubbeYok()
    {
        var dome = new OtukenDomeState();
        dome.Reset(0f);
        Assert.IsFalse(dome.IsUp);
        Assert.AreEqual(0f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_KismiHasar_AyaktaKalir_FalseDoner()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        Assert.IsFalse(dome.TakeDamage(100f, 0f, 8f));
        Assert.IsTrue(dome.IsUp);
        Assert.AreEqual(200f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_HPSifirlanir_Yikilir_TrueDoner()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(250f, 0f, 8f);
        Assert.IsTrue(dome.TakeDamage(60f, 1f, 8f), "HP 0'a inince bu vuruş yıkımı bildirmeli");
        Assert.IsFalse(dome.IsUp);
        Assert.AreEqual(0f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_YikikKubbe_HasarYoksayilir()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(300f, 0f, 8f);        // yıkıldı
        Assert.IsFalse(dome.TakeDamage(100f, 1f, 8f), "Yıkık kubbe hasar almaz");
        Assert.AreEqual(0f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void TakeDamage_SifirHasar_Yoksayilir()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        Assert.IsFalse(dome.TakeDamage(0f, 0f, 8f));
        Assert.AreEqual(300f, dome.CurrentHP, 1e-5f);
    }

    [Test]
    public void Tick_RespawnOncesi_Kalkmaz()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(300f, 10f, 8f);       // t=10'da yıkıldı, respawn t=18
        Assert.IsFalse(dome.Tick(17.99f));
        Assert.IsFalse(dome.IsUp);
    }

    [Test]
    public void Tick_RespawnSonrasi_TamHPileKalkar_TrueDoner()
    {
        var dome = new OtukenDomeState();
        dome.Reset(300f);
        dome.TakeDamage(300f, 10f, 8f);       // respawn t=18
        Assert.IsTrue(dome.Tick(18f), "Respawn anında bu tick doğuşu bildirmeli");
        Assert.IsTrue(dome.IsUp);
        Assert.AreEqual(300f, dome.CurrentHP, 1e-5f);
        Assert.IsFalse(dome.Tick(19f), "İkinci tick tekrar doğuş bildirmez");
    }

    [TestCase(4f, 0f, 4f, 5f, true)]
    [TestCase(5f, 0f, 4f, 5f, true)]
    [TestCase(3.99f, 0f, 4f, 5f, false)]
    [TestCase(5.01f, 0f, 4f, 5f, false)]
    [TestCase(3f, 4f, 4f, 5f, true)]
    public void IsInContactShellXZ_SinirlariDogruUygular(
        float deltaX, float deltaZ, float inner, float outer, bool expected)
    {
        Assert.AreEqual(expected,
            OtukenDomeGeometry.IsInContactShellXZ(deltaX, deltaZ, inner, outer));
    }

    [Test]
    public void IsInContactShellXZ_NegatifYaricaplariSifiraClampEder()
    {
        Assert.IsTrue(OtukenDomeGeometry.IsInContactShellXZ(0f, 0f, -1f, -2f));
        Assert.IsFalse(OtukenDomeGeometry.IsInContactShellXZ(0.01f, 0f, -1f, -2f));
    }
}
