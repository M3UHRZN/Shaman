using UnityEngine;

/// <summary>
/// Büyü/mermi görsel animasyonu - Lerp ile hareket.
/// </summary>
public class ProjectileVisual : MonoBehaviour
{
    [Header("Hareket")]
    private Vector3 _startPosition;
    private Vector3 _targetPosition;
    private float _travelTime;
    private float _currentTime;
    
    [Header("Görsel")]
    [SerializeField] private bool useSmoothStep = true; // Smoothstep kullan (daha yumuşak)
    
    /// <summary>
    /// Büyüyü başlat.
    /// </summary>
    public void Initialize(Vector3 startPos, Vector3 targetPos, float travelTime)
    {
        _startPosition = startPos;
        _targetPosition = targetPos;
        _travelTime = travelTime;
        _currentTime = 0f;
        
        transform.position = _startPosition;
        
        // Hedefe doğru dön
        Vector3 direction = (_targetPosition - _startPosition).normalized;
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }
    
    private void Update()
    {
        if (_travelTime <= 0f) return;
        
        // Timer'ı artır
        _currentTime += Time.deltaTime;
        
        // Progress hesapla (0-1 arası)
        float progress = _currentTime / _travelTime;
        
        // Clamp (1'i geçmesin)
        if (progress > 1f)
        {
            progress = 1f;
        }
        
        // Smoothstep uygula (daha yumuşak hareket)
        if (useSmoothStep)
        {
            progress = progress * progress * (3f - 2f * progress); // Smoothstep formülü
        }
        
        // Lerp ile pozisyon güncelle
        transform.position = Vector3.Lerp(_startPosition, _targetPosition, progress);
        
        // Hedefe ulaştıysa yok et
        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
