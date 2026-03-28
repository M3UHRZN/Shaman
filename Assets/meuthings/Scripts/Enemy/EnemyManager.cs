using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tüm düşmanları tek bir Update döngüsünde tick eder.
/// 1500 MonoBehaviour.Update() → 1 Update() + for loop.
/// Native→managed overhead: ~2ms tasarruf.
/// </summary>
[DefaultExecutionOrder(-80)]
public class EnemyManager : MonoBehaviour
{
    public static EnemyManager Instance { get; private set; }

    private readonly List<Enemy> _enemies = new List<Enemy>(2048);

    /// <summary>
    /// Aktif düşman sayısı (Inspector/UI için).
    /// </summary>
    public int ActiveCount => _enemies.Count;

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
    /// Düşmanı merkezi tick listesine kaydet.
    /// Enemy.OnEnable veya Initialize'dan çağrılır.
    /// </summary>
    public void Register(Enemy enemy)
    {
        _enemies.Add(enemy);
    }

    /// <summary>
    /// Düşmanı merkezi tick listesinden çıkar.
    /// Enemy.OnDisable'dan çağrılır. O(1) swap-remove.
    /// </summary>
    public void Unregister(Enemy enemy)
    {
        int idx = _enemies.IndexOf(enemy);
        if (idx >= 0)
        {
            int last = _enemies.Count - 1;
            _enemies[idx] = _enemies[last];
            _enemies.RemoveAt(last);
        }
    }

    private void Update()
    {
        // Merkezi tick — swap-remove ile null/deaktif temizliği + tick
        for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            var e = _enemies[i];
            if (e == null || !e.isActiveAndEnabled)
            {
                // Swap-remove O(1)
                int last = _enemies.Count - 1;
                _enemies[i] = _enemies[last];
                _enemies.RemoveAt(last);
                continue;
            }
            e.Tick();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
