using System.Collections.Generic;
using UnityEngine;
using Shaman.FusionCore;

/// <summary>
/// GPU düşmanları için merkezi slow yönetimi (FUSION_DESIGN §5).
///
/// Neden merkezi: EnemyGPUManager.SetSpeedMultiplier SET semantiğidir
/// (_commandsCPU[i].speedMultSet = deger). Birden fazla kule bağımsız yazarsa
/// son yazan kazanır ve süre takibi kaybolur. Tablo tek doğruluk kaynağıdır.
///
/// gpuIndex free-list'ten geri dönüştüğü için despawn'da kayıt SİLİNMEK ZORUNDA —
/// yoksa aynı slot'u alan yeni düşman eski slow'u miras alır.
/// </summary>
public static class EnemySlowSystem
{
    private static readonly SlowTable _table = new SlowTable();
    private static readonly List<int> _changedBuffer = new List<int>(32);

    /// <summary>Şu an aktif slow kaydı sayısı (kanal başına ayrı sayılır — doğrulama/debug).</summary>
    public static int ActiveSlowCount => _table.Count;

    /// <summary>
    /// Slow uygula (Tower kanalı). slowPercent cap'lenmiş NİHAİ değerdir —
    /// çağıran ModifierMath.EffectiveSlow'dan geçirmiş olmalıdır.
    /// </summary>
    public static void ApplySlow(EnemyProxy proxy, float slowPercent, float duration)
        => ApplySlow(proxy, SlowChannel.Tower, slowPercent, duration);

    /// <summary>
    /// Kanal belirterek slow uygula. Her kanal KENDİ süresini tutar; düşmana
    /// yazılan hız kanalların maksimumundan türetilir.
    ///
    /// Sürekli yeniden uygulanan bir kaynak (oyuncu aurası) kendi kanalını
    /// kullanmalıdır — aksi halde başka bir kaynağın slow'unun ömrünü uzatır.
    /// </summary>
    public static void ApplySlow(EnemyProxy proxy, SlowChannel channel,
        float slowPercent, float duration)
    {
        if (proxy == null || proxy.isDead) return;
        if (slowPercent <= 0f || duration <= 0f) return;

        // Yalnız ETKİN yüzde değiştiyse GPU'ya yaz (süre yenilemesi GPU'ya gitmez)
        if (_table.Apply(proxy.gpuIndex, channel, slowPercent, duration, Time.time))
        {
            _table.TryGetSlow(proxy.gpuIndex, out float pct);
            proxy.SetSpeedMultiplier(1f - pct);
        }
    }

    /// <summary>
    /// Etkin yüzdesi değişen düşmanların hızını yeniden yaz.
    /// EnemyGPUManager.Update başında çağrılır.
    ///
    /// DİKKAT: "kayıt silindi" ile "slow bitti" aynı şey DEĞİLDİR — başka bir
    /// kanal hâlâ yaşıyor olabilir. Bu yüzden körü körüne 1f yazmak yerine
    /// yeni etkin değer okunur (kanal kalmadıysa pct = 0 → 1f).
    /// </summary>
    public static void Tick()
    {
        if (_table.Count == 0) return;

        _changedBuffer.Clear();
        _table.Tick(Time.time, _changedBuffer);
        if (_changedBuffer.Count == 0) return;

        var mgr = EnemyGPUManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < _changedBuffer.Count; i++)
        {
            var proxy = mgr.GetProxy(_changedBuffer[i]);
            if (proxy == null || proxy.isDead) continue;

            _table.TryGetSlow(_changedBuffer[i], out float pct);
            proxy.SetSpeedMultiplier(1f - pct);
        }
    }

    /// <summary>
    /// Slot geri dönüşümü koruması — DespawnEnemy içinden çağrılır.
    /// Ölüm de despawn'dan geçtiği için tek kanca yeterli.
    /// </summary>
    public static void OnEnemyDespawned(int gpuIndex)
    {
        _table.Remove(gpuIndex);
    }

    /// <summary>Sahne/manager teardown'ında tabloyu boşalt (static state sızıntısı yok).</summary>
    public static void Clear()
    {
        _table.Clear();
        _changedBuffer.Clear();
    }
}
