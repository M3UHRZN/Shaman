using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Envanterdeki tek bir item slot'u — ikon, adet, rarity çerçevesi.
/// InventoryUI tarafından instantiate edilir.
/// </summary>
public class InventorySlotUI : MonoBehaviour
{
    [Header("Görsel Alanlar (opsiyonel — atanmayanlar yok sayılır)")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private Image _rarityBorder;
    [SerializeField] private TMP_Text _countText;
    [SerializeField] private TMP_Text _nameText;

    [Header("Rarity Renkleri")]
    [SerializeField] private Color _commonColor = new Color(0.7f, 0.7f, 0.7f, 1f);
    [SerializeField] private Color _uncommonColor = new Color(0.3f, 0.9f, 0.3f, 1f);
    [SerializeField] private Color _rareColor = new Color(0.3f, 0.5f, 1f, 1f);
    [SerializeField] private Color _epicColor = new Color(0.8f, 0.3f, 1f, 1f);

    private ItemData _item;

    public ItemData Item => _item;

    public void Setup(ItemData item, int count)
    {
        _item = item;

        if (_iconImage != null)
        {
            _iconImage.sprite = item.icon;
            _iconImage.enabled = item.icon != null;
        }

        if (_rarityBorder != null)
            _rarityBorder.color = GetRarityColor(item.rarity);

        if (_nameText != null)
            _nameText.text = item.itemName;

        UpdateCount(count);
    }

    public void UpdateCount(int count)
    {
        if (_countText == null) return;

        // Tek adet gösterilmez — "1" yazısı slot'u kalabalık eder
        if (count > 1)
        {
            _countText.enabled = true;
            _countText.text = count.ToString();
        }
        else
        {
            _countText.enabled = false;
        }
    }

    private Color GetRarityColor(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Uncommon: return _uncommonColor;
            case ItemRarity.Rare: return _rareColor;
            case ItemRarity.Epic: return _epicColor;
            default: return _commonColor;
        }
    }
}
