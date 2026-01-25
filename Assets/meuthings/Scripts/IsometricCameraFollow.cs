using UnityEngine;

/// <summary>
/// İzometrik kamera - hedefi takip eder, rotasyon sabit kalır.
/// Cinemachine'e gerek yok.
/// </summary>
public class IsometricCameraFollow : MonoBehaviour
{
    [Header("Takip Ayarları")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 10f, -10f);
    [SerializeField] private float smoothSpeed = 5f;

    private void LateUpdate()
    {
        if (target == null) return;
        
        Vector3 desiredPos = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
    }
}
