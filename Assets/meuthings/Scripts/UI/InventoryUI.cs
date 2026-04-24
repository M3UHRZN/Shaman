using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// HUD'daki envanter paneli — PlayerInventory.OnItemChanged event'ine bağlanır,
/// her item için bir InventorySlotUI instantiate eder ve değişiklikleri yansıtır.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("Referanslar")]
    [Tooltip("Slot'ların instantiate edileceği parent (GridLayoutGroup tavsiye)")]
    [SerializeField] private Transform _slotContainer;

    [Tooltip("InventorySlotUI component'i taşıyan prefab")]
    [SerializeField] private InventorySlotUI _slotPrefab;

    private readonly Dictionary<ItemData, InventorySlotUI> _activeSlots = new Dictionary<ItemData, InventorySlotUI>();

    private void OnEnable()
    {
        PlayerInventory.OnItemChanged += HandleItemChanged;
        PopulateFromInventory();
    }

    private void OnDisable()
    {
        PlayerInventory.OnItemChanged -= HandleItemChanged;
    }

    private void PopulateFromInventory()
    {
        if (PlayerInventory.Instance == null) return;
        if (_slotPrefab == null || _slotContainer == null) return;

        // Temizle — tekrar OnEnable olursa çift slot olmasın
        ClearSlots();

        foreach (var kvp in PlayerInventory.Instance.GetAllItems())
        {
            if (kvp.Key == null || kvp.Value <= 0) continue;
            SpawnSlot(kvp.Key, kvp.Value);
        }
    }

    private void HandleItemChanged(ItemData item, int newCount)
    {
        if (item == null) return;
        if (_slotPrefab == null || _slotContainer == null) return;

        if (newCount <= 0)
        {
            // Slot'u kaldır
            if (_activeSlots.TryGetValue(item, out var slot))
            {
                if (slot != null) Destroy(slot.gameObject);
                _activeSlots.Remove(item);
            }
            return;
        }

        if (_activeSlots.TryGetValue(item, out var existing))
        {
            if (existing != null)
            {
                existing.UpdateCount(newCount);
                return;
            }
            // Reference null olmuş (scene unload vs.) — sil ve yeniden spawn et
            _activeSlots.Remove(item);
        }

        SpawnSlot(item, newCount);
    }

    private void SpawnSlot(ItemData item, int count)
    {
        var slot = Instantiate(_slotPrefab, _slotContainer);
        slot.Setup(item, count);
        _activeSlots[item] = slot;
    }

    private void ClearSlots()
    {
        foreach (var kvp in _activeSlots)
        {
            if (kvp.Value != null) Destroy(kvp.Value.gameObject);
        }
        _activeSlots.Clear();
    }
}
