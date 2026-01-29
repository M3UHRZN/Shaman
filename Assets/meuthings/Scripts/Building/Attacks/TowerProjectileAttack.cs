using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerProjectileAttack : TowerAttackBehaviour
{
    private TowerProjectileData _data;

    public override TowerAttackData BaseData => _data;

    public void Initialize(TowerProjectileData data)
    {
        _data = data;
    }

    protected override void TryAttack()
    {
        if (_data == null) return;

        // Upgrade range bonus dahil
        float effectiveRange = GetEffectiveRange();
        Transform target = FindNearestEnemy(effectiveRange);
        if (target != null)
        {
            // Multi-target kontrolü
            if (ownerTower.HasMultiTarget && ownerTower.AdditionalTargets > 0)
            {
                StartCoroutine(PerformMultiTargetAttack(target, effectiveRange));
            }
            else
            {
                StartCoroutine(PerformAttackRoutine(target));
            }
            // Upgrade cooldown multiplier dahil
            currentCooldown = GetEffectiveCooldown();
        }
    }

    private IEnumerator PerformAttackRoutine(Transform target)
    {
        for (int i = 0; i < _data.projectileCount; i++)
        {
            if (target == null) break;

            // Ateş etmeden önce mana harca
            if (CanAttack())
            {
                ConsumeResource();
                FireProjectile(target);
            }
            else
            {
                // Mana bittiyse dur
                yield break;
            }

            if (_data.projectileCount > 1)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots);
            }
        }
    }

    private IEnumerator PerformMultiTargetAttack(Transform primaryTarget, float range)
    {
        // Birincil hedef
        if (CanAttack())
        {
            ConsumeResource();
            FireProjectile(primaryTarget);
        }
        else
        {
            yield break;
        }

        // Ek hedefler
        List<Transform> additionalTargets = FindAdditionalTargets(primaryTarget, range, ownerTower.AdditionalTargets);
        
        foreach (Transform target in additionalTargets)
        {
            if (target == null) continue;
            
            if (_data.delayBetweenShots > 0)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots * 0.5f);
            }
            
            // Ek hedefler için mana harcamıyoruz (zaten primary için harcandı)
            FireProjectile(target, true); // Split damage için true
        }
    }

    private List<Transform> FindAdditionalTargets(Transform primary, float range, int count)
    {
        List<Transform> targets = new List<Transform>();
        
        Collider[] colliders = Physics.OverlapSphere(transform.position, range, (int)TargetLayerMask);
        
        foreach (var col in colliders)
        {
            if (targets.Count >= count) break;
            if (col.transform == primary) continue;
            
            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                targets.Add(col.transform);
            }
        }
        
        return targets;
    }

    private void FireProjectile(Transform target, bool isSplitDamage = false)
    {
        // Kuleye dönme eylemi (Basit)
        Vector3 dir = (target.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        // Hasar hesapla (upgrade multiplier dahil)
        float damage = GetEffectiveDamage();
        if (isSplitDamage && ownerTower.HasMultiTarget)
        {
            damage *= 0.75f; // Split damage multiplier
        }

        // Damage Coordinator: Hasar rezerve et
        Enemy targetEnemy = target.GetComponent<Enemy>();
        bool claimGranted = false;
        float reservedDamage = damage;
        
        if (TowerDamageCoordinator.Instance != null && targetEnemy != null)
        {
            reservedDamage = TowerDamageCoordinator.Instance.ReserveDamage(targetEnemy, damage, out claimGranted);
            
            // Eğer hiç hasar rezerve edilemezse (hedef zaten ölecek), ateş etme
            if (reservedDamage <= 0f)
            {
                return;
            }
        }

        // Fire point (yoksa transform)
        Vector3 startPos = transform.position + Vector3.up * 1.5f; 
        
        // Predictive Targeting: Düşmanın OLACAĞI konuma ateşle
        Vector3 predictedPos = GetPredictedPosition(target, _data.baseSpeed);
        Vector3 targetPos = predictedPos + Vector3.up * 0.5f;

        // Görsel oluştur
        if (_data.visualPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);
        
        ArcProjectileController arcController = visual.GetComponent<ArcProjectileController>();
        
        if (arcController != null)
        {
            // Veriyi Generic Config formatına çevir
            ArcProjectileController.ArcConfig config = new ArcProjectileController.ArcConfig
            {
                baseSpeed = _data.baseSpeed,
                speedCurve = _data.speedCurve,
                trajectoryCurve = _data.trajectoryCurve,
                arcHeight = _data.arcHeight,
                scaleArcWithDistance = _data.scaleArcWithDistance
            };

            // Callback için damage değerini capture et
            float finalDamage = damage;
            Enemy capturedEnemy = targetEnemy;

            // Callback (Mermi çarpınca)
            System.Action onImpact = () => 
            {
                HandleImpact(target, finalDamage, capturedEnemy);
            };

            arcController.Fire(startPos, targetPos, config, onImpact);
        }
        else
        {
            Debug.LogError($"Tower Projectile prefabında 'ArcProjectileController' eksik: {visual.name}");
            SimpleObjectPool.Instance.ReturnToPool(visual);
            
            // Claim'i geri ver
            if (TowerDamageCoordinator.Instance != null && targetEnemy != null && claimGranted)
            {
                TowerDamageCoordinator.Instance.ReleaseClaim(targetEnemy);
            }
        }
    }

    private void HandleImpact(Transform target, float damage, Enemy cachedEnemy = null)
    {
        Enemy primaryEnemy = cachedEnemy ?? (target != null ? target.GetComponent<Enemy>() : null);
        
        // Coordinator: Claim'i serbest bırak
        if (TowerDamageCoordinator.Instance != null && primaryEnemy != null)
        {
            TowerDamageCoordinator.Instance.ReleaseClaim(primaryEnemy);
        }

        if (primaryEnemy == null || primaryEnemy.IsDead) return;

        // Primary hedef hasarı
        primaryEnemy.TakeDamage(damage);
        
        // Coordinator: Hasarı onayla (rezervasyondan düş)
        if (TowerDamageCoordinator.Instance != null)
        {
            TowerDamageCoordinator.Instance.ConfirmDamage(primaryEnemy, damage);
        }

        // Mana Siphon kontrolü
        if (ownerTower.HasManaSiphon && primaryEnemy.IsDead)
        {
            ownerTower.AddMana(ownerTower.ManaPerKill);
        }

        // Splash damage kontrolü
        if (ownerTower.HasSplash && ownerTower.SplashRadius > 0)
        {
            ApplySplashDamage(target.position, damage * ownerTower.SplashDamageMultiplier, ownerTower.SplashRadius);
        }

        // Pierce kontrolü
        if (ownerTower.HasPierce && ownerTower.PierceCount > 0)
        {
            // Pierce, projectile devam ediyor gibi ek hedeflere de vurur
            // Burada basit versiyon: yakındaki diğer düşmanlara da vur
            ApplyPierceDamage(target.position, damage * ownerTower.PierceDamageMultiplier, ownerTower.PierceCount);
        }
    }

    private void ApplySplashDamage(Vector3 center, float damage, float radius)
    {
        Collider[] colliders = Physics.OverlapSphere(center, radius, (int)TargetLayerMask);
        
        foreach (var col in colliders)
        {
            // Birincil hedefi atla (zaten vurduk)
            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                // Mesafeye göre azalan hasar (opsiyonel)
                float dist = Vector3.Distance(center, col.transform.position);
                float falloff = 1f - (dist / radius) * 0.5f; // %50 azalma max
                enemy.TakeDamage(damage * falloff);
            }
        }
    }

    private void ApplyPierceDamage(Vector3 origin, float damage, int pierceCount)
    {
        // Pierce için ateş yönündeki en yakın düşmanları bul
        List<Enemy> hitEnemies = new List<Enemy>();
        Collider[] colliders = Physics.OverlapSphere(origin, 3f, (int)TargetLayerMask);
        
        foreach (var col in colliders)
        {
            if (hitEnemies.Count >= pierceCount) break;
            
            Enemy enemy = col.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead && !hitEnemies.Contains(enemy))
            {
                hitEnemies.Add(enemy);
                enemy.TakeDamage(damage);
                
                // Mana Siphon kontrolü
                if (ownerTower.HasManaSiphon && enemy.IsDead)
                {
                    ownerTower.AddMana(ownerTower.ManaPerKill);
                }
            }
        }
    }

    /// <summary>
    /// Upgrade uygulandığında çağrılır.
    /// </summary>
    public override void OnTowerUpgraded(TowerUpgradeData upgrade)
    {
        base.OnTowerUpgraded(upgrade);
        
        // Gerekirse özel efektler veya davranış değişiklikleri burada yapılabilir
        // Örneğin chain lightning, slow effect vb.
    }
}
