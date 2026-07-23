using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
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

    [Header("Veri")]
    [SerializeField] private TowerSkillTreeData _skillTreeData;

    private InputAction _cancelAction;
    private bool _playerInSafeZone;
    private readonly List<SkillTreeNodeUI> _spawnedNodes = new List<SkillTreeNodeUI>();
    private readonly List<SkillTreeBezierLine> _spawnedLines = new List<SkillTreeBezierLine>();
    private readonly Dictionary<string, SkillTreeNodeUI> _nodeUIMap = new Dictionary<string, SkillTreeNodeUI>();
    private readonly Dictionary<SkillTreeBezierLine, string> _lineFromNodeMap = new Dictionary<SkillTreeBezierLine, string>();

    // Açılmış node ID'leri
    private readonly HashSet<string> _purchasedNodeIds = new HashSet<string>();

    private void OnEnable()
    {
        SafeZone.OnPlayerInSafeZone += OnSafeZoneChanged;
        TowerTypeUpgradeManager.OnTypeUpgradeUnlocked += OnUpgradeUnlocked;
        _cancelAction.Enable();
    }

    private void OnDisable()
    {
        SafeZone.OnPlayerInSafeZone -= OnSafeZoneChanged;
        TowerTypeUpgradeManager.OnTypeUpgradeUnlocked -= OnUpgradeUnlocked;
        _cancelAction.Disable();
    }

    private void Awake()
    {
        _cancelAction = new InputAction("CloseSkillTree", binding: "<Keyboard>/escape");
        _cancelAction.performed += _ => { if (_skillTreePanel != null && _skillTreePanel.activeSelf) CloseSkillTree(); };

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
/// <summary>
    /// Yetenek ağacını aç.
    /// </summary>
    public void OpenSkillTree()
    {
        if (_skillTreePanel == null) return;

        _skillTreePanel.SetActive(true);
        BuildTree();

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

        // Önkoşul kontrolünden ÖNCE satın alınmışlığı türet (sıra bağımlılığı olmasın)
        RefreshPurchasedFromManagers();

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

        // Bağlantı çizgilerini prosedürel oluştur (Bezier)
        if (_lineContainer != null)
        {
            foreach (var nodeData in _skillTreeData.nodes)
            {
                if (nodeData == null || nodeData.prerequisiteNodeIds == null) continue;

                foreach (var prereqId in nodeData.prerequisiteNodeIds)
                {
                    if (!_nodeUIMap.TryGetValue(prereqId, out var fromUI)) continue;
                    if (!_nodeUIMap.TryGetValue(nodeData.nodeId, out var toUI)) continue;

                    // Prosedürel Bezier çizgi oluştur
                    GameObject lineObj = new GameObject($"Line_{prereqId}_{nodeData.nodeId}");
                    lineObj.transform.SetParent(_lineContainer, false);

                    // RectTransform — lineContainer'ı tamamen kapla
                    RectTransform rt = lineObj.AddComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;

                    SkillTreeBezierLine bezier = lineObj.AddComponent<SkillTreeBezierLine>();
                    bezier.raycastTarget = false;

                    // ScriptableObject'tan çizgi ayarlarını aktar
                    bezier.Configure(
                        _skillTreeData.lineCurvature,
                        _skillTreeData.lineWidth,
                        _skillTreeData.lineLockedColor,
                        _skillTreeData.lineUnlockedColor
                    );

                    bool isUnlocked = _purchasedNodeIds.Contains(prereqId);
                    bezier.SetEndpoints(
                        fromUI.GetComponent<RectTransform>(),
                        toUI.GetComponent<RectTransform>(),
                        isUnlocked
                    );

                    _spawnedLines.Add(bezier);
                    _lineFromNodeMap[bezier] = prereqId;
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
            if (line != null) Destroy(line.gameObject);
        }
        _spawnedLines.Clear();
        _lineFromNodeMap.Clear();
    }

    /// <summary>
    /// Node tıklama işleyicisi.
    /// </summary>
    private void OnNodeClicked(SkillTreeNode node)
    {
        if (node == null) return;

        // Maliyet kontrolü — karşılayamıyorsa işlem yapma
        if (!CanAffordNode(node))
        {
            Debug.Log($"[SkillTree] Yetersiz kaynak: {node.displayName}");
            RefreshNodeStates(); // Renkleri güncelle (mavi → kırmızı)
            return;
        }

        switch (node.type)
        {
            case SkillNodeType.TowerUpgrade:
                HandleTowerUpgradeNode(node);
                break;
            case SkillNodeType.FusionUnlock:
                HandleFusionUnlockNode(node);
                break;
            case SkillNodeType.TowerUnlock:
                HandleTowerUnlockNode(node);
                break;
            case SkillNodeType.StackPermission:
                HandleStackPermissionNode(node);
                break;
        }
    }

    /// <summary>
    /// Maliyeti öde. Başarılıysa true döner, değilse hiçbir şey harcamaz.
    /// </summary>
    private bool TryPayNodeCost(SkillTreeNode node)
    {
        if (PlayerStats.Instance == null) return false;

        // Önce tüm kaynakları kontrol et
        if (!CanAffordNode(node)) return false;

        // Gold harca
        if (node.goldCost > 0 && !PlayerStats.Instance.TrySpendGold(node.goldCost))
            return false;

        // Soul harca
        if (node.soulCost > 0 && !PlayerStats.Instance.TrySpendSoul(node.soulCost))
        {
            // Gold'u geri ver
            if (node.goldCost > 0) PlayerStats.Instance.AddGold(node.goldCost);
            return false;
        }

        // Item'ları harca
        if (node.itemCosts != null && node.itemCosts.Count > 0 && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                if (!PlayerInventory.Instance.HasItem(itemCost.item, itemCost.amount))
                {
                    // Harcananları geri ver
                    if (node.goldCost > 0) PlayerStats.Instance.AddGold(node.goldCost);
                    if (node.soulCost > 0) PlayerStats.Instance.AddSoul(node.soulCost);
                    return false;
                }
            }

            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                PlayerInventory.Instance.RemoveItem(itemCost.item, itemCost.amount);
            }
        }

        return true;
    }

    private void HandleTowerUpgradeNode(SkillTreeNode node)
    {
        if (TowerTypeUpgradeManager.Instance == null) return;
        if (node.targetTowerType == null || node.upgradeData == null) return;

        // Zaten açılmış mı? (çift tıklama koruması)
        if (TowerTypeUpgradeManager.Instance.IsUpgradeUnlocked(node.targetTowerType, node.upgradeData))
        {
            _purchasedNodeIds.Add(node.nodeId);
            RefreshNodeStates();
            return;
        }

        // Maliyet öde (gold + soul + item)
        if (!TryPayNodeCost(node))
        {
            RefreshNodeStates();
            return;
        }

        // Maliyet SkillTreeUI tarafından ödendi, tekrar ödeme yapma
        TowerTypeUpgradeManager.Instance.UnlockUpgradeWithoutCost(node.targetTowerType, node.upgradeData);
        _purchasedNodeIds.Add(node.nodeId);

        // Mevcut kulelere uygula (event tetiklenecek)
        RefreshNodeStates();
    }

    private void HandleFusionUnlockNode(SkillTreeNode node)
    {
        if (FusionUnlockManager.Instance == null) return;
        if (node.fusionData == null) return;

        // Maliyet öde (ortak metot)
        if (!TryPayNodeCost(node)) return;

        FusionUnlockManager.Instance.UnlockFusion(node.fusionData);
        _purchasedNodeIds.Add(node.nodeId);
        RefreshNodeStates();
    }

    private void HandleTowerUnlockNode(SkillTreeNode node)
    {
        if (FusionUnlockManager.Instance == null) return;
        if (node.targetUnlockTower == null) return;

        // Zaten açılmış mı? (çift tıklama koruması — bedava işaretle, ödeme alma)
        if (FusionUnlockManager.Instance.IsTotemUnlocked(node.targetUnlockTower))
        {
            _purchasedNodeIds.Add(node.nodeId);
            RefreshNodeStates();
            return;
        }

        if (!TryPayNodeCost(node))
        {
            RefreshNodeStates();
            return;
        }

        FusionUnlockManager.Instance.UnlockTotem(node.targetUnlockTower);
        _purchasedNodeIds.Add(node.nodeId);
        RefreshNodeStates();
    }

    private void HandleStackPermissionNode(SkillTreeNode node)
    {
        if (FusionUnlockManager.Instance == null) return;

        int height = node.stackPermissionHeight;
        if (height < 2 || height > 3) return;

        if (FusionUnlockManager.Instance.IsStackHeightUnlocked(height))
        {
            _purchasedNodeIds.Add(node.nodeId);
            RefreshNodeStates();
            return;
        }

        if (!TryPayNodeCost(node))
        {
            RefreshNodeStates();
            return;
        }

        FusionUnlockManager.Instance.UnlockStackHeight(height);
        _purchasedNodeIds.Add(node.nodeId);
        RefreshNodeStates();
    }

    /// <summary>
    /// Node durumunu belirle.
    /// </summary>
    /// <summary>
    /// Satın alınmışlığı manager state'lerinden türet — TÜM düğümler için, durum
    /// hesabından ÖNCE. Önkoşul kontrolü `_purchasedNodeIds`'i okuduğu için bu tek
    /// seferde yapılmalı: aksi halde bir çocuk düğüm ebeveyninden önce
    /// değerlendirilirse ebeveyn henüz sette olmaz ve çocuk yanlışlıkla Locked
    /// görünür (düğüm listesi sırasına bağımlılık).
    /// </summary>
    private void RefreshPurchasedFromManagers()
    {
        if (_skillTreeData == null || _skillTreeData.nodes == null) return;

        foreach (var node in _skillTreeData.nodes)
        {
            if (node == null || string.IsNullOrEmpty(node.nodeId)) continue;
            if (IsNodeAlreadyUnlocked(node)) _purchasedNodeIds.Add(node.nodeId);
        }
    }

    /// <summary>Bu düğümün hedefi ilgili manager'da zaten açık mı?</summary>
    private bool IsNodeAlreadyUnlocked(SkillTreeNode node)
    {
        switch (node.type)
        {
            case SkillNodeType.TowerUpgrade:
                return TowerTypeUpgradeManager.Instance != null &&
                       node.targetTowerType != null &&
                       node.upgradeData != null &&
                       TowerTypeUpgradeManager.Instance.IsUpgradeUnlocked(
                           node.targetTowerType, node.upgradeData);

            case SkillNodeType.FusionUnlock:
                return FusionUnlockManager.Instance != null &&
                       node.fusionData != null &&
                       FusionUnlockManager.Instance.IsFusionUnlocked(node.fusionData);

            case SkillNodeType.TowerUnlock:
                return FusionUnlockManager.Instance != null &&
                       node.targetUnlockTower != null &&
                       FusionUnlockManager.Instance.IsTotemUnlocked(node.targetUnlockTower);

            case SkillNodeType.StackPermission:
                // 1 ve altı her zaman "açık" döner — yanlış yapılandırılmış düğüm
                // kendini Purchased göstermesin diye 2-3 aralığı şart.
                return FusionUnlockManager.Instance != null &&
                       node.stackPermissionHeight >= 2 && node.stackPermissionHeight <= 3 &&
                       FusionUnlockManager.Instance.IsStackHeightUnlocked(node.stackPermissionHeight);
        }

        return false;
    }

    private NodeState GetNodeState(SkillTreeNode node)
    {
        if (node == null) return NodeState.Locked;

        // Zaten açılmış mı? (türetme RefreshPurchasedFromManagers'da toplu yapıldı)
        if (_purchasedNodeIds.Contains(node.nodeId))
            return NodeState.Purchased;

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
            return NodeState.Unavailable;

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
        // Önkoşul kontrolünden ÖNCE satın alınmışlığı türet (sıra bağımlılığı olmasın)
        RefreshPurchasedFromManagers();

        foreach (var nodeUI in _spawnedNodes)
        {
            if (nodeUI == null || nodeUI.NodeData == null) continue;
            NodeState state = GetNodeState(nodeUI.NodeData);
            nodeUI.SetState(state);
        }

        // Çizgi renklerini güncelle
        foreach (var line in _spawnedLines)
        {
            if (line == null) continue;
            if (_lineFromNodeMap.TryGetValue(line, out var fromId))
            {
                bool isUnlocked = _purchasedNodeIds.Contains(fromId);
                line.SetUnlocked(isUnlocked);
            }
        }
    }
}
