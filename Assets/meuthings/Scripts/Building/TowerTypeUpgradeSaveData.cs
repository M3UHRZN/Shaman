using System.Collections.Generic;

/// <summary>
/// Kule türü upgrade kayıt verisi.
/// </summary>
[System.Serializable]
public class TowerTypeUpgradeSaveData
{
    public List<TypeUpgradeEntry> unlockedUpgrades = new List<TypeUpgradeEntry>();

    [System.Serializable]
    public class TypeUpgradeEntry
    {
        public string towerDataName;
        public List<string> upgradeNames = new List<string>();
    }
}
