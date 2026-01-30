using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bounce Projectile saldırısı davranışı.
/// Hedefler arasında fiziksel olarak zıplayan projectile fırlatır.
/// </summary>
public class BounceProjectileBehaviour : AttackBehaviour
{
    private BounceProjectileData _data;
    
    public override AttackData BaseData => _data;

    public void SetData(BounceProjectileData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"BounceProjectile Data hatalı! ({gameObject.name})");
            return;
        }

        // İlk hedefi bul
        Transform initialTarget = FindNearestEnemy(_data.initialRange);
        if (initialTarget == null) return;

        // Bounce projectile'ı başlat
        StartCoroutine(FireBounceProjectile(initialTarget));

        // Cooldown'u sıfırla
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Bounce projectile'ı fırlat ve hedefler arasında zıplat.
    /// </summary>
    private IEnumerator FireBounceProjectile(Transform firstTarget)
    {
        HashSet<Enemy> hitEnemies = new HashSet<Enemy>();
        Vector3 currentPosition = transform.position + _data.playerOffset;
        Transform currentTarget = firstTarget;
        float currentDamage = GetEffectiveDamage();

        for (int i = 0; i < _data.bounceCount; i++)
        {
            if (currentTarget == null) break;

            Enemy enemy = currentTarget.GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) break;

            Vector3 targetPos = currentTarget.position + _data.enemyOffset;

            // Projectile'ı spawn et ve hedefe uçur (homing destekli)
            yield return StartCoroutine(FlyProjectile(currentPosition, currentTarget));

            // Hasar uygula
            enemy.TakeDamage(currentDamage);
            hitEnemies.Add(enemy);

            // Impact VFX
            SpawnImpactVFX(currentTarget.position + _data.enemyOffset);

            // Sonraki hedefi bul
            Transform nextTarget = FindNearestUnhitEnemy(
                currentTarget.position, 
                _data.bounceRange, 
                hitEnemies
            );

            if (nextTarget == null) break;

            // Sonraki bounce için hazırlan
            currentPosition = targetPos;
            currentDamage *= _data.damageDecayPerBounce;
            currentTarget = nextTarget;
        }
    }

    /// <summary>
    /// Projectile'ı başlangıçtan hedefe uçur (Homing destekli).
    /// </summary>
    private IEnumerator FlyProjectile(Vector3 startPos, Transform targetTransform)
    {
        if (_data.projectilePrefab == null) yield break;
        if (SimpleObjectPool.Instance == null) yield break;

        // Projectile spawn
        GameObject projectile = SimpleObjectPool.Instance.SpawnFromPool(
            _data.projectilePrefab,
            startPos,
            Quaternion.identity
        );

        if (projectile == null) yield break;

        // Uçuş parametreleri
        Vector3 targetPos = targetTransform.position + _data.enemyOffset;
        Vector3 originalTargetPos = targetPos; // Arc hesabı için orijinal hedef
        float distance = Vector3.Distance(startPos, targetPos);
        float flightDuration = distance / _data.projectileSpeed;
        float elapsed = 0f;

        // Arc hareketi (Homing destekli)
        while (elapsed < flightDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / flightDuration;

            // Homing: Hedef hala yaşıyorsa pozisyonunu güncelle
            if (_data.enableHoming && targetTransform != null)
            {
                Vector3 newTargetPos = targetTransform.position + _data.enemyOffset;
                // Yumuşak geçiş (lerp) ile hedefi takip et
                targetPos = Vector3.Lerp(targetPos, newTargetPos, _data.homingStrength * Time.deltaTime * 10f);
            }

            // Lerp pozisyon (güncel hedefe)
            Vector3 flatPos = Vector3.Lerp(startPos, targetPos, t);

            // Arc yüksekliği
            float arcOffset;
            if (_data.trajectoryCurve != null && _data.trajectoryCurve.length > 0)
            {
                // AnimationCurve kullan
                arcOffset = _data.trajectoryCurve.Evaluate(t) * _data.arcHeight;
            }
            else
            {
                // Varsayılan sin eğrisi
                arcOffset = Mathf.Sin(t * Mathf.PI) * _data.arcHeight;
            }

            Vector3 currentPos = flatPos + Vector3.up * arcOffset;
            projectile.transform.position = currentPos;

            // Rotasyon (hareket yönüne bak)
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

        // Hedefe ulaştı, projectile'ı havuza geri gönder
        projectile.transform.position = targetPos;
        SimpleObjectPool.Instance.ReturnToPool(projectile);
    }

    /// <summary>
    /// Vurulan düşmanlar hariç en yakın düşmanı bul.
    /// </summary>
    private Transform FindNearestUnhitEnemy(Vector3 origin, float range, HashSet<Enemy> hitEnemies)
    {
        if (SpatialGrid.Instance == null) return null;

        List<Enemy> candidates = SpatialGrid.Instance.GetEnemiesInRadius(origin, range);

        Transform nearest = null;
        float nearestDistSqr = float.MaxValue;

        foreach (Enemy enemy in candidates)
        {
            if (enemy == null || enemy.IsDead) continue;
            if (hitEnemies.Contains(enemy)) continue;

            float distSqr = (enemy.transform.position - origin).sqrMagnitude;
            if (distSqr < nearestDistSqr)
            {
                nearestDistSqr = distSqr;
                nearest = enemy.transform;
            }
        }

        return nearest;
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

        // İlk hedef menzilini göster
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, _data.initialRange);

        // Bounce mesafesini göster
        Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _data.bounceRange);
    }

    #endregion
}
