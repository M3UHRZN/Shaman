using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Ayin alanı sınır sistemi.
/// Dairesel duvarlar ve VFX ring efekti ile oyuncuyu sınırlar.
/// </summary>
public class RitualBoundary : MonoBehaviour
{
    private GameObject _wallPrefab;
    private int _wallSegments = 24;
    private float _wallHeight = 5f;
    private float _wallThickness = 0.5f;

    private readonly List<GameObject> _wallObjects = new List<GameObject>();
    private float _radius;
    private ParticleSystem _boundaryVFX;

    /// <summary>
    /// Duvar prefab'ını set et. Initialize'dan önce çağrılmalı.
    /// </summary>
    public void SetWallPrefab(GameObject wallPrefab)
    {
        _wallPrefab = wallPrefab;
    }

    /// <summary>
    /// Sınırı verilen merkez ve yarıçapla oluşturur.
    /// </summary>
    public void Initialize(Vector3 center, float radius)
    {
        _radius = radius;
        transform.position = center;

        SpawnWalls();
        SpawnVFX();
    }

    private void SpawnWalls()
    {
        float angleStep = 360f / _wallSegments;
        // Her segmentin genişliği (dairenin çevresini eşit böler)
        float segmentWidth = 2f * Mathf.PI * _radius / _wallSegments * 1.05f; // %5 overlap

        for (int i = 0; i < _wallSegments; i++)
        {
            float angleDeg = i * angleStep;
            float angleRad = angleDeg * Mathf.Deg2Rad;

            Vector3 position = new Vector3(
                transform.position.x + Mathf.Cos(angleRad) * _radius,
                transform.position.y + _wallHeight * 0.5f,
                transform.position.z + Mathf.Sin(angleRad) * _radius
            );

            GameObject wall;
            if (_wallPrefab != null)
            {
                wall = Instantiate(_wallPrefab, position, Quaternion.identity, transform);
            }
            else
            {
                // Prefab yoksa basit küp oluştur
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(transform);
                wall.transform.position = position;
            }

            // Duvara döndür (merkeze dik olacak şekilde)
            Vector3 dirToCenter = (transform.position - position);
            dirToCenter.y = 0f;
            wall.transform.rotation = Quaternion.LookRotation(dirToCenter);

            // Boyutlandır
            wall.transform.localScale = new Vector3(segmentWidth, _wallHeight, _wallThickness);

            // Collider kontrolü
            if (wall.GetComponent<Collider>() == null)
            {
                wall.AddComponent<BoxCollider>();
            }

            _wallObjects.Add(wall);
        }
    }

    private void SpawnVFX()
    {
        if (_boundaryVFX == null) return;

        _boundaryVFX.transform.position = transform.position;

        // Ring şeklinde parçacık
        var shape = _boundaryVFX.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = _radius;

        _boundaryVFX.Play();
    }

    /// <summary>
    /// Sınırı temizle ve yok et.
    /// </summary>
    public void Cleanup()
    {
        foreach (GameObject wall in _wallObjects)
        {
            if (wall != null)
                Destroy(wall);
        }
        _wallObjects.Clear();

        if (_boundaryVFX != null)
            _boundaryVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _radius > 0 ? _radius : 15f);
    }
}
