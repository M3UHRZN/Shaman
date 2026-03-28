using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Orb hasar sistemi - Collider YOK, SpatialGrid proximity check kullanır.
/// </summary>
public class OrbDamageDealer : MonoBehaviour, IProjectileTick
{
    private float _damage;
    private float _hitCooldown = 0.5f;
    private float _hitRadius = 0.8f; // Orb'un hasar yarıçapı
    private Dictionary<Enemy, float> _hitCooldowns = new Dictionary<Enemy, float>();

    // GPU proxy cooldown tracking (gpuIndex → expire time)
    private Dictionary<int, float> _gpuHitCooldowns = new Dictionary<int, float>();

    // GC-friendly: cooldown temizleme için cached list
    private List<Enemy> _toRemove = new List<Enemy>(8);
    private List<int> _gpuToRemove = new List<int>(8);
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(32);

    // Throttle: Her frame değil, belirli aralıklarla kontrol et
    private float _nextCheckTime;
    private const float CHECK_INTERVAL = 0.1f; // ~10 FPS yeterli

    // IProjectileTick
    public bool IsActive => isActiveAndEnabled;

    public void Initialize(float dmg, float hitCooldown = 0.5f, float hitRadius = 0.8f)
    {
        _damage = dmg;
        _hitCooldown = hitCooldown;
        _hitRadius = hitRadius;
    }

    private void OnEnable()
    {
        if (ProjectileManager.Instance != null)
            ProjectileManager.Instance.Register(this);
    }

    private void OnDisable()
    {
        if (ProjectileManager.Instance != null)
            ProjectileManager.Instance.Unregister(this);
    }

    /// <summary>
    /// ProjectileManager tarafından çağrılır — Update() yerine merkezi tick.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (Time.time < _nextCheckTime) return;
        _nextCheckTime = Time.time + CHECK_INTERVAL;

        // 1. Expired cooldown'ları temizle (GC-friendly)
        _toRemove.Clear();
        foreach (var kvp in _hitCooldowns)
        {
            if (kvp.Key == null || kvp.Key.IsDead || Time.time >= kvp.Value)
                _toRemove.Add(kvp.Key);
        }
        for (int i = 0; i < _toRemove.Count; i++)
            _hitCooldowns.Remove(_toRemove[i]);

        _gpuToRemove.Clear();
        foreach (var kvp in _gpuHitCooldowns)
        {
            if (Time.time >= kvp.Value) _gpuToRemove.Add(kvp.Key);
        }
        for (int i = 0; i < _gpuToRemove.Count; i++)
            _gpuHitCooldowns.Remove(_gpuToRemove[i]);

        // 2. CPU dusmanlar (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> nearby = SpatialGrid.Instance.GetEnemiesInRadius(transform.position, _hitRadius);
            for (int i = 0; i < nearby.Count; i++)
            {
                Enemy enemy = nearby[i];
                if (enemy != null && !enemy.IsDead && !_hitCooldowns.ContainsKey(enemy))
                {
                    enemy.TakeDamage(_damage);
                    _hitCooldowns[enemy] = Time.time + _hitCooldown;
                }
            }
        }

        // 3. GPU dusmanlar
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(transform.position, _hitRadius, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                var proxy = _gpuProxyBuffer[i];
                if (proxy != null && !proxy.isDead && !_gpuHitCooldowns.ContainsKey(proxy.gpuIndex))
                {
                    proxy.TakeDamage(_damage);
                    _gpuHitCooldowns[proxy.gpuIndex] = Time.time + _hitCooldown;
                }
            }
        }
    }
}
