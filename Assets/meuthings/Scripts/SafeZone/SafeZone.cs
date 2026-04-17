using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Güvenli bölge sistemi. Düşman spawn olmaz, giremez.
/// Oyuncu içerideyken yetenek ağacı açılabilir.
/// RitualBoundary pattern'ini takip eder.
/// </summary>
public class SafeZone : MonoBehaviour
{
    public static SafeZone Instance { get; private set; }

    /// <summary>
    /// Oyuncu safe zone'a girdi/çıktı.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// </summary>
    public static event Action<bool> OnPlayerInSafeZone;

    [Header("Ayarlar")]
    [SerializeField] private float _radius = 15f;

    [Header("Duvar Ayarları")]
    [SerializeField] private GameObject _wallPrefab;
    [SerializeField] private int _wallSegments = 24;
    [SerializeField] private float _wallHeight = 5f;
    [SerializeField] private float _wallThickness = 0.5f;

    [Header("Kapı Ayarları")]
    [Tooltip("Kapı açıklığının merkez açısı (derece). 0=Doğu, 90=Kuzey, 180=Batı, 270=Güney")]
    [SerializeField] private float _gateAngle = 225f;
    [Tooltip("Kaç segment atlanacak (1 segment ≈ 360/wallSegments derece)")]
    [SerializeField] [Range(1, 6)] private int _gateSegments = 2;

    private bool _playerInside;
    private SphereCollider _triggerCollider;
    private readonly List<GameObject> _wallObjects = new List<GameObject>();

    public bool IsPlayerInside => _playerInside;
    public float Radius => _radius;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Trigger collider ekle
        _triggerCollider = gameObject.AddComponent<SphereCollider>();
        _triggerCollider.isTrigger = true;
        _triggerCollider.radius = _radius;

        // Duvarları oluştur
        SpawnWalls();
    }

    private void SpawnWalls()
    {
        float angleStep = 360f / _wallSegments;
        float segmentWidth = 2f * Mathf.PI * _radius / _wallSegments * 1.05f; // %5 overlap
        float gateHalfWidth = _gateSegments * angleStep * 0.5f;

        for (int i = 0; i < _wallSegments; i++)
        {
            float angleDeg = i * angleStep;

            // Kapı açıklığındaysa bu segmenti atla
            if (Mathf.Abs(Mathf.DeltaAngle(angleDeg, _gateAngle)) <= gateHalfWidth)
                continue;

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
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(transform);
                wall.transform.position = position;
            }

            // Duvara döndür (merkeze dik)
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

    /// <summary>
    /// Belirtilen pozisyon safe zone içinde mi?
    /// </summary>
    public bool IsInsideZone(Vector3 position)
    {
        Vector3 diff = position - transform.position;
        diff.y = 0f;
        return diff.sqrMagnitude <= _radius * _radius;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (_playerInside) return;

        _playerInside = true;
        OnPlayerInSafeZone?.Invoke(true);

        #if UNITY_EDITOR
        Debug.Log("SafeZone: Oyuncu güvenli bölgeye girdi");
        #endif
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (!_playerInside) return;

        _playerInside = false;
        OnPlayerInSafeZone?.Invoke(false);

        #if UNITY_EDITOR
        Debug.Log("SafeZone: Oyuncu güvenli bölgeden çıktı");
        #endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _radius);
    }
}
