using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Basit, jenerik olmayan bir GameObject havuzu.
/// </summary>
public class SimpleObjectPool : MonoBehaviour
{
    private Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();

    public static SimpleObjectPool Instance { get; private set; }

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
    /// Havuzdan obje çeker. Yoksa yenisini oluşturur.
    /// </summary>
    public GameObject SpawnFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        string key = prefab.name;

        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary.Add(key, new Queue<GameObject>());
        }

        GameObject objectToSpawn;

        if (poolDictionary[key].Count > 0)
        {
            objectToSpawn = poolDictionary[key].Dequeue();
            objectToSpawn.SetActive(true);
            objectToSpawn.transform.position = position;
            objectToSpawn.transform.rotation = rotation;
        }
        else
        {
            // Havuz boşsa yeni yarat
            objectToSpawn = Instantiate(prefab, position, rotation);
            objectToSpawn.name = prefab.name; // "(Clone)" ekini önlemek veya yönetmek için
        }

        return objectToSpawn;
    }

    /// <summary>
    /// Objeyi havuza geri gönderir.
    /// </summary>
    public void ReturnToPool(GameObject objectToReturn)
    {
        if (objectToReturn == null) return;

        objectToReturn.SetActive(false);
        
        string key = objectToReturn.name;

        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary.Add(key, new Queue<GameObject>());
        }

        poolDictionary[key].Enqueue(objectToReturn);
    }
}
