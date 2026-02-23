using UnityEngine;

public class SafeZoneEnemyRepeller : MonoBehaviour
{
    [SerializeField] private float _checkInterval = 0.2f;
    [SerializeField] private float _repelForce = 3f;
    [SerializeField] private float _scanRadiusPadding = 3f;

    private float _nextCheckTime;

    private void Update()
    {
        if (SafeZone.Instance == null || SpatialGrid.Instance == null) return;
        if (Time.time < _nextCheckTime) return;

        _nextCheckTime = Time.time + _checkInterval;

        float scanRadius = 20f;
        if (TryGetComponent<SphereCollider>(out var sphere))
        {
            scanRadius = sphere.radius + _scanRadiusPadding;
        }

        var enemies = SpatialGrid.Instance.GetEnemiesInRadius(transform.position, scanRadius);
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy == null) continue;

            if (!SafeZone.Instance.IsInsideZone(enemy.transform.position)) continue;

            Vector3 pushDir = enemy.transform.position - transform.position;
            pushDir.y = 0f;

            if (pushDir.sqrMagnitude < 0.0001f)
            {
                pushDir = Vector3.forward;
            }

            enemy.transform.position += pushDir.normalized * _repelForce;
        }
    }
}
