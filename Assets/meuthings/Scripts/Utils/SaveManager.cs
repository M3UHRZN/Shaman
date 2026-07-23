using UnityEngine;
using System.Collections.Generic;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    private const string SAVE_KEY = "ShamanGameSave_v1";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    [System.Serializable]
    public class GameSaveData
    {
        public PlayerSaveData playerData;
        public BuildingSaveData buildingData;
        public PlayerAttackUpgradeSaveData attackUpgradeData;
        public InventorySaveData inventoryData;
        public TowerTypeUpgradeSaveData towerTypeUpgradeData;
        public FusionUnlockSaveData fusionUnlockData;
        public PlayerSkillTreeSaveData playerSkillTreeData;
        public string timestamp;
    }

    [System.Serializable]
    public class BuildingSaveData
    {
        public List<TowerSaveData> placedTowers;
    }

    [System.Serializable]
    public class PlayerAttackUpgradeSaveData
    {
        public List<AttackTierEntry> attackTiers;

        [System.Serializable]
        public class AttackTierEntry
        {
            public string attackName;
            public int tier;
        }
    }

    public void SaveGame()
    {
        GameSaveData saveData = new GameSaveData
        {
            playerData = PlayerStats.Instance.GetSaveData(),
            buildingData = GetBuildingData(),
            attackUpgradeData = GetAttackUpgradeData(),
            inventoryData = PlayerInventory.Instance != null ? PlayerInventory.Instance.GetSaveData() : null,
            towerTypeUpgradeData = TowerTypeUpgradeManager.Instance != null ? TowerTypeUpgradeManager.Instance.GetSaveData() : null,
            fusionUnlockData = FusionUnlockManager.Instance != null ? FusionUnlockManager.Instance.GetSaveData() : null,
            playerSkillTreeData = PlayerSkillTreeManager.Instance != null ? PlayerSkillTreeManager.Instance.GetSaveData() : null,
            timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        string json = JsonUtility.ToJson(saveData, true);
        PlayerPrefs.SetString(SAVE_KEY, json);
        PlayerPrefs.Save();

        Debug.Log("Oyun kaydedildi!");
    }

    public void LoadGame()
    {
        if (!PlayerPrefs.HasKey(SAVE_KEY))
        {
            Debug.LogWarning("Kaydedilmiş oyun bulunamadı!");
            return;
        }

        string json = PlayerPrefs.GetString(SAVE_KEY);
        GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);

        // Player verilerini yükle
        PlayerStats.Instance.LoadSaveData(saveData.playerData);

        // Fusion kilitleri kuleler kurulmadan önce yüklenmeli; efektif kimlik ilk hesapta doğru çıkar
        if (FusionUnlockManager.Instance != null)
            FusionUnlockManager.Instance.LoadSaveData(saveData.fusionUnlockData);

        // Building verilerini yükle
        LoadBuildingData(saveData.buildingData);

        // Attack upgrade verilerini yükle
        LoadAttackUpgradeData(saveData.attackUpgradeData);

        // Envanter verilerini yükle
        if (saveData.inventoryData != null && PlayerInventory.Instance != null)
            PlayerInventory.Instance.LoadSaveData(saveData.inventoryData);

        // Kule türü upgrade verilerini yükle
        if (saveData.towerTypeUpgradeData != null && TowerTypeUpgradeManager.Instance != null)
            TowerTypeUpgradeManager.Instance.LoadSaveData(saveData.towerTypeUpgradeData);

        // Oyuncu skill tree verilerini yükle
        if (saveData.playerSkillTreeData != null && PlayerSkillTreeManager.Instance != null)
            PlayerSkillTreeManager.Instance.LoadSaveData(saveData.playerSkillTreeData);

        Debug.Log($"Oyun yüklendi! (Kayıt: {saveData.timestamp})");
    }

    private BuildingSaveData GetBuildingData()
    {
        var towers = FindObjectsByType<Tower>(FindObjectsSortMode.None);
        var data = new BuildingSaveData { placedTowers = new List<TowerSaveData>() };

        foreach (var tower in towers)
        {
            data.placedTowers.Add(tower.GetSaveData());
        }

        return data;
    }

    private void LoadBuildingData(BuildingSaveData data)
    {
        if (data == null) return;

        // Mevcut kuleleri temizle
        var existingTowers = FindObjectsByType<Tower>(FindObjectsSortMode.None);
        foreach (var tower in existingTowers)
        {
            Destroy(tower.gameObject);
        }

        // Kaydedilmiş kuleleri spawn et
        foreach (var towerData in data.placedTowers)
        {
            // TowerData asset'ini bul
            TowerData towerType = Resources.Load<TowerData>($"TowerData/{towerData.towerDataName}");
            if (towerType == null)
            {
                Debug.LogWarning($"TowerData bulunamadı: {towerData.towerDataName}");
                continue;
            }

            // Kuleyi spawn et
            Vector3 worldPos = GridSystem.Instance.GridToWorld(towerData.gridPosition);
            GameObject towerObj = Instantiate(towerType.prefab, worldPos, Quaternion.identity);
            Tower tower = towerObj.GetComponent<Tower>();

            tower.Initialize(towerType, towerData.gridPosition, towerData.placementOrder);

            // Üst katmanları geri yükle (maliyetsiz — Omurga #6); eski kayıtta alan null olabilir
            if (towerData.layerDataNames != null)
            {
                foreach (var layerName in towerData.layerDataNames)
                {
                    TowerData layerType = Resources.Load<TowerData>($"TowerData/{layerName}");
                    if (layerType != null)
                        tower.AddLayer(layerType, false);
                    else
                        Debug.LogWarning($"Katman TowerData bulunamadı: {layerName}");
                }
            }

            // HP/mana restore katlardan SONRA olmalı: efektif kimlik (yıldız) belirlenmeden
            // yapılırsa ApplyUpgrade taban totemin MaxHP/MaxMana'sına clamp'ler ve
            // her kayıt-yükle turunda yıldızın fazla manası kırpılır.
            tower.LoadSaveData(towerData);

            GridSystem.Instance.PlaceTower(towerData.gridPosition, tower);
            SpatialGrid.Instance.RegisterTower(tower);
        }
    }

    private PlayerAttackUpgradeSaveData GetAttackUpgradeData()
    {
        var data = new PlayerAttackUpgradeSaveData { attackTiers = new List<PlayerAttackUpgradeSaveData.AttackTierEntry>() };
        var tiers = PlayerAttackUpgradeManager.Instance.GetSaveData();

        foreach (var kvp in tiers)
        {
            data.attackTiers.Add(new PlayerAttackUpgradeSaveData.AttackTierEntry
            {
                attackName = kvp.Key,
                tier = kvp.Value
            });
        }

        return data;
    }

    private void LoadAttackUpgradeData(PlayerAttackUpgradeSaveData data)
    {
        if (data == null) return;

        var dict = new Dictionary<string, int>();
        foreach (var entry in data.attackTiers)
        {
            dict[entry.attackName] = entry.tier;
        }

        PlayerAttackUpgradeManager.Instance.LoadSaveData(dict);
    }

    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SAVE_KEY);
        PlayerPrefs.Save();
        Debug.Log("Kayıt silindi!");
    }

    public bool HasSaveData()
    {
        return PlayerPrefs.HasKey(SAVE_KEY);
    }
}
