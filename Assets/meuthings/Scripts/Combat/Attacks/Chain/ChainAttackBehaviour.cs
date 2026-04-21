using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zincir saldırısı davranışı.
/// Düşmanlar arasında zincir şeklinde hasar yayarak saldırır.
/// CPU (Enemy) ve GPU (EnemyProxy) düşmanları destekler.
/// </summary>
public class ChainAttackBehaviour : AttackBehaviour
{
    private ChainAttackData _data;
    private float _localChainDamagePercent = -1f; // -1 = data default'u kullan

    public override AttackData BaseData => _data;

    // GPU proxy gecici listesi (GC-friendly)
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(64);

    // Birlesik hedef struct'i — CPU ve GPU dusmanlar icin
    private struct ChainTarget
    {
        public Vector3 position;
        public Enemy enemy;          // null ise GPU dusman
        public EnemyProxy proxy;     // null ise CPU dusman
        public int id;               // CPU: instanceID, GPU: -(gpuIndex+1)

        public bool IsValid => (enemy != null && !enemy.IsDead) || (proxy != null && !proxy.isDead);
        public bool IsGPU => proxy != null;
    }

    public void SetData(ChainAttackData data)
    {
        _data = data;
        Initialize(data);
    }

    public override void OnGlobalUpgradeApplied(PlayerAttackUpgradeData upgrade)
    {
        base.OnGlobalUpgradeApplied(upgrade);
        if (upgrade == null || BaseData == null) return;
        if (upgrade.targetAttackName != BaseData.attackName) return;
        if (upgrade.chainDamagePercent > 0f)
            _localChainDamagePercent = upgrade.chainDamagePercent;
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"Chain Data hatali! ({gameObject.name})");
            return;
        }

        // Ilk hedefi bul (CPU + GPU)
        ChainTarget? firstTarget = FindFirstTarget(_data.initialRange);
        if (!firstTarget.HasValue) return;

        StartCoroutine(ExecuteChain(firstTarget.Value));
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Ilk hedefi bul — hem CPU hem GPU dusmanlardan en yakini.
    /// </summary>
    private ChainTarget? FindFirstTarget(float range)
    {
        ChainTarget? best = null;
        float bestDistSqr = range * range;

        // CPU dusmanlar
        if (SpatialGrid.Instance != null)
        {
            Enemy cpuEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range);
            if (cpuEnemy != null && !cpuEnemy.IsDead)
            {
                float distSqr = (cpuEnemy.transform.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = new ChainTarget
                    {
                        position = cpuEnemy.transform.position,
                        enemy = cpuEnemy,
                        proxy = null,
                        id = cpuEnemy.GetInstanceID()
                    };
                }
            }
        }

        // GPU dusmanlar
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            EnemyProxy gpuProxy = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
            if (gpuProxy != null && !gpuProxy.isDead)
            {
                float distSqr = (gpuProxy.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    best = new ChainTarget
                    {
                        position = gpuProxy.position,
                        enemy = null,
                        proxy = gpuProxy,
                        id = -(gpuProxy.gpuIndex + 1)
                    };
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Zincir saldırısını yürüt — CPU ve GPU hedefler arası zıplar.
    /// </summary>
    private IEnumerator ExecuteChain(ChainTarget firstTarget)
    {
        HashSet<int> hitIds = new HashSet<int>();
        Vector3 previousPosition = transform.position;
        ChainTarget current = firstTarget;
        float currentDamage = GetEffectiveDamage();

        for (int i = 0; i < _data.chainCount; i++)
        {
            if (!current.IsValid) break;

            // Guncellenmis pozisyon al (hareket eden dusmanlar icin)
            Vector3 currentPos = current.IsGPU ? current.proxy.position : current.enemy.transform.position;

            // Hasar uygula
            if (current.IsGPU)
                current.proxy.TakeDamage(currentDamage);
            else
                current.enemy.TakeDamage(currentDamage);

            hitIds.Add(current.id);

            // Zincir VFX olustur (pozisyon bazli — Transform gerektirmez)
            SpawnChainVFX(previousPosition, currentPos, i == 0);

            // Sonraki hedefi bul (CPU + GPU, vurulanlar haric)
            ChainTarget? next = FindNearestUnhitTarget(currentPos, _data.chainRange, hitIds);
            if (!next.HasValue) break;

            previousPosition = currentPos;
            float decay = _localChainDamagePercent > 0f ? _localChainDamagePercent : _data.damageDecayPerChain;
            currentDamage *= decay;

            if (_data.chainDelay > 0)
            {
                yield return new WaitForSeconds(_data.chainDelay);
            }

            current = next.Value;
        }
    }

    /// <summary>
    /// Vurulan dusmanlar haric en yakin hedefi bul (CPU + GPU).
    /// </summary>
    private ChainTarget? FindNearestUnhitTarget(Vector3 origin, float range, HashSet<int> hitIds)
    {
        ChainTarget? best = null;
        float bestDistSqr = range * range;

        // CPU dusmanlar
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> candidates = SpatialGrid.Instance.GetEnemiesInRadius(origin, range);
            for (int i = 0; i < candidates.Count; i++)
            {
                Enemy enemy = candidates[i];
                if (enemy == null || enemy.IsDead) continue;
                int id = enemy.GetInstanceID();
                if (hitIds.Contains(id)) continue;

                float distSqr = (enemy.transform.position - origin).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = new ChainTarget
                    {
                        position = enemy.transform.position,
                        enemy = enemy,
                        proxy = null,
                        id = id
                    };
                }
            }
        }

        // GPU dusmanlar
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(origin, range, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                var proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                int id = -(proxy.gpuIndex + 1);
                if (hitIds.Contains(id)) continue;

                float distSqr = (proxy.position - origin).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = new ChainTarget
                    {
                        position = proxy.position,
                        enemy = null,
                        proxy = proxy,
                        id = id
                    };
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Zincir VFX olustur — pozisyon bazli (Transform gerektirmez).
    /// Ilk zincir player'a baglanir, sonrakiler sabit pozisyonda spawn olur.
    /// </summary>
    private void SpawnChainVFX(Vector3 sourcePos, Vector3 targetPos, bool isFirstChain)
    {
        if (_data.chainVFXPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        Vector3 sourceOffset = isFirstChain ? _data.playerVFXOffset : _data.enemyVFXOffset;
        Vector3 startPos = sourcePos + sourceOffset;
        Vector3 endPos = targetPos + _data.enemyVFXOffset;

        GameObject vfx = SimpleObjectPool.Instance.SpawnFromPool(
            _data.chainVFXPrefab,
            startPos,
            Quaternion.identity
        );

        if (vfx != null)
        {
            // Ilk zincir player'a bagla (hareket etsin), sonrakiler serbest
            if (isFirstChain)
            {
                vfx.transform.SetParent(transform);
                vfx.transform.localPosition = _data.playerVFXOffset;
            }

            // Hedefe dogru bak (sadece XZ duzlemi)
            Vector3 direction = endPos - startPos;
            direction.y = 0;
            if (direction != Vector3.zero)
            {
                vfx.transform.rotation = Quaternion.LookRotation(direction.normalized);
            }

            StartCoroutine(ReturnVFXToPool(vfx, _data.vfxDuration));
        }
    }

    private IEnumerator ReturnVFXToPool(GameObject vfx, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (vfx != null && SimpleObjectPool.Instance != null)
        {
            vfx.transform.SetParent(null);
            vfx.transform.localScale = Vector3.one;
            SimpleObjectPool.Instance.ReturnToPool(vfx);
        }
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _data.initialRange);

        Gizmos.color = new Color(1f, 0.8f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _data.chainRange);
    }

    #endregion
}
