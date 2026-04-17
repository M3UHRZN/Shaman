using UnityEngine;

/// <summary>
/// Düşman mermisi — uzak saldırı yapan GPU düşmanları tarafından fırlatılır.
/// SimpleObjectPool ile havuzlanır; IPoolable ile state reset desteklenir.
/// Oyuncuya çarptığında PlayerStats.ModifyHealth ile hasar uygular.
/// </summary>
public class EnemyProjectile : MonoBehaviour, IPoolable
{
    private float _speed;
    private float _damage;
    private Transform _playerTransform;
    private float _spawnTime;
    private bool _hasHit;

    // Maksimum yaşam süresi — oyuncuya ulaşamazsa havuza dön
    private const float MAX_LIFETIME = 8f;
    // Çarpma eşik mesafesi (kare)
    private const float HIT_DIST_SQR = 0.4f * 0.4f;

    // ===================================================================
    // IPoolable
    // ===================================================================

    public void OnSpawnFromPool()
    {
        _hasHit = false;
        _spawnTime = Time.time;
        if (PlayerStats.Instance != null)
            _playerTransform = PlayerStats.Instance.transform;
    }

    public void OnReturnToPool()
    {
        _playerTransform = null;
    }

    // ===================================================================
    // Public API
    // ===================================================================

    /// <summary>
    /// Mermiye hasar ve hız ata. SpawnFromPool'dan hemen sonra çağrılır.
    /// </summary>
    public void Fire(float damage, float speed)
    {
        _damage = damage;
        _speed = speed;
    }

    // ===================================================================
    // Update
    // ===================================================================

    private void Update()
    {
        if (_hasHit) return;

        // Ömür kontrolü
        if (Time.time - _spawnTime > MAX_LIFETIME)
        {
            ReturnToPool();
            return;
        }

        if (_playerTransform == null)
        {
            ReturnToPool();
            return;
        }

        // Oyuncuyu takip et (XZ düzlemi)
        Vector3 toPlayer = _playerTransform.position - transform.position;
        toPlayer.y = 0f;
        float distSqr = toPlayer.sqrMagnitude;

        if (distSqr < HIT_DIST_SQR)
        {
            OnHitPlayer();
            return;
        }

        transform.position += toPlayer.normalized * _speed * Time.deltaTime;
    }

    // ===================================================================
    // Private
    // ===================================================================

    private void OnHitPlayer()
    {
        if (_hasHit) return;
        _hasHit = true;

        if (PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
            PlayerStats.Instance.ModifyHealth(-_damage);

        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (SimpleObjectPool.Instance != null)
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        else
            gameObject.SetActive(false);
    }
}
