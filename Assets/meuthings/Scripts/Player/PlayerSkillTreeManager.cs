using UnityEngine;
using System;
using System.Collections.Generic;

[DefaultExecutionOrder(0)]
public class PlayerSkillTreeManager : MonoBehaviour
{
    public static PlayerSkillTreeManager Instance { get; private set; }

    [Header("Veri")]
    [SerializeField] private PlayerSkillTreeData _skillTreeData;

    private readonly HashSet<string> _unlockedNodeIds = new HashSet<string>();

    public static event Action<PlayerSkillNode> OnPlayerNodeUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public bool IsNodeUnlocked(string nodeId) => _unlockedNodeIds.Contains(nodeId);

    public bool ArePrerequisitesMet(PlayerSkillNode node)
    {
        if (node.prerequisiteNodeIds == null || node.prerequisiteNodeIds.Count == 0) return true;
        foreach (var id in node.prerequisiteNodeIds)
        {
            if (!_unlockedNodeIds.Contains(id)) return false;
        }
        return true;
    }

    public bool CanAffordNode(PlayerSkillNode node)
    {
        if (PlayerStats.Instance == null) return false;
        if (PlayerStats.Instance.Gold < node.goldCost) return false;
        if (PlayerStats.Instance.Soul < node.soulCost) return false;

        if (node.itemCosts != null && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                if (!PlayerInventory.Instance.HasItem(itemCost.item, itemCost.amount)) return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Maliyet öder ve node'u açar. UI tarafından çağrılır. True dönerse başarılı.
    /// </summary>
    public bool UnlockNode(PlayerSkillNode node)
    {
        if (node == null) return false;
        if (_unlockedNodeIds.Contains(node.nodeId)) return false;
        if (!ArePrerequisitesMet(node)) return false;
        if (!CanAffordNode(node)) return false;

        if (node.goldCost > 0 && !PlayerStats.Instance.TrySpendGold(node.goldCost)) return false;
        if (node.soulCost > 0 && !PlayerStats.Instance.TrySpendSoul(node.soulCost))
        {
            if (node.goldCost > 0) PlayerStats.Instance.AddGold(node.goldCost);
            return false;
        }
        if (node.itemCosts != null && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in node.itemCosts)
            {
                if (itemCost.item == null) continue;
                PlayerInventory.Instance.RemoveItem(itemCost.item, itemCost.amount);
            }
        }

        _unlockedNodeIds.Add(node.nodeId);
        ApplyNode(node);
        OnPlayerNodeUnlocked?.Invoke(node);
        return true;
    }

    /// <summary>
    /// Load sırası için — maliyet ödemeden unlock eder.
    /// StatPerk yeniden uygulanmaz: PlayerStats.LoadSaveData zaten kalıcı bonus toplamını geri yükler.
    /// </summary>
    public void UnlockNodeWithoutCost(PlayerSkillNode node)
    {
        if (node == null || _unlockedNodeIds.Contains(node.nodeId)) return;
        _unlockedNodeIds.Add(node.nodeId);
        if (node.type != PlayerSkillNodeType.StatPerk)
            ApplyNode(node);
    }

    private void ApplyNode(PlayerSkillNode node)
    {
        switch (node.type)
        {
            case PlayerSkillNodeType.AttackUnlock:
                if (node.targetAttackData == null)
                    { Debug.LogWarning($"[SkillTree] '{node.nodeId}': targetAttackData atanmamış!"); break; }
                if (PlayerAttackManager.Instance == null)
                    { Debug.LogWarning("[SkillTree] PlayerAttackManager.Instance null — AttackUnlock uygulanamadı."); break; }
                PlayerAttackManager.Instance.AddAttack(node.targetAttackData);
                break;

            case PlayerSkillNodeType.AttackTierUpgrade:
                if (node.targetUpgradeData == null)
                    { Debug.LogWarning($"[SkillTree] '{node.nodeId}': targetUpgradeData atanmamış!"); break; }
                if (PlayerAttackUpgradeManager.Instance == null)
                    { Debug.LogWarning("[SkillTree] PlayerAttackUpgradeManager.Instance null — upgrade uygulanamadı."); break; }
                PlayerAttackUpgradeManager.Instance.ApplyUpgrade(node.targetUpgradeData);
                break;

            case PlayerSkillNodeType.StatPerk:
                if (node.targetPerkData == null)
                    { Debug.LogWarning($"[SkillTree] '{node.nodeId}': targetPerkData atanmamış!"); break; }
                if (PlayerStats.Instance == null)
                    { Debug.LogWarning("[SkillTree] PlayerStats.Instance null — perk uygulanamadı."); break; }
                node.targetPerkData.Apply(PlayerStats.Instance);
                break;
        }
    }

    public PlayerSkillTreeData SkillTreeData => _skillTreeData;

    // --- Save / Load ---

    public PlayerSkillTreeSaveData GetSaveData()
    {
        return new PlayerSkillTreeSaveData { unlockedNodeIds = new List<string>(_unlockedNodeIds) };
    }

    public void LoadSaveData(PlayerSkillTreeSaveData data)
    {
        if (data?.unlockedNodeIds == null || _skillTreeData == null) return;

        foreach (var nodeId in data.unlockedNodeIds)
        {
            var node = _skillTreeData.nodes.Find(n => n.nodeId == nodeId);
            if (node != null) UnlockNodeWithoutCost(node);
        }
    }
}

[System.Serializable]
public class PlayerSkillTreeSaveData
{
    public List<string> unlockedNodeIds = new List<string>();
}
