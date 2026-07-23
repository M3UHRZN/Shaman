using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Kayıt edilecek kule verileri.
/// </summary>
[System.Serializable]
public class TowerSaveData
{
    public string towerDataName;           // TowerData asset name
    public Vector2Int gridPosition;        // Grid position
    public long placementOrder;            // Deterministik Ak Ana eşleşme sırası
    public float currentHP;                // Current health
    public float currentMana;              // Current mana
    public int upgradeLevel;               // Total upgrades applied
    public List<string> appliedUpgradeNames; // Upgrade asset names
    public bool isPassive;                 // Passive mode state
    public List<string> layerDataNames;    // Üst katman TowerData asset adları (taban towerDataName'de) — null: tek kat (eski kayıt)
}
