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
    private static readonly List<int> _expiredBuffer = new List<int>(32);

    /// <summary>Şu an yavaşlatılmış düşman sayısı (doğrulama/debug).</summary>
    public static int ActiveSlowCount => _table.Count;

    /// <summary>
    /// Slow uygula. slowPercent cap'lenmiş NİHAİ değerdir —
    /// çağıran ModifierMath.EffectiveSlow'dan geçirmiş olmalıdır.
    /// </summary>
    public static void ApplySlow(EnemyProxy proxy, float slowPercent, float duration)
    {
        if (proxy == null || proxy.isDead) return;
        if (slowPercent <= 0f || duration <= 0f) return;

        // Yalnız etkin yüzde değiştiyse GPU'ya yaz (süre yenilemesi GPU'ya gitmez)
        if (_table.Apply(proxy.gpuIndex, slowPercent, duration, Time.time))
        {
            _table.TryGetSlow(proxy.gpuIndex, out float pct);
            proxy.SetSpeedMultiplier(1f - pct);
        }
    }

    /// <summary>
    /// Süresi dolanları tam hıza döndür. EnemyGPUManager.Update başında çağrılır.
    /// </summary>
    public static void Tick()
    {
        if (_table.Count == 0) return;

        _expiredBuffer.Clear();
        _table.Tick(Time.time, _expiredBuffer);
        if (_expiredBuffer.Count == 0) return;

        var mgr = EnemyGPUManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < _expiredBuffer.Count; i++)
        {
            var proxy = mgr.GetProxy(_expiredBuffer[i]);
            if (proxy == null || proxy.isDead) continue;
            proxy.SetSpeedMultiplier(1f);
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
        _expiredBuffer.Clear();
    }
}
