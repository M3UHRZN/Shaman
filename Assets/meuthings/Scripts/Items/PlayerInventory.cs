using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }
    public static event Action<ItemData, int> OnItemChanged;

    private readonly Dictionary<ItemData, int> _items = new Dictionary<ItemData, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void AddItem(ItemData itemData, int amount)
    {
        if (itemData == null || amount <= 0) return;

        if (!_items.ContainsKey(itemData))
        {
            _items[itemData] = 0;
        }

        int max = itemData.isStackable ? Mathf.Max(1, itemData.maxStack) : 1;
        _items[itemData] = Mathf.Clamp(_items[itemData] + amount, 0, max);
        OnItemChanged?.Invoke(itemData, _items[itemData]);
    }

    public bool RemoveItem(ItemData itemData, int amount)
    {
        if (itemData == null || amount <= 0) return false;
        if (!HasItem(itemData, amount)) return false;

        _items[itemData] -= amount;
        if (_items[itemData] <= 0)
        {
            _items.Remove(itemData);
            OnItemChanged?.Invoke(itemData, 0);
            return true;
        }

        OnItemChanged?.Invoke(itemData, _items[itemData]);
        return true;
    }

    public bool HasItem(ItemData itemData, int amount)
    {
        if (itemData == null || amount <= 0) return false;
        return _items.TryGetValue(itemData, out int count) && count >= amount;
    }

    public int GetItemCount(ItemData itemData)
    {
        if (itemData == null) return 0;
        return _items.TryGetValue(itemData, out int count) ? count : 0;
    }

    public Dictionary<ItemData, int> GetAllItems()
    {
        return new Dictionary<ItemData, int>(_items);
    }

    public InventorySaveData GetSaveData()
    {
        InventorySaveData data = new InventorySaveData();
        foreach (var kvp in _items)
        {
            if (kvp.Key == null || kvp.Value <= 0) continue;
            data.items.Add(new InventorySaveData.ItemEntry
            {
                itemName = kvp.Key.name,
                count = kvp.Value
            });
        }

        return data;
    }

    public void LoadSaveData(InventorySaveData data)
    {
        _items.Clear();
        if (data?.items == null) return;

        foreach (var entry in data.items)
        {
            if (string.IsNullOrEmpty(entry.itemName) || entry.count <= 0) continue;

            ItemData item = Resources.Load<ItemData>($"Items/{entry.itemName}");
            if (item == null)
            {
                Debug.LogWarning($"ItemData bulunamadı: {entry.itemName}");
                continue;
            }

            _items[item] = entry.count;
            OnItemChanged?.Invoke(item, entry.count);
        }
    }
}
