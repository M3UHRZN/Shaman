using UnityEngine;

/// <summary>
/// Tüm saldırı türleri için temel veri sınıfı.
/// </summary>
public abstract class AttackData : ScriptableObject
{
    [Header("General")]
    public string attackName;
    public Sprite icon;
    public GameObject visualPrefab; // Görsel efekt/mermi prefab'ı

    [Header("Base Stats")]
    public float baseDamage = 10f;
    public float baseCooldown = 1.0f;
    public float baseRange = 5.0f;
    
    [Header("Upgrade Values (Per Level)")]
    public float damageMultiplierPerLevel = 0.1f;    // %10 artış
    public float cooldownReductionPerLevel = 0.05f;  // %5 düşüş
}
