using UnityEngine;

/// <summary>
/// Global combat settings and helper methods.
/// </summary>
[DefaultExecutionOrder(-100)] // Diğer sistemlerden önce başlat
public class CombatManager : MonoBehaviour
{
    private static CombatManager _instance;
    public static CombatManager Instance 
    {
        get
        {
            if (_instance == null)
            {
                // Sahne içinde ara
                _instance = FindFirstObjectByType<CombatManager>();
                
                // Yoksa oluştur
                if (_instance == null)
                {
                    GameObject go = new GameObject("CombatManager");
                    _instance = go.AddComponent<CombatManager>();
                }
            }
            return _instance;
        }
    }

    [Header("Global Targeting Settings")]
    [Tooltip("If an attack has no specific layer mask, use this default.")]
    public LayerMask defaultEnemyLayer;
    
    [Tooltip("If true, also check for 'Enemy' tag as a secondary validation.")]
    public bool validateEnemyTag = true;
    public string enemyTag = "Enemy";

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        
        // Eğer editörde layer setlenmemişse otomatik bulmaya çalış
        if (defaultEnemyLayer == 0)
        {
            defaultEnemyLayer = LayerMask.GetMask("Enemy");
            if (defaultEnemyLayer == 0)
            {
                Debug.LogWarning("CombatManager: 'Enemy' layer not found! defaulting to 'Default'. Please configure Layers.");
                defaultEnemyLayer = LayerMask.GetMask("Default");
            }
        }
    }
}
