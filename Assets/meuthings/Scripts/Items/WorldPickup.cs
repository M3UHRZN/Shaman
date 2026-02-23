using UnityEngine;

/// <summary>
/// Dünyada yerde duran toplanabilir item.
/// Oyuncuya yaklaşınca mıknatıs efektiyle çekilir ve toplanır.
/// Pool'a geri döner (IPoolable).
/// </summary>
public class WorldPickup : MonoBehaviour
{
    [Header("Item Verisi")]
    [SerializeField] private ItemData _itemData;
    [SerializeField] private int _amount = 1;

    [Header("Toplama Ayarları")]
    [SerializeField] private float _magnetRange = 3f;
    [SerializeField] private float _magnetSpeed = 8f;
    [SerializeField] private float _collectRange = 0.5f;

    private Transform _playerTransform;
    private bool _isBeingCollected;

    /// <summary>
    /// Pool'dan spawn edildiğinde çağrılır.
    /// </summary>
    public void Setup(ItemData item, int amount)
    {
        _itemData = item;
        _amount = amount;
        _isBeingCollected = false;
    }

    private void Update()
    {
        if (_itemData == null) return;

        // Player referansını al
        if (_playerTransform == null)
        {
            if (PlayerStats.Instance != null)
                _playerTransform = PlayerStats.Instance.transform;
            else
                return;
        }

        Vector3 direction = _playerTransform.position - transform.position;
        float distSqr = direction.sqrMagnitude;
        float magnetRangeSqr = _magnetRange * _magnetRange;
        float collectRangeSqr = _collectRange * _collectRange;

        // Mıknatıs efekti
        if (distSqr <= magnetRangeSqr)
        {
            _isBeingCollected = true;
            transform.position = Vector3.MoveTowards(
                transform.position,
                _playerTransform.position,
                _magnetSpeed * Time.deltaTime
            );
        }

        // Toplama
        if (distSqr <= collectRangeSqr)
        {
            Collect();
        }
    }

    private void Collect()
    {
        if (PlayerInventory.Instance == null) return;

        PlayerInventory.Instance.AddItem(_itemData, _amount);

        #if UNITY_EDITOR
        Debug.Log($"Item toplandı: {_itemData.itemName} x{_amount}");
        #endif

        // Pool'a geri döndür
        if (SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
