using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Oyuncu yetenek ağacı UI. SkillTreeUI'nin player versiyonu.
/// SafeZone içinde PlayerSkillTreeInteractable üzerinden açılır.
/// </summary>
public class PlayerSkillTreeUI : MonoBehaviour
{
    public static PlayerSkillTreeUI Instance { get; private set; }

    [Header("UI Referansları")]
    [SerializeField] private GameObject _skillTreePanel;
    [SerializeField] private ScrollRect _scrollRect;
    [SerializeField] private Transform _nodeContainer;
    [SerializeField] private Transform _lineContainer;

    [Header("Prefablar")]
    [SerializeField] private GameObject _nodePrefab;

    [Header("Butonlar")]
    [SerializeField] private UnityEngine.UI.Button _closeButton;

    [Header("Veri")]
    [SerializeField] private PlayerSkillTreeData _skillTreeData;

    private InputAction _cancelAction;
    private bool _playerInSafeZone;
    private readonly List<PlayerSkillTreeNodeUI> _spawnedNodes = new List<PlayerSkillTreeNodeUI>();
    private readonly List<SkillTreeBezierLine> _spawnedLines = new List<SkillTreeBezierLine>();
    private readonly Dictionary<string, PlayerSkillTreeNodeUI> _nodeUIMap = new Dictionary<string, PlayerSkillTreeNodeUI>();
    private readonly Dictionary<SkillTreeBezierLine, string> _lineFromNodeMap = new Dictionary<SkillTreeBezierLine, string>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (_closeButton != null) _closeButton.onClick.AddListener(CloseSkillTree);

        _cancelAction = new InputAction("CloseSkillTree", binding: "<Keyboard>/escape");
        _cancelAction.performed += _ => { if (_skillTreePanel != null && _skillTreePanel.activeSelf) CloseSkillTree(); };
    }

    private void OnEnable()
    {
        SafeZone.OnPlayerInSafeZone += OnSafeZoneChanged;
        PlayerSkillTreeManager.OnPlayerNodeUnlocked += OnNodeUnlocked;
        _cancelAction.Enable();
    }

    private void OnDisable()
    {
        SafeZone.OnPlayerInSafeZone -= OnSafeZoneChanged;
        PlayerSkillTreeManager.OnPlayerNodeUnlocked -= OnNodeUnlocked;
        _cancelAction.Disable();
    }

    private void OnSafeZoneChanged(bool isInside)
    {
        _playerInSafeZone = isInside;
        if (!isInside && _skillTreePanel != null && _skillTreePanel.activeSelf)
            CloseSkillTree();
    }

    private void OnNodeUnlocked(PlayerSkillNode _) => RefreshNodeStates();

    public void OpenSkillTree()
    {
        if (_skillTreePanel == null) return;
        _skillTreePanel.SetActive(true);
        BuildTree();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Paused);
    }

    public void CloseSkillTree()
    {
        if (_skillTreePanel != null) _skillTreePanel.SetActive(false);
        ClearTree();
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.FreeRoam);
    }

    private void BuildTree()
    {
        ClearTree();
        if (_skillTreeData == null || _nodePrefab == null || _nodeContainer == null) return;

        foreach (var nodeData in _skillTreeData.nodes)
        {
            if (nodeData == null) continue;

            GameObject nodeObj = Instantiate(_nodePrefab, _nodeContainer);
            RectTransform rt = nodeObj.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = nodeData.uiPosition;

            PlayerSkillTreeNodeUI nodeUI = nodeObj.GetComponent<PlayerSkillTreeNodeUI>();
            if (nodeUI != null)
            {
                NodeState state = GetNodeState(nodeData);
                nodeUI.Initialize(nodeData, state, () => OnNodeClicked(nodeData));
                _spawnedNodes.Add(nodeUI);
                _nodeUIMap[nodeData.nodeId] = nodeUI;
            }
        }

        if (_lineContainer != null)
        {
            foreach (var nodeData in _skillTreeData.nodes)
            {
                if (nodeData == null || nodeData.prerequisiteNodeIds == null) continue;

                foreach (var prereqId in nodeData.prerequisiteNodeIds)
                {
                    if (!_nodeUIMap.TryGetValue(prereqId, out var fromUI)) continue;
                    if (!_nodeUIMap.TryGetValue(nodeData.nodeId, out var toUI)) continue;

                    GameObject lineObj = new GameObject($"Line_{prereqId}_{nodeData.nodeId}");
                    lineObj.transform.SetParent(_lineContainer, false);

                    RectTransform lineRt = lineObj.AddComponent<RectTransform>();
                    lineRt.anchorMin = Vector2.zero;
                    lineRt.anchorMax = Vector2.one;
                    lineRt.offsetMin = Vector2.zero;
                    lineRt.offsetMax = Vector2.zero;

                    SkillTreeBezierLine bezier = lineObj.AddComponent<SkillTreeBezierLine>();
                    bezier.raycastTarget = false;

                    bezier.Configure(
                        _skillTreeData.lineCurvature,
                        _skillTreeData.lineWidth,
                        _skillTreeData.lineLockedColor,
                        _skillTreeData.lineUnlockedColor
                    );

                    bool isUnlocked = PlayerSkillTreeManager.Instance != null &&
                                      PlayerSkillTreeManager.Instance.IsNodeUnlocked(prereqId);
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

    private void ClearTree()
    {
        foreach (var node in _spawnedNodes)
            if (node != null) Destroy(node.gameObject);
        _spawnedNodes.Clear();
        _nodeUIMap.Clear();

        foreach (var line in _spawnedLines)
            if (line != null) Destroy(line.gameObject);
        _spawnedLines.Clear();
        _lineFromNodeMap.Clear();
    }

    private void OnNodeClicked(PlayerSkillNode node)
    {
        if (node == null || PlayerSkillTreeManager.Instance == null) return;
        bool success = PlayerSkillTreeManager.Instance.UnlockNode(node);
        if (!success) Debug.Log($"[PlayerSkillTree] Açılamadı: {node.displayName}");
        RefreshNodeStates();
    }

    private NodeState GetNodeState(PlayerSkillNode node)
    {
        if (node == null || PlayerSkillTreeManager.Instance == null) return NodeState.Locked;

        if (PlayerSkillTreeManager.Instance.IsNodeUnlocked(node.nodeId))
            return NodeState.Purchased;

        if (!PlayerSkillTreeManager.Instance.ArePrerequisitesMet(node))
            return NodeState.Locked;

        if (!PlayerSkillTreeManager.Instance.CanAffordNode(node))
            return NodeState.Unavailable;

        return NodeState.Available;
    }

    private void RefreshNodeStates()
    {
        foreach (var nodeUI in _spawnedNodes)
        {
            if (nodeUI == null || nodeUI.NodeData == null) continue;
            nodeUI.SetState(GetNodeState(nodeUI.NodeData));
        }

        foreach (var line in _spawnedLines)
        {
            if (line == null) continue;
            if (_lineFromNodeMap.TryGetValue(line, out var fromId))
            {
                bool isUnlocked = PlayerSkillTreeManager.Instance != null &&
                                  PlayerSkillTreeManager.Instance.IsNodeUnlocked(fromId);
                line.SetUnlocked(isUnlocked);
            }
        }
    }
}
