using UnityEngine;

public abstract class AttackBehaviour : MonoBehaviour
{
    protected float currentCooldown;
    
    // Abstract Properties that concrete classes must implement
    public abstract AttackData BaseData { get; }

    public virtual void Initialize(AttackData data)
    {
        // Setup initial values
        currentCooldown = 0f;
    }

    public virtual void Tick()
    {
        if (currentCooldown > 0f)
        {
            currentCooldown -= Time.deltaTime;
        }
        else
        {
            TryAttack();
        }
    }

    protected abstract void TryAttack();

    protected Transform FindNearestEnemy(float range)
    {
        // 1. Spatial Grid (Optimized - O(1))
        if (SpatialGrid.Instance != null)
        {
            Enemy gridEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range);
            if (gridEnemy != null)
            {
                return gridEnemy.transform;
            }
            return null;
        }

        // 2. Physics Fallback (Slow & Requires Colliders)
        Collider[] hits = Physics.OverlapSphere(transform.position, range);
        Transform bestTarget = null;
        float closestDistSqr = Mathf.Infinity;

        foreach (var hit in hits)
        {
            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                float distSqr = (hit.transform.position - transform.position).sqrMagnitude;
                if (distSqr < closestDistSqr)
                {
                    closestDistSqr = distSqr;
                    bestTarget = enemy.transform;
                }
            }
        }
        return bestTarget;
    }

    /// <summary>
    /// Global upgrade uygulandığında çağrılır. Alt sınıflar override edebilir.
    /// </summary>
    public virtual void OnGlobalUpgradeApplied(PlayerAttackUpgradeData upgrade)
    {
        // Alt sınıflar override edebilir
    }

    #region Effective Stats (with Global Upgrade Multipliers)

    /// <summary>
    /// Global upgrade multiplier'ları dahil efektif hasar.
    /// </summary>
    protected float GetEffectiveDamage()
    {
        float baseDmg = BaseData.baseDamage;

        if (PlayerAttackManager.Instance != null)
        {
            baseDmg *= PlayerAttackManager.Instance.GlobalDamageMultiplier;
        }

        return baseDmg;
    }

    /// <summary>
    /// Global upgrade multiplier'ları dahil efektif cooldown.
    /// </summary>
    protected float GetEffectiveCooldown()
    {
        float cd = BaseData.baseCooldown;

        if (PlayerAttackManager.Instance != null)
        {
            cd *= PlayerAttackManager.Instance.GlobalCooldownMultiplier;
        }

        return cd;
    }

    /// <summary>
    /// Global upgrade bonus dahil efektif menzil.
    /// </summary>
    protected float GetEffectiveRange()
    {
        float range = BaseData.baseRange;

        if (PlayerAttackManager.Instance != null)
        {
            range += PlayerAttackManager.Instance.GlobalRangeBonus;
        }

        return range;
    }

    /// <summary>
    /// Global upgrade bonus dahil efektif mermi sayısı.
    /// </summary>
    protected int GetEffectiveProjectileCount()
    {
        // ProjectileAttackData için
        if (BaseData is ProjectileAttackData projData)
        {
            int count = projData.projectileCount;

            if (PlayerAttackManager.Instance != null)
            {
                count += PlayerAttackManager.Instance.GlobalProjectileBonus;
            }

            return Mathf.Max(1, count);
        }

        return 1;
    }

    #endregion
}
