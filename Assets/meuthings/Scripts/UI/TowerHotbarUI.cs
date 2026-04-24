using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kule seçim hotbar'ı — BuildingManager.AvailableTowers üzerinden slot üretir,
/// 1/2/3... klavye seçimini highlight'la yansıtır, mana yetersizliğinde slot'u kırmızıya boyar.
/// </summary>
public class TowerHotbarUI : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Transform _slotContainer;
    [SerializeField] private TowerHotbarSlotUI _slotPrefab;

    private readonly List<TowerHotbarSlotUI> _spawnedSlots = new List<TowerHotbarSlotUI>();

    private void OnEnable()
    {
        BuildingManager.OnTowerIndexChanged += HandleIndexChanged;
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnManaChanged += HandleManaChanged;
    }

    private void OnDisable()
    {
        BuildingManager.OnTowerIndexChanged -= HandleIndexChanged;
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnManaChanged -= HandleManaChanged;
    }

    private void Start()
    {
        BuildSlots();

        if (BuildingManager.Instance != null)
            HandleIndexChanged(BuildingManager.Instance.CurrentTowerIndex);

        if (PlayerStats.Instance != null)
            HandleManaChanged(PlayerStats.Instance.CurrentMana, PlayerStats.Instance.MaxMana);
    }

    private void BuildSlots()
    {
        if (BuildingManager.Instance == null) return;
        if (_slotPrefab == null || _slotContainer == null) return;

        ClearSlots();

        var towers = BuildingManager.Instance.AvailableTowers;
        for (int i = 0; i < towers.Count; i++)
        {
            if (towers[i] == null) continue;

            var slot = Instantiate(_slotPrefab, _slotContainer);
            slot.Setup(towers[i], i + 1);
            _spawnedSlots.Add(slot);
        }
    }

    private void ClearSlots()
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
                Destroy(_spawnedSlots[i].gameObject);
        }
        _spawnedSlots.Clear();
    }

    private void HandleIndexChanged(int index)
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
                _spawnedSlots[i].SetSelected(i == index);
        }
    }

    private void HandleManaChanged(float current, float max)
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            var slot = _spawnedSlots[i];
            if (slot == null || slot.Data == null) continue;
            slot.SetAffordable(current >= slot.Data.placementManaCost);
        }
    }
}
