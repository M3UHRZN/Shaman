using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tek bir reward kartı — ikon, isim, açıklama, rarity ve seçim butonu.
/// LevelRewardUI tarafından instantiate edilir, tıklanınca onClicked callback'ini tetikler.
/// </summary>
public class LevelRewardCardUI : MonoBehaviour
{
    [Header("Görsel Alanlar (hepsi opsiyonel — atanmayanlar yok sayılır)")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text rarityText;

    [Header("Seçim Butonu")]
    [SerializeField] private Button selectButton;

    private LevelRewardData _reward;
    private Action<LevelRewardData> _onClicked;

    public void Setup(LevelRewardData reward, Action<LevelRewardData> onClicked)
    {
        _reward = reward;
        _onClicked = onClicked;

        if (iconImage != null)
        {
            iconImage.sprite = reward.icon;
            iconImage.enabled = reward.icon != null;
        }
        if (nameText != null)
            nameText.text = reward.displayName;
        if (descriptionText != null)
            descriptionText.text = reward.description;
        if (rarityText != null)
            rarityText.text = reward.rarity.ToString();

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(HandleClick);
        }
    }

    private void HandleClick()
    {
        _onClicked?.Invoke(_reward);
    }
}
