using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spread/Shotgun saldırı davranışı.
/// Mermiler yolda karşılaştıkları ilk düşmana vurur - gerçek shotgun mantığı.
/// SpatialGrid kullanarak yüksek performans sağlar.
/// </summary>
public class SpreadAttackBehaviour : AttackBehaviour
{
    private SpreadAttackData _data;

    // Aktif mermileri takip et (performans için)
    private List<SpreadProjectile> _activeProjectiles = new List<SpreadProjectile>();

    // Throttled update için
    private const float PROJECTILE_UPDATE_INTERVAL = 0.02f; // 50 FPS update rate

    public override AttackData BaseData => _data;

    public void SetData(SpreadAttackData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"SpreadAttackData hatalı! ({gameObject.name})");
            return;
        }

        // Hedef bul (upgrade range bonus dahil) — GPU + CPU destekli
        float effectiveRange = GetEffectiveRange();
        Transform target = FindNearestEnemy(effectiveRange);

        Vector3 baseDirection;
        if (target != null)
        {
            baseDirection = (target.position - transform.position).normalized;
        }
        else if (_lastFoundProxy != null && !_lastFoundProxy.isDead)
        {
            // GPU dusman — proxy pozisyonundan yon hesapla
            baseDirection = (_lastFoundProxy.position - transform.position).normalized;
        }
        else
        {
            return; // Hedef yok
        }

        baseDirection.y = 0;
        baseDirection.Normalize();

        // Spread saldırısını başlat
        FireSpreadPattern(baseDirection);

        // Cooldown'u sıfırla
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Spread pattern'e gore tum mermileri atesler.
    /// Direction bazli — Transform gerektirmez, GPU dusmanlar icin de calisir.
    /// </summary>
    private void FireSpreadPattern(Vector3 baseDirection)
    {
        Vector3 startPos = transform.position + Vector3.up * 1.2f;

        int count = _data.projectileCount + GetGlobalProjectileBonus();
        float totalAngle = _data.spreadAngle;
        float effectiveDamage = GetEffectiveDamage();

        for (int i = 0; i < count; i++)
        {
            float angle = CalculateProjectileAngle(i, count, totalAngle);

            // Yönü hesapla
            Vector3 direction = Quaternion.Euler(0, angle, 0) * baseDirection;

            // Mermiyi oluştur ve ateşle
            SpawnProjectile(startPos, direction, effectiveDamage);
        }
    }

    /// <summary>
    /// Pattern tipine göre mermi açısını hesaplar.
    /// </summary>
    private float CalculateProjectileAngle(int index, int totalCount, float totalAngle)
    {
        float angle;

        switch (_data.spreadPattern)
        {
            case SpreadPatternType.Fan:
                // Fan: Eşit açı dağılımı
                float angleStep = totalCount > 1 ? totalAngle / (totalCount - 1) : 0f;
                float startAngle = -totalAngle / 2f;
                angle = startAngle + (angleStep * index);
                break;

            case SpreadPatternType.Shotgun:
                // Shotgun: Rastgele koni yayılımı
                angle = Random.Range(-totalAngle / 2f, totalAngle / 2f);
                break;

            case SpreadPatternType.Burst:
                // Burst: Hepsi aynı yönde, çok hafif random
                angle = Random.Range(-5f, 5f);
                break;

            default:
                angle = 0f;
                break;
        }

        // Opsiyonel rastgele varyans
        if (_data.randomizeAngles)
        {
            angle += Random.Range(-_data.randomVariance, _data.randomVariance);
        }

        return angle;
    }

    /// <summary>
    /// Tek bir mermi spawn eder ve hareket ettirmeye başlar.
    /// </summary>
    private void SpawnProjectile(Vector3 startPos, Vector3 direction, float damage)
    {
        GameObject visual = null;

        // Visual prefab varsa pool'dan al
        if (_data.projectilePrefab != null && SimpleObjectPool.Instance != null)
        {
            visual = SimpleObjectPool.Instance.SpawnFromPool(_data.projectilePrefab, startPos, Quaternion.LookRotation(direction));
            visual.transform.localScale = _data.projectileVFXScale; // VFX scale'i Data'dan al
        }

        // Projectile data oluştur
        SpreadProjectile projectile = new SpreadProjectile
        {
            position = startPos,
            direction = direction,
            speed = _data.projectileSpeed,
            damage = damage,
            radius = _data.projectileRadius,
            lifetime = _data.projectileLifetime,
            spawnTime = Time.time,
            visualObject = visual,
            maxRange = GetEffectiveRange(),
            startPosition = startPos,
            isActive = true
        };

        _activeProjectiles.Add(projectile);
    }

    /// <summary>
    /// Mermileri günceller - SpatialGrid ile çarpışma kontrolü.
    /// </summary>
    private void Update()
    {
        if (_activeProjectiles.Count == 0) return;

        float deltaTime = Time.deltaTime;

        // Ters döngü - silme işlemi için güvenli
        for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
        {
            SpreadProjectile proj = _activeProjectiles[i];
            if (!proj.isActive) continue;

            // Ömür kontrolü
            if (Time.time - proj.spawnTime > proj.lifetime)
            {
                DestroyProjectile(proj, i);
                continue;
            }

            // Menzil kontrolü
            float distanceTraveledSqr = (proj.position - proj.startPosition).sqrMagnitude;
            if (distanceTraveledSqr > proj.maxRange * proj.maxRange)
            {
                DestroyProjectile(proj, i);
                continue;
            }

            // Pozisyon güncelle
            Vector3 newPosition = proj.position + proj.direction * proj.speed * deltaTime;
            proj.position = newPosition;

            // Visual güncelle
            if (proj.visualObject != null)
            {
                proj.visualObject.transform.position = newPosition;
            }

            // Çarpışma kontrolü — CPU + GPU düşman destekli
            Enemy hitEnemy = CheckCollision(proj);
            if (hitEnemy != null)
            {
                OnProjectileHit(proj, hitEnemy, null, i);
            }
            else
            {
                EnemyProxy hitProxy = CheckCollisionGPU(proj);
                if (hitProxy != null)
                {
                    OnProjectileHit(proj, null, hitProxy, i);
                }
            }
        }
    }

    /// <summary>
    /// SpatialGrid kullanarak çarpışma kontrolü yapar.
    /// Physics.OverlapSphere kullanmıyoruz - performans için!
    /// </summary>
    private Enemy CheckCollision(SpreadProjectile proj)
    {
        if (SpatialGrid.Instance == null) return null;

        // SpatialGrid ile yakındaki düşmanları al
        var enemies = SpatialGrid.Instance.GetEnemiesInRadius(proj.position, proj.radius + 0.5f);

        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            // Mesafe kontrolü
            float distSqr = (enemy.transform.position - proj.position).sqrMagnitude;
            float hitRadius = proj.radius + 0.5f; // Enemy radius assumption

            if (distSqr <= hitRadius * hitRadius)
            {
                return enemy;
            }
        }

        return null;
    }

    /// <summary>
    /// GPU düşman çarpışma kontrolü.
    /// </summary>
    private EnemyProxy CheckCollisionGPU(SpreadProjectile proj)
    {
        if (EnemyGPUManager.Instance == null || EnemyGPUManager.Instance.ActiveCount <= 0) return null;

        _gpuProxyResults.Clear();
        EnemyGPUManager.Instance.GetEnemiesInRadius(proj.position, proj.radius, _gpuProxyResults);

        for (int i = 0; i < _gpuProxyResults.Count; i++)
        {
            var proxy = _gpuProxyResults[i];
            if (proxy == null || proxy.isDead) continue;

            float distSqr = (proxy.position - proj.position).sqrMagnitude;
            float totalRadius = proj.radius + proxy.hitRadius;
            if (distSqr <= totalRadius * totalRadius)
            {
                return proxy;
            }
        }
        return null;
    }

    private System.Collections.Generic.List<EnemyProxy> _gpuProxyResults = new System.Collections.Generic.List<EnemyProxy>(64);

    /// <summary>
    /// Mermi bir düşmana çarptığında — CPU Enemy veya GPU EnemyProxy.
    /// </summary>
    private void OnProjectileHit(SpreadProjectile proj, Enemy enemy, EnemyProxy proxy, int index)
    {
        // Hasar ver
        if (enemy != null)
            enemy.TakeDamage(proj.damage);
        else if (proxy != null)
            proxy.TakeDamage(proj.damage);

        // Impact VFX
        if (_data.impactVFXPrefab != null && SimpleObjectPool.Instance != null)
        {
            GameObject vfx = SimpleObjectPool.Instance.SpawnFromPool(
                _data.impactVFXPrefab, proj.position, Quaternion.identity);
            vfx.transform.localScale = _data.impactVFXScale; // VFX scale'i Data'dan al

            StartCoroutine(ReturnToPoolAfterDelay(vfx, _data.impactVFXDuration));
        }

        // Mermiyi yok et
        DestroyProjectile(proj, index);
    }

    /// <summary>
    /// Mermiyi yok eder ve listeden çıkarır.
    /// </summary>
    private void DestroyProjectile(SpreadProjectile proj, int index)
    {
        proj.isActive = false;

        // Visual'ı pool'a geri ver
        if (proj.visualObject != null && SimpleObjectPool.Instance != null)
        {
            proj.visualObject.transform.localScale = Vector3.one; // Scale sıfırla
            SimpleObjectPool.Instance.ReturnToPool(proj.visualObject);
            proj.visualObject = null;
        }

        _activeProjectiles.RemoveAt(index);
    }

    private IEnumerator ReturnToPoolAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null && SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(obj);
        }
    }

    /// <summary>
    /// Global projectile bonus'u al.
    /// </summary>
    private int GetGlobalProjectileBonus()
    {
        if (PlayerAttackManager.Instance != null)
        {
            return PlayerAttackManager.Instance.GlobalProjectileBonus;
        }
        return 0;
    }

    private void OnDisable()
    {
        // Tüm aktif mermileri temizle
        for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
        {
            DestroyProjectile(_activeProjectiles[i], i);
        }
    }

    /// <summary>
    /// Mermi veri yapısı - class olarak (referans semantiği için).
    /// </summary>
    private class SpreadProjectile
    {
        public Vector3 position;
        public Vector3 direction;
        public Vector3 startPosition;
        public float speed;
        public float damage;
        public float radius;
        public float lifetime;
        public float spawnTime;
        public float maxRange;
        public GameObject visualObject;
        public bool isActive;
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Spread açısını ve menzilini göster
        Gizmos.color = Color.green;

        Vector3 forward = transform.forward;
        float halfAngle = _data.spreadAngle / 2f;
        float range = _data.baseRange;

        // Sol kenar
        Vector3 left = Quaternion.Euler(0, -halfAngle, 0) * forward;
        Gizmos.DrawLine(transform.position, transform.position + left * range);

        // Sağ kenar
        Vector3 right = Quaternion.Euler(0, halfAngle, 0) * forward;
        Gizmos.DrawLine(transform.position, transform.position + right * range);

        // Orta çizgi
        Gizmos.DrawLine(transform.position, transform.position + forward * range);

        // Arc (yay) çiz
        int segments = 20;
        float angleStep = _data.spreadAngle / segments;
        Vector3 prevPoint = transform.position + left * range;

        for (int i = 1; i <= segments; i++)
        {
            float currentAngle = -halfAngle + (angleStep * i);
            Vector3 dir = Quaternion.Euler(0, currentAngle, 0) * forward;
            Vector3 point = transform.position + dir * range;
            Gizmos.DrawLine(prevPoint, point);
            prevPoint = point;
        }
    }

    #endregion
}
