using System.Collections;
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

        // Hedef bul (upgrade range bonus dahil)
        float effectiveRange = GetEffectiveRange();
        Transform target = FindNearestEnemy(effectiveRange);
        if (target == null) return;

        // Saldırıyı başlat (Coroutine ile çoklu mermi yönetimi)
        StartCoroutine(PerformAttack(target));

        // Cooldown'u sıfırla (upgrade cooldown multiplier dahil)
        currentCooldown = GetEffectiveCooldown();
    }

    private IEnumerator PerformAttack(Transform target)
    {
        // Upgrade ile artan projectile sayısı
        int effectiveProjectileCount = GetEffectiveProjectileCount();

        for (int i = 0; i < effectiveProjectileCount; i++)
        {
            // Hedef ölmüş veya yok olmuş olabilir, kontrol et
            if (target == null) break;

            FireProjectile(target);

            // Çoklu atış arası bekleme
            if (effectiveProjectileCount > 1)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots);
            }
        }
    }

    private void FireProjectile(Transform target)
    {
        Vector3 startPos = transform.position + Vector3.up * 1.5f; // Başlangıç yüksekliği
        Vector3 targetPos = target.position + Vector3.up * 0.5f;   // Hedef merkezi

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

        // 3. Callback Tanımla (Mermi hedefe varınca ne olacak?)
        System.Action onImpact = () =>
        {
            // Hedef hala geçerli mi?
            if (target != null)
            {
                Enemy enemy = target.GetComponent<Enemy>();
                if (enemy != null && !enemy.IsDead)
                {
                    // Upgrade multiplier dahil hasar
                    float effectiveDamage = GetEffectiveDamage();
                    enemy.TakeDamage(effectiveDamage);

                    // Special effects
                    HandleSpecialEffects(target.position, effectiveDamage);
                }
            }
        };

        // 4. Mermiyi Ateşle (Hız, Yörünge ve Callback Config'den yönetilir)
        // Homing ayarları ScriptableObject'ten okunuyor
        Transform homingTarget = _data.enableHoming ? target : null;
        float homingStrength = _data.enableHoming ? _data.homingStrength : 0f;
        arcController.Fire(startPos, targetPos, _data, onImpact, homingTarget, homingStrength);
    }

    #region Special Effects (Pierce, Splash, Chain)

    private void HandleSpecialEffects(Vector3 impactPosition, float damage)
    {
        if (PlayerAttackManager.Instance == null) return;

        // Pierce: Merminin geçtiği düşmanları vur
        if (PlayerAttackManager.Instance.HasPierce)
        {
            ApplyPierceDamage(impactPosition, damage, PlayerAttackManager.Instance.PierceCount);
        }

        // Splash: Patlama hasarı
        if (PlayerAttackManager.Instance.HasSplash)
        {
            ApplySplashDamage(impactPosition, damage * PlayerAttackManager.Instance.SplashDamagePercent, PlayerAttackManager.Instance.SplashRadius);
        }

        // Chain: Yakındaki düşmanlara zincir
        if (PlayerAttackManager.Instance.HasChain)
        {
            ApplyChainDamage(impactPosition, damage * 0.5f, PlayerAttackManager.Instance.ChainCount, PlayerAttackManager.Instance.ChainRange);
        }
    }

    private void ApplyPierceDamage(Vector3 origin, float damage, int pierceCount)
    {
        if (pierceCount <= 0) return;

        Collider[] colliders = Physics.OverlapSphere(origin, 3f, LayerMask.GetMask("Enemy"));
        int hitCount = 0;

        foreach (var col in colliders)
        {
            if (hitCount >= pierceCount) break;

            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(damage * 0.75f); // Pierce 75% hasar
                hitCount++;
            }
        }
    }

    private void ApplySplashDamage(Vector3 center, float damage, float radius)
    {
        if (radius <= 0) return;

        Collider[] colliders = Physics.OverlapSphere(center, radius, LayerMask.GetMask("Enemy"));

        foreach (var col in colliders)
        {
            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                // Mesafeye göre azalan hasar
                float dist = Vector3.Distance(center, col.transform.position);
                float falloff = 1f - (dist / radius) * 0.5f; // Max %50 azalma
                enemy.TakeDamage(damage * falloff);
            }
        }
    }

    private void ApplyChainDamage(Vector3 origin, float damage, int chainCount, float chainRange)
    {
        if (chainCount <= 0) return;

        Collider[] colliders = Physics.OverlapSphere(origin, chainRange, LayerMask.GetMask("Enemy"));
        int hitCount = 0;

        foreach (var col in colliders)
        {
            if (hitCount >= chainCount) break;

            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(damage);
                hitCount++;

                // TODO: Chain lightning visual effect
            }
        }
    }

    #endregion
}
