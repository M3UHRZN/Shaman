using UnityEngine;

[DefaultExecutionOrder(0)]
public class EnemyLootDropper : MonoBehaviour
{
    [SerializeField] private GameObject _worldPickupPrefab;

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
        if (enemy == null || enemy.Data == null || enemy.Data.lootTable == null) return;
        if (_worldPickupPrefab == null || SimpleObjectPool.Instance == null) return;

        foreach (var entry in enemy.Data.lootTable.entries)
        {
            if (entry == null || entry.item == null) continue;
            if (Random.value >= entry.dropChance) continue;

            int amount = Random.Range(entry.minAmount, entry.maxAmount + 1);
            if (amount <= 0) continue;

            GameObject pickupObj = SimpleObjectPool.Instance.SpawnFromPool(_worldPickupPrefab, enemy.transform.position, Quaternion.identity);
            WorldPickup pickup = pickupObj.GetComponent<WorldPickup>();
            if (pickup != null)
            {
                pickup.Setup(entry.item, amount);
            }
        }
    }
}
