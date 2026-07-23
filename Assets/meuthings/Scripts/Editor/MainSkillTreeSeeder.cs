using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// FUSION_DESIGN §9 kilit zincirini MainSkillTree.asset icine kurar.
/// Idempotent — her calistirmada 14 dugumu bastan yazar.
/// Kartal agacta YOKTUR: FusionUnlockManager._startingTotem ile baslangicta aciktir.
/// </summary>
public static class MainSkillTreeSeeder
{
    private const string TREE_PATH = "Assets/Resources/MainSkillTree.asset";
    private const string TOWER_DIR = "Assets/Resources/TowerData";
    private const string FUSION_DIR = "Assets/Resources/FusionData";

    private const float COL = 220f;
    private const float ROW = 170f;

    [MenuItem("Shaman/Fusion/Seed MainSkillTree (Faz 5)")]
    public static void Seed()
    {
        var tree = AssetDatabase.LoadAssetAtPath<TowerSkillTreeData>(TREE_PATH);
        if (tree == null)
        {
            Debug.LogError($"MainSkillTree bulunamadi: {TREE_PATH}");
            return;
        }

        var nodes = new List<SkillTreeNode>();

        // --- Satir 0: taban totemler (Kartal baslangicta acik, dugumu yok) ---
        nodes.Add(TotemNode("totem_kurt", "Kurt", "Kurt", 60, 0,
            new Vector2(-COL * 0.5f, 0f)));
        nodes.Add(TotemNode("totem_umay", "Umay", "Umay", 120, 0,
            new Vector2(COL * 0.5f, 0f), "totem_kurt"));

        // --- Satir 1: 2. kat izni ---
        nodes.Add(PermissionNode("izin_kat2", "2. Kat Izni", 2, 200, 1,
            new Vector2(0f, ROW), "totem_kurt", "totem_umay"));

        // --- Satir 2: 2 kat yildizlari (6) ---
        string[] tier2Ids    = { "yildiz_semruk", "yildiz_tulpar", "yildiz_bozkurt",
                                 "yildiz_asena", "yildiz_huma", "yildiz_akana" };
        string[] tier2Names  = { "Semruk", "Tulpar", "Bozkurt", "Asena", "Huma", "Ak Ana" };
        string[] tier2Recipe = { "Recipe_Semruk", "Recipe_Tulpar", "Recipe_Bozkurt",
                                 "Recipe_Asena", "Recipe_Huma", "Recipe_AkAna" };

        for (int i = 0; i < tier2Ids.Length; i++)
        {
            float x = (i - (tier2Ids.Length - 1) * 0.5f) * COL;
            nodes.Add(FusionNode(tier2Ids[i], tier2Names[i], tier2Recipe[i], 300, 1,
                new Vector2(x, ROW * 2f), "izin_kat2"));
        }

        // --- Satir 3: 3. kat izni ---
        nodes.Add(PermissionNode("izin_kat3", "3. Kat Izni", 3, 600, 3,
            new Vector2(0f, ROW * 3f), "izin_kat2"));

        // --- Satir 4: 3 kat yildizlari (4) — hat devamliligi onkosullari (§9) ---
        nodes.Add(FusionNode("yildiz_tengri", "Tengri", "Recipe_Tengri", 900, 4,
            new Vector2(-COL * 1.5f, ROW * 4f), "izin_kat3", "yildiz_semruk"));
        nodes.Add(FusionNode("yildiz_kokbori", "Kok Bori", "Recipe_KokBori", 900, 4,
            new Vector2(-COL * 0.5f, ROW * 4f), "izin_kat3", "yildiz_bozkurt"));
        nodes.Add(FusionNode("yildiz_otuken", "Otuken Ana", "Recipe_OtukenAna", 900, 4,
            new Vector2(COL * 0.5f, ROW * 4f), "izin_kat3", "yildiz_akana"));
        // Kam ISTISNASI (§9): yalnizca 3. Kat Izni ister, hat onkosulu YOK
        nodes.Add(FusionNode("yildiz_kam", "Kam", "Recipe_Kam", 900, 4,
            new Vector2(COL * 1.5f, ROW * 4f), "izin_kat3"));

        tree.nodes = nodes;
        EditorUtility.SetDirty(tree);
        AssetDatabase.SaveAssets();

        Debug.Log($"MainSkillTree kuruldu: {nodes.Count} dugum.");
    }

    private static SkillTreeNode TotemNode(string id, string displayName, string towerAsset,
        int gold, int soul, Vector2 pos, params string[] prereqs)
    {
        var node = BaseNode(id, displayName, gold, soul, pos, prereqs);
        node.type = SkillNodeType.TowerUnlock;
        node.targetUnlockTower =
            AssetDatabase.LoadAssetAtPath<TowerData>($"{TOWER_DIR}/{towerAsset}.asset");
        if (node.targetUnlockTower == null)
            Debug.LogError($"TowerData bulunamadi: {towerAsset}");
        node.description = $"{displayName} totemini insa edilebilir yapar.";
        return node;
    }

    private static SkillTreeNode PermissionNode(string id, string displayName, int height,
        int gold, int soul, Vector2 pos, params string[] prereqs)
    {
        var node = BaseNode(id, displayName, gold, soul, pos, prereqs);
        node.type = SkillNodeType.StackPermission;
        node.stackPermissionHeight = height;
        node.description = $"Totem yiginini {height}. kata cikarmaya izin verir.";
        return node;
    }

    private static SkillTreeNode FusionNode(string id, string displayName, string recipeAsset,
        int gold, int soul, Vector2 pos, params string[] prereqs)
    {
        var node = BaseNode(id, displayName, gold, soul, pos, prereqs);
        node.type = SkillNodeType.FusionUnlock;
        node.fusionData =
            AssetDatabase.LoadAssetAtPath<TowerFusionData>($"{FUSION_DIR}/{recipeAsset}.asset");
        if (node.fusionData == null)
            Debug.LogError($"TowerFusionData bulunamadi: {recipeAsset}");
        node.description = $"{displayName} yildiz kimligini uyandirir.";
        return node;
    }

    private static SkillTreeNode BaseNode(string id, string displayName,
        int gold, int soul, Vector2 pos, string[] prereqs)
    {
        return new SkillTreeNode
        {
            nodeId = id,
            displayName = displayName,
            goldCost = gold,
            soulCost = soul,
            uiPosition = pos,
            prerequisiteNodeIds = new List<string>(prereqs ?? new string[0])
        };
    }
}
