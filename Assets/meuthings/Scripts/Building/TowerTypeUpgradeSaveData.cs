using System;
using System.Collections.Generic;

[Serializable]
public class TowerTypeUpgradeSaveData
{
    public List<TypeUpgradeEntry> unlockedUpgrades = new List<TypeUpgradeEntry>();

    [Serializable]
    public class TypeUpgradeEntry
    {
        public string towerDataName;
        public List<string> upgradeNames = new List<string>();
    }
}
