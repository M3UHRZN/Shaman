using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tek envanter slot UI'i. Icon + adet text.
/// InventoryUI tarafından Bind/Clear çağrılır.
/// </summary>
public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _countText;
    [SerializeField] private GameObject _emptyOverlay; // opsiyonel: boş slot frame'i

    [Header("Empty Görünüm")]
    [SerializeField] private Color _emptyIconColor = new Color(1f, 1f, 1f, 0f);
    [SerializeField] private Color _filledIconColor = Color.white;

    private ItemData _currentItem;
    public ItemData CurrentItem => _currentItem;

    public void Bind(ItemData item, int count)
    {
        _currentItem = item;
        if (_iconImage != null)
        {
            _iconImage.sprite = item != null ? item.icon : null;
            _iconImage.color = item != null ? _filledIconColor : _emptyIconColor;
            _iconImage.enabled = item != null;
        }
        if (_countText != null)
        {
            _countText.text = (item != null && count > 1) ? count.ToString() : string.Empty;
        }
        if (_emptyOverlay != null)
            _emptyOverlay.SetActive(item == null);
    }

    public void Clear()
    {
        Bind(null, 0);
    }
}
