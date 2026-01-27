using UnityEngine;

/// <summary>
/// Kule saldırı verisi tabanı.
/// Player saldırılarından tamamen ayrıdır.
/// </summary>
public abstract class TowerAttackData : ScriptableObject
{
    [Header("General")]
    public string attackName;
    public Sprite icon;
    public GameObject visualPrefab; // Görsel efekt/mermi prefab'ı

    [Header("Base Stats")]
    public float baseDamage = 10f;
    public float baseCooldown = 1.0f;
    public float baseRange = 5.0f;
    public LayerMask targetLayer; // Hedef katmanı (Inspector'dan seç)
    
    [Header("Resource")]
    public float manaCost = 10f; // Kulelere özel stat
    
    [Header("Upgrade Stats (Optional)")]
    public float damagePerLevel = 2f;
}
