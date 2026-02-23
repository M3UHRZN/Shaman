using UnityEngine;

public class WorldPickup : MonoBehaviour
{
    [SerializeField] private ItemData _itemData;
    [SerializeField] private int _amount = 1;
    [SerializeField] private float _magnetRange = 3f;
    [SerializeField] private float _magnetSpeed = 8f;
    [SerializeField] private float _collectRange = 0.5f;

    private Transform _player;

    public void Setup(ItemData itemData, int amount)
    {
        _itemData = itemData;
        _amount = Mathf.Max(1, amount);
    }

    private void OnEnable()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        _player = player != null ? player.transform : null;
    }

    private void Update()
    {
        if (_player == null) return;

        Vector3 toPlayer = _player.position - transform.position;
        float distSqr = toPlayer.sqrMagnitude;

        if (distSqr <= _magnetRange * _magnetRange)
        {
            transform.position += toPlayer.normalized * (_magnetSpeed * Time.deltaTime);
        }

        if (distSqr <= _collectRange * _collectRange)
        {
            Collect();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Collect();
    }

    private void Collect()
    {
        if (_itemData != null && PlayerInventory.Instance != null)
        {
            PlayerInventory.Instance.AddItem(_itemData, _amount);
        }

        if (SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
