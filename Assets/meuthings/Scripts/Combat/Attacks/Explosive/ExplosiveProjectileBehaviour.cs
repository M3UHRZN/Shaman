using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Patlayan mermi davranışı.
/// Hedefe ulaşınca patlama hasarı ve knockback uygular.
/// SpatialGrid optimizasyonu ile 2000+ düşman desteği.
/// </summary>
public class ExplosiveProjectileBehaviour : AttackBehaviour
{
    private ExplosiveProjectileData _data;

    public override AttackData BaseData => _data;

    public void SetData(ExplosiveProjectileData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"ExplosiveProjectile Data hatali! ({gameObject.name})");
            return;
        }

        float effectiveRange = GetEffectiveRange();
        Transform target = FindNearestEnemy(effectiveRange);

        if (target != null)
        {
            StartCoroutine(PerformAttack(target, null));
            currentCooldown = GetEffectiveCooldown();
        }
        else if (_lastFoundProxy != null && !_lastFoundProxy.isDead)
        {
            // GPU dusman — proxy pozisyonuna ates et
            EnemyProxy capturedProxy = _lastFoundProxy;
            StartCoroutine(PerformAttack(null, capturedProxy));
            currentCooldown = GetEffectiveCooldown();
        }
    }

    private IEnumerator PerformAttack(Transform target, EnemyProxy proxy)
    {
        int effectiveProjectileCount = GetEffectiveProjectileCount();

        for (int i = 0; i < effectiveProjectileCount; i++)
        {
            bool valid = (target != null) || (proxy != null && !proxy.isDead);
            if (!valid) break;

            FireExplosiveProjectile(target, proxy);

            if (effectiveProjectileCount > 1)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots);
            }
        }
    }

    private void FireExplosiveProjectile(Transform target, EnemyProxy proxy)
    {
        Vector3 startPos = transform.position + Vector3.up * 1.5f;
        Vector3 targetPos;

        if (target != null)
            targetPos = target.position + Vector3.up * 0.5f;
        else if (proxy != null)
            targetPos = proxy.position + Vector3.up * 0.5f;
        else
            return;

        if (_data.visualPrefab == null || SimpleObjectPool.Instance == null) return;

        GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);
        ArcProjectileController arcController = visual.GetComponent<ArcProjectileController>();

        if (arcController == null)
        {
            Debug.LogError($"'{visual.name}' uzerinde 'ArcProjectileController' scripti yok!");
            SimpleObjectPool.Instance.ReturnToPool(visual);
            return;
        }

        // Closure icin capture
        Vector3 capturedTargetPos = targetPos;
        EnemyProxy capturedProxy = proxy;

        System.Action onImpact = () =>
        {
            // Direkt hedef hasari
            float effectiveDamage = GetEffectiveDamage();

            if (target != null)
            {
                Enemy enemy = target.GetComponent<Enemy>();
                if (enemy != null && !enemy.IsDead)
                    enemy.TakeDamage(effectiveDamage);
            }
            else if (capturedProxy != null && !capturedProxy.isDead)
            {
                capturedProxy.TakeDamage(effectiveDamage);
            }

            // Patlama efekti ve AoE hasari
            StartCoroutine(TriggerExplosion(capturedTargetPos));
        };

        // Homing: GPU dusmanlar icin Transform yok, sadece CPU icin
        Transform homingTarget = (_data.enableHoming && target != null) ? target : null;
        float homingStrength = _data.enableHoming ? _data.homingStrength : 0f;

        arcController.Fire(startPos, targetPos, _data, onImpact, homingTarget, homingStrength);
    }

    private IEnumerator TriggerExplosion(Vector3 position)
    {
        // Kısa gecikme (görsel efekt için)
        if (_data.explosionDelay > 0)
        {
            yield return new WaitForSeconds(_data.explosionDelay);
        }

        // Patlama VFX
        SpawnExplosionVFX(position);

        // AoE hasar ve knockback (SpatialGrid kullan!)
        ApplyExplosionDamage(position);
    }

    private void SpawnExplosionVFX(Vector3 position)
    {
        // Defansif NaN/Inf guard — rendering katmanina NaN sizmasin.
        if (float.IsNaN(position.x) || float.IsNaN(position.y) || float.IsNaN(position.z) ||
            float.IsInfinity(position.x) || float.IsInfinity(position.y) || float.IsInfinity(position.z))
        {
            Debug.LogWarning($"[ExplosiveProjectile] NaN/Inf explosion position — VFX skip.");
            return;
        }

        if (_data.explosionVFXPrefab != null && SimpleObjectPool.Instance != null)
        {
            GameObject vfx = SimpleObjectPool.Instance.SpawnFromPool(
                _data.explosionVFXPrefab, position, Quaternion.identity);

            if (vfx != null)
            {
                // VFX scale'i Data'dan al
                vfx.transform.localScale = _data.explosionVFXScale;

                // VFX'i 2 saniye sonra havuza geri gönder
                StartCoroutine(ReturnToPoolAfterDelay(vfx, 2f));
            }
        }
    }

    private void ApplyExplosionDamage(Vector3 center)
    {
        float baseExplosionDamage = GetEffectiveDamage(_data.explosionDamage);

        // CPU düşmanları (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, _data.explosionRadius);
            foreach (Enemy enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                ApplyExplosionToPosition(enemy.transform.position, center, baseExplosionDamage, enemy, null);
            }
        }

        // GPU düşmanları (EnemyGPUManager)
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyResults.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, _data.explosionRadius, _gpuProxyResults);
            foreach (var proxy in _gpuProxyResults)
            {
                if (proxy == null || proxy.isDead) continue;
                ApplyExplosionToPosition(proxy.position, center, baseExplosionDamage, null, proxy);
            }
        }
    }

    private List<EnemyProxy> _gpuProxyResults = new List<EnemyProxy>(64);

    private void ApplyExplosionToPosition(Vector3 enemyPos, Vector3 center, float baseExplosionDamage, Enemy enemy, EnemyProxy proxy)
    {
        float distSqr = (center - enemyPos).sqrMagnitude;
        float distance = Mathf.Sqrt(distSqr);
        // Buyuk dusmanlar icin: kenardan mesafe hesapla
        float hitRad = (proxy != null) ? proxy.hitRadius : 0.5f;
        float effectiveDistance = Mathf.Max(0f, distance - hitRad);
        float normalizedDistance = effectiveDistance / _data.explosionRadius;

        float damageMultiplier = 1f;
        if (_data.useDamageFalloff)
        {
            damageMultiplier = Mathf.Lerp(_data.centerDamagePercent, _data.edgeDamagePercent, normalizedDistance);
        }

        float finalDamage = baseExplosionDamage * damageMultiplier;

        if (enemy != null) enemy.TakeDamage(finalDamage);
        else if (proxy != null) proxy.TakeDamage(finalDamage);

        // Knockback uygula
        if (_data.knockbackForce > 0)
        {
            Vector3 delta = enemyPos - center;
            // Enemy tam center'da: (0,0,0).normalized = NaN → GPU command buffer zehirlenir. Skip.
            if (delta.sqrMagnitude < 1e-6f) return;
            Vector3 knockbackDir = delta.normalized;
            knockbackDir.y = 0;
            // y=0 sonrasi sifir vektor olabilir (enemy tam ustte/altta):
            if (knockbackDir.sqrMagnitude < 1e-6f) return;
            float knockbackMultiplier = 1f - (normalizedDistance * 0.5f);

            if (enemy != null) enemy.ApplyKnockback(knockbackDir, _data.knockbackForce * knockbackMultiplier);
            else if (proxy != null) proxy.ApplyKnockback(knockbackDir, _data.knockbackForce * knockbackMultiplier);
        }
    }

    private IEnumerator ReturnToPoolAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null && SimpleObjectPool.Instance != null)
        {
            obj.transform.localScale = Vector3.one; // Scale sıfırla
            SimpleObjectPool.Instance.ReturnToPool(obj);
        }
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Saldırı menzilini göster (kırmızı)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _data.baseRange);

        // Patlama yarıçapını göster (turuncu - daha şeffaf)
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, _data.explosionRadius);
    }

    #endregion
}
