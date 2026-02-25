using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Kule türü bazlı global upgrade sistemi.
/// Bir kule türüne yapılan upgrade, mevcut ve gelecekteki TÜM o tür kulelerini etkiler.
/// Per-instance upgrade sistemi (TowerUpgradeManager) ile birlikte çalışır.
/// </summary>
public class TowerTypeUpgradeManager : MonoBehaviour
{
    public static TowerTypeUpgradeManager Instance { get; private set; }

    /// <summary>
    /// Tür upgrade'i açıldığında tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// </summary>
    public static event Action<TowerData, TowerUpgradeData> OnTypeUpgradeUnlocked;

    // Her kule türü için açılmış upgrade'ler
    private Dictionary<TowerData, List<TowerUpgradeData>> _unlockedUpgrades = new Dictionary<TowerData, List<TowerUpgradeData>>();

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
    /// Upgrade aç. Maliyet kontrol ve harcama dahil.
    /// </summary>
    public bool UnlockUpgrade(TowerData towerType, TowerUpgradeData upgrade)
    {
        if (towerType == null || upgrade == null) return false;

        // Zaten açılmış mı?
        if (IsUpgradeUnlocked(towerType, upgrade)) return false;

        // Gold maliyet kontrolü ve harcama
        if (PlayerStats.Instance == null) return false;

        if (!PlayerStats.Instance.TrySpendGold(upgrade.goldCost))
        {
            #if UNITY_EDITOR
            Debug.LogWarning($"Yetersiz altın! Gerekli: {upgrade.goldCost}");
            #endif
            return false;
        }

        // Soul maliyet kontrolü ve harcama
        if (upgrade.soulCost > 0 && !PlayerStats.Instance.TrySpendSoul(upgrade.soulCost))
        {
            // Geri ver
            PlayerStats.Instance.AddGold(upgrade.goldCost);
            #if UNITY_EDITOR
            Debug.LogWarning($"Yetersiz ruh! Gerekli: {upgrade.soulCost}");
            #endif
            return false;
        }

        // Item maliyet kontrolü ve harcama
        if (upgrade.itemCosts != null && upgrade.itemCosts.Count > 0)
        {
            if (PlayerInventory.Instance == null)
            {
                PlayerStats.Instance.AddGold(upgrade.goldCost);
                if (upgrade.soulCost > 0) PlayerStats.Instance.AddSoul(upgrade.soulCost);
                Debug.LogWarning("PlayerInventory bulunamadı — sahneye ekleyin!");
                return false;
            }

            // Önce tüm itemlar yeterli mi kontrol et
            foreach (var itemCost in upgrade.itemCosts)
            {
                if (itemCost.item == null) continue;
                if (!PlayerInventory.Instance.HasItem(itemCost.item, itemCost.amount))
                {
                    // Geri ver
                    PlayerStats.Instance.AddGold(upgrade.goldCost);
                    if (upgrade.soulCost > 0) PlayerStats.Instance.AddSoul(upgrade.soulCost);
                    #if UNITY_EDITOR
                    Debug.LogWarning($"Yetersiz malzeme: {itemCost.item.itemName} x{itemCost.amount}");
                    #endif
                    return false;
                }
            }

            // Tüm itemları harca
            foreach (var itemCost in upgrade.itemCosts)
            {
                if (itemCost.item == null) continue;
                PlayerInventory.Instance.RemoveItem(itemCost.item, itemCost.amount);
            }
        }

        // Upgrade'i kaydet
        if (!_unlockedUpgrades.ContainsKey(towerType))
            _unlockedUpgrades[towerType] = new List<TowerUpgradeData>();

        _unlockedUpgrades[towerType].Add(upgrade);

        // Mevcut tüm kulelere uygula
        ApplyToAllTowersOfType(towerType);

        // Event tetikle
        OnTypeUpgradeUnlocked?.Invoke(towerType, upgrade);

        #if UNITY_EDITOR
        Debug.Log($"Tür upgrade açıldı: {upgrade.upgradeName} → {towerType.towerName}");
        #endif

        return true;
    }

    /// <summary>
    /// Maliyet ödemeden upgrade aç (SkillTreeUI ödemeyi zaten yaptığında veya yükleme için).
    /// </summary>
    public void UnlockUpgradeWithoutCost(TowerData towerType, TowerUpgradeData upgrade)
    {
        if (towerType == null || upgrade == null) return;
        if (IsUpgradeUnlocked(towerType, upgrade)) return;

        if (!_unlockedUpgrades.ContainsKey(towerType))
            _unlockedUpgrades[towerType] = new List<TowerUpgradeData>();

        _unlockedUpgrades[towerType].Add(upgrade);

        // Mevcut tüm kulelere uygula
        ApplyToAllTowersOfType(towerType);

        // Event tetikle
        OnTypeUpgradeUnlocked?.Invoke(towerType, upgrade);

        #if UNITY_EDITOR
        Debug.Log($"Tür upgrade açıldı: {upgrade.upgradeName} → {towerType.towerName}");
        #endif
    }

