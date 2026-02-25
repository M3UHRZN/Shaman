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
    }

    private void OnDisable()
    {
        Enemy.OnEnemyDeath -= HandleEnemyDeath;
    }

    private void HandleEnemyDeath(Enemy enemy)
    {
        if (enemy == null || enemy.Data == null) return;
        if (enemy.Data.lootTable == null) return;
        if (_pickupPrefab == null) return;

        LootTableData lootTable = enemy.Data.lootTable;
        Vector3 dropPos = enemy.transform.position;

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
