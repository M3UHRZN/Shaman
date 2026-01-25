using UnityEngine;

/// <summary>
/// Sprite'ı her zaman kameraya döndürür.
/// </summary>
public class BillboardSprite : MonoBehaviour
{
    private Camera _mainCamera;

    private void Start()
    {
        _mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (_mainCamera != null)
        {
            transform.rotation = _mainCamera.transform.rotation;
        }
    }
}
