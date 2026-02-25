using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Yetenek ağacı ana UI bileşeni.
/// Tüm kule türlerinin upgrade ve fusion node'larını gösterir.
/// Sadece safe zone içinde açılabilir.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
    [Header("UI Referansları")]
    [SerializeField] private GameObject _skillTreePanel;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private Transform _nodeContainer;
    [SerializeField] private Transform _lineContainer;

    [Header("Prefablar")]
    [SerializeField] private GameObject _nodePrefab;
    [SerializeField] private GameObject _linePrefab;

    [Header("Veri")]
    [SerializeField] private TowerSkillTreeData _skillTreeData;

    private bool _playerInSafeZone;
    private readonly List<SkillTreeNodeUI> _spawnedNodes = new List<SkillTreeNodeUI>();
    private readonly List<GameObject> _spawnedLines = new List<GameObject>();
    private readonly Dictionary<string, SkillTreeNodeUI> _nodeUIMap = new Dictionary<string, SkillTreeNodeUI>();

    // Açılmış node ID'leri
    private readonly HashSet<string> _purchasedNodeIds = new HashSet<string>();

    private void OnEnable()
    {
        SafeZone.OnPlayerInSafeZone += OnSafeZoneChanged;
        TowerTypeUpgradeManager.OnTypeUpgradeUnlocked += OnUpgradeUnlocked;
    }

    private void OnDisable()
    {
        SafeZone.OnPlayerInSafeZone -= OnSafeZoneChanged;
        TowerTypeUpgradeManager.OnTypeUpgradeUnlocked -= OnUpgradeUnlocked;
    }

    private void Start()
    {
        if (_skillTreePanel != null)
            _skillTreePanel.SetActive(false);
    }

    private void OnSafeZoneChanged(bool isInside)
    {
        _playerInSafeZone = isInside;

        // Safe zone dışına çıkınca paneli kapat
        if (!isInside && _skillTreePanel != null && _skillTreePanel.activeSelf)
        {
            CloseSkillTree();
        }
    }

    private void OnUpgradeUnlocked(TowerData towerType, TowerUpgradeData upgrade)
    {
        // Node durumlarını güncelle
        RefreshNodeStates();
    }

    /// <summary>
    /// Yetenek ağacını aç. Sadece safe zone içindeyken çalışır.
    /// </summary>
    public void OpenSkillTree()
    {
        if (!_playerInSafeZone)
        {
            #if UNITY_EDITOR
            Debug.LogWarning("SkillTreeUI: Safe zone dışında açılamaz!");
            #endif
            return;
        }

        if (_skillTreePanel == null) return;

        _skillTreePanel.SetActive(true);
        BuildTree();

        // GameStateManager ile etkileşimi duraklat
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Paused);
    }

    /// <summary>
    /// Yetenek ağacını kapat.
    /// </summary>
    public void CloseSkillTree()
    {
        if (_skillTreePanel != null)
            _skillTreePanel.SetActive(false);

        ClearTree();

        // Oyunu devam ettir
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.FreeRoam);
    }

    /// <summary>
    /// Ağaç görselini oluştur.
    /// </summary>
    private void BuildTree()
    {
        ClearTree();

        if (_skillTreeData == null || _nodePrefab == null || _nodeContainer == null) return;

        // Node'ları oluştur
        foreach (var nodeData in _skillTreeData.nodes)
        {
            if (nodeData == null) continue;

            GameObject nodeObj = Instantiate(_nodePrefab, _nodeContainer);
            RectTransform rt = nodeObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = nodeData.uiPosition;
            }

            SkillTreeNodeUI nodeUI = nodeObj.GetComponent<SkillTreeNodeUI>();
            if (nodeUI != null)
            {
                NodeState state = GetNodeState(nodeData);
                nodeUI.Initialize(nodeData, state, () => OnNodeClicked(nodeData));
                _spawnedNodes.Add(nodeUI);
                _nodeUIMap[nodeData.nodeId] = nodeUI;
            }
        }

        // Bağlantı çizgilerini oluştur
        if (_linePrefab != null && _lineContainer != null)
        {
            foreach (var nodeData in _skillTreeData.nodes)
            {
                if (nodeData == null || nodeData.prerequisiteNodeIds == null) continue;

                foreach (var prereqId in nodeData.prerequisiteNodeIds)
                {
                    if (!_nodeUIMap.TryGetValue(prereqId, out var fromUI)) continue;
                    if (!_nodeUIMap.TryGetValue(nodeData.nodeId, out var toUI)) continue;

                    GameObject lineObj = Instantiate(_linePrefab, _lineContainer);
                    SkillTreeConnectionLine line = lineObj.GetComponent<SkillTreeConnectionLine>();
                    if (line != null)
                    {
                        bool isUnlocked = _purchasedNodeIds.Contains(prereqId);
                        line.Initialize(
                            fromUI.GetComponent<RectTransform>(),
                            toUI.GetComponent<RectTransform>(),
                            isUnlocked
                        );
                    }
                    _spawnedLines.Add(lineObj);
                }
            }
        }
    }

    /// <summary>
    /// Ağaç görselini temizle.
    /// </summary>
    private void ClearTree()
    {
        foreach (var node in _spawnedNodes)
        {
            if (node != null) Destroy(node.gameObject);
        }
        _spawnedNodes.Clear();
        _nodeUIMap.Clear();

        foreach (var line in _spawnedLines)
        {
            if (line != null) Destroy(line);
        }
        _spawnedLines.Clear();
    }

    /// <summary>
    /// Node tıklama işleyicisi.
    /// </summary>
    private void OnNodeClicked(SkillTreeNode node)
    {
        if (node == null) return;

        switch (node.type)
        {
            case SkillNodeType.TowerUpgrade:
                HandleTowerUpgradeNode(node);
                break;
            case SkillNodeType.FusionUnlock:
                HandleFusionUnlockNode(node);
                break;
        }
    }

    private void HandleTowerUpgradeNode(SkillTreeNode node)
    {
        if (TowerTypeUpgradeManager.Instance == null) return;
        if (node.targetTowerType == null || node.upgradeData == null) return;

        bool success = TowerTypeUpgradeManager.Instance.UnlockUpgrade(node.targetTowerType, node.upgradeData);
        if (success)
        {
            _purchasedNodeIds.Add(node.nodeId);
            RefreshNodeStates();
        }
    }

    private void HandleFusionUnlockNode(SkillTreeNode node)
    {
        if (FusionUnlockManager.Instance == null) return;
        if (node.fusionData == null) return;

        // Maliyet kontrolü
        if (PlayerStats.Instance == null) return;

        // Gold kontrolü
        if (!PlayerStats.Instance.TrySpendGold(node.goldCost)) return;

        // Soul kontrolü
        if (node.soulCost > 0 && !PlayerStats.Instance.TrySpendSoul(node.soulCost))
        {
            PlayerStats.Instance.AddGold(node.goldCost);
            return;
        }

        // Item kontrolü
        if (node.itemCosts != null && node.itemCosts.Count > 0 && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                if (!PlayerInventory.Instance.HasItem(itemCost.item, itemCost.amount))
                {
                    // Geri ver
                    PlayerStats.Instance.AddGold(node.goldCost);
                    if (node.soulCost > 0) PlayerStats.Instance.AddSoul(node.soulCost);
                    return;
                }
            }

            // Item'ları harca
            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                PlayerInventory.Instance.RemoveItem(itemCost.item, itemCost.amount);
            }
        }

        FusionUnlockManager.Instance.UnlockFusion(node.fusionData);
        _purchasedNodeIds.Add(node.nodeId);
        RefreshNodeStates();
    }

    /// <summary>
    /// Node durumunu belirle.
    /// </summary>
    private NodeState GetNodeState(SkillTreeNode node)
    {
        if (node == null) return NodeState.Locked;

        // Zaten açılmış mı?
        if (_purchasedNodeIds.Contains(node.nodeId))
            return NodeState.Purchased;

        // TowerUpgrade tipi için: TowerTypeUpgradeManager'dan kontrol et
        if (node.type == SkillNodeType.TowerUpgrade &&
            TowerTypeUpgradeManager.Instance != null &&
            node.targetTowerType != null &&
            node.upgradeData != null &&
            TowerTypeUpgradeManager.Instance.IsUpgradeUnlocked(node.targetTowerType, node.upgradeData))
        {
            _purchasedNodeIds.Add(node.nodeId);
            return NodeState.Purchased;
        }

        // FusionUnlock tipi için
        if (node.type == SkillNodeType.FusionUnlock &&
            FusionUnlockManager.Instance != null &&
            node.fusionData != null &&
            FusionUnlockManager.Instance.IsFusionUnlocked(node.fusionData))
        {
            _purchasedNodeIds.Add(node.nodeId);
            return NodeState.Purchased;
        }

        // Prerequisite'ler karşılanmış mı?
        if (node.prerequisiteNodeIds != null && node.prerequisiteNodeIds.Count > 0)
        {
            foreach (var prereqId in node.prerequisiteNodeIds)
            {
                if (!_purchasedNodeIds.Contains(prereqId))
                    return NodeState.Locked;
            }
        }

        // Maliyet karşılanabiliyor mu?
        if (!CanAffordNode(node))
            return NodeState.Available; // Renkli ama karşılanamıyor olabilir — UI'da gösterilir

        return NodeState.Available;
    }

    private bool CanAffordNode(SkillTreeNode node)
    {
        if (PlayerStats.Instance == null) return false;

        if (PlayerStats.Instance.Gold < node.goldCost) return false;
        if (PlayerStats.Instance.Soul < node.soulCost) return false;

        if (node.itemCosts != null && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                if (!PlayerInventory.Instance.HasItem(itemCost.item, itemCost.amount))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Tüm node durumlarını yenile.
    /// </summary>
    private void RefreshNodeStates()
    {
        foreach (var nodeUI in _spawnedNodes)
        {
            if (nodeUI == null || nodeUI.NodeData == null) continue;
            NodeState state = GetNodeState(nodeUI.NodeData);
            nodeUI.SetState(state);
        }
    }
}
