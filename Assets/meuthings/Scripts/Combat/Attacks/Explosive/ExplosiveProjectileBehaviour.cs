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
            Debug.LogWarning($"ExplosiveProjectile Data hatalı! ({gameObject.name})");
            return;
        }

        // Hedef bul (upgrade range bonus dahil)
        float effectiveRange = GetEffectiveRange();
        Transform target = FindNearestEnemy(effectiveRange);
        if (target == null) return;

        // Saldırıyı başlat
        StartCoroutine(PerformAttack(target));

        // Cooldown'u sıfırla
        currentCooldown = GetEffectiveCooldown();
    }

    private IEnumerator PerformAttack(Transform target)
    {
        int effectiveProjectileCount = GetEffectiveProjectileCount();

        for (int i = 0; i < effectiveProjectileCount; i++)
        {
            if (target == null) break;

            FireExplosiveProjectile(target);

            if (effectiveProjectileCount > 1)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots);
            }
        }
    }

    private void FireExplosiveProjectile(Transform target)
    {
        Vector3 startPos = transform.position + Vector3.up * 1.5f;
        Vector3 targetPos = target.position + Vector3.up * 0.5f;

        // Görsel mermiyi havuzdan çek
        if (_data.visualPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);

        ArcProjectileController arcController = visual.GetComponent<ArcProjectileController>();

        if (arcController == null)
        {
            Debug.LogError($"'{visual.name}' üzerinde 'ArcProjectileController' scripti yok!");
            SimpleObjectPool.Instance.ReturnToPool(visual);
            return;
        }

        // Impact callback - patlama tetikle
        Vector3 capturedTargetPos = targetPos; // Closure için capture
        System.Action onImpact = () =>
        {
            // Direkt hedef hasarı
            if (target != null)
            {
                Enemy enemy = target.GetComponent<Enemy>();
                if (enemy != null && !enemy.IsDead)
                {
                    float effectiveDamage = GetEffectiveDamage();
                    enemy.TakeDamage(effectiveDamage);
                }
            }

            // Patlama efekti ve AoE hasarı
            StartCoroutine(TriggerExplosion(capturedTargetPos));
        };

        // Homing ayarları
        Transform homingTarget = _data.enableHoming ? target : null;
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
        // KRITIK: Physics.OverlapSphere KULLANMA! SpatialGrid kullan!
        if (SpatialGrid.Instance == null)
        {
            Debug.LogWarning("SpatialGrid.Instance null! Explosion damage atlandı.");
            return;
        }

        List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, _data.explosionRadius);

        float baseExplosionDamage = _data.explosionDamage *
            (PlayerAttackManager.Instance != null ? PlayerAttackManager.Instance.GlobalDamageMultiplier : 1f);

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            // Mesafe hesapla
            float distance = Vector3.Distance(center, enemy.transform.position);
            float normalizedDistance = distance / _data.explosionRadius;

            // Hasar hesapla (falloff ile)
            float damageMultiplier = 1f;
            if (_data.useDamageFalloff)
            {
                damageMultiplier = Mathf.Lerp(_data.centerDamagePercent, _data.edgeDamagePercent, normalizedDistance);
            }

            float finalDamage = baseExplosionDamage * damageMultiplier;
            enemy.TakeDamage(finalDamage);

            // Knockback uygula
            if (_data.knockbackForce > 0)
            {
                Vector3 knockbackDir = (enemy.transform.position - center).normalized;
                knockbackDir.y = 0; // Y ekseninde itme yapma

                // Mesafeye göre knockback azalt
                float knockbackMultiplier = 1f - (normalizedDistance * 0.5f);
                enemy.ApplyKnockback(knockbackDir, _data.knockbackForce * knockbackMultiplier);
            }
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
