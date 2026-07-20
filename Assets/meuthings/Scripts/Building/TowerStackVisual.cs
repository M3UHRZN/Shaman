using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Totem stack'inin fiziksel küp görsellerini yönetir (FUSION_DESIGN §4 görsel kural:
/// katman küpleri her zaman görünür; yıldız yalnız VFX/tepe işaretiyle belli olur — Faz 4).
/// Tower.Initialize tarafından otomatik eklenir; OnStackChanged ile yeniden çizer.
/// </summary>
public class TowerStackVisual : MonoBehaviour
{
    private Tower _tower;
    private Transform _segmentRoot;
    private readonly List<GameObject> _segments = new List<GameObject>();
    private float _baseColliderHeight = -1f;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        if (_tower != null) _tower.OnStackChanged += Rebuild;
    }

    private void OnDisable()
    {
        if (_tower != null) _tower.OnStackChanged -= Rebuild;
    }

    /// <summary>Segment görsellerini stack durumuna göre baştan kur.</summary>
    public void Rebuild(Tower tower)
    {
        if (_segmentRoot == null)
        {
            var rootObj = new GameObject("StackSegments");
            rootObj.transform.SetParent(transform, false);
            _segmentRoot = rootObj.transform;
        }

        foreach (var seg in _segments)
        {
            if (seg != null) Destroy(seg);
        }
        _segments.Clear();

        float segmentHeight = tower.Data != null ? tower.Data.towerHeight : 2f;

        for (int i = 0; i < tower.UpperLayers.Count; i++)
        {
            var layerData = tower.UpperLayers[i];
            if (layerData == null || layerData.stackSegmentPrefab == null) continue;

            var seg = Instantiate(layerData.stackSegmentPrefab, _segmentRoot);
            seg.transform.localPosition = Vector3.up * segmentHeight * (i + 1);
            _segments.Add(seg);
        }

        UpdateCollider(tower, segmentHeight);
    }

    /// <summary>BoxCollider varsa yüksekliğini stack'e göre büyüt (hedefleme/raycast/obstacle tutarlılığı).</summary>
    private void UpdateCollider(Tower tower, float segmentHeight)
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;

        if (_baseColliderHeight < 0f) _baseColliderHeight = box.size.y;

        float extra = segmentHeight * tower.UpperLayers.Count;
        var size = box.size;
        var center = box.center;
        center.y += (_baseColliderHeight + extra - size.y) * 0.5f;
        size.y = _baseColliderHeight + extra;
        box.size = size;
        box.center = center;
    }
}
