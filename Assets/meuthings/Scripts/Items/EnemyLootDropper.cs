using UnityEngine;

/// <summary>
/// Düşman öldüğünde loot tablosuna göre item düşürür.
/// </summary>
public class EnemyLootDropper : MonoBehaviour
{
    [Header("Pickup Prefab")]
    [SerializeField] private GameObject _pickupPrefab;

    [Header("Drop Ayarları")]
    [SerializeField] private float _dropSpreadRadius = 0.5f;

    private void OnEnable()
    {
        Enemy.OnEnemyDeath += HandleEnemyDeath;
        EnemyGPUManager.OnEnemyGPUDeath += HandleGPUEnemyDeath;
    }

    private void OnDisable()
    {
        Enemy.OnEnemyDeath -= HandleEnemyDeath;
        EnemyGPUManager.OnEnemyGPUDeath -= HandleGPUEnemyDeath;
    }

    private void HandleEnemyDeath(Enemy enemy)
    {
        if (enemy == null || enemy.Data == null) return;
        DropLoot(enemy.Data, enemy.transform.position);
    }

    /// <summary>
    /// GPU düşman ölümünde loot düşür (EnemyProxy üzerinden).
    /// </summary>
    private void HandleGPUEnemyDeath(EnemyProxy proxy)
    {
        if (proxy == null || proxy.data == null) return;
        DropLoot(proxy.data, proxy.position);
    }

    /// <summary>
    /// Ortak loot drop mantığı — hem CPU Enemy hem GPU EnemyProxy için.
    /// </summary>
    private void DropLoot(EnemyData enemyData, Vector3 dropPos)
    {
        if (enemyData.lootTable == null) return;
        if (_pickupPrefab == null) return;

        LootTableData lootTable = enemyData.lootTable;

        foreach (var entry in lootTable.entries)
        {
            if (entry.item == null) continue;
            if (Random.value > entry.dropChance) continue;

            int amount = Random.Range(entry.minAmount, entry.maxAmount + 1);
            if (amount <= 0) continue;

            // Drop pozisyonuna küçük offset ekle
            Vector3 offset = new Vector3(
                Random.Range(-_dropSpreadRadius, _dropSpreadRadius),
                0f,
                Random.Range(-_dropSpreadRadius, _dropSpreadRadius)
            );

            // Pool'dan spawn et
            if (SimpleObjectPool.Instance == null) return;
            GameObject pickupObj = SimpleObjectPool.Instance.SpawnFromPool(
                _pickupPrefab, dropPos + offset, Quaternion.identity
            );

            WorldPickup pickup = pickupObj.GetComponent<WorldPickup>();
            if (pickup != null)
            {
                pickup.Setup(entry.item, amount);
            }
        }
    }
}
