using UnityEngine;

/// <summary>
/// Hasar yazisi yonetici singleton'i.
/// DamageNumber prefab'ini SimpleObjectPool uzerinden spawn eder.
/// </summary>
public class DamageNumberManager : MonoBehaviour
{
    public static DamageNumberManager Instance { get; private set; }

    [SerializeField] private GameObject _damageNumberPrefab;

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
    /// Hasar yazisi spawn et. Her yerden cagirilabilir.
    /// </summary>
    public static void Spawn(float damage, Vector3 position)
    {
        if (Instance == null) return;
        if (Instance._damageNumberPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;
        if (damage <= 0f) return;

        GameObject go = SimpleObjectPool.Instance.SpawnFromPool(
            Instance._damageNumberPrefab,
            position,
            Quaternion.identity
        );

        if (go != null)
        {
            DamageNumber dn = go.GetComponent<DamageNumber>();
            if (dn != null)
            {
                dn.Show(damage, position);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
