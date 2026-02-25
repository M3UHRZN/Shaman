using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Safe zone duvarını aşmayı başaran düşmanları geri iter.
/// Güvenlik ağı olarak çalışır.
/// </summary>
public class SafeZoneEnemyRepeller : MonoBehaviour
{
    [Header("Ayarlar")]
    [SerializeField] private float _repelForce = 10f;
    [SerializeField] private float _checkInterval = 0.2f;

    private float _nextCheckTime;

    private void Update()
    {
        if (SafeZone.Instance == null) return;
        if (SpatialGrid.Instance == null) return;
        if (Time.time < _nextCheckTime) return;

        _nextCheckTime = Time.time + _checkInterval;

        Vector3 center = SafeZone.Instance.transform.position;
        float radius = SafeZone.Instance.Radius;

        // Safe zone içindeki düşmanları bul
        List<Enemy> nearbyEnemies = SpatialGrid.Instance.GetEnemiesInRadius(center, radius);

        foreach (var enemy in nearbyEnemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            // Düşmanı dışarı it
            Vector3 direction = enemy.transform.position - center;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.01f)
            {
                // Tam merkezde ise rastgele yön
                direction = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            }

            direction.Normalize();

            // Safe zone sınırının dışına taşı
            enemy.transform.position = center + direction * (radius + 1f);
        }
    }
}
