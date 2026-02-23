using System;
using UnityEngine;

public class SafeZone : MonoBehaviour
{
    public static SafeZone Instance { get; private set; }
    public static event Action<bool> OnPlayerInSafeZone;

    [SerializeField] private float _radius = 15f;
    [SerializeField] private int _wallSegments = 24;
    [SerializeField] private float _wallHeight = 4f;
    [SerializeField] private float _wallThickness = 0.5f;

    private bool _playerInside;

    public bool IsPlayerInside => _playerInside;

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
        CreateBoundaryWalls();

        SphereCollider trigger = GetComponent<SphereCollider>();
        if (trigger == null)
        {
            trigger = gameObject.AddComponent<SphereCollider>();
        }

        trigger.isTrigger = true;
        trigger.radius = _radius;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        _playerInside = true;
        if (EnemySpawner.Instance != null)
        {
            EnemySpawner.Instance.SetPaused(true);
        }
        OnPlayerInSafeZone?.Invoke(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        _playerInside = false;
        if (EnemySpawner.Instance != null)
        {
            EnemySpawner.Instance.SetPaused(false);
        }
        OnPlayerInSafeZone?.Invoke(false);
    }

    public bool IsInsideZone(Vector3 worldPosition)
    {
        Vector3 delta = worldPosition - transform.position;
        delta.y = 0f;
        return delta.sqrMagnitude <= _radius * _radius;
    }

    private void CreateBoundaryWalls()
    {
        for (int i = 0; i < _wallSegments; i++)
        {
            float t = (float)i / _wallSegments;
            float angle = t * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            GameObject wall = new GameObject($"SafeZoneWall_{i}");
            wall.transform.SetParent(transform);
            wall.transform.position = transform.position + (dir * _radius) + Vector3.up * (_wallHeight * 0.5f);
            wall.transform.rotation = Quaternion.LookRotation(dir);

            BoxCollider box = wall.AddComponent<BoxCollider>();
            float arc = 2f * Mathf.PI * _radius / _wallSegments;
            box.size = new Vector3(_wallThickness, _wallHeight, arc);
        }
    }
}
