using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hollow Knight tarzı mana mataras UI'i.
/// Mask + animated liquid sprite + Y pozisyon lerp.
/// PlayerStats.OnManaChanged'e bağlanır.
/// </summary>
public class ManaFlaskUI : MonoBehaviour
{
    [Header("Liquid")]
    [Tooltip("Mask altındaki animasyonlu sıvı RectTransform.")]
    [SerializeField] private RectTransform _liquid;

    [Tooltip("Mana 0 iken liquid'in anchoredPosition.y değeri.")]
    [SerializeField] private float _emptyY = -200f;

    [Tooltip("Mana max iken liquid'in anchoredPosition.y değeri.")]
    [SerializeField] private float _fullY = 0f;

    [Tooltip("Mana değişiminde lerp süresi (saniye).")]
    [SerializeField, Min(0.05f)] private float _lerpDuration = 0.3f;

    [Header("Empty Pulse (opsiyonel)")]
    [Tooltip("Mana 0 olduğunda liquid sprite'ı bu renge boyar.")]
    [SerializeField] private bool _useEmptyTint = false;
    [SerializeField] private Color _emptyTint = new Color(0.4f, 0.4f, 0.6f, 1f);
    [SerializeField] private Color _normalTint = Color.white;

    private Image _liquidImage;
    private Tween _activeTween;
    private PlayerStats _stats;

    private void Awake()
    {
        if (_liquid != null)
            _liquidImage = _liquid.GetComponent<Image>();
    }

    private void Start()
    {
        _stats = PlayerStats.Instance;
        if (_stats == null)
        {
            Debug.LogWarning("ManaFlaskUI: PlayerStats.Instance null!");
            return;
        }

        _stats.OnManaChanged += HandleManaChanged;
        // İlk sync — Start'tan önce mana değişmiş olabilir
        HandleManaChanged(_stats.CurrentMana, _stats.MaxMana);
    }

    private void OnDestroy()
    {
        if (_stats != null)
            _stats.OnManaChanged -= HandleManaChanged;

        _activeTween?.Kill();
    }

    private void HandleManaChanged(float current, float max)
    {
        if (_liquid == null || max <= 0f) return;

        float ratio = Mathf.Clamp01(current / max);
        float targetY = Mathf.Lerp(_emptyY, _fullY, ratio);

        _activeTween?.Kill();
        _activeTween = _liquid.DOAnchorPosY(targetY, _lerpDuration).SetEase(Ease.OutCubic);

        if (_useEmptyTint && _liquidImage != null)
        {
            _liquidImage.color = ratio <= 0.001f ? _emptyTint : _normalTint;
        }
    }
}
