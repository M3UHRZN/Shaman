using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tüm projectile/orb'ları tek Update döngüsünde tick eder.
/// Per-projectile MonoBehaviour.Update() overhead'ini elimine eder.
/// EnemyManager pattern'i ile aynı mantık.
/// </summary>
[DefaultExecutionOrder(-50)]
public class ProjectileManager : MonoBehaviour
{
    public static ProjectileManager Instance { get; private set; }

    private readonly List<IProjectileTick> _tickables = new List<IProjectileTick>(256);

    public int ActiveCount => _tickables.Count;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void Register(IProjectileTick tickable)
    {
        _tickables.Add(tickable);
    }

    /// <summary>
    /// O(1) swap-remove ile çıkar.
    /// </summary>
    public void Unregister(IProjectileTick tickable)
    {
        int idx = _tickables.IndexOf(tickable);
        if (idx >= 0)
        {
            int last = _tickables.Count - 1;
            _tickables[idx] = _tickables[last];
            _tickables.RemoveAt(last);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = _tickables.Count - 1; i >= 0; i--)
        {
            var t = _tickables[i];
            if (t == null || !t.IsActive)
            {
                // Swap-remove O(1)
                int last = _tickables.Count - 1;
                _tickables[i] = _tickables[last];
                _tickables.RemoveAt(last);
                continue;
            }
            t.Tick(dt);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
