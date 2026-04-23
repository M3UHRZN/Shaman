using UnityEngine;

public class DummyProjectile : MonoBehaviour, IProjectileTick, IPoolable
{
    private Vector3 _targetPos;
    private float _speed;
    private bool _active;

    // IProjectileTick
    public bool IsActive => _active;

    public void Initialize(Vector3 target, float speed, float lifetime)
    {
        _targetPos = target;
        _speed = speed;
        _active = true;

        // Hedefe dön
        transform.LookAt(target);

        // Süre bitince havuza dön
        Invoke(nameof(Despawn), lifetime);
    }

    private void OnEnable()
    {
        if (ProjectileManager.Instance != null)
            ProjectileManager.Instance.Register(this);
    }

    private void OnDisable()
    {
        if (ProjectileManager.Instance != null)
            ProjectileManager.Instance.Unregister(this);
    }

    public void OnSpawnFromPool()
    {
        _active = false;
        _targetPos = Vector3.zero;
        _speed = 0f;
        CancelInvoke();
    }

    public void OnReturnToPool()
    {
        _active = false;
        CancelInvoke();
    }

    /// <summary>
    /// ProjectileManager tarafından çağrılır — Update() yerine merkezi tick.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (!_active) return;
        float step = _speed * deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, _targetPos, step);
    }

    private void Despawn()
    {
        _active = false;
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
