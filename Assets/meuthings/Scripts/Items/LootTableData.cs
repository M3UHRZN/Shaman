using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Loot tablosu girişi.
/// </summary>
[System.Serializable]
public class LootEntry
{
    public ItemData item;
    [Range(0f, 1f)] public float dropChance = 0.5f;
    public int minAmount = 1;
    public int maxAmount = 1;
}

/// <summary>
/// Düşman veya ritual için loot tablosu.
/// </summary>
[CreateAssetMenu(fileName = "NewLootTable", menuName = "Items/Loot Table")]
public class LootTableData : ScriptableObject
{
    [Header("Loot Girişleri")]
    public List<LootEntry> entries = new List<LootEntry>();
}
