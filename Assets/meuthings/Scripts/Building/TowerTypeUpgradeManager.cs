using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(0)]
public class TowerTypeUpgradeManager : MonoBehaviour
{
    public static TowerTypeUpgradeManager Instance { get; private set; }

    private readonly Dictionary<TowerData, List<TowerUpgradeData>> _unlockedUpgrades = new Dictionary<TowerData, List<TowerUpgradeData>>();

    public static event Action<TowerData, TowerUpgradeData> OnTypeUpgradeUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public bool UnlockUpgrade(TowerData towerType, TowerUpgradeData upgrade)
    {
        if (towerType == null || upgrade == null) return false;
        if (IsUpgradeUnlocked(towerType, upgrade)) return false;
        if (!CanAfford(upgrade)) return false;

        SpendCosts(upgrade);

        if (!_unlockedUpgrades.ContainsKey(towerType))
        {
            _unlockedUpgrades[towerType] = new List<TowerUpgradeData>();
        }

        _unlockedUpgrades[towerType].Add(upgrade);
        ApplyToAllTowersOfType(towerType);
        OnTypeUpgradeUnlocked?.Invoke(towerType, upgrade);
        return true;
    }

    public void ApplyToAllTowersOfType(TowerData type)
    {
        if (type == null || GridSystem.Instance == null) return;

        var allTowers = GridSystem.Instance.GetAllTowers();
        foreach (var tower in allTowers)
        {
            if (tower == null || tower.Data != type) continue;
            ReapplyTypeUpgrades(tower);
        }
    }

    public void ApplyTypeUpgradesToTower(Tower tower)
    {
        if (tower == null || tower.Data == null) return;

        if (!_unlockedUpgrades.TryGetValue(tower.Data, out var upgrades)) return;

        foreach (var upgrade in upgrades)
        {
            if (upgrade == null) continue;
            if (tower.HasUpgrade(upgrade)) continue;
            tower.ApplyUpgrade(upgrade);
        }
    }

    public void ReapplyTypeUpgrades(Tower tower)
    {
        if (tower == null) return;
        ApplyTypeUpgradesToTower(tower);
    }

    public List<TowerUpgradeData> GetUnlockedUpgrades(TowerData type)
    {
        if (type == null) return new List<TowerUpgradeData>();
        return _unlockedUpgrades.TryGetValue(type, out var upgrades)
            ? new List<TowerUpgradeData>(upgrades)
            : new List<TowerUpgradeData>();
    }

    public bool IsUpgradeUnlocked(TowerData type, TowerUpgradeData upgrade)
    {
        if (type == null || upgrade == null) return false;
        return _unlockedUpgrades.TryGetValue(type, out var upgrades) && upgrades.Contains(upgrade);
    }

    private bool CanAfford(TowerUpgradeData upgrade)
    {
        if (PlayerStats.Instance == null) return false;
        if (PlayerStats.Instance.Gold < upgrade.goldCost || PlayerStats.Instance.Soul < upgrade.soulCost) return false;

        if (upgrade.itemCosts != null && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in upgrade.itemCosts)
            {
                if (itemCost == null || itemCost.item == null || itemCost.amount <= 0) continue;
                if (!PlayerInventory.Instance.HasItem(itemCost.item, itemCost.amount))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private void SpendCosts(TowerUpgradeData upgrade)
    {
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.TrySpendGold(upgrade.goldCost);
            PlayerStats.Instance.TrySpendSoul(upgrade.soulCost);
        }

        if (upgrade.itemCosts != null && PlayerInventory.Instance != null)
        {
            foreach (var itemCost in upgrade.itemCosts)
            {
                if (itemCost == null || itemCost.item == null || itemCost.amount <= 0) continue;
                PlayerInventory.Instance.RemoveItem(itemCost.item, itemCost.amount);
            }
        }
    }

    public TowerTypeUpgradeSaveData GetSaveData()
    {
        TowerTypeUpgradeSaveData data = new TowerTypeUpgradeSaveData();

        foreach (var pair in _unlockedUpgrades)
        {
            if (pair.Key == null) continue;

            var entry = new TowerTypeUpgradeSaveData.TypeUpgradeEntry
            {
                towerDataName = pair.Key.name,
                upgradeNames = new List<string>()
            };

            foreach (var upgrade in pair.Value)
            {
                if (upgrade != null)
                {
                    entry.upgradeNames.Add(upgrade.name);
                }
            }

            data.unlockedUpgrades.Add(entry);
        }

        return data;
    }

    public void LoadSaveData(TowerTypeUpgradeSaveData data)
    {
        _unlockedUpgrades.Clear();

        if (data?.unlockedUpgrades == null) return;

        foreach (var entry in data.unlockedUpgrades)
        {
            if (string.IsNullOrEmpty(entry.towerDataName)) continue;

            TowerData towerData = Resources.Load<TowerData>($"TowerData/{entry.towerDataName}");
            if (towerData == null) continue;

            if (!_unlockedUpgrades.ContainsKey(towerData))
            {
                _unlockedUpgrades[towerData] = new List<TowerUpgradeData>();
            }

            foreach (var upgradeName in entry.upgradeNames)
            {
                TowerUpgradeData upgrade = Resources.Load<TowerUpgradeData>($"TowerUpgrades/{upgradeName}");
                if (upgrade != null && !_unlockedUpgrades[towerData].Contains(upgrade))
                {
                    _unlockedUpgrades[towerData].Add(upgrade);
                }
            }
        }

        if (GridSystem.Instance == null) return;

        foreach (var tower in GridSystem.Instance.GetAllTowers())
        {
            if (tower != null)
            {
                ApplyTypeUpgradesToTower(tower);
            }
        }
    }
}
