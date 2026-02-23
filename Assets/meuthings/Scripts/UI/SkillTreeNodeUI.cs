using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum NodeState
{
    Locked,
    Available,
    Purchased
}

public class SkillTreeNodeUI : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private Button _button;

    private SkillTreeNode _nodeData;

    public void Initialize(SkillTreeNode data, NodeState state, Action onClick)
    {
        _nodeData = data;
        _nameText.text = data.displayName;
        _costText.text = BuildCostText(data);
        _icon.sprite = data.icon;

        _button.onClick.RemoveAllListeners();
        _button.onClick.AddListener(() => onClick?.Invoke());

        SetState(state);
    }

    public void SetState(NodeState state)
    {
        switch (state)
        {
            case NodeState.Locked:
                _background.color = Color.gray;
                _button.interactable = false;
                break;
            case NodeState.Available:
                _background.color = Color.white;
                _button.interactable = true;
                break;
            case NodeState.Purchased:
                _background.color = Color.yellow;
                _button.interactable = false;
                break;
        }
    }

    private string BuildCostText(SkillTreeNode data)
    {
        string text = $"{data.goldCost} Altın, {data.soulCost} Ruh";
        if (data.itemCosts == null) return text;

        foreach (var itemCost in data.itemCosts)
        {
            if (itemCost?.item == null || itemCost.amount <= 0) continue;
            text += $", {itemCost.amount}x {itemCost.item.itemName}";
        }

        return text;
    }
}
