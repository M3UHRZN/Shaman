using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD üstünde health bar, altın ve ruh etiketlerini yönetir.
/// PlayerStats instance event'lerine bağlanır; mana matarası ayrı bir component (ManaFlaskUI).
/// </summary>
public class PlayerStatsUI : MonoBehaviour
{
    [Header("Health")]
    [Tooltip("Image.type = Filled olmalı")]
    [SerializeField] private Image _healthFill;
    [SerializeField] private TMP_Text _healthText;

    [Header("Gold")]
    [SerializeField] private TMP_Text _goldText;

    [Header("Soul")]
    [SerializeField] private TMP_Text _soulText;

    private void OnEnable()
    {
        if (PlayerStats.Instance == null) return;

        PlayerStats.Instance.OnHealthChanged += HandleHealth;
        PlayerStats.Instance.OnGoldChanged += HandleGold;
        PlayerStats.Instance.OnSoulChanged += HandleSoul;

        // İlk değerleri elle çek — event'leri kaçırmış olabiliriz
        HandleHealth(PlayerStats.Instance.CurrentHealth, PlayerStats.Instance.MaxHealth);
        HandleGold(PlayerStats.Instance.Gold);
        HandleSoul(PlayerStats.Instance.Soul);
    }

    private void OnDisable()
    {
        if (PlayerStats.Instance == null) return;

        PlayerStats.Instance.OnHealthChanged -= HandleHealth;
        PlayerStats.Instance.OnGoldChanged -= HandleGold;
        PlayerStats.Instance.OnSoulChanged -= HandleSoul;
    }

    private void HandleHealth(float current, float max)
    {
        if (_healthFill != null)
            _healthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (_healthText != null)
            _healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    private void HandleGold(int amount)
    {
        if (_goldText != null)
            _goldText.text = amount.ToString();
    }

    private void HandleSoul(int amount)
    {
        if (_soulText != null)
            _soulText.text = amount.ToString();
    }
}
