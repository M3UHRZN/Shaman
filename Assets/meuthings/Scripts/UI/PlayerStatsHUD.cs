using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Health bar + Gold/Soul/XP göstergeleri.
/// PlayerStats event'lerine bağlanır, değer değişince fillAmount/text + punch feedback.
/// </summary>
public class PlayerStatsHUD : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Image _healthFill;
    [SerializeField] private TMP_Text _healthText;
    [SerializeField, Min(0.05f)] private float _healthLerpDuration = 0.25f;

    [Header("Gold")]
    [SerializeField] private TMP_Text _goldText;
    [SerializeField] private RectTransform _goldPunchTarget;

    [Header("Soul")]
    [SerializeField] private TMP_Text _soulText;
    [SerializeField] private RectTransform _soulPunchTarget;

    [Header("XP (opsiyonel)")]
    [SerializeField] private Image _xpFill;
    [SerializeField] private TMP_Text _levelText;

    [Header("Feel")]
    [SerializeField] private float _punchScale = 0.15f;
    [SerializeField] private float _punchDuration = 0.18f;

    private PlayerStats _stats;
    private Tween _healthTween;

    private void Start()
    {
        _stats = PlayerStats.Instance;
        if (_stats == null)
        {
            Debug.LogWarning("PlayerStatsHUD: PlayerStats.Instance null!");
            return;
        }

        _stats.OnHealthChanged += HandleHealthChanged;
        _stats.OnGoldChanged += HandleGoldChanged;
        _stats.OnSoulChanged += HandleSoulChanged;
        _stats.OnXPChanged += HandleXPChanged;
        _stats.OnLevelUp += HandleLevelUp;

        // İlk sync
        HandleHealthChanged(_stats.CurrentHealth, _stats.MaxHealth);
        HandleGoldChanged(_stats.Gold);
        HandleSoulChanged(_stats.Soul);
        HandleXPChanged(_stats.CurrentXP, _stats.XPToNextLevel);
        HandleLevelUp(_stats.Level);
    }

    private void OnDestroy()
    {
        if (_stats != null)
        {
            _stats.OnHealthChanged -= HandleHealthChanged;
            _stats.OnGoldChanged -= HandleGoldChanged;
            _stats.OnSoulChanged -= HandleSoulChanged;
            _stats.OnXPChanged -= HandleXPChanged;
            _stats.OnLevelUp -= HandleLevelUp;
        }

        _healthTween?.Kill();
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (_healthFill != null && max > 0f)
        {
            float target = Mathf.Clamp01(current / max);
            _healthTween?.Kill();
            _healthTween = _healthFill.DOFillAmount(target, _healthLerpDuration).SetEase(Ease.OutCubic);
        }
        if (_healthText != null)
            _healthText.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
    }

    private void HandleGoldChanged(int gold)
    {
        if (_goldText != null) _goldText.text = gold.ToString();
        Punch(_goldPunchTarget);
    }

    private void HandleSoulChanged(int soul)
    {
        if (_soulText != null) _soulText.text = soul.ToString();
        Punch(_soulPunchTarget);
    }

    private void HandleXPChanged(float current, float xpToNext)
    {
        if (_xpFill != null && xpToNext > 0f)
            _xpFill.fillAmount = Mathf.Clamp01(current / xpToNext);
    }

    private void HandleLevelUp(int level)
    {
        if (_levelText != null) _levelText.text = level.ToString();
    }

    private void Punch(RectTransform target)
    {
        if (target == null) return;
        target.DOKill(true);
        target.DOPunchScale(Vector3.one * _punchScale, _punchDuration, 1, 0.5f);
    }
}
