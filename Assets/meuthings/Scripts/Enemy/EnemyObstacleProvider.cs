using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sahne nesnelerini (SafeZone, kuleler, RitualNPC, duvarlar, oyuncu)
/// otomatik olarak EnemyGPUManager'ın obstacle buffer'ına kaydeder.
/// Collider tipine göre Sphere veya Box obstacle oluşturur.
/// </summary>
public class EnemyObstacleProvider : MonoBehaviour
{
    [Header("Tarama Ayarları")]
    [Tooltip("Obstacle listesi kaç saniyede bir güncellenir")]
    [SerializeField] private float _updateInterval = 0.5f;

    [Header("Oyuncu")]
    [Tooltip("Oyuncunun obstacle yarıçapı (düşman içine girmesin)")]
    [SerializeField] private float _playerRadius = 1.0f;

    [Header("Varsayılan Yarıçaplar (Collider yoksa)")]
    [Tooltip("Kule varsayılan yarıçap")]
    [SerializeField] private float _defaultTowerRadius = 1.5f;
    [Tooltip("SafeZone varsayılan yarıçap")]
    [SerializeField] private float _defaultSafeZoneRadius = 5f;
    [Tooltip("RitualNPC varsayılan yarıçap")]
    [SerializeField] private float _defaultRitualRadius = 3f;
    [Tooltip("Duvar varsayılan yarıçap")]
    [SerializeField] private float _defaultWallRadius = 2f;

    [Header("Statik Engeller (Tag Bazlı)")]
    [Tooltip("Bu tag'e sahip tüm GameObject'ler obstacle olarak eklenir")]
    [SerializeField] private string _wallTag = "Wall";

    private float _timer;
    private List<EnemyGPUManager.ObstacleData> _obstacleList = new List<EnemyGPUManager.ObstacleData>(64);

    private void Start()
    {
        _timer = _updateInterval;
    }

    private void Update()
    {
        if (EnemyGPUManager.Instance == null) return;

        _timer += Time.deltaTime;
        if (_timer < _updateInterval) return;
        _timer = 0f;

        RebuildObstacleList();
    }

    private void RebuildObstacleList()
    {
        _obstacleList.Clear();

        // --- 1. OYUNCU (her zaman sphere) ---
        if (PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
        {
            _obstacleList.Add(MakeSphere(PlayerStats.Instance.transform.position, _playerRadius));
        }

        // --- 2. KULELER ---
        if (GridSystem.Instance != null)
        {
            var towers = GridSystem.Instance.GetComponentsInChildren<Tower>(false);
            for (int i = 0; i < towers.Length; i++)
            {
                if (towers[i] == null || !towers[i].gameObject.activeInHierarchy) continue;
                AddFromColliderOrDefault(towers[i].gameObject, _defaultTowerRadius);
            }
        }

        // --- 3. SAFEZONE ---
        var safeZones = FindObjectsByType<SafeZone>(FindObjectsSortMode.None);
        for (int i = 0; i < safeZones.Length; i++)
        {
            if (!safeZones[i].gameObject.activeInHierarchy) continue;
            AddFromColliderOrDefault(safeZones[i].gameObject, _defaultSafeZoneRadius);
        }

        // --- 4. RITUAL NPC ---
        if (RitualNPC.ActiveInstance != null)
        {
            AddFromColliderOrDefault(RitualNPC.ActiveInstance.gameObject, _defaultRitualRadius);
        }

        // --- 5. DUVARLAR (Tag bazlı) ---
        try
        {
            var walls = GameObject.FindGameObjectsWithTag(_wallTag);
            for (int i = 0; i < walls.Length; i++)
            {
                if (!walls[i].activeInHierarchy) continue;
                AddFromColliderOrDefault(
                    walls[i],
                    _defaultWallRadius,
                    EnemyGPUManager.OBSTACLE_SHAPE_HARD_SPHERE);
            }
        }
        catch (UnityException) { /* Tag bulunamadi */ }

        // --- GPU'ya gonder ---
        EnemyGPUManager.Instance.SetObstacles(_obstacleList);
    }

    /// <summary>
    /// GameObject'teki collider'a göre otomatik obstacle oluştur.
    /// BoxCollider → Box, SphereCollider → Sphere, yoksa → default sphere.
    /// </summary>
    private void AddFromColliderOrDefault(
        GameObject go,
        float defaultRadius,
        uint sphereShapeType = EnemyGPUManager.OBSTACLE_SHAPE_SPHERE)
    {
        // BoxCollider kontrolü (öncelikli)
        var box = go.GetComponent<BoxCollider>();
        if (box != null)
        {
            Vector3 scale = go.transform.lossyScale;
            Vector3 halfExtents = Vector3.Scale(box.size * 0.5f, scale);
            Vector3 center = go.transform.TransformPoint(box.center);

            _obstacleList.Add(new EnemyGPUManager.ObstacleData
            {
                position = center,
                radius = 0f,
                halfExtents = halfExtents,
                shapeType = EnemyGPUManager.OBSTACLE_SHAPE_BOX
            });
            return;
        }

        // SphereCollider kontrolü
        var sphere = go.GetComponent<SphereCollider>();
        if (sphere != null)
        {
            float maxScale = Mathf.Max(go.transform.lossyScale.x,
                             Mathf.Max(go.transform.lossyScale.y, go.transform.lossyScale.z));
            float radius = sphere.radius * maxScale;
            Vector3 center = go.transform.TransformPoint(sphere.center);

            _obstacleList.Add(MakeSphere(center, radius, sphereShapeType));
            return;
        }

        // CapsuleCollider kontrolü (sphere olarak yaklaşık)
        var capsule = go.GetComponent<CapsuleCollider>();
        if (capsule != null)
        {
            float maxScale = Mathf.Max(go.transform.lossyScale.x, go.transform.lossyScale.z);
            float radius = capsule.radius * maxScale;
            Vector3 center = go.transform.TransformPoint(capsule.center);

            _obstacleList.Add(MakeSphere(center, radius, sphereShapeType));
            return;
        }

        // Collider yok — varsayılan sphere
        _obstacleList.Add(MakeSphere(go.transform.position, defaultRadius, sphereShapeType));
    }

    private static EnemyGPUManager.ObstacleData MakeSphere(
        Vector3 pos,
        float radius,
        uint shapeType = EnemyGPUManager.OBSTACLE_SHAPE_SPHERE)
    {
        return new EnemyGPUManager.ObstacleData
        {
            position = pos,
            radius = radius,
            halfExtents = Vector3.zero,
            shapeType = shapeType
        };
    }
}
