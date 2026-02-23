using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Items/Loot Table")]
public class LootTableData : ScriptableObject
{
    public List<LootEntry> entries = new List<LootEntry>();
}

[Serializable]
public class LootEntry
{
    public ItemData item;
    [Range(0f, 1f)] public float dropChance = 0.1f;
    public int minAmount = 1;
    public int maxAmount = 1;
}
