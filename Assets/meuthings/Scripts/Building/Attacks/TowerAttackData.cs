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
    
    [Header("Yıldız Kimlik Efektleri (FUSION_DESIGN §7-§8)")]
    [Tooltip("Semrük: vuruş noktasında AoE patlama yarıçapı. 0 = patlama yok.")]
    public float starAoeRadius = 0f;

    [Tooltip("AoE patlamanın ana hasara oranı (0.5 = yarısı).")]
    [Range(0f, 2f)]
    public float starAoeDamageMultiplier = 0.5f;

    [Tooltip("Asena: vuruşta uygulanan kanama hasarı (saniye başına). 0 = kanama yok.")]
    public float starBleedDps = 0f;

    [Tooltip("Kanama süresi (saniye). Yeni vuruş süreyi yeniler, yığmaz.")]
    public float starBleedDuration = 0f;

    [Tooltip("Hüma: bu saldırının ÖLDÜRDÜĞÜ düşman başına kuleye dönen mana. 0 = yok.")]
    public float starManaOnKill = 0f;

    [Tooltip("Kök Böri: her atışta ek olarak vurulan hedef sayısı. 0 = tek hedef.")]
    public int starBonusTargets = 0;

    [Tooltip("Ek hedeflere giden hasarın ana hasara oranı. YALNIZ starBonusTargets > 0 iken uygulanır.")]
    [Range(0f, 1f)]
    public float starBonusTargetDamageMultiplier = 0.6f;

    [Header("Upgrade Stats (Optional)")]
    public float damagePerLevel = 2f;
}
