using TMPro;
using UnityEngine;

/// <summary>
/// Hollow Knight tarzı matara UI — içindeki sıvının yüksekliği mana yüzdesine göre animasyonla değişir.
/// Liquid child'ı matara cam alanını tanımlayan RectMask2D içinde konumlanır;
/// anchoredPosition.y değeri mana yüzdesine göre _bottomY ile _topY arasında SmoothDamp ile interpolate edilir.
/// </summary>
public class ManaFlaskUI : MonoBehaviour
{
    [Header("Sıvı Hareketi")]
    [Tooltip("Maskelenmiş sıvı child'ı — anchoredPosition.y buradan güncellenir")]
    [SerializeField] private RectTransform _liquidRect;

    [Tooltip("Mana = 0 iken sıvının anchoredPosition.y değeri (cam dışında, alt)")]
    [SerializeField] private float _bottomY = -200f;

    [Tooltip("Mana = Max iken sıvının anchoredPosition.y değeri (cam tamamen dolu)")]
    [SerializeField] private float _topY = 0f;

    [Tooltip("Sıvının hedefe ulaşma süresi (saniye)")]
    [SerializeField] private float _smoothTime = 0.15f;

    [Header("Opsiyonel Etiket")]
    [Tooltip("\"42 / 100\" formatında değeri gösterir — null ise atlanır")]
    [SerializeField] private TMP_Text _valueText;

    private float _targetPercent;
    private float _currentPercent;
    private float _velocity;
    private float _cachedCurrent;
    private float _cachedMax;

    private void OnEnable()
    {
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.OnManaChanged += HandleMana;
            // İlk değeri elle çek — OnEnable event'leri kaçırmış olabilir
            HandleMana(PlayerStats.Instance.CurrentMana, PlayerStats.Instance.MaxMana);
            _currentPercent = _targetPercent;
            ApplyLiquidPosition();
        }
    }

    private void OnDisable()
    {
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnManaChanged -= HandleMana;
    }

    private void HandleMana(float current, float max)
    {
        _cachedCurrent = current;
        _cachedMax = max;
        _targetPercent = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (_valueText != null)
            _valueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    private void Update()
    {
        if (_liquidRect == null) return;

        if (!Mathf.Approximately(_currentPercent, _targetPercent))
        {
            _currentPercent = Mathf.SmoothDamp(_currentPercent, _targetPercent, ref _velocity, _smoothTime);
            ApplyLiquidPosition();
        }
    }

    private void ApplyLiquidPosition()
    {
        Vector2 pos = _liquidRect.anchoredPosition;
        pos.y = Mathf.Lerp(_bottomY, _topY, _currentPercent);
        _liquidRect.anchoredPosition = pos;
    }
}
