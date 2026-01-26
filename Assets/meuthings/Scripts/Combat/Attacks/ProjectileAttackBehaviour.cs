using System.Collections;
using UnityEngine;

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
        if (_data == null) return;

        // Hedef bul
        Transform target = FindNearestEnemy(_data.baseRange);
        if (target == null) return;

        // Saldırıyı başlat
        StartCoroutine(PerformAttack(target));
        
        // Cooldown'u sıfırla
        currentCooldown = _data.baseCooldown;
    }

    private IEnumerator PerformAttack(Transform target)
    {
        for (int i = 0; i < _data.projectileCount; i++)
        {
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
        Vector3 startPos = transform.position + Vector3.up * 1.5f; // Karakterin ortasından/üstünden çıksın
        Vector3 targetPos = target.position + Vector3.up * 0.5f; // Düşmanın ortasına

        float distance = Vector3.Distance(startPos, targetPos);
        float speed = _data.projectileSpeed;
        float travelTime = distance / speed;

        // 1. Görsel Mermiyi Fırlat (Pool'dan)
        if (_data.visualPrefab != null)
        {
            if (SimpleObjectPool.Instance != null)
            {
                GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);
                
                // Görsel script ekle veya varsa ayarla (Sadece görsel hareket için)
                // Basit bir MoveTo scripti ekleyelim.
                DummyProjectile dummy = visual.GetComponent<DummyProjectile>();
                if (dummy == null) dummy = visual.AddComponent<DummyProjectile>();
                
                dummy.Initialize(targetPos, speed, travelTime);
            }
            else
            {
                Debug.LogWarning("SimpleObjectPool eksik! Görsel mermi fırlatılamadı.");
            }
        }

        // 2. Hasarı Gecikmeli Ver
        StartCoroutine(ApplyDamageAfterDelay(target.GetComponent<Enemy>(), travelTime));
    }

    private IEnumerator ApplyDamageAfterDelay(Enemy enemy, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (enemy != null && !enemy.IsDead)
        {
            enemy.TakeDamage(_data.baseDamage);
        }
    }
}
    

