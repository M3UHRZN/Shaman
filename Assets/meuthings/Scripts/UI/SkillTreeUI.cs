using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreeUI : MonoBehaviour
{
    [SerializeField] private GameObject _skillTreePanel;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private TowerSkillTreeData _skillTreeData;
    [SerializeField] private Transform _nodeContainer;
    [SerializeField] private SkillTreeNodeUI _nodePrefab;

    private readonly List<SkillTreeNodeUI> _spawnedNodes = new List<SkillTreeNodeUI>();
    private bool _playerInSafeZone;

    private void OnEnable()
    {
        SafeZone.OnPlayerInSafeZone += HandleSafeZoneChanged;
    }

    private void OnDisable()
    {
        SafeZone.OnPlayerInSafeZone -= HandleSafeZoneChanged;
    }

    private void HandleSafeZoneChanged(bool isInside)
    {
        _playerInSafeZone = isInside;
        if (!isInside && _skillTreePanel != null)
        {
            _skillTreePanel.SetActive(false);
        }
    }

    public void OpenSkillTree()
    {
        if (!_playerInSafeZone || _skillTreeData == null || _nodePrefab == null || _nodeContainer == null) return;

        _skillTreePanel.SetActive(true);
        ClearNodes();

        foreach (var node in _skillTreeData.nodes)
        {
            var nodeUi = Instantiate(_nodePrefab, _nodeContainer);
            (nodeUi.transform as RectTransform).anchoredPosition = node.uiPosition;

            NodeState state = GetNodeState(node);
            nodeUi.Initialize(node, state, () => OnNodeClicked(node));
            _spawnedNodes.Add(nodeUi);
        }
    }

    public void RefreshNodeStates()
    {
        for (int i = 0; i < _skillTreeData.nodes.Count && i < _spawnedNodes.Count; i++)
        {
            _spawnedNodes[i].SetState(GetNodeState(_skillTreeData.nodes[i]));
        }
    }

    private NodeState GetNodeState(SkillTreeNode node)
    {
        if (IsNodePurchased(node)) return NodeState.Purchased;
        if (!HasPrerequisites(node)) return NodeState.Locked;
        return CanAfford(node) ? NodeState.Available : NodeState.Locked;
    }

    private bool IsNodePurchased(SkillTreeNode node)
    {
        if (node.type == SkillNodeType.TowerUpgrade)
        {
            return TowerTypeUpgradeManager.Instance != null && TowerTypeUpgradeManager.Instance.IsUpgradeUnlocked(node.targetTowerType, node.upgradeData);
        }

        return FusionUnlockManager.Instance != null && FusionUnlockManager.Instance.IsFusionUnlocked(node.fusionData);
    }

    private bool HasPrerequisites(SkillTreeNode node)
    {
        if (node.prerequisiteNodeIds == null || node.prerequisiteNodeIds.Count == 0) return true;

        for (int i = 0; i < node.prerequisiteNodeIds.Count; i++)
        {
            var prereqNode = _skillTreeData.nodes.Find(n => n.nodeId == node.prerequisiteNodeIds[i]);
            if (prereqNode == null || !IsNodePurchased(prereqNode)) return false;
        }

        return true;
    }

    private bool CanAfford(SkillTreeNode node)
    {
        if (PlayerStats.Instance == null) return false;
        if (PlayerStats.Instance.Gold < node.goldCost || PlayerStats.Instance.Soul < node.soulCost) return false;

        if (PlayerInventory.Instance == null || node.itemCosts == null) return true;

        foreach (var cost in node.itemCosts)
        {
            if (cost?.item == null || cost.amount <= 0) continue;
            if (!PlayerInventory.Instance.HasItem(cost.item, cost.amount)) return false;
        }

        return true;
    }

    private void OnNodeClicked(SkillTreeNode node)
    {
        if (!HasPrerequisites(node) || !CanAfford(node)) return;

        bool unlocked = false;
        if (node.type == SkillNodeType.TowerUpgrade && TowerTypeUpgradeManager.Instance != null)
        {
            unlocked = TowerTypeUpgradeManager.Instance.UnlockUpgrade(node.targetTowerType, node.upgradeData);
        }
        else if (node.type == SkillNodeType.FusionUnlock && FusionUnlockManager.Instance != null)
        {
            unlocked = FusionUnlockManager.Instance.UnlockFusion(node.fusionData);
            if (unlocked)
            {
                PlayerStats.Instance.TrySpendGold(node.goldCost);
                PlayerStats.Instance.TrySpendSoul(node.soulCost);
                if (PlayerInventory.Instance != null)
                {
                    foreach (var cost in node.itemCosts)
                    {
                        if (cost?.item == null || cost.amount <= 0) continue;
                        PlayerInventory.Instance.RemoveItem(cost.item, cost.amount);
                    }
                }
            }
        }

        if (unlocked)
        {
            RefreshNodeStates();
        }
    }

    private void ClearNodes()
    {
        for (int i = 0; i < _spawnedNodes.Count; i++)
        {
            if (_spawnedNodes[i] != null)
            {
                Destroy(_spawnedNodes[i].gameObject);
            }
        }

        _spawnedNodes.Clear();
    }
}
