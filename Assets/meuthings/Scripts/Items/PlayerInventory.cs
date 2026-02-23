using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Oyuncu envanter sistemi. Item toplama, harcama ve kaydetme.
/// </summary>
[DefaultExecutionOrder(-100)]
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    /// <summary>
    /// Item miktarı değiştiğinde tetiklenir (item, yeni toplam miktar).
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// </summary>
    public static event Action<ItemData, int> OnItemChanged;

    private Dictionary<ItemData, int> _items = new Dictionary<ItemData, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Envantere item ekle.
    /// </summary>
    public void AddItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return;

        if (_items.ContainsKey(item))
        {
            _items[item] = Mathf.Min(_items[item] + amount, item.isStackable ? item.maxStack : 1);
        }
        else
        {
            _items[item] = Mathf.Min(amount, item.isStackable ? item.maxStack : 1);
        }

        OnItemChanged?.Invoke(item, _items[item]);
    }

    /// <summary>
    /// Envanterden item kaldır.
    /// </summary>
    public bool RemoveItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        if (!HasItem(item, amount)) return false;

        _items[item] -= amount;

        if (_items[item] <= 0)
        {
            _items.Remove(item);
            OnItemChanged?.Invoke(item, 0);
        }
        else
        {
            OnItemChanged?.Invoke(item, _items[item]);
        }

        return true;
    }

    /// <summary>
    /// Envanterde belirtilen miktarda item var mı?
    /// </summary>
    public bool HasItem(ItemData item, int amount = 1)
    {
        if (item == null) return false;
        return _items.TryGetValue(item, out int count) && count >= amount;
    }

    /// <summary>
    /// Item miktarını döndür.
    /// </summary>
    public int GetItemCount(ItemData item)
    {
        if (item == null) return 0;
        return _items.TryGetValue(item, out int count) ? count : 0;
    }

    /// <summary>
    /// Tüm itemları döndür (kopyası).
    /// </summary>
    public Dictionary<ItemData, int> GetAllItems()
    {
        return new Dictionary<ItemData, int>(_items);
    }

    /// <summary>
    /// Kayıt verisi oluştur.
    /// </summary>
    public InventorySaveData GetSaveData()
    {
        var data = new InventorySaveData { items = new List<InventorySaveData.ItemEntry>() };

        foreach (var kvp in _items)
        {
            if (kvp.Key != null && kvp.Value > 0)
            {
                data.items.Add(new InventorySaveData.ItemEntry
                {
                    itemName = kvp.Key.name,
                    count = kvp.Value
                });
            }
        }

        return data;
    }

    /// <summary>
    /// Kayıttan veri yükle.
    /// </summary>
    public void LoadSaveData(InventorySaveData data)
    {
        _items.Clear();

        if (data == null || data.items == null) return;

        foreach (var entry in data.items)
        {
            ItemData item = Resources.Load<ItemData>($"Items/{entry.itemName}");
            if (item != null)
            {
                _items[item] = entry.count;
                OnItemChanged?.Invoke(item, entry.count);
            }
            else
            {
                Debug.LogWarning($"Item bulunamadı: {entry.itemName}");
            }
        }
    }
}
