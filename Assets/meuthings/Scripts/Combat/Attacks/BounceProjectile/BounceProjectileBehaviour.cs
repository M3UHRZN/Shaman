using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bounce Projectile saldırısı davranışı.
/// Hedefler arasında fiziksel olarak zıplayan projectile fırlatır.
/// CPU (Enemy) ve GPU (EnemyProxy) düşmanları destekler.
/// </summary>
public class BounceProjectileBehaviour : AttackBehaviour
{
    private BounceProjectileData _data;

    public override AttackData BaseData => _data;

    // GPU proxy gecici listesi (GC-friendly)
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(64);

    // Birlesik hedef struct'i — CPU ve GPU dusmanlar icin
    private struct BounceTarget
    {
        public Vector3 position;
        public Enemy enemy;          // null ise GPU dusman
        public EnemyProxy proxy;     // null ise CPU dusman
        public int id;               // CPU: instanceID, GPU: -(gpuIndex+1)

        public bool IsValid => (enemy != null && !enemy.IsDead) || (proxy != null && !proxy.isDead);
        public bool IsGPU => proxy != null;

        /// <summary>
        /// Guncellenmis pozisyonu dondur (hareket eden dusmanlar icin).
        /// </summary>
        public Vector3 CurrentPosition
        {
            get
            {
                if (IsGPU && proxy != null) return proxy.position;
                if (enemy != null) return enemy.transform.position;
                return position; // Fallback
            }
        }
    }

