using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Upgrade panelindeki buton bileşeni.
/// </summary>
[RequireComponent(typeof(Button))]
public class TowerUpgradeButton : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button button;
    [SerializeField] private CanvasGroup canvasGroup;

    private TowerUpgradeData _upgradeData;
    private Action _onClick;

    private void Awake()
    {
        // Button referansı yoksa otomatik bul
        if (button == null)
            button = GetComponent<Button>();
    }

    /// <summary>
    /// Butonu başlat.
    /// </summary>
    public void Initialize(TowerUpgradeData data, bool canAfford, Action onClick)
    {
        _upgradeData = data;
        _onClick = onClick;

        Debug.Log($"TowerUpgradeButton.Initialize: {data.upgradeName}, canAfford: {canAfford}");

        // Button referansı yoksa bul
        if (button == null)
            button = GetComponent<Button>();

        // UI'yi güncelle
        if (iconImage != null && data.icon != null)
            iconImage.sprite = data.icon;

        if (nameText != null)
            nameText.text = data.upgradeName;
        else
        {
            // Child'da TMP_Text bul
            TMP_Text childText = GetComponentInChildren<TMP_Text>();
            if (childText != null)
                childText.text = $"{data.upgradeName}\n{data.goldCost} Gold";
        }

        if (descriptionText != null)
            descriptionText.text = data.description;

        if (costText != null)
        {
            string costString = $"{data.goldCost} Gold";
            if (data.soulCost > 0)
                costString += $" + {data.soulCost} Soul";
            costText.text = costString;
        }

        // Buton durumu
        if (button != null)
        {
            button.interactable = canAfford;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnButtonClicked);
            Debug.Log($"<color=orange>Button listener eklendi: {data.upgradeName}, interactable: {canAfford}, onClick null: {(_onClick == null)}</color>");
        }
        else
        {
            Debug.LogError("<color=red>Button component bulunamadı!</color>");
        }

        // Görsel geri bildirim
        if (canvasGroup != null)
        {
            canvasGroup.alpha = canAfford ? 1f : 0.5f;
        }
    }

    private void OnButtonClicked()
    {
        Debug.Log($"<color=lime>OnButtonClicked ÇAĞRILDI: {_upgradeData?.upgradeName}</color>");

        if (_onClick == null)
        {
            Debug.LogError("_onClick callback null!");
            return;
        }

        Debug.Log($"<color=lime>Callback invoke ediliyor...</color>");
        _onClick.Invoke();
        Debug.Log($"<color=lime>Callback çağrıldı!</color>");
    }
}
