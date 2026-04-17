using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Node görsel durumu.
/// </summary>
public enum NodeState
{
    Locked,       // Gri, tıklanamaz — prerequisite'ler karşılanmamış
    Unavailable,  // Koyu kırmızı, tıklanamaz — prerequisite'ler karşılanmış ama kaynak yok
    Available,    // Renkli, tıklanabilir — açılabilir
    Purchased     // Yeşil/altın border — zaten açılmış
}

/// <summary>
/// Yetenek ağacı tek bir node'unun UI bileşeni.
/// </summary>
public class SkillTreeNodeUI : MonoBehaviour
{
    [Header("UI Referansları")]
    [SerializeField] private Image _icon;
    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private Button _button;

    [Header("Durum Renkleri")]
    [SerializeField] private Color _lockedColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
    [SerializeField] private Color _unavailableColor = new Color(0.6f, 0.25f, 0.15f, 0.9f);
    [SerializeField] private Color _availableColor = new Color(0.2f, 0.5f, 0.8f, 1f);
    [SerializeField] private Color _purchasedColor = new Color(0.2f, 0.8f, 0.3f, 1f);

    private SkillTreeNode _nodeData;
    private NodeState _currentState;
    private Action _onClick;

    private void Awake()
    {
        // _background prefab'da atanmamışsa otomatik bul
        if (_background == null)
        {
            // Önce "BackGround" isimli child'ı dene
            var bgChild = transform.Find("BackGround");
            if (bgChild != null)
                _background = bgChild.GetComponent<Image>();
        }
        // Hâlâ null ise root Image'ı kullan
        if (_background == null)
            _background = GetComponent<Image>();
    }

    /// <summary>
    /// Node'u başlat.
    /// </summary>
    public void Initialize(SkillTreeNode data, NodeState state, Action onClick)
    {
        _nodeData = data;
        _onClick = onClick;

        if (_icon != null && data.icon != null)
            _icon.sprite = data.icon;

        if (_nameText != null)
            _nameText.text = data.displayName;

        if (_button != null)
            _button.onClick.AddListener(OnButtonClicked);

        SetState(state);
        UpdateCostText();
    }

    /// <summary>
    /// Görsel durumu güncelle.
    /// </summary>
    public void SetState(NodeState state)
    {
        _currentState = state;

        Color stateColor;
        switch (state)
        {
            case NodeState.Locked:      stateColor = _lockedColor; break;
            case NodeState.Unavailable: stateColor = _unavailableColor; break;
            case NodeState.Available:   stateColor = _availableColor; break;
            case NodeState.Purchased:   stateColor = _purchasedColor; break;
            default:                    stateColor = _lockedColor; break;
        }

        // Background Image'ı boyars
        if (_background != null)
            _background.color = stateColor;

        // Root Image da varsa onu da boyars (prefab'da root + child ayrı Image olabilir)
        Image rootImage = GetComponent<Image>();
        if (rootImage != null && rootImage != _background)
            rootImage.color = stateColor;

        // Button — interactable + renk tint'ini devre dışı bırak
        if (_button != null)
        {
            _button.interactable = state == NodeState.Available;

            // Button kendi ColorBlock'uyla rengi override etmesin
            var colors = _button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white; // Kendi gri tintini uygulamaması için
            colors.colorMultiplier = 1f;
            _button.colors = colors;
        }

        // İkon rengi: kilitli/yetersiz ise gri/soluk, aksi halde beyaz
        if (_icon != null)
        {
            _icon.color = (state == NodeState.Locked || state == NodeState.Unavailable)
                ? Color.gray : Color.white;
        }
    }

    private void UpdateCostText()
    {
        if (_costText == null || _nodeData == null) return;

        string costStr = "";

        if (_nodeData.goldCost > 0)
            costStr += $"{_nodeData.goldCost} Altın";

        if (_nodeData.soulCost > 0)
        {
            if (costStr.Length > 0) costStr += ", ";
            costStr += $"{_nodeData.soulCost} Ruh";
        }

        if (_nodeData.itemCosts != null)
        {
            foreach (var itemCost in _nodeData.itemCosts)
            {
                if (itemCost.item == null) continue;
                if (costStr.Length > 0) costStr += ", ";
                costStr += $"{itemCost.amount}x {itemCost.item.itemName}";
            }
        }

        _costText.text = costStr;
    }

    private void OnButtonClicked()
    {
        if (_currentState != NodeState.Available) return;
        _onClick?.Invoke();
    }

    private void OnDestroy()
    {
        if (_button != null)
            _button.onClick.RemoveAllListeners();
    }

    public SkillTreeNode NodeData => _nodeData;
    public NodeState CurrentState => _currentState;
}
