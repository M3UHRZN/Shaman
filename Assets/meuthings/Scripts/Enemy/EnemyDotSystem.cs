using System.Collections.Generic;
using UnityEngine;
using Shaman.FusionCore;

/// <summary>
/// GPU düşmanları için merkezi süreli hasar (DoT) yönetimi.
///
/// EnemySlowSystem'in birebir ikizi — aynı yaşam döngüsü kancalarına bağlanır.
/// Neden merkezi: her kule kendi coroutine'ini tutarsa düşman despawn'ında
/// sızıntı ve slot geri dönüşümünde yanlış hedef hasarı oluşur.
///
/// gpuIndex free-list'ten geri dönüştüğü için despawn'da kayıt SİLİNMEK ZORUNDA.
/// </summary>
public static class EnemyDotSystem
{
    /// <summary>DoT hasarının uygulanma aralığı (saniye). Hasar yazısı sıklığını da belirler.</summary>
    private const float TICK_INTERVAL = 0.5f;

    private static readonly DotTable _table = new DotTable();
    private static readonly List<DotHit> _hitBuffer = new List<DotHit>(64);
    private static float _nextTickTime;

    /// <summary>Şu an DoT altındaki kanal sayısı (doğrulama/soak testi).</summary>
    public static int ActiveDotCount => _table.Count;

    /// <summary>
    /// Süreli hasar uygula. dps ve duration çağıranın hesapladığı NİHAİ değerlerdir.
    /// Aynı kanala gelen yeni vuruş yığmaz, süreyi yeniler (en güçlü dps kazanır).
    /// </summary>
    public static void ApplyDot(EnemyProxy proxy, DotChannel channel, float dps, float duration)
    {
        if (proxy == null || proxy.isDead) return;
        if (dps <= 0f || duration <= 0f) return;

        _table.Apply(proxy.gpuIndex, channel, dps, duration, Time.time);
    }

    /// <summary>
    /// Sabit aralıklı hasar uygulaması. EnemyGPUManager.Update başında çağrılır.
    /// </summary>
    public static void Tick()
    {
        if (_table.Count == 0) return;
        if (Time.time < _nextTickTime) return;
        _nextTickTime = Time.time + TICK_INTERVAL;

        _hitBuffer.Clear();
        _table.Tick(Time.time, TICK_INTERVAL, _hitBuffer);
        if (_hitBuffer.Count == 0) return;

        var mgr = EnemyGPUManager.Instance;
        if (mgr == null) return;

        for (int i = 0; i < _hitBuffer.Count; i++)
        {
            var proxy = mgr.GetProxy(_hitBuffer[i].key);
            if (proxy == null || proxy.isDead) continue;
            // CLAUDE.md: HP'ye asla dokunma — daima TakeDamage
            proxy.TakeDamage(_hitBuffer[i].damage);
        }
    }

    /// <summary>
    /// Slot geri dönüşümü koruması — DespawnEnemy içinden çağrılır.
    /// Ölüm de despawn'dan geçtiği için tek kanca yeterli.
    /// </summary>
    public static void OnEnemyDespawned(int gpuIndex)
    {
        _table.RemoveEnemy(gpuIndex);
    }

    /// <summary>Sahne/manager teardown'ında tabloyu boşalt (static state sızıntısı yok).</summary>
    public static void Clear()
    {
        _table.Clear();
        _hitBuffer.Clear();
        _nextTickTime = 0f;
    }
}
