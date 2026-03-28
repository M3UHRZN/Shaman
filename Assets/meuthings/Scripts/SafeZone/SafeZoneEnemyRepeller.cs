using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Safe zone duvarını aşmayı başaran düşmanları geri iter.
/// Güvenlik ağı olarak çalışır.
/// </summary>
public class SafeZoneEnemyRepeller : MonoBehaviour
{
    [Header("Ayarlar")]
    [SerializeField] private float _checkInterval = 0.2f;

    private float _nextCheckTime;

    // GPU proxy gecici listesi
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(32);

    private void Update()
    {
        if (SafeZone.Instance == null) return;
        if (Time.time < _nextCheckTime) return;

        _nextCheckTime = Time.time + _checkInterval;

        Vector3 center = SafeZone.Instance.transform.position;
        float radius = SafeZone.Instance.Radius;

        // CPU dusmanlar (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> nearbyEnemies = SpatialGrid.Instance.GetEnemiesInRadius(center, radius);
            foreach (var enemy in nearbyEnemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector3 direction = enemy.transform.position - center;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f)
                    direction = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                direction.Normalize();
                enemy.transform.position = center + direction * (radius + 1f);
            }
        }

        // GPU dusmanlar — knockback ile iter (pozisyon GPU compute'da hesaplaniyor)
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                var proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                Vector3 direction = proxy.position - center;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f)
                    direction = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                direction.Normalize();
                // GPU dusmanlar icin knockback uygula (transform yok, pozisyon GPU'da)
                proxy.ApplyKnockback(direction, radius * 2f);
            }
        }
    }
}
