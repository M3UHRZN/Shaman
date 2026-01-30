using UnityEngine;

/// <summary>
/// Patlayan mermi saldırısı verisi.
/// Hedefe ulaşınca patlama hasarı ve knockback uygular.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Explosive Projectile")]
public class ExplosiveProjectileData : ProjectileAttackData
{
    [Header("Explosion Settings")]
    [Tooltip("Patlama yarıçapı")]
    public float explosionRadius = 3f;

    [Tooltip("Patlama hasarı (direkt hedefe ek olarak)")]
    public float explosionDamage = 15f;

    [Tooltip("Geri itme kuvveti")]
    public float knockbackForce = 5f;

    [Tooltip("Patlama VFX prefab'ı (placeholder: Sphere)")]
    public GameObject explosionVFXPrefab;

    [Tooltip("Patlama gecikmesi (impact sonrası)")]
    public float explosionDelay = 0.05f;

    [Header("Damage Falloff")]
    [Tooltip("Mesafeye göre hasar azalması aktif mi?")]
    public bool useDamageFalloff = true;

    [Tooltip("Merkezdeki hasar yüzdesi (1.0 = %100)")]
    public float centerDamagePercent = 1f;

    [Tooltip("Kenardaki hasar yüzdesi (0.5 = %50)")]
    public float edgeDamagePercent = 0.5f;

    [Header("VFX Settings")]
    [Tooltip("Patlama VFX ölçeği")]
    public Vector3 explosionVFXScale = Vector3.one;
}
