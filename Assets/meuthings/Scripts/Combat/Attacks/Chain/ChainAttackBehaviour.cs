using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zincir saldırısı davranışı.
/// Düşmanlar arasında zincir şeklinde hasar yayarak saldırır.
/// </summary>
public class ChainAttackBehaviour : AttackBehaviour
{
    private ChainAttackData _data;
    
    public override AttackData BaseData => _data;

    public void SetData(ChainAttackData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"Chain Data hatalı! ({gameObject.name})");
            return;
        }

        // İlk hedefi bul
        Transform initialTarget = FindNearestEnemy(_data.initialRange);
        if (initialTarget == null) return;

        // Zincir saldırısını başlat
        StartCoroutine(ExecuteChain(initialTarget));

        // Cooldown'u sıfırla
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Zincir saldırısını yürüt - hedefler arasında zıplayarak hasar ver.
    /// </summary>
    private IEnumerator ExecuteChain(Transform firstTarget)
    {
        HashSet<Enemy> hitEnemies = new HashSet<Enemy>();
        Transform previousTransform = transform; // Player transform (ilk zincir için)
        Transform currentTarget = firstTarget;
        float currentDamage = GetEffectiveDamage();

        for (int i = 0; i < _data.chainCount; i++)
        {
            if (currentTarget == null) break;

            Enemy enemy = currentTarget.GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) break;

            // Hasar uygula
            enemy.TakeDamage(currentDamage);
            hitEnemies.Add(enemy);

            // Zincir VFX'i oluştur
            // i=0: Player→Düşman (player'a parent)
            // i>0: Düşman→Düşman (önceki düşmana parent)
            SpawnChainVFX(previousTransform, currentTarget, i == 0);

            // Sonraki hedefi bul
            Transform nextTarget = FindNearestUnhitEnemy(
                currentTarget.position, 
                _data.chainRange, 
                hitEnemies
            );

            // Sonraki zincir için hazırlan
            previousTransform = currentTarget;
            
            if (nextTarget == null) break;

            // Hasarı azalt
            currentDamage *= _data.damageDecayPerChain;

            // Görsel gecikme
            if (_data.chainDelay > 0)
            {
                yield return new WaitForSeconds(_data.chainDelay);
            }

            currentTarget = nextTarget;
        }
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
    /// Zincir VFX'i oluştur.
    /// İlk zincir (player→düşman) player'a bağlanır.
    /// Sonraki zincirler (düşman→düşman) kaynak düşmana bağlanır.
    /// </summary>
    /// <param name="sourceTransform">VFX'in başladığı transform (player veya düşman)</param>
    /// <param name="targetTransform">VFX'in hedeflediği transform (düşman)</param>
    /// <param name="isFirstChain">İlk zincir mi? (player'dan başlıyorsa true)</param>
    private void SpawnChainVFX(Transform sourceTransform, Transform targetTransform, bool isFirstChain)
    {
        if (_data.chainVFXPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;
        if (sourceTransform == null || targetTransform == null) return;

        // Ofset hesapla - ilk zincir player ofseti, sonrakiler düşman ofseti
        Vector3 sourceOffset = isFirstChain ? _data.playerVFXOffset : _data.enemyVFXOffset;
        Vector3 startPos = sourceTransform.position + sourceOffset;
        Vector3 endPos = targetTransform.position + _data.enemyVFXOffset;

        // VFX'i START pozisyonunda spawn et
        GameObject vfx = SimpleObjectPool.Instance.SpawnFromPool(
            _data.chainVFXPrefab,
            startPos,
            Quaternion.identity
        );

        if (vfx != null)
        {
            // Parent ayarla:
            // - İlk zincir (player→düşman): Player'a bağla
            // - Sonraki zincirler (düşman→düşman): Kaynak düşmana bağla
            if (isFirstChain)
            {
                vfx.transform.SetParent(transform); // Player (this = AttackBehaviour on player)
                vfx.transform.localPosition = _data.playerVFXOffset; // Player ofseti
            }
            else
            {
                vfx.transform.SetParent(sourceTransform); // Önceki düşman
                vfx.transform.localPosition = _data.enemyVFXOffset; // Düşman ofseti
            }

            // Sadece Y ekseninde döndür (X rotasyonu = 0)
            Vector3 direction = endPos - startPos;
            direction.y = 0; // Y farkını sıfırla -> yatay düzlemde bak
            if (direction != Vector3.zero)
            {
                vfx.transform.rotation = Quaternion.LookRotation(direction.normalized);
            }

            // VFX'i havuza geri gönder
            StartCoroutine(ReturnVFXToPool(vfx, _data.vfxDuration));
        }
    }

    private IEnumerator ReturnVFXToPool(GameObject vfx, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (vfx != null && SimpleObjectPool.Instance != null)
        {
            vfx.transform.localScale = Vector3.one; // Scale sıfırla
            SimpleObjectPool.Instance.ReturnToPool(vfx);
        }
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // İlk hedef menzilini göster
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _data.initialRange);

        // Zincir mesafesini göster (daha küçük, noktalı)
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _data.chainRange);
    }

    #endregion
}