    public void SetData(BounceProjectileData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"BounceProjectile Data hatali! ({gameObject.name})");
            return;
        }

        // Ilk hedefi bul (CPU + GPU)
        BounceTarget? firstTarget = FindFirstTarget(_data.initialRange);
        if (!firstTarget.HasValue) return;

        StartCoroutine(FireBounceProjectile(firstTarget.Value));
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Ilk hedefi bul — hem CPU hem GPU dusmanlardan en yakini.
    /// </summary>
    private BounceTarget? FindFirstTarget(float range)
    {
        BounceTarget? best = null;
        float bestDistSqr = range * range;

        // CPU dusmanlar
        if (SpatialGrid.Instance != null)
        {
            Enemy cpuEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range);
            if (cpuEnemy != null && !cpuEnemy.IsDead)
            {
                float distSqr = (cpuEnemy.transform.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = new BounceTarget
                    {
                        position = cpuEnemy.transform.position,
                        enemy = cpuEnemy,
                        proxy = null,
                        id = cpuEnemy.GetInstanceID()
                    };
                }
            }
        }

        // GPU dusmanlar
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            EnemyProxy gpuProxy = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
            if (gpuProxy != null && !gpuProxy.isDead)
            {
                float distSqr = (gpuProxy.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    best = new BounceTarget
                    {
                        position = gpuProxy.position,
                        enemy = null,
                        proxy = gpuProxy,
                        id = -(gpuProxy.gpuIndex + 1)
                    };
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Bounce projectile firlat — CPU ve GPU hedefler arasi ziplar.
    /// </summary>
    private IEnumerator FireBounceProjectile(BounceTarget firstTarget)
    {
        HashSet<int> hitIds = new HashSet<int>();
        Vector3 currentPosition = transform.position + _data.playerOffset;
        BounceTarget current = firstTarget;
        float currentDamage = GetEffectiveDamage();

        for (int i = 0; i < _data.bounceCount; i++)
        {
            if (!current.IsValid) break;

            Vector3 targetPos = current.CurrentPosition + _data.enemyOffset;

            // Projectile ucur (homing: her frame hedef pozisyonunu guncelle)
            yield return StartCoroutine(FlyProjectile(currentPosition, current));

            // Hasar uygula (hedef hala yasiyorsa)
            if (current.IsValid)
            {
                if (current.IsGPU)
                    current.proxy.TakeDamage(currentDamage);
                else
                    current.enemy.TakeDamage(currentDamage);
            }

            hitIds.Add(current.id);

            // Impact VFX
            SpawnImpactVFX(current.CurrentPosition + _data.enemyOffset);

            // Sonraki hedefi bul (CPU + GPU, vurulanlar haric)
            BounceTarget? next = FindNearestUnhitTarget(current.CurrentPosition, _data.bounceRange, hitIds);
            if (!next.HasValue) break;

            currentPosition = current.CurrentPosition + _data.enemyOffset;
            currentDamage *= _data.damageDecayPerBounce;
            current = next.Value;
        }
    }

    /// <summary>
    /// Projectile ucusu — pozisyon bazli, hem CPU hem GPU hedef destekli.
    /// Homing: hedef hareket ediyorsa her frame pozisyon guncellenir.
    /// </summary>
    private IEnumerator FlyProjectile(Vector3 startPos, BounceTarget target)
    {
        if (_data.projectilePrefab == null) yield break;
        if (SimpleObjectPool.Instance == null) yield break;

        GameObject projectile = SimpleObjectPool.Instance.SpawnFromPool(
            _data.projectilePrefab,
            startPos,
            Quaternion.identity
        );

        if (projectile == null) yield break;

        Vector3 targetPos = target.CurrentPosition + _data.enemyOffset;
        float distance = Vector3.Distance(startPos, targetPos);
        float flightDuration = distance / Mathf.Max(_data.projectileSpeed, 1f);
        float elapsed = 0f;

        while (elapsed < flightDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / flightDuration;

            // Homing: hedef hala yasiyorsa pozisyonunu guncelle
            if (_data.enableHoming && target.IsValid)
            {
                Vector3 newTargetPos = target.CurrentPosition + _data.enemyOffset;
                targetPos = Vector3.Lerp(targetPos, newTargetPos, _data.homingStrength * Time.deltaTime * 10f);
            }

            // Lerp pozisyon
            Vector3 flatPos = Vector3.Lerp(startPos, targetPos, t);

            // Arc yuksekligi
            float arcOffset;
            if (_data.trajectoryCurve != null && _data.trajectoryCurve.length > 0)
                arcOffset = _data.trajectoryCurve.Evaluate(t) * _data.arcHeight;
            else
                arcOffset = Mathf.Sin(t * Mathf.PI) * _data.arcHeight;

            Vector3 currentPos = flatPos + Vector3.up * arcOffset;
            projectile.transform.position = currentPos;

            // Rotasyon (hareket yonune bak)
            float futureT = Mathf.Min(t + 0.05f, 1f);
            Vector3 futurePos = Vector3.Lerp(startPos, targetPos, futureT);
            float futureArc = _data.trajectoryCurve != null && _data.trajectoryCurve.length > 0
                ? _data.trajectoryCurve.Evaluate(futureT) * _data.arcHeight
                : Mathf.Sin(futureT * Mathf.PI) * _data.arcHeight;

            Vector3 moveDirection = (futurePos + Vector3.up * futureArc - currentPos).normalized;
            if (moveDirection != Vector3.zero)
            {
                projectile.transform.rotation = Quaternion.LookRotation(moveDirection);
            }

            yield return null;
        }

        projectile.transform.position = targetPos;
        SimpleObjectPool.Instance.ReturnToPool(projectile);
    }

    /// <summary>
    /// Vurulan dusmanlar haric en yakin hedefi bul (CPU + GPU).
    /// </summary>
    private BounceTarget? FindNearestUnhitTarget(Vector3 origin, float range, HashSet<int> hitIds)
    {
        BounceTarget? best = null;
        float bestDistSqr = range * range;

        // CPU dusmanlar
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> candidates = SpatialGrid.Instance.GetEnemiesInRadius(origin, range);
            for (int i = 0; i < candidates.Count; i++)
            {
                Enemy enemy = candidates[i];
                if (enemy == null || enemy.IsDead) continue;
                int id = enemy.GetInstanceID();
                if (hitIds.Contains(id)) continue;

                float distSqr = (enemy.transform.position - origin).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = new BounceTarget
                    {
                        position = enemy.transform.position,
                        enemy = enemy,
                        proxy = null,
                        id = id
                    };
                }
            }
        }

        // GPU dusmanlar
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(origin, range, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                var proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                int id = -(proxy.gpuIndex + 1);
                if (hitIds.Contains(id)) continue;

                float distSqr = (proxy.position - origin).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = new BounceTarget
                    {
                        position = proxy.position,
                        enemy = null,
                        proxy = proxy,
                        id = id
                    };
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Impact VFX spawn.
    /// </summary>
    private void SpawnImpactVFX(Vector3 position)
    {
        if (_data.impactVFXPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        GameObject vfx = SimpleObjectPool.Instance.SpawnFromPool(
            _data.impactVFXPrefab,
            position,
            Quaternion.identity
        );

        if (vfx != null)
        {
            StartCoroutine(ReturnVFXToPool(vfx, _data.impactVFXDuration));
        }
    }

    private IEnumerator ReturnVFXToPool(GameObject vfx, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (vfx != null && SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(vfx);
        }
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, _data.initialRange);

        Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _data.bounceRange);
    }

    #endregion
}
