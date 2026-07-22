using TMPro;
using UnityEngine;

/// <summary>
/// Şamanik yıldız uyanışı: altın-turkuaz, world-space ve pool tabanlı kısa bildirim.
/// </summary>
public class TowerAwakeningFeedback : MonoBehaviour, IPoolable
{
    private const float DURATION = 1.6f;

    [SerializeField] private TextMeshPro _label;
    private float _startTime;
    private float _endTime;
    private bool _active;

    public static void Spawn(TowerData identity, Vector3 position)
    {
        if (identity == null || identity.starAwakeningPrefab == null ||
            SimpleObjectPool.Instance == null) return;

        GameObject go = SimpleObjectPool.Instance.SpawnFromPool(identity.starAwakeningPrefab,
            position + Vector3.up * 2f, Quaternion.identity);
        TowerAwakeningFeedback feedback = go != null
            ? go.GetComponent<TowerAwakeningFeedback>()
            : null;
        if (feedback != null) feedback.Show(identity.towerName, identity.starAwakeningClip);
    }

    public void Show(string displayName, AudioClip clip)
    {
        if (_label != null)
        {
            _label.text = displayName + " uyandı!";
            _label.alpha = 1f;
        }
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);

        _startTime = Time.time;
        _endTime = _startTime + DURATION;
        _active = true;
    }

    private void Update()
    {
        if (!_active) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null) transform.rotation = mainCamera.transform.rotation;

        if (_label != null)
        {
            float normalized = Mathf.InverseLerp(_endTime, _startTime, Time.time);
            _label.alpha = Mathf.Clamp01(normalized * 2f);
        }

        if (Time.time >= _endTime && SimpleObjectPool.Instance != null)
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
    }

    public void OnSpawnFromPool()
    {
        _active = false;
        if (_label != null) _label.alpha = 1f;
    }

    public void OnReturnToPool()
    {
        _active = false;
    }
}
