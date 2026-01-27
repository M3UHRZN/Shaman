using System.Collections;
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

        Transform target = FindNearestEnemy(_data.baseRange);
        if (target != null)
        {
            // Tek seferlik veya seri atış başlat
            StartCoroutine(PerformAttackRoutine(target));
            currentCooldown = _data.baseCooldown;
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

    private void FireProjectile(Transform target)
    {
        // Kuleye dönme eylemi (Basit)
        Vector3 dir = (target.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        // Fire point (yoksa transform)
        Vector3 startPos = transform.position + Vector3.up * 1.5f; 
        Vector3 targetPos = target.position + Vector3.up * 0.5f;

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

            // Callback (Mermi çarpınca)
            System.Action onImpact = () => 
            {
                if (target != null)
                {
                    Enemy enemy = target.GetComponent<Enemy>();
                    if (enemy != null && !enemy.IsDead)
                    {
                        enemy.TakeDamage(_data.baseDamage);
                    }
                }
            };

            arcController.Fire(startPos, targetPos, config, onImpact);
        }
        else
        {
            Debug.LogError($"Tower Projectile prefabında 'ArcProjectileController' eksik: {visual.name}");
            SimpleObjectPool.Instance.ReturnToPool(visual);
        }
    }
}
