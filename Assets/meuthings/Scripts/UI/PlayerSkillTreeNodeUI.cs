using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// PlayerSkillNode için SkillTreeNodeUI klonu.
/// </summary>
public class PlayerSkillTreeNodeUI : MonoBehaviour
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

    private PlayerSkillNode _nodeData;
    private NodeState _currentState;
    private Action _onClick;

    private void Awake()
    {
        if (_background == null)
        {
            var bgChild = transform.Find("BackGround");
            if (bgChild != null) _background = bgChild.GetComponent<Image>();
        }
        if (_background == null) _background = GetComponent<Image>();
    }

    public void Initialize(PlayerSkillNode data, NodeState state, Action onClick)
    {
        _nodeData = data;
        _onClick = onClick;

        if (_icon != null && data.icon != null) _icon.sprite = data.icon;
        if (_nameText != null) _nameText.text = data.displayName;
        if (_button != null) _button.onClick.AddListener(OnButtonClicked);

        SetState(state);
        UpdateCostText();
    }

    public void SetState(NodeState state)
    {
        _currentState = state;

        Color stateColor = state switch
        {
            NodeState.Locked      => _lockedColor,
            NodeState.Unavailable => _unavailableColor,
            NodeState.Available   => _availableColor,
            NodeState.Purchased   => _purchasedColor,
            _                     => _lockedColor
        };

        if (_background != null) _background.color = stateColor;
        Image rootImage = GetComponent<Image>();
        if (rootImage != null && rootImage != _background) rootImage.color = stateColor;

        if (_button != null)
        {
            _button.interactable = state == NodeState.Available;
            var colors = _button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            _button.colors = colors;
        }

        if (_icon != null)
            _icon.color = (state == NodeState.Locked || state == NodeState.Unavailable) ? Color.gray : Color.white;
    }

    private void UpdateCostText()
    {
        if (_costText == null || _nodeData == null) return;

        string costStr = "";
        if (_nodeData.goldCost > 0) costStr += $"{_nodeData.goldCost} Altın";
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
        if (_button != null) _button.onClick.RemoveAllListeners();
    }

    public PlayerSkillNode NodeData => _nodeData;
    public NodeState CurrentState => _currentState;
}
