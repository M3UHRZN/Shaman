using UnityEngine;

/// <summary>
/// Ritual alanı için sınır yönetimi.
/// - Collider tabanlı fiziksel engelleme
/// - Karakter pozisyonunu çember içinde clamp etme
/// - Opsiyonel duvar prefabı ve VFX aç/kapa
/// </summary>
public class RitualBoundaryController : MonoBehaviour
{
    public enum BoundaryEnforcementMode
    {
        PhysicalCollider = 0,
        ClampCharacterController = 1
    }

    [Header("Boundary Setup")]
    [SerializeField] private Collider boundaryCollider;
    [SerializeField] private BoundaryEnforcementMode enforcementMode = BoundaryEnforcementMode.PhysicalCollider;
    [SerializeField] private bool hideBoundaryWhenInactive = true;

    [Header("Optional Wall")]
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private Transform wallParent;
    [SerializeField] private Vector3 wallScaleMultiplier = Vector3.one;

    [Header("Optional VFX")]
    [SerializeField] private GameObject[] boundaryVfxObjects;

    [Header("Clamp Mode")]
    [SerializeField] private IsometricCharacterController targetCharacter;

    private GameObject _spawnedWall;
    private CharacterController _targetCharacterController;

    private Vector3 _center;
    private float _radius;
    private bool _isActive;

    public bool IsActive => _isActive;
    public Vector3 Center => _center;
    public float Radius => _radius;

    private void Awake()
    {
        if (targetCharacter == null)
        {
            targetCharacter = FindObjectOfType<IsometricCharacterController>();
        }

        if (targetCharacter != null)
        {
            _targetCharacterController = targetCharacter.GetComponent<CharacterController>();
        }

        SetBoundaryObjectsEnabled(false);
    }

    private void LateUpdate()
    {
        if (!_isActive)
        {
            return;
        }

        if (enforcementMode == BoundaryEnforcementMode.ClampCharacterController)
        {
            ClampCharacterToBoundary();
        }
    }

    public void ActivateBoundary(Vector3 center, float radius)
    {
        _center = center;
        _radius = Mathf.Max(0.1f, radius);
        _isActive = true;

        transform.position = center;
        UpdateColliderShape(_radius);
        EnsureWallInstance();
        UpdateWallTransform(_radius);

        SetBoundaryObjectsEnabled(true);
    }

    public void DeactivateBoundary()
    {
        _isActive = false;

        SetBoundaryObjectsEnabled(false);

        if (_spawnedWall != null)
        {
            Destroy(_spawnedWall);
            _spawnedWall = null;
        }
    }

    public bool IsInsideBoundary(Vector3 position)
    {
        if (!_isActive)
        {
            return true;
        }

        Vector3 horizontalOffset = position - _center;
        horizontalOffset.y = 0f;
        return horizontalOffset.sqrMagnitude <= _radius * _radius;
    }

    /// <summary>
    /// Ritual hazırlık başlangıcında çağırmak için yardımcı event metodu.
    /// </summary>
    public void OnRitualPreparationStarted(Vector3 center, float radius)
    {
        ActivateBoundary(center, radius);
    }

    /// <summary>
    /// Ritual/event bittiğinde çağırmak için yardımcı event metodu.
    /// </summary>
    public void OnRitualEventFinished()
    {
        DeactivateBoundary();
    }

    private void ClampCharacterToBoundary()
    {
        if (targetCharacter == null)
        {
            return;
        }

        Vector3 currentPos = targetCharacter.transform.position;
        Vector3 horizontalOffset = currentPos - _center;
        horizontalOffset.y = 0f;

        float maxDistance = _radius;
        float sqrDistance = horizontalOffset.sqrMagnitude;
        float maxSqrDistance = maxDistance * maxDistance;

        if (sqrDistance <= maxSqrDistance)
        {
            return;
        }

        Vector3 clampedOffset = horizontalOffset.normalized * maxDistance;
        Vector3 clampedPos = _center + clampedOffset;
        clampedPos.y = currentPos.y;

        if (_targetCharacterController != null && _targetCharacterController.enabled)
        {
            Vector3 delta = clampedPos - currentPos;
            _targetCharacterController.Move(delta);
        }
        else
        {
            targetCharacter.transform.position = clampedPos;
        }
    }

    private void SetBoundaryObjectsEnabled(bool enabled)
    {
        if (boundaryCollider != null)
        {
            boundaryCollider.enabled = enabled;
        }

        if (_spawnedWall != null)
        {
            _spawnedWall.SetActive(enabled);
        }

        if (boundaryVfxObjects != null)
        {
            for (int i = 0; i < boundaryVfxObjects.Length; i++)
            {
                if (boundaryVfxObjects[i] != null)
                {
                    boundaryVfxObjects[i].SetActive(enabled);
                }
            }
        }

        if (hideBoundaryWhenInactive && boundaryCollider != null)
        {
            Renderer renderer = boundaryCollider.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.enabled = enabled;
            }
        }
    }

    private void EnsureWallInstance()
    {
        if (wallPrefab == null || _spawnedWall != null)
        {
            return;
        }

        Transform parent = wallParent != null ? wallParent : transform;
        _spawnedWall = Instantiate(wallPrefab, parent);
    }

    private void UpdateWallTransform(float radius)
    {
        if (_spawnedWall == null)
        {
            return;
        }

        _spawnedWall.transform.position = _center;
        _spawnedWall.transform.rotation = Quaternion.identity;
        _spawnedWall.transform.localScale = new Vector3(radius * 2f, 1f, radius * 2f);
        _spawnedWall.transform.localScale = Vector3.Scale(_spawnedWall.transform.localScale, wallScaleMultiplier);
    }

    private void UpdateColliderShape(float radius)
    {
        if (boundaryCollider == null)
        {
            return;
        }

        if (boundaryCollider is SphereCollider sphere)
        {
            sphere.center = Vector3.zero;
            sphere.radius = radius;
        }
        else if (boundaryCollider is CapsuleCollider capsule)
        {
            capsule.center = Vector3.zero;
            capsule.radius = radius;
            capsule.height = Mathf.Max(capsule.height, radius * 2f);
        }
        else
        {
            Vector3 scale = boundaryCollider.transform.localScale;
            boundaryCollider.transform.localScale = new Vector3(radius * 2f, scale.y, radius * 2f);
        }
    }
}
