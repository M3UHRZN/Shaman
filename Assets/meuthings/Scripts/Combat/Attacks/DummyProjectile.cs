using UnityEngine;

public class DummyProjectile : MonoBehaviour
{
    private Vector3 _targetPos;
    private float _speed;
    private bool _active;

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

    private void Update()
    {
        if (!_active) return;
        // Basit hareket
        float step = _speed * Time.deltaTime;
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
