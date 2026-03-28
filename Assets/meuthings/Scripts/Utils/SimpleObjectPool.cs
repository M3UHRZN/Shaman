using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool'dan çıkarken state reset için interface.
/// </summary>
public interface IPoolable
{
    /// <summary>
    /// Obje pool'dan çıkarıldığında çağrılır.
    /// Tüm state'i başlangıç durumuna sıfırlar.
    /// </summary>
    void OnSpawnFromPool();

    /// <summary>
    /// Obje pool'a geri döndürüldüğünde çağrılır.
    /// Temizlik işlemleri için kullanılır.
    /// </summary>
    void OnReturnToPool();
}

/// <summary>
/// Basit, jenerik olmayan bir GameObject havuzu.
/// IPoolable interface'i ile opsiyonel state reset destekler.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer sistemlerden önce başlat
public class SimpleObjectPool : MonoBehaviour
{
    private Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();

    // IPoolable component cache (performans için)
    private Dictionary<GameObject, IPoolable[]> poolableCache = new Dictionary<GameObject, IPoolable[]>();

    // Pool key cache — her spawn/return'de string alloc önleme
    private Dictionary<GameObject, string> _keyCache = new Dictionary<GameObject, string>();

    [System.Serializable]
    public struct PoolItem
    {
        public GameObject prefab;
        public int amount;
    }

    public List<PoolItem> prewarmItems;

    public static SimpleObjectPool Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        PrewarmPool();
    }

    private void PrewarmPool()
    {
        if (prewarmItems == null) return;

        foreach (var item in prewarmItems)
        {
            if (item.prefab == null) continue;

            string key = GetPoolKey(item.prefab.name);
            if (!poolDictionary.ContainsKey(key))
            {
                poolDictionary.Add(key, new Queue<GameObject>());
            }

            for (int i = 0; i < item.amount; i++)
            {
                CreateNewObject(item.prefab, key);
            }
        }
    }

    private GameObject CreateNewObject(GameObject prefab, string key)
    {
        GameObject obj = Instantiate(prefab, transform); // Keep hierarchy clean
        obj.name = prefab.name;
        obj.SetActive(false);
        poolDictionary[key].Enqueue(obj);
        return obj;
    }

    /// <summary>
    /// Havuzdan obje çeker. Yoksa yenisini oluşturur.
    /// </summary>
    public GameObject SpawnFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        string key = GetPoolKey(prefab.name);

        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary.Add(key, new Queue<GameObject>());
        }

        GameObject objectToSpawn;

        if (poolDictionary[key].Count == 0)
        {
            CreateNewObject(prefab, key);
        }

        objectToSpawn = poolDictionary[key].Dequeue();
        
        // Eğer obje destroy edilmişse, yeni bir tane oluştur
        if (objectToSpawn == null)
        {
            objectToSpawn = Instantiate(prefab, transform);
            objectToSpawn.name = prefab.name;
        }
        
        objectToSpawn.SetActive(true);
        objectToSpawn.transform.position = position;
        objectToSpawn.transform.rotation = rotation;

        // IPoolable callback - state reset
        NotifySpawn(objectToSpawn);

        return objectToSpawn;
    }

    /// <summary>
    /// IPoolable componentleri bilgilendir (spawn).
    /// </summary>
    private void NotifySpawn(GameObject obj)
    {
        IPoolable[] poolables = GetCachedPoolables(obj);
        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnSpawnFromPool();
        }
    }

    /// <summary>
    /// IPoolable componentleri bilgilendir (return).
    /// </summary>
    private void NotifyReturn(GameObject obj)
    {
        IPoolable[] poolables = GetCachedPoolables(obj);
        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnReturnToPool();
        }
    }

    /// <summary>
    /// IPoolable componentlerini cache'le (performans için).
    /// </summary>
    private IPoolable[] GetCachedPoolables(GameObject obj)
    {
        if (!poolableCache.TryGetValue(obj, out IPoolable[] poolables))
        {
            poolables = obj.GetComponents<IPoolable>();
            poolableCache[obj] = poolables;
        }
        return poolables;
    }

    /// <summary>
    /// Objeyi havuza geri gönderir.
    /// </summary>
    public void ReturnToPool(GameObject objectToReturn)
    {
        if (objectToReturn == null) return;

        // IPoolable callback - cleanup before deactivate
        NotifyReturn(objectToReturn);

        objectToReturn.SetActive(false);

        // Cache'li key kullan — string alloc önleme
        string key = GetCachedPoolKey(objectToReturn);

        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary.Add(key, new Queue<GameObject>());
        }

        poolDictionary[key].Enqueue(objectToReturn);
    }

    /// <summary>
    /// Güvenli pool key oluşturur - "(Clone)" suffix'lerini temizler.
    /// </summary>
    private string GetPoolKey(string name)
    {
        // "(Clone)" veya " (Clone)" suffix'lerini kaldır
        const string cloneSuffix = "(Clone)";
        while (name.EndsWith(cloneSuffix))
        {
            name = name.Substring(0, name.Length - cloneSuffix.Length).TrimEnd();
        }
        return name;
    }

    /// <summary>
    /// GameObject bazında cache'lenmiş pool key — string alloc önleme.
    /// </summary>
    private string GetCachedPoolKey(GameObject obj)
    {
        if (!_keyCache.TryGetValue(obj, out string key))
        {
            key = GetPoolKey(obj.name);
            _keyCache[obj] = key;
        }
        return key;
    }
}
