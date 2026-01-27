using UnityEngine;

[CreateAssetMenu(menuName = "Shaman/Tower/Attacks/Projectile Attack")]
public class TowerProjectileData : TowerAttackData
{
    [Header("Projectile Specific")]
    public float baseSpeed = 10f;
    public AnimationCurve speedCurve;
    public AnimationCurve trajectoryCurve;
    public float arcHeight = 2f;
    public bool scaleArcWithDistance = true;

    [Header("Barrage Settings")]
    public int projectileCount = 1;
    public float delayBetweenShots = 0.1f;
}
