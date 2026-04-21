using UnityEngine;

public abstract class AttackBehaviour : MonoBehaviour
{
    protected float currentCooldown;

    // Bu attack'a özgü kalıcı upgrade çarpanları (PlayerAttackUpgradeData ile güncellenir)
    private float _localDamageMultiplier = 1f;
    private float _localCooldownMultiplier = 1f;
    private float _localRangeBonus = 0f;
    private int   _localProjectileBonus = 0;
    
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

    // GPU sistemi icin son bulunan proxy (saldiri callback'lerinde kullanilir)
    protected EnemyProxy _lastFoundProxy;

    protected Transform FindNearestEnemy(float range)
    {
        _lastFoundProxy = null;

        // GPU sistemi aktifse ondan bul
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _lastFoundProxy = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
            // GPU proxy Transform döndüremez — null dönecek ama _lastFoundProxy set edilmiş olacak
            // Çağıran sınıf FindNearestEnemyPosition() kullanmalı
        }

        // CPU sistemi: SpatialGrid
        if (SpatialGrid.Instance != null)
        {
            Enemy gridEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range);
            if (gridEnemy != null)
            {
                // GPU proxy da bulunduysa mesafe karşılaştır
                if (_lastFoundProxy != null)
                {
                    float cpuDistSqr = (gridEnemy.transform.position - transform.position).sqrMagnitude;
                    float gpuDistSqr = (_lastFoundProxy.position - transform.position).sqrMagnitude;
                    if (cpuDistSqr < gpuDistSqr)
                    {
                        _lastFoundProxy = null; // CPU düşman daha yakın
                        return gridEnemy.transform;
                    }
                    // GPU düşman daha yakın — proxy kullanılacak, Transform yok
                    return null;
                }
                return gridEnemy.transform;
            }
        }

        // GPU proxy bulunduysa ama CPU düşman yoksa
        // _lastFoundProxy set, Transform null — çağıran sınıf kontrol etmeli
        return null;
    }

    /// <summary>
    /// En yakın düşmanın pozisyonunu döndür (GPU veya CPU).
    /// Transform olmayan GPU düşmanları için de çalışır.
    /// </summary>
    protected bool FindNearestEnemyPosition(float range, out Vector3 targetPos, out Transform targetTransform)
    {
        targetTransform = FindNearestEnemy(range);

        if (targetTransform != null)
        {
            targetPos = targetTransform.position;
            return true;
        }

        if (_lastFoundProxy != null)
        {
            targetPos = _lastFoundProxy.position;
            return true;
        }

        targetPos = Vector3.zero;
        return false;
    }

    /// <summary>
    /// Düşmana hasar ver — hem CPU Enemy hem GPU EnemyProxy destekler.
    /// Transform varsa Enemy component arar, yoksa proxy kullanır.
    /// </summary>
    protected void DealDamageToEnemy(Transform target, EnemyProxy proxy, float damage)
    {
        if (target != null)
        {
            Enemy enemy = target.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(damage);
                return;
            }
        }

        if (proxy != null && !proxy.isDead)
        {
            proxy.TakeDamage(damage);
        }
    }

    /// <summary>
    /// Per-attack upgrade uygulandığında çağrılır.
    /// targetAttackName bu attack ile eşleşiyorsa local multiplier'ları günceller.
    /// </summary>
    public virtual void OnGlobalUpgradeApplied(PlayerAttackUpgradeData upgrade)
    {
        if (upgrade == null || BaseData == null) return;
        if (upgrade.targetAttackName != BaseData.attackName) return;

        _localDamageMultiplier   *= upgrade.damageMultiplier;
        _localCooldownMultiplier *= upgrade.cooldownMultiplier;
        _localRangeBonus         += upgrade.rangeBonus;
        _localProjectileBonus    += upgrade.projectileCountBonus;
    }

    #region Effective Stats (with Global Upgrade Multipliers)

    /// <summary>
    /// Herhangi bir ham hasar değerine tüm upgrade çarpanlarını uygular.
    /// explosionDamage, damagePerTick gibi ikincil hasar alanları için kullanılır.
    /// </summary>
    protected float GetEffectiveDamage(float rawDamage)
    {
        rawDamage *= _localDamageMultiplier;

        if (PlayerStats.Instance != null)
            rawDamage *= PlayerStats.Instance.DamageMultiplier;

        if (PlayerAttackManager.Instance != null)
            rawDamage *= PlayerAttackManager.Instance.GlobalDamageMultiplier;

        return rawDamage;
    }

    /// <summary>
    /// Global upgrade multiplier'ları dahil efektif hasar (baseDamage üzerinden).
    /// </summary>
    protected float GetEffectiveDamage() => GetEffectiveDamage(BaseData.baseDamage);

    /// <summary>
    /// Global upgrade multiplier'ları dahil efektif cooldown.
    /// </summary>
    protected float GetEffectiveCooldown()
    {
        float cd = BaseData.baseCooldown;

        cd *= _localCooldownMultiplier;

        if (PlayerAttackManager.Instance != null)
            cd *= PlayerAttackManager.Instance.GlobalCooldownMultiplier;

        if (PlayerStats.Instance != null && PlayerStats.Instance.AttackSpeedMultiplier > 0f)
            cd /= PlayerStats.Instance.AttackSpeedMultiplier;

        return cd;
    }

    /// <summary>
    /// Global upgrade bonus dahil efektif menzil.
    /// </summary>
    protected float GetEffectiveRange()
    {
        float range = BaseData.baseRange;

        range += _localRangeBonus;

        if (PlayerAttackManager.Instance != null)
            range += PlayerAttackManager.Instance.GlobalRangeBonus;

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
