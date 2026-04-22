using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Oyuncu yetenek ağacı node tipi.
/// </summary>
public enum PlayerSkillNodeType
{
    AttackUnlock,      // Yeni saldırı türü açar → PlayerAttackManager.AddAttack
    AttackTierUpgrade, // Mevcut saldırıyı yükseltir → PlayerAttackUpgradeManager
    StatPerk           // Kalıcı stat bonusu → PlayerStats.AddPermanentBonus
}

/// <summary>
/// Oyuncu yetenek ağacı tek bir node'u.
/// SkillTreeNode'un player versiyonu — aynı prerequisite/maliyet mantığı,
/// farklı hedef alanları (kule yerine saldırı/perk).
/// </summary>
[System.Serializable]
public class PlayerSkillNode
{
    [Header("Kimlik")]
    public string nodeId;
    public string displayName;
    [TextArea(2, 3)] public string description;
    public Sprite icon;

    [Header("Tip")]
    public PlayerSkillNodeType type = PlayerSkillNodeType.StatPerk;

    [Header("Hedef — AttackUnlock")]
    [Tooltip("Açılacak saldırı türü SO'su")]
    public AttackData targetAttackData;

    [Header("Hedef — AttackTierUpgrade")]
    [Tooltip("Uygulanacak upgrade tier SO'su")]
    public PlayerAttackUpgradeData targetUpgradeData;

    [Header("Hedef — StatPerk")]
    [Tooltip("Uygulanacak kalıcı stat bonusu SO'su")]
    public PlayerPerkData targetPerkData;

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
/// Oyuncu yetenek ağacı verisi — SafeZone altarından açılır.
/// PlayerSkillTreeManager bu SO'yu okur; PlayerSkillTreeEditorWindow ile düzenlenir.
/// </summary>
[CreateAssetMenu(fileName = "PlayerSkillTree", menuName = "Player/Skill Tree")]
public class PlayerSkillTreeData : ScriptableObject
{
    [Header("Ağaç Node'ları")]
    public List<PlayerSkillNode> nodes = new List<PlayerSkillNode>();

    [Header("Çizgi Ayarları")]
    [Range(0f, 1f)] public float lineCurvature = 0.5f;
    [Range(1f, 10f)] public float lineWidth = 3f;
    public Color lineLockedColor = new Color(0.35f, 0.35f, 0.35f, 0.5f);
    public Color lineUnlockedColor = new Color(0.3f, 0.9f, 0.4f, 0.9f);
}
