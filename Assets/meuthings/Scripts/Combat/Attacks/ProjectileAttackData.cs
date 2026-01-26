using UnityEngine;

/// <summary>
/// Fırlatılabilir mermi saldırısı verisi.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Projectile Attack")]
public class ProjectileAttackData : AttackData
{
    [Header("Projectile Specific")]
    public float projectileSpeed = 10f;
    public int projectileCount = 1;
    [Tooltip("Çoklu mermi atarken aradaki gecikme (saniye)")]
    public float delayBetweenShots = 0.1f;
}
