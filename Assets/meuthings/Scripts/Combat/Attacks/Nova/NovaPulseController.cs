using UnityEngine;

/// <summary>
/// Nova pulse VFX'ini kontrol eder.
/// Shader'ın _Progress özelliğini animasyonlar ve callback sağlar.
/// </summary>
public class NovaPulseController : MonoBehaviour
{
    private MeshRenderer _renderer;
    private MaterialPropertyBlock _mpb;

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
        _mpb = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (!_isAnimating || _renderer == null) return;

        _elapsedTime += Time.deltaTime;
        _progress = Mathf.Clamp01(_elapsedTime / _duration);

        // Shader'a progress gönder (MaterialPropertyBlock — GC alloc yok, batching bozulmaz)
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat(ProgressID, _progress);
        _renderer.SetPropertyBlock(_mpb);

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

        if (_renderer != null)
        {
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(ProgressID, 0f);
            _mpb.SetFloat(PulseAlphaID, 1f);
            _renderer.SetPropertyBlock(_mpb);
        }
    }

    /// <summary>
    /// Pulse ayarlarını konfigüre et.
    /// </summary>
    public void Configure(Color color, Color coreColor, float intensity, float ringWidth)
    {
        if (_renderer == null) return;

        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(ColorID, color);
        _mpb.SetColor(CoreColorID, coreColor);
        _mpb.SetFloat(IntensityID, intensity);
        _mpb.SetFloat(RingWidthID, ringWidth);
        _renderer.SetPropertyBlock(_mpb);
    }

    /// <summary>
    /// Animasyonu sıfırla.
    /// </summary>
    public void Reset()
    {
        _isAnimating = false;
        _progress = 0f;
        _elapsedTime = 0f;

        if (_renderer != null)
        {
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(ProgressID, 0f);
            _renderer.SetPropertyBlock(_mpb);
        }
    }

    private void OnDisable()
    {
        Reset();
    }
}
