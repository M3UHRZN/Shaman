using System;
using System.Collections.Generic;
using UnityEngine;

public enum SkillNodeType
{
    TowerUpgrade,
    FusionUnlock
}

[CreateAssetMenu(menuName = "Building/Tower Skill Tree")]
public class TowerSkillTreeData : ScriptableObject
{
    public List<SkillTreeNode> nodes = new List<SkillTreeNode>();
}

[Serializable]
public class SkillTreeNode
{
    public string nodeId;
    public SkillNodeType type;
    public TowerData targetTowerType;
    public TowerUpgradeData upgradeData;
    public TowerFusionData fusionData;
    public List<string> prerequisiteNodeIds = new List<string>();
    public int goldCost;
    public int soulCost;
    public List<TowerUpgradeData.ItemCost> itemCosts = new List<TowerUpgradeData.ItemCost>();
    public Vector2 uiPosition;
    public string displayName;
    [TextArea(2, 5)] public string description;
    public Sprite icon;
}