    /// <summary>
    /// Belirtilen türdeki tüm mevcut kulelere upgrade'leri uygula.
    /// </summary>
    private void ApplyToAllTowersOfType(TowerData type)
    {
        if (GridSystem.Instance == null) return;

        List<Tower> allTowers = GridSystem.Instance.GetAllTowers();
        foreach (var tower in allTowers)
        {
            if (tower != null && tower.Data == type)
            {
                ReapplyTypeUpgrades(tower);
            }
        }
    }

    /// <summary>
    /// Kuleye tüm tür upgrade'lerini yeniden uygula.
    /// </summary>
    private void ReapplyTypeUpgrades(Tower tower)
    {
        if (!_unlockedUpgrades.TryGetValue(tower.Data, out var upgrades)) return;

        foreach (var upgrade in upgrades)
        {
            // Zaten uygulanmışsa atla
            if (tower.HasUpgrade(upgrade)) continue;
            tower.ApplyUpgrade(upgrade);
        }
    }

    /// <summary>
    /// Yeni yerleştirilen kuleye mevcut tür upgrade'lerini uygula.
    /// Tower.Initialize() sonrası çağrılır.
    /// </summary>
    public void ApplyTypeUpgradesToTower(Tower tower)
    {
        if (tower == null || tower.Data == null) return;
        if (!_unlockedUpgrades.TryGetValue(tower.Data, out var upgrades)) return;

        foreach (var upgrade in upgrades)
        {
            tower.ApplyUpgrade(upgrade);
        }
    }

    /// <summary>
    /// Belirtilen tür için açılmış upgrade'leri döndür.
    /// </summary>
    public List<TowerUpgradeData> GetUnlockedUpgrades(TowerData type)
    {
        if (type == null || !_unlockedUpgrades.TryGetValue(type, out var upgrades))
            return new List<TowerUpgradeData>();

        return new List<TowerUpgradeData>(upgrades);
    }

    /// <summary>
    /// Upgrade zaten açılmış mı?
    /// </summary>
    public bool IsUpgradeUnlocked(TowerData type, TowerUpgradeData upgrade)
    {
        if (type == null || upgrade == null) return false;
        return _unlockedUpgrades.TryGetValue(type, out var upgrades) && upgrades.Contains(upgrade);
    }

    /// <summary>
    /// Kayıt verisi oluştur.
    /// </summary>
    public TowerTypeUpgradeSaveData GetSaveData()
    {
        var data = new TowerTypeUpgradeSaveData
        {
            unlockedUpgrades = new List<TowerTypeUpgradeSaveData.TypeUpgradeEntry>()
        };

        foreach (var kvp in _unlockedUpgrades)
        {
            if (kvp.Key == null) continue;

            var upgradeNames = new List<string>();
            foreach (var upgrade in kvp.Value)
            {
                if (upgrade != null) upgradeNames.Add(upgrade.name);
            }

            data.unlockedUpgrades.Add(new TowerTypeUpgradeSaveData.TypeUpgradeEntry
            {
                towerDataName = kvp.Key.name,
                upgradeNames = upgradeNames
            });
        }

        return data;
    }

    /// <summary>
    /// Kayıttan veri yükle.
    /// </summary>
    public void LoadSaveData(TowerTypeUpgradeSaveData data)
    {
        _unlockedUpgrades.Clear();

        if (data == null || data.unlockedUpgrades == null) return;

        foreach (var entry in data.unlockedUpgrades)
        {
            TowerData towerType = Resources.Load<TowerData>($"TowerData/{entry.towerDataName}");
            if (towerType == null)
            {
                Debug.LogWarning($"TowerData bulunamadı: {entry.towerDataName}");
                continue;
            }

            foreach (var upgradeName in entry.upgradeNames)
            {
                TowerUpgradeData upgrade = Resources.Load<TowerUpgradeData>($"TowerUpgrades/{upgradeName}");
                if (upgrade != null)
                {
                    UnlockUpgradeWithoutCost(towerType, upgrade);
                }
                else
                {
                    Debug.LogWarning($"Upgrade bulunamadı: {upgradeName}");
                }
            }
        }

        // Yükleme sonrası mevcut kulelere uygula
        foreach (var kvp in _unlockedUpgrades)
        {
            ApplyToAllTowersOfType(kvp.Key);
        }
    }
}
