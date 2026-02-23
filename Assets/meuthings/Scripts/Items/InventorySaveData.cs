using System;
using System.Collections.Generic;

[Serializable]
public class InventorySaveData
{
    public List<ItemEntry> items = new List<ItemEntry>();

    [Serializable]
    public class ItemEntry
    {
        public string itemName;
        public int count;
    }
}
