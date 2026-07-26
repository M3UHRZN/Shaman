using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEditor;
using UnityEngine;

/// <summary>
/// "Shaman/Fusion/Doğrula (Reçete + Skill Tree)" menü komutu: projedeki tüm
/// TowerFusionData ve TowerSkillTreeData asset'lerini yükler, saf
/// FusionContentValidator ile YAPISAL kontrol yapar (boş zorunlu alan, dangling
/// önkoşul, girdi çakışması) ve sonucu console'a yazar. Balans/tasarım kontrolü DEĞİL.
/// </summary>
public static class FusionContentValidatorMenu
{
    [MenuItem("Shaman/Fusion/Doğrula (Reçete + Skill Tree)")]
    public static void Validate()
    {
        var issues = new List<string>();

        int recipeCount = ValidateRecipes(issues);
        int nodeCount = ValidateSkillTrees(issues);

        if (issues.Count == 0)
        {
            Debug.Log($"[Fusion Doğrulama] ✓ Temiz — {recipeCount} reçete, {nodeCount} node yapısal sorunsuz.");
            return;
        }

        Debug.LogWarning($"[Fusion Doğrulama] {issues.Count} sorun bulundu ({recipeCount} reçete, {nodeCount} node tarandı):");
        for (int i = 0; i < issues.Count; i++)
            Debug.LogWarning("  • " + issues[i]);
    }

    private static int ValidateRecipes(List<string> issues)
    {
        var inputs = new List<RecipeInput>();
        foreach (string guid in AssetDatabase.FindAssets("t:TowerFusionData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var recipe = AssetDatabase.LoadAssetAtPath<TowerFusionData>(path);
            if (recipe == null) continue;
            inputs.Add(new RecipeInput(
                recipe.name,
                recipe.baseTotem != null ? recipe.baseTotem.name : null,
                recipe.upperA != null ? recipe.upperA.name : null,
                recipe.upperB != null ? recipe.upperB.name : null,
                recipe.resultTower != null ? recipe.resultTower.name : null));
        }
        FusionContentValidator.ValidateRecipes(inputs, issues);
        return inputs.Count;
    }

    private static int ValidateSkillTrees(List<string> issues)
    {
        int total = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:TowerSkillTreeData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var tree = AssetDatabase.LoadAssetAtPath<TowerSkillTreeData>(path);
            if (tree == null || tree.nodes == null) continue;

            var inputs = new List<SkillNodeInput>(tree.nodes.Count);
            foreach (SkillTreeNode node in tree.nodes)
            {
                if (node == null) continue;
                inputs.Add(new SkillNodeInput(
                    node.nodeId,
                    node.type.ToString(),
                    HasTarget(node),
                    node.prerequisiteNodeIds));
            }

            // Ağaç adını sorun mesajlarına iliştir
            var treeIssues = new List<string>();
            FusionContentValidator.ValidateSkillNodes(inputs, treeIssues);
            for (int i = 0; i < treeIssues.Count; i++)
                issues.Add($"[{tree.name}] {treeIssues[i]}");

            total += inputs.Count;
        }
        return total;
    }

    /// <summary>Node'un tipine özel hedefi atanmış mı.</summary>
    private static bool HasTarget(SkillTreeNode node)
    {
        switch (node.type)
        {
            case SkillNodeType.TowerUpgrade: return node.upgradeData != null;
            case SkillNodeType.FusionUnlock: return node.fusionData != null;
            case SkillNodeType.TowerUnlock: return node.targetUnlockTower != null;
            case SkillNodeType.StackPermission: return node.stackPermissionHeight is 2 or 3;
            default: return false;
        }
    }
}
