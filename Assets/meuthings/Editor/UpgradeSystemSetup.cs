using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor utility to setup TowerUpgradeManager with test upgrades.
/// </summary>
public class UpgradeSystemSetup : EditorWindow
{
    [MenuItem("Tools/Setup Upgrade System Test")]
    public static void SetupUpgradeSystemTest()
    {
        // Find or create TowerUpgradeManager in scene
        TowerUpgradeManager manager = GameObject.FindFirstObjectByType<TowerUpgradeManager>();
        
        if (manager == null)
        {
            Debug.LogWarning("TowerUpgradeManager not found in scene. Please add it to a GameObject first.");
            return;
        }

        // Load all upgrade assets
        string[] guids = AssetDatabase.FindAssets("t:TowerUpgradeData", new[] { "Assets/meuthings/Data/TowerUpgrades" });
        
        if (guids.Length == 0)
        {
            Debug.LogError("No TowerUpgradeData assets found! Run 'Tools/Create Phase 1 Test Upgrades' first.");
            return;
        }

        // Use reflection to set the private _availableUpgrades field
        var field = typeof(TowerUpgradeManager).GetField("_availableUpgrades", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        if (field == null)
        {
            Debug.LogError("Could not find _availableUpgrades field in TowerUpgradeManager!");
            return;
        }

        var upgradeList = new System.Collections.Generic.List<TowerUpgradeData>();
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TowerUpgradeData upgrade = AssetDatabase.LoadAssetAtPath<TowerUpgradeData>(path);
            if (upgrade != null)
            {
                upgradeList.Add(upgrade);
                Debug.Log($"Added upgrade: {upgrade.upgradeName}");
            }
        }

        field.SetValue(manager, upgradeList);
        EditorUtility.SetDirty(manager);
        
        Debug.Log($"✅ TowerUpgradeManager configured with {upgradeList.Count} upgrades!");
    }
}
