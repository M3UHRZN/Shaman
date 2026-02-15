using UnityEngine;

/// <summary>
/// Ritual alanı sınır kontrolü.
/// </summary>
public class RitualBoundaryController : MonoBehaviour
{
    [SerializeField] private Transform boundaryCenter;
    [SerializeField] private float boundaryRadius = 8f;
    [SerializeField] private GameObject boundaryVisual;

    private bool _isBoundaryActive;

    public void SetBoundaryActive(bool isActive)
    {
        _isBoundaryActive = isActive;

        if (boundaryVisual != null)
        {
            boundaryVisual.SetActive(isActive);
        }
    }

    public bool IsInsideBoundary(Vector3 worldPosition)
    {
        if (!_isBoundaryActive) return true;

        Vector3 center = boundaryCenter != null ? boundaryCenter.position : transform.position;
        center.y = 0f;

        Vector3 checkPosition = worldPosition;
        checkPosition.y = 0f;

        return Vector3.Distance(center, checkPosition) <= boundaryRadius;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = boundaryCenter != null ? boundaryCenter.position : transform.position;
        Gizmos.color = _isBoundaryActive ? Color.cyan : Color.gray;
        Gizmos.DrawWireSphere(center, boundaryRadius);
    }
}
