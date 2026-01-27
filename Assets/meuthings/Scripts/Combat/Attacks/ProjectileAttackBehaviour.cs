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

        // Hedef bul
        Transform target = FindNearestEnemy(_data.baseRange);
        if (target == null) return;

        // Saldırıyı başlat (Coroutine ile çoklu mermi yönetimi)
        StartCoroutine(PerformAttack(target));
        
        // Cooldown'u sıfırla
        currentCooldown = _data.baseCooldown;
    }

    private IEnumerator PerformAttack(Transform target)
    {
        for (int i = 0; i < _data.projectileCount; i++)
        {
            // Hedef ölmüş veya yok olmuş olabilir, kontrol et
            if (target == null) break;

            FireProjectile(target);

            // Çoklu atış arası bekleme
            if (_data.projectileCount > 1)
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
                    enemy.TakeDamage(_data.baseDamage);
                    // İleride burada patlama efekti de oluşturabiliriz
                }
            }
        };

        // 4. Mermiyi Ateşle (Hız, Yörünge ve Callback Config'den yönetilir)
        arcController.Fire(startPos, targetPos, _data, onImpact);
    }
}
