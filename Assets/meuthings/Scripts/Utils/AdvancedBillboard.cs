using UnityEngine;

/// <summary>
/// Gelişmiş Billboard scripti. Nesnenin sürekli kameraya bakmasını sağlar.
/// "Elindeki her şeyle" döner: Hem pozisyon hem rotasyon bazlı modları destekler.
/// </summary>
public class AdvancedBillboard : MonoBehaviour
{
    public enum BillboardMode
    {
        CameraForward, // Kameranın baktığı yöne bakar (Düzlem paralel olur)
        LookAtCamera   // Direkt kameranın pozisyonuna bakar (Perspektif bozulabilir)
    }

    [Header("Settings")]
    public BillboardMode mode = BillboardMode.CameraForward;
    
    [Header("Axis Locking")]
    public bool lockX = false; // X ekseninde dönmeyi kilitler
    public bool lockY = false; // Y ekseninde dönmeyi kilitler (Örn: Sadece sağa/sola dönsün)
    public bool lockZ = false; // Z ekseninde dönmeyi kilitler

    private Camera _mainCamera;

    private void Start()
    {
        _mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
            if (_mainCamera == null) return;
        }

        Quaternion targetRotation = transform.rotation;

        switch (mode)
        {
            case BillboardMode.CameraForward:
                targetRotation = _mainCamera.transform.rotation;
                break;

            case BillboardMode.LookAtCamera:
                Vector3 direction = _mainCamera.transform.position - transform.position;
                if (direction != Vector3.zero)
                {
                    // Sprite'lar genelde ters durur, o yüzden 'back' vektörüne bakabiliriz
                    // Ama standart LookRotation 'forward' içindir. Deneme yanılma gerekebilir.
                    // Şimdilik standart LookRotation kullanıp 180 derece çevirebiliriz gerekirse.
                    targetRotation = Quaternion.LookRotation(-direction); 
                }
                break;
        }

        // Eksen Kilitleme
        Vector3 euler = targetRotation.eulerAngles;
        Vector3 currentEuler = transform.rotation.eulerAngles;

        if (lockX) euler.x = currentEuler.x;
        if (lockY) euler.y = currentEuler.y;
        if (lockZ) euler.z = currentEuler.z;

        transform.rotation = Quaternion.Euler(euler);
    }
}
