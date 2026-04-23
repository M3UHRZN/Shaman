using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Pool'dan çıkarken state reset için interface.
/// </summary>
public interface IPoolable
{
    /// <summary>Obje pool'dan çıkarıldığında çağrılır. Tüm state'i başlangıç durumuna sıfırlar.</summary>
    void OnSpawnFromPool();

    /// <summary>Obje pool'a geri döndürüldüğünde çağrılır. Temizlik işlemleri için kullanılır.</summary>
    void OnReturnToPool();
}

/// <summary>
/// Unity'nin built-in <see cref="UnityEngine.Pool.ObjectPool{T}"/> üzerine inşa edilmiş,
/// prefab-bazlı singleton GameObject havuzu.
///
/// Özellikler:
///  • Her prefab tipi için ayrı ObjectPool&lt;GameObject&gt; (stack-tabanlı, GC-dostu)
///  • collectionCheck: double-release hatalarını Editor'da yakalar
///  • maxSize limiti ile sonsuz büyümeyi engeller
///  • IPoolable callback desteği (cachedlenmiş GetComponents)
///  • DontDestroyOnLoad: sahne geçişlerinde pool korunur
///  • OnDestroy'da tüm pool'lar Dispose edilir (bellek temizliği)
/// </summary>
[DefaultExecutionOrder(-100)]
public class SimpleObjectPool : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────────────────
    [System.Serializable]
    public struct PoolItem
    {
        public GameObject prefab;
        public int        prewarmAmount;

        [Tooltip("Pool'un maksimum tutabileceği inaktif obje sayısı. Aşıldığında obje Destroy edilir.")]
        public int maxSize;
    }

    [SerializeField] private List<PoolItem> prewarmItems = new();

    [Tooltip("Tüm havuzlar için varsayılan max boyut (PoolItem.maxSize = 0 ise kullanılır).")]
    [SerializeField] private int defaultMaxSize = 100;

    // ── Singleton ────────────────────────────────────────────────────────────
    public static SimpleObjectPool Instance { get; private set; }

    // ── Internal state ───────────────────────────────────────────────────────

    /// <summary>Prefab adı → Unity ObjectPool</summary>
    private readonly Dictionary<string, ObjectPool<GameObject>> _pools
        = new Dictionary<string, ObjectPool<GameObject>>();

    /// <summary>Prefab adı → prefab referansı (runtime'da yeni pool açmak için)</summary>
    private readonly Dictionary<string, GameObject> _prefabRegistry
        = new Dictionary<string, GameObject>();

    /// <summary>GameObject → IPoolable[] (GetComponents çağrısını önbelleğe alır)</summary>
    private readonly Dictionary<GameObject, IPoolable[]> _poolableCache
        = new Dictionary<GameObject, IPoolable[]>();

    /// <summary>GameObject → TrailRenderer[] (spawn'da trail temizliği için cache)</summary>
    private readonly Dictionary<GameObject, TrailRenderer[]> _trailCache
        = new Dictionary<GameObject, TrailRenderer[]>();

    /// <summary>GameObject → ParticleSystem[] (spawn'da particle temizliği için cache)</summary>
    private readonly Dictionary<GameObject, ParticleSystem[]> _particleCache
        = new Dictionary<GameObject, ParticleSystem[]>();

    // ── Lifecycle ────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        PrewarmAll();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        foreach (var pool in _pools.Values)
            pool.Dispose();

        _pools.Clear();
        _prefabRegistry.Clear();
        _poolableCache.Clear();
        _trailCache.Clear();
        _particleCache.Clear();
        Instance = null;
    }

    // ── Prewarm ──────────────────────────────────────────────────────────────

    private void PrewarmAll()
    {
        foreach (var item in prewarmItems)
        {
            if (item.prefab == null) continue;

            string key = NormalizeKey(item.prefab.name);
            int max = item.maxSize > 0 ? item.maxSize : defaultMaxSize;
            ObjectPool<GameObject> pool = GetOrCreatePool(item.prefab, key, max);

            // Prewarm: objeleri al, hemen geri ver → havuz sıcak başlar
            var temp = new GameObject[item.prewarmAmount];
            for (int i = 0; i < item.prewarmAmount; i++)
                temp[i] = pool.Get();
            for (int i = 0; i < item.prewarmAmount; i++)
                pool.Release(temp[i]);
        }
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Havuzdan bir obje çeker ve konumlandırır.
    /// Havuz boşsa Unity ObjectPool otomatik olarak yeni bir örnek oluşturur.
    /// </summary>
    public GameObject SpawnFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        string key = NormalizeKey(prefab.name);
        ObjectPool<GameObject> pool = GetOrCreatePool(prefab, key, defaultMaxSize);

        GameObject obj = pool.Get();
        int retry = 0;
        while (obj == null && retry++ < 3)
            obj = CreatePooledObject(key);
        if (obj == null) return null;

        // Pozisyon ÖNCE — trail/particle eski konumdan iz bırakmasın
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);

        ClearTrails(obj);
        ClearParticles(obj);
        NotifySpawn(obj);
        return obj;
    }

    /// <summary>
    /// Objeyi havuza geri gönderir.
    /// Pool maxSize'a ulaştıysa Unity otomatik olarak Destroy eder (actionOnDestroy).
    /// </summary>
    public void ReturnToPool(GameObject obj)
    {
        // Unity-null check (destroyed obje): sessizce skip.
        if (obj == null || !obj) return;

        string key = NormalizeKey(obj.name);

        NotifyReturn(obj);

        if (_pools.TryGetValue(key, out ObjectPool<GameObject> pool))
        {
            pool.Release(obj);  // actionOnRelease: SetActive(false)
        }
        else
        {
            // Havuzu tanımıyorsak güvenli fallback
            Debug.LogWarning($"[SimpleObjectPool] '{key}' için kayıtlı pool bulunamadı. Obje devre dışı bırakılıyor.");
            obj.SetActive(false);
        }
    }

    // ── Pool Factory ─────────────────────────────────────────────────────────

    private ObjectPool<GameObject> GetOrCreatePool(GameObject prefab, string key, int maxSize)
    {
        if (_pools.TryGetValue(key, out ObjectPool<GameObject> existing))
            return existing;

        _prefabRegistry[key] = prefab;

        var newPool = new ObjectPool<GameObject>(
            createFunc:      () => CreatePooledObject(key),
            actionOnGet:     null,  // Aktivasyon SpawnFromPool'da pozisyon ayarından SONRA yapılır
            actionOnRelease: static obj => { if (obj != null) obj.SetActive(false); },
            actionOnDestroy: obj =>
            {
                if (obj == null) return;
                _poolableCache.Remove(obj);
                _trailCache.Remove(obj);
                _particleCache.Remove(obj);
                Destroy(obj);
            },
            collectionCheck: Application.isEditor, // Editor'da double-release hatalarını yakala
            defaultCapacity: 10,
            maxSize:         maxSize
        );

        _pools[key] = newPool;
        return newPool;
    }

    private GameObject CreatePooledObject(string key)
    {
        if (!_prefabRegistry.TryGetValue(key, out GameObject prefab))
        {
            Debug.LogError($"[SimpleObjectPool] '{key}' prefab'ı registry'de bulunamadı!");
            return null;
        }

        GameObject obj = Instantiate(prefab, transform);
        obj.name = prefab.name;  // "(Clone)" suffix'ini temizler
        obj.SetActive(false);
        return obj;
    }

    // ── IPoolable Callbacks ──────────────────────────────────────────────────

    private void NotifySpawn(GameObject obj)
    {
        IPoolable[] poolables = GetCachedPoolables(obj);
        for (int i = 0; i < poolables.Length; i++)
            poolables[i].OnSpawnFromPool();
    }

    private void NotifyReturn(GameObject obj)
    {
        IPoolable[] poolables = GetCachedPoolables(obj);
        for (int i = 0; i < poolables.Length; i++)
            poolables[i].OnReturnToPool();
    }

    private IPoolable[] GetCachedPoolables(GameObject obj)
    {
        if (!_poolableCache.TryGetValue(obj, out IPoolable[] poolables))
        {
            poolables = obj.GetComponents<IPoolable>();
            _poolableCache[obj] = poolables;
        }
        return poolables;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>"(Clone)" suffix'lerini temizleyerek normalize edilmiş pool key döner.</summary>
    private static string NormalizeKey(string name)
    {
        const string suffix = "(Clone)";
        while (name.EndsWith(suffix))
            name = name.Substring(0, name.Length - suffix.Length).TrimEnd();
        return name;
    }

    // ── Visual Effect Clearing ─────────────────────────────────────────────

    private void ClearTrails(GameObject obj)
    {
        TrailRenderer[] trails = GetCachedTrails(obj);
        for (int i = 0; i < trails.Length; i++)
        {
            if (trails[i] != null)
                trails[i].Clear();
        }
    }

    private void ClearParticles(GameObject obj)
    {
        ParticleSystem[] particles = GetCachedParticles(obj);
        for (int i = 0; i < particles.Length; i++)
        {
            if (particles[i] != null)
            {
                particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles[i].Clear(true);
                particles[i].Play();
            }
        }
    }

    private TrailRenderer[] GetCachedTrails(GameObject obj)
    {
        if (!_trailCache.TryGetValue(obj, out TrailRenderer[] trails))
        {
            trails = obj.GetComponentsInChildren<TrailRenderer>(true);
            _trailCache[obj] = trails;
        }
        return trails;
    }

    private ParticleSystem[] GetCachedParticles(GameObject obj)
    {
        if (!_particleCache.TryGetValue(obj, out ParticleSystem[] particles))
        {
            particles = obj.GetComponentsInChildren<ParticleSystem>(true);
            _particleCache[obj] = particles;
        }
        return particles;
    }

    // ── Debug / Editor Helpers ───────────────────────────────────────────────

#if UNITY_EDITOR
    /// <summary>Inspector sağ-tık → "Log Pool Stats" ile pool durumunu logla.</summary>
    [ContextMenu("Log Pool Stats")]
    private void LogPoolStats()
    {
        if (_pools.Count == 0)
        {
            Debug.Log("[SimpleObjectPool] Henüz aktif pool yok.");
            return;
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("[SimpleObjectPool] Pool İstatistikleri:");
        foreach (var kv in _pools)
        {
            var p = kv.Value;
            sb.AppendLine($"  {kv.Key,-30} | Active: {p.CountActive,4} | Inactive: {p.CountInactive,4} | Total: {p.CountAll,4}");
        }
        Debug.Log(sb.ToString());
    }
#endif
}
