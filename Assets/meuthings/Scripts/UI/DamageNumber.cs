using UnityEngine;
using TMPro;

/// <summary>
/// Havuzlanabilir hasar yazisi. World-space TextMeshPro ile calisir (Canvas gerektirmez).
/// Yukari kayar, siliklesir, 0.8sn sonra havuza doner.
/// </summary>
[RequireComponent(typeof(TextMeshPro))]
public class DamageNumber : MonoBehaviour, IPoolable
{
    private TextMeshPro _tmp;
    private float _elapsed;
    private float _duration;
    private Vector3 _startPos;
    private Color _baseColor;
    private bool _active;

    // Ayarlar
    private const float RISE_HEIGHT = 1.2f;       // Yukari kayma mesafesi
    private const float DEFAULT_DURATION = 0.8f;   // Toplam sure

    private void Awake()
    {
        _tmp = GetComponent<TextMeshPro>();
    }

    /// <summary>
    /// Hasar yazisini goster. DamageNumberManager tarafindan cagrilir.
    /// </summary>
    public void Show(float damage, Vector3 worldPos, float duration = DEFAULT_DURATION)
    {
        _duration = duration;
        _elapsed = 0f;
        _active = true;

        // Hafif random X/Z offset (ust uste binmeyi azalt)
        float rx = Random.Range(-0.3f, 0.3f);
        float rz = Random.Range(-0.1f, 0.1f);
        _startPos = worldPos + new Vector3(rx, 1.5f, rz); // Dusmanin biraz ustunde
        transform.position = _startPos;

        // Text
        int dmg = Mathf.CeilToInt(damage);
        _tmp.text = $"-{dmg}";

        // Renk: yuksek hasar kirmizi, dusuk hasar beyaz
        _baseColor = Color.white;
        _tmp.color = _baseColor;
        _tmp.alpha = 1f;
    }

    private void LateUpdate()
    {
        if (!_active) return;

        _elapsed += Time.deltaTime;
        float t = _elapsed / _duration; // 0→1

        if (t >= 1f)
        {
            _active = false;
            if (SimpleObjectPool.Instance != null)
                SimpleObjectPool.Instance.ReturnToPool(gameObject);
            return;
        }

        // Yukari kay
        float rise = RISE_HEIGHT * t;
        transform.position = _startPos + Vector3.up * rise;

        // Silikles (ilk %30 tam gorunur, sonra fade out)
        float fadeStart = 0.3f;
        float alpha = t < fadeStart ? 1f : 1f - ((t - fadeStart) / (1f - fadeStart));
        _tmp.alpha = alpha;

        // Kameraya bak (billboard)
        Camera cam = Camera.main;
        if (cam != null)
        {
            transform.rotation = cam.transform.rotation;
        }
    }

    // --- IPoolable ---

    public void OnSpawnFromPool()
    {
        _active = false;
        _elapsed = 0f;
        if (_tmp == null) _tmp = GetComponent<TextMeshPro>();
        _tmp.alpha = 1f;
    }

    public void OnReturnToPool()
    {
        _active = false;
    }
}
