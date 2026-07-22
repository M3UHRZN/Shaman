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

    [Header("Slow (FUSION_DESIGN §6)")]
    [Tooltip("Vuruşta uygulanan taban yavaşlatma (0.15 = %15). 0 = slow yok.")]
    [Range(0f, 1f)]
    public float baseSlowOnHit = 0f;

    [Tooltip("Taban slow süresi (saniye). Üst küp süresiyle max alınır.")]
    public float baseSlowDuration = 0f;
    
    [Header("Upgrade Stats (Optional)")]
    public float damagePerLevel = 2f;
}
