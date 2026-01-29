using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to create Tier 1 upgrades from Claudework.md plan.
/// </summary>
public class Tier1UpgradeCreator : EditorWindow
{
    [MenuItem("Tools/Create Tier 1 Upgrades (Plan)")]
    public static void CreateTier1Upgrades()
    {
        string folderPath = "Assets/meuthings/Data/TowerUpgrades";
        
        // Ensure folder exists
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Directory.CreateDirectory(folderPath);
            AssetDatabase.Refresh();
        }

        // 1. Reinforced Foundation (50 gold)
        CreateUpgrade(
            folderPath + "/ReinforcedFoundation.asset",
            "Reinforced Foundation",
            "+50 HP base\n+20% max HP multiplier",
            goldCost: 50,
            hpBonus: 50f,
            hpMultiplier: 1.2f,
            isStackable: false
        );

        // 2. Mana Crystal (75 gold)
        CreateUpgrade(
            folderPath + "/ManaCrystal.asset",
            "Mana Crystal",
            "+50 max mana base\n+20% mana capacity multiplier",
            goldCost: 75,
            manaCapacityBonus: 50f,
            manaCapacityMultiplier: 1.2f,
            isStackable: false
        );

        // 3. Efficient Runes (60 gold) - Stackable up to 2x
        CreateUpgrade(
            folderPath + "/EfficientRunes.asset",
            "Efficient Runes",
            "0.75x mana cost multiplier (-25% cost)\nAffects all attacks on this tower\nStackable up to 2x",
            goldCost: 60,
            manaEfficiencyMultiplier: 0.75f,
            isStackable: true,
            maxStacks: 2
        );

        // 4. Power Infusion (80 gold) - Stackable up to 3x
        CreateUpgrade(
            folderPath + "/PowerInfusion.asset",
            "Power Infusion",
            "1.3x damage multiplier (+30%)\nAffects all attacks on this tower\nStackable up to 3x",
            goldCost: 80,
            damageMultiplier: 1.3f,
            isStackable: true,
            maxStacks: 3
        );

        // 5. Rapid Casting (70 gold) - Stackable up to 3x
        CreateUpgrade(
            folderPath + "/RapidCasting.asset",
            "Rapid Casting",
            "0.8x cooldown multiplier (-20% cooldown)\nAffects all attacks on this tower\nStackable up to 3x",
            goldCost: 70,
            cooldownMultiplier: 0.8f,
            isStackable: true,
            maxStacks: 3
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("✅ Tier 1 upgrades (from plan) created successfully in " + folderPath);
    }

    private static void CreateUpgrade(
        string assetPath,
        string upgradeName,
        string description,
        int goldCost = 50,
        int soulCost = 0,
        int requiredTowerLevel = 0,
        float hpBonus = 0f,
        float hpMultiplier = 1f,
        float manaCapacityBonus = 0f,
        float manaCapacityMultiplier = 1f,
        float manaEfficiencyMultiplier = 1f,
        float damageMultiplier = 1f,
        float cooldownMultiplier = 1f,
        float rangeBonus = 0f,
        bool isStackable = false,
        int maxStacks = 1
    )
    {
        // Check if asset already exists
        TowerUpgradeData existing = AssetDatabase.LoadAssetAtPath<TowerUpgradeData>(assetPath);
        if (existing != null)
        {
            Debug.LogWarning($"Asset already exists: {assetPath}. Skipping.");
            return;
        }

        TowerUpgradeData upgrade = ScriptableObject.CreateInstance<TowerUpgradeData>();
        
        // Identity
        upgrade.upgradeName = upgradeName;
        upgrade.description = description;
        
        // Requirements
        upgrade.requiredTowerLevel = requiredTowerLevel;
        upgrade.goldCost = goldCost;
        upgrade.soulCost = soulCost;
        upgrade.isStackable = isStackable;
        upgrade.maxStacks = maxStacks;
        
        // Tower Stat Bonuses
        upgrade.hpBonus = hpBonus;
        upgrade.hpMultiplier = hpMultiplier;
        upgrade.manaCapacityBonus = manaCapacityBonus;
        upgrade.manaCapacityMultiplier = manaCapacityMultiplier;
        upgrade.manaEfficiencyMultiplier = manaEfficiencyMultiplier;
        
        // Attack Stat Bonuses
        upgrade.damageMultiplier = damageMultiplier;
        upgrade.cooldownMultiplier = cooldownMultiplier;
        upgrade.rangeBonus = rangeBonus;
        
        AssetDatabase.CreateAsset(upgrade, assetPath);
        Debug.Log($"Created: {assetPath}");
    }
}
