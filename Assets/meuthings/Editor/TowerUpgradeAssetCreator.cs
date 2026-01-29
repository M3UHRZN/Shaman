using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to create test TowerUpgradeData assets for Phase 1.
/// </summary>
public class TowerUpgradeAssetCreator : EditorWindow
{
    [MenuItem("Tools/Create Phase 1 Test Upgrades")]
    public static void CreatePhase1TestUpgrades()
    {
        string folderPath = "Assets/meuthings/Data/TowerUpgrades";
        
        // Ensure folder exists
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            Directory.CreateDirectory(folderPath);
            AssetDatabase.Refresh();
        }

        // 1. HP Boost Tier 1
        CreateUpgrade(
            folderPath + "/HPBoost_Tier1.asset",
            "HP Boost I",
            "Increases tower HP by 50 and HP multiplier by 20%",
            goldCost: 50,
            hpBonus: 50f,
            hpMultiplier: 1.2f
        );

        // 2. Damage Boost Tier 1
        CreateUpgrade(
            folderPath + "/DamageBoost_Tier1.asset",
            "Damage Boost I",
            "Increases tower damage by 30%",
            goldCost: 75,
            damageMultiplier: 1.3f
        );

        // 3. Attack Speed Tier 1
        CreateUpgrade(
            folderPath + "/AttackSpeed_Tier1.asset",
            "Attack Speed I",
            "Reduces cooldown by 20% (faster attacks)",
            goldCost: 60,
            cooldownMultiplier: 0.8f
        );

        // 4. Mana Capacity Tier 1
        CreateUpgrade(
            folderPath + "/ManaCapacity_Tier1.asset",
            "Mana Capacity I",
            "Increases mana capacity by 50",
            goldCost: 40,
            manaCapacityBonus: 50f
        );

        // 5. Mana Efficiency Tier 1
        CreateUpgrade(
            folderPath + "/ManaEfficiency_Tier1.asset",
            "Mana Efficiency I",
            "Reduces mana cost by 15%",
            goldCost: 70,
            manaEfficiencyMultiplier: 0.85f
        );

        // 6. Range Boost Tier 1
        CreateUpgrade(
            folderPath + "/RangeBoost_Tier1.asset",
            "Range Boost I",
            "Increases attack range by 2 units",
            goldCost: 55,
            rangeBonus: 2f
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("✅ Phase 1 test upgrades created successfully in " + folderPath);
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
