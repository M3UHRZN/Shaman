using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Node görsel durumu.
/// </summary>
public enum NodeState
{
    Locked,     // Gri, tıklanamaz — prerequisite'ler karşılanmamış
    Available,  // Renkli, tıklanabilir — açılabilir
    Purchased   // Yeşil/altın border — zaten açılmış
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
    [SerializeField] private Color _availableColor = new Color(0.2f, 0.5f, 0.8f, 1f);
    [SerializeField] private Color _purchasedColor = new Color(0.2f, 0.8f, 0.3f, 1f);

    private SkillTreeNode _nodeData;
    private NodeState _currentState;
    private Action _onClick;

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

        if (_background != null)
        {
            switch (state)
            {
                case NodeState.Locked:
                    _background.color = _lockedColor;
                    break;
                case NodeState.Available:
                    _background.color = _availableColor;
                    break;
                case NodeState.Purchased:
                    _background.color = _purchasedColor;
                    break;
            }
        }

        if (_button != null)
        {
            _button.interactable = state == NodeState.Available;
        }

        // İkon gri filtre (kilitli ise)
        if (_icon != null)
        {
            _icon.color = state == NodeState.Locked ? Color.gray : Color.white;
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
