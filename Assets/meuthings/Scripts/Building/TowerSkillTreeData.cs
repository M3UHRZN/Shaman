using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Yetenek ağacı node tipi.
/// </summary>
public enum SkillNodeType
{
    TowerUpgrade,
    FusionUnlock
}

/// <summary>
/// Yetenek ağacı tek bir node'u.
/// </summary>
[System.Serializable]
public class SkillTreeNode
{
    [Header("Kimlik")]
    public string nodeId;
    public string displayName;
    [TextArea(2, 3)] public string description;
    public Sprite icon;

    [Header("Tip")]
    public SkillNodeType type = SkillNodeType.TowerUpgrade;

    [Header("Hedef (TowerUpgrade tipi için)")]
    public TowerData targetTowerType;
    public TowerUpgradeData upgradeData;

    [Header("Hedef (FusionUnlock tipi için)")]
    public TowerFusionData fusionData;

    [Header("Gereksinimler")]
    public List<string> prerequisiteNodeIds = new List<string>();

    [Header("Maliyet")]
    public int goldCost;
    public int soulCost;
    public List<ItemCost> itemCosts = new List<ItemCost>();

    [Header("UI Konumu")]
    public Vector2 uiPosition;
}

/// <summary>
/// Item maliyet yapısı.
/// </summary>
[System.Serializable]
public class ItemCost
{
    public ItemData item;
    public int amount;
}

/// <summary>
/// Tüm kule türlerini kapsayan tek yetenek ağacı verisi.
/// </summary>
[CreateAssetMenu(fileName = "TowerSkillTree", menuName = "Building/Tower Skill Tree")]
public class TowerSkillTreeData : ScriptableObject
{
    [Header("Ağaç Node'ları")]
    public List<SkillTreeNode> nodes = new List<SkillTreeNode>();

    [Header("Çizgi Ayarları")]
    [Range(0f, 1f)] public float lineCurvature = 0.5f;
    [Range(1f, 10f)] public float lineWidth = 3f;
    public Color lineLockedColor = new Color(0.35f, 0.35f, 0.35f, 0.5f);
    public Color lineUnlockedColor = new Color(0.3f, 0.9f, 0.4f, 0.9f);
}
