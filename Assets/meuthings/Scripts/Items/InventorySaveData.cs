using System.Collections.Generic;

/// <summary>
/// Envanter kayıt verisi.
/// </summary>
[System.Serializable]
public class InventorySaveData
{
    public List<ItemEntry> items = new List<ItemEntry>();

    [System.Serializable]
    public class ItemEntry
    {
        public string itemName;
        public int count;
    }
}
