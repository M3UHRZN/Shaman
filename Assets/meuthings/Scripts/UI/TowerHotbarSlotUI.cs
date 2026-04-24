using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kule hotbar'ında tek bir slot — ikon, hotkey numarası, mana maliyeti ve seçim çerçevesi.
/// TowerHotbarUI tarafından yönetilir.
/// </summary>
public class TowerHotbarSlotUI : MonoBehaviour
{
    [Header("Görsel Alanlar (opsiyonel)")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private GameObject _highlightFrame;
    [SerializeField] private TMP_Text _hotkeyText;
    [SerializeField] private TMP_Text _costText;

    [Header("Mana Renkleri")]
    [SerializeField] private Color _affordableColor = Color.white;
    [SerializeField] private Color _unaffordableColor = new Color(1f, 0.3f, 0.3f, 1f);

    private TowerData _data;

    public TowerData Data => _data;

    public void Setup(TowerData data, int hotkey)
    {
        _data = data;

        if (_iconImage != null)
        {
            _iconImage.sprite = data.icon;
            _iconImage.enabled = data.icon != null;
        }

        if (_hotkeyText != null)
            _hotkeyText.text = hotkey.ToString();

        if (_costText != null)
            _costText.text = Mathf.CeilToInt(data.placementManaCost).ToString();

        SetSelected(false);
        SetAffordable(true);
    }

    public void SetSelected(bool selected)
    {
        if (_highlightFrame != null)
            _highlightFrame.SetActive(selected);
    }

    public void SetAffordable(bool affordable)
    {
        if (_costText != null)
            _costText.color = affordable ? _affordableColor : _unaffordableColor;
    }
}
