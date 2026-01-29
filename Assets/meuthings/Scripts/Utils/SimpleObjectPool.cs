using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Basit, jenerik olmayan bir GameObject havuzu.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer sistemlerden önce başlat
public class SimpleObjectPool : MonoBehaviour
{
    private Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();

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
        objectToSpawn.SetActive(true);
        objectToSpawn.transform.position = position;
        objectToSpawn.transform.rotation = rotation;

        return objectToSpawn;
    }

    /// <summary>
    /// Objeyi havuza geri gönderir.
    /// </summary>
    public void ReturnToPool(GameObject objectToReturn)
    {
        if (objectToReturn == null) return;

        objectToReturn.SetActive(false);

        // "(Clone)" suffix'ini temizle - güvenli key oluştur
        string key = GetPoolKey(objectToReturn.name);
        objectToReturn.name = key; // İsmi de düzelt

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
}
