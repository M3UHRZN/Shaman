using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mermi saldırısını yöneten davranış.
/// Tamamen ArcProjectileController ve ProjectileConfig üzerine kuruludur.
/// </summary>
public class ProjectileAttackBehaviour : AttackBehaviour
{
    private ProjectileAttackData _data;
    
    public override AttackData BaseData => _data;

    public void SetData(ProjectileAttackData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"Projectile Data hatalı! ({gameObject.name})");
            return;
        }

        // Hedef bul (upgrade range bonus dahil) — GPU + CPU destekli
        float effectiveRange = GetEffectiveRange();
        if (!FindNearestEnemyPosition(effectiveRange, out Vector3 targetPos, out Transform target))
            return;

        // GPU proxy'yi capture et (closure icin)
        EnemyProxy capturedProxy = _lastFoundProxy;

        // Saldırıyı başlat (Coroutine ile çoklu mermi yönetimi)
        StartCoroutine(PerformAttack(target, targetPos, capturedProxy));

        // Cooldown'u sıfırla (upgrade cooldown multiplier dahil)
        currentCooldown = GetEffectiveCooldown();
    }

    private IEnumerator PerformAttack(Transform target, Vector3 targetPos, EnemyProxy proxy)
    {
        int effectiveProjectileCount = GetEffectiveProjectileCount();

        for (int i = 0; i < effectiveProjectileCount; i++)
        {
            // Hedef hala geçerli mi kontrol et
            bool targetValid = (target != null) || (proxy != null && !proxy.isDead);
            if (!targetValid) break;

            FireProjectile(target, targetPos, proxy);

            if (effectiveProjectileCount > 1)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots);
            }
        }
    }

    private void FireProjectile(Transform target, Vector3 fallbackTargetPos, EnemyProxy proxy)
    {
        Vector3 startPos = transform.position + Vector3.up * 1.5f;

        // Hedef pozisyonu: Transform varsa ondan, yoksa proxy'den veya fallback'ten
        Vector3 targetPos;
        if (target != null)
            targetPos = target.position + Vector3.up * 0.5f;
        else if (proxy != null && !proxy.isDead)
            targetPos = proxy.position + Vector3.up * 0.5f;
        else
            targetPos = fallbackTargetPos + Vector3.up * 0.5f;

        // 1. Görsel Mermiyi Havuzdan Çek
        if (_data.visualPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);

        // 2. Arc Controller'ı Al
        ArcProjectileController arcController = visual.GetComponent<ArcProjectileController>();

        if (arcController == null)
        {
            Debug.LogError($"'{visual.name}' üzerinde 'ArcProjectileController' scripti yok! Lütfen Prefab'a ekleyin.");
            SimpleObjectPool.Instance.ReturnToPool(visual);
            return;
        }

        // 3. Callback Tanımla — GPU ve CPU düşman destekli
        System.Action onImpact = () =>
        {
            Vector3 impactPos = target != null ? target.position :
                               (proxy != null ? proxy.position : fallbackTargetPos);

            // Impact VFX spawn
            SpawnImpactVFX(impactPos);

            // Hasar ver — hem CPU Enemy hem GPU EnemyProxy
            float effectiveDamage = GetEffectiveDamage();
            DealDamageToEnemy(target, proxy, effectiveDamage);

            // Special effects
            HandleSpecialEffects(impactPos, effectiveDamage);
        };

        // 4. Mermiyi Ateşle
        // GPU düşmanları Transform'a sahip değil → homing sadece CPU düşmanlar için
        Transform homingTarget = (_data.enableHoming && target != null) ? target : null;
        float homingStrength = _data.enableHoming ? _data.homingStrength : 0f;
        arcController.Fire(startPos, targetPos, _data, onImpact, homingTarget, homingStrength);
    }

    #region Special Effects (Pierce, Splash, Chain)

    // GPU proxy gecici listesi (GC-friendly)
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(64);

    private void HandleSpecialEffects(Vector3 impactPosition, float damage)
    {
        if (PlayerAttackManager.Instance == null) return;

        if (PlayerAttackManager.Instance.HasPierce)
        {
            ApplyPierceDamage(impactPosition, damage, PlayerAttackManager.Instance.PierceCount);
        }

        if (PlayerAttackManager.Instance.HasSplash)
        {
            ApplySplashDamage(impactPosition, damage * PlayerAttackManager.Instance.SplashDamagePercent, PlayerAttackManager.Instance.SplashRadius);
        }

        if (PlayerAttackManager.Instance.HasChain)
        {
            ApplyChainDamage(impactPosition, damage * PlayerAttackManager.Instance.ChainDamagePercent, PlayerAttackManager.Instance.ChainCount, PlayerAttackManager.Instance.ChainRange);
        }
    }

    private void ApplyPierceDamage(Vector3 origin, float damage, int pierceCount)
    {
        if (pierceCount <= 0) return;
        int hitCount = 0;

        // CPU dusmanlar
        var enemies = SpatialGrid.Instance?.GetEnemiesInRadius(origin, 3f);
        if (enemies != null)
        {
            foreach (var enemy in enemies)
            {
                if (hitCount >= pierceCount) break;
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.TakeDamage(damage * PlayerAttackManager.Instance.PierceDamagePercent);
                    hitCount++;
                }
            }
        }

        // GPU dusmanlar
        if (hitCount < pierceCount && EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(origin, 3f, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                if (hitCount >= pierceCount) break;
                var proxy = _gpuProxyBuffer[i];
                if (proxy != null && !proxy.isDead)
                {
                    proxy.TakeDamage(damage * PlayerAttackManager.Instance.PierceDamagePercent);
                    hitCount++;
                }
            }
        }
    }

    private void ApplySplashDamage(Vector3 center, float damage, float radius)
    {
        if (radius <= 0) return;

        // CPU dusmanlar
        var enemies = SpatialGrid.Instance?.GetEnemiesInRadius(center, radius);
        if (enemies != null)
        {
            foreach (var enemy in enemies)
            {
                if (enemy != null && !enemy.IsDead)
                {
                    float distSqr = (center - enemy.transform.position).sqrMagnitude;
                    float dist = Mathf.Sqrt(distSqr);
                    float falloff = 1f - (dist / radius) * 0.5f;
                    enemy.TakeDamage(damage * falloff);
                }
            }
        }

        // GPU dusmanlar
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                var proxy = _gpuProxyBuffer[i];
                if (proxy != null && !proxy.isDead)
                {
                    float distSqr = (center - proxy.position).sqrMagnitude;
                    float dist = Mathf.Sqrt(distSqr);
                    float falloff = 1f - (dist / radius) * 0.5f;
                    proxy.TakeDamage(damage * falloff);
                }
            }
        }
    }

    private void ApplyChainDamage(Vector3 origin, float damage, int chainCount, float chainRange)
    {
        if (chainCount <= 0) return;
        int hitCount = 0;

        // CPU dusmanlar
        var enemies = SpatialGrid.Instance?.GetEnemiesInRadius(origin, chainRange);
        if (enemies != null)
        {
            foreach (var enemy in enemies)
            {
                if (hitCount >= chainCount) break;
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.TakeDamage(damage);
                    hitCount++;
                }
            }
        }

        // GPU dusmanlar
        if (hitCount < chainCount && EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(origin, chainRange, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                if (hitCount >= chainCount) break;
                var proxy = _gpuProxyBuffer[i];
                if (proxy != null && !proxy.isDead)
                {
                    proxy.TakeDamage(damage);
                    hitCount++;
                }
            }
        }
    }

    #endregion

    #region Impact VFX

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
            vfx.transform.localScale = _data.impactVFXScale;
            StartCoroutine(ReturnVFXToPool(vfx, _data.impactVFXDuration));
        }
    }

    private IEnumerator ReturnVFXToPool(GameObject vfx, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (vfx != null && SimpleObjectPool.Instance != null)
        {
            vfx.transform.localScale = Vector3.one;
            SimpleObjectPool.Instance.ReturnToPool(vfx);
        }
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Saldırı menzilini göster
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _data.baseRange);
    }

    #endregion
}
