using UnityEngine;

/// <summary>
/// Nova pulse VFX'ini kontrol eder.
/// Shader'ın _Progress özelliğini animasyonlar ve callback sağlar.
/// </summary>
public class NovaPulseController : MonoBehaviour
{
    private Material _material;
    private MeshRenderer _renderer;

    private float _progress;
    private float _duration;
    private float _elapsedTime;
    private bool _isAnimating;

    // Shader property ID'leri (cache)
    private static readonly int ProgressID = Shader.PropertyToID("_Progress");
    private static readonly int PulseAlphaID = Shader.PropertyToID("_PulseAlpha");
    private static readonly int ColorID = Shader.PropertyToID("_Color");
    private static readonly int CoreColorID = Shader.PropertyToID("_CoreColor");
    private static readonly int IntensityID = Shader.PropertyToID("_Intensity");
    private static readonly int RingWidthID = Shader.PropertyToID("_RingWidth");

    /// <summary>
    /// Mevcut pulse progress'i (0-1 arası).
    /// </summary>
    public float Progress => _progress;

    /// <summary>
    /// Pulse animasyonu aktif mi?
    /// </summary>
    public bool IsAnimating => _isAnimating;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        if (_renderer != null)
        {
            // Material instance oluştur (paylaşımlı material'ı değiştirmemek için)
            _material = _renderer.material;
        }
    }

    private void Update()
    {
        if (!_isAnimating || _material == null) return;

        _elapsedTime += Time.deltaTime;
        _progress = Mathf.Clamp01(_elapsedTime / _duration);

        // Shader'a progress gönder
        _material.SetFloat(ProgressID, _progress);

        // Animasyon bitti mi?
        if (_progress >= 1f)
        {
            _isAnimating = false;
        }
    }

    /// <summary>
    /// Pulse animasyonunu başlat.
    /// </summary>
    /// <param name="duration">Pulse'ın merkeden kenara ulaşma süresi</param>
    public void StartPulse(float duration)
    {
        _duration = Mathf.Max(0.1f, duration);
        _elapsedTime = 0f;
        _progress = 0f;
        _isAnimating = true;

        if (_material != null)
        {
            _material.SetFloat(ProgressID, 0f);
            _material.SetFloat(PulseAlphaID, 1f);
        }
    }

    /// <summary>
    /// Pulse ayarlarını konfigüre et.
    /// </summary>
    public void Configure(Color color, Color coreColor, float intensity, float ringWidth)
    {
        if (_material == null) return;

        _material.SetColor(ColorID, color);
        _material.SetColor(CoreColorID, coreColor);
        _material.SetFloat(IntensityID, intensity);
        _material.SetFloat(RingWidthID, ringWidth);
    }

    /// <summary>
    /// Animasyonu sıfırla.
    /// </summary>
    public void Reset()
    {
        _isAnimating = false;
        _progress = 0f;
        _elapsedTime = 0f;

        if (_material != null)
        {
            _material.SetFloat(ProgressID, 0f);
        }
    }

    private void OnDisable()
    {
        Reset();
    }

    private void OnDestroy()
    {
        // Instance material'ı temizle
        if (_material != null)
        {
            Destroy(_material);
        }
    }
}
