using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tek tower hotbar slot UI'i. Icon + cost + hotkey + selection outline + greyed-out overlay.
/// </summary>
public class TowerHotbarSlotUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _hotkeyText;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private GameObject _selectionOutline;
    [SerializeField] private Image _greyedOverlay;
    [SerializeField] private RectTransform _root;

    [Header("Greyed Look")]
    [SerializeField, Range(0f, 1f)] private float _affordableOverlayAlpha = 0f;
    [SerializeField, Range(0f, 1f)] private float _unaffordableOverlayAlpha = 0.6f;

    [Header("Selection Feel")]
    [SerializeField] private float _selectPunch = 0.18f;
    [SerializeField] private float _selectDuration = 0.18f;

    private TowerData _data;
    public TowerData Data => _data;

    public void Bind(TowerData data, int hotkeyNumber)
    {
        _data = data;
        if (_iconImage != null)
        {
            _iconImage.sprite = data != null ? data.icon : null;
            _iconImage.enabled = data != null && data.icon != null;
        }
        if (_hotkeyText != null)
            _hotkeyText.text = hotkeyNumber.ToString();
        if (_costText != null)
            _costText.text = data != null ? Mathf.CeilToInt(data.placementManaCost).ToString() : "-";
        SetSelected(false);
        SetAffordable(true);
    }

    public void SetSelected(bool selected)
    {
        if (_selectionOutline != null)
            _selectionOutline.SetActive(selected);

        if (selected && _root != null)
        {
            _root.DOKill(true);
            _root.DOPunchScale(Vector3.one * _selectPunch, _selectDuration, 1, 0.5f);
        }
    }

    public void SetAffordable(bool affordable)
    {
        if (_greyedOverlay == null) return;
        var c = _greyedOverlay.color;
        c.a = affordable ? _affordableOverlayAlpha : _unaffordableOverlayAlpha;
        _greyedOverlay.color = c;
    }
}
