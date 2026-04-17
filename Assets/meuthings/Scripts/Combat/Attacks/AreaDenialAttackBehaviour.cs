using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ultra-optimized Area Denial attack behaviour.
/// 2000+ düşman için tasarlandı: SpatialGrid + Object Pooling + Throttled ticks.
/// </summary>
public class AreaDenialAttackBehaviour : AttackBehaviour
{
    private AreaDenialAttackData _data;
    private List<DangerPatch> _activePatches = new List<DangerPatch>();

    public override AttackData BaseData => _data;

    public void SetData(AreaDenialAttackData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null) return;

        // Pattern'e göre spawn
        switch (_data.spawnPattern)
        {
            case AreaDenialAttackData.SpawnPattern.Random:
                // Random: Tek patch spawn et, cooldown'da tekrar
                if (_activePatches.Count >= _data.maxActivePatchCount)
                {
                    RemoveOldestPatch();
                }
                SpawnPatch();
                break;

            case AreaDenialAttackData.SpawnPattern.Circle:
            case AreaDenialAttackData.SpawnPattern.Line:
                // Circle/Line: Tüm patch'leri tek seferde spawn et
                ClearAllPatches(); // Eski pattern'i temizle
                SpawnPatternBurst();
                break;
        }

        // Cooldown
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Circle veya Line pattern için tüm patch'leri spawn et.
    /// Line için delay'li, Circle için instant.
    /// </summary>
    private void SpawnPatternBurst()
    {
        if (_data.spawnPattern == AreaDenialAttackData.SpawnPattern.Line)
        {
            // Line: Delay'li spawn (görsel efekt)
            StartCoroutine(SpawnLineWithDelay());
        }
        else
        {
            // Circle: Instant spawn
            int patchCount = _data.maxActivePatchCount;
            Vector3 playerPos = transform.position;

            for (int i = 0; i < patchCount; i++)
            {
                Vector3 spawnPos = GetBurstSpawnPosition(i, patchCount, playerPos);
                SpawnPatchAt(spawnPos);
            }
        }
    }

    /// <summary>
    /// Line pattern için delay'li spawn (görsel efekt).
    /// </summary>
    private System.Collections.IEnumerator SpawnLineWithDelay()
    {
        int patchCount = _data.maxActivePatchCount;
        Vector3 playerPos = transform.position;

        for (int i = 0; i < patchCount; i++)
        {
            Vector3 spawnPos = GetBurstSpawnPosition(i, patchCount, playerPos);
            SpawnPatchAt(spawnPos);

            // Patch'ler arası delay (ScriptableObject'ten)
            if (i < patchCount - 1 && _data.lineSpawnDelay > 0)
            {
                yield return new WaitForSeconds(_data.lineSpawnDelay);
            }
        }
    }

    /// <summary>
    /// Burst spawn için pozisyon hesapla.
    /// </summary>
    private Vector3 GetBurstSpawnPosition(int index, int totalCount, Vector3 center)
    {
        switch (_data.spawnPattern)
        {
            case AreaDenialAttackData.SpawnPattern.Circle:
                // Daire üzerinde eşit aralıklı
                float angle = (index * 360f / totalCount) * Mathf.Deg2Rad;
                float x = Mathf.Cos(angle) * _data.circleRadius;
                float z = Mathf.Sin(angle) * _data.circleRadius;
                return center + new Vector3(x, 0, z);

            case AreaDenialAttackData.SpawnPattern.Line:
                // Player'ın baktığı yönde çizgi (ScriptableObject ayarları)
                Vector3 forward = transform.forward;
                float startOffset = _data.lineStartOffset;
                float distance = startOffset + (index * _data.patchRadius * _data.lineSpacing);
                return center + forward * distance;

            default:
                return center;
        }
    }

    /// <summary>
    /// Tüm aktif patch'leri temizle.
    /// </summary>
    private void ClearAllPatches()
    {
        foreach (var patch in _activePatches)
        {
            RemovePatch(patch);
        }
        _activePatches.Clear();
    }

    /// <summary>
    /// Random pattern için tek patch spawn et.
    /// </summary>
    private void SpawnPatch()
    {
        Vector3 spawnPos = GetRandomSpawnPosition();
        SpawnPatchAt(spawnPos);
    }

    /// <summary>
    /// Belirli pozisyonda patch spawn et (hem Random hem Burst için).
    /// </summary>
    private void SpawnPatchAt(Vector3 spawnPos)
    {
        // Visual spawn et (pool'dan)
        GameObject visual = null;
        if (_data.patchVisualPrefab != null && SimpleObjectPool.Instance != null)
        {
            visual = SimpleObjectPool.Instance.SpawnFromPool(_data.patchVisualPrefab, spawnPos, Quaternion.identity);
            visual.transform.localScale = _data.patchVFXScale; // VFX scale'i Data'dan al
        }

        // Spawn efekti (opsiyonel)
        if (_data.spawnEffectPrefab != null && SimpleObjectPool.Instance != null)
        {
            GameObject spawnFx = SimpleObjectPool.Instance.SpawnFromPool(_data.spawnEffectPrefab, spawnPos, Quaternion.identity);
            spawnFx.transform.localScale = _data.spawnVFXScale; // VFX scale'i Data'dan al
            // Auto-return after 2 seconds
            StartCoroutine(ReturnToPoolAfterDelay(spawnFx, 2f));
        }

        // DangerPatch oluştur
        DangerPatch patch = new DangerPatch
        {
            position = spawnPos,
            radius = _data.patchRadius,
            damagePerTick = GetEffectiveDamage() * _data.damagePerTick / _data.baseDamage, // Upgrade multiplier dahil
            tickRate = _data.damageTickRate,
            duration = _data.patchDuration,
            visualObject = visual,
            nextTickTime = Time.time + _data.damageTickRate,
            endTime = Time.time + _data.patchDuration
        };

        _activePatches.Add(patch);
    }

    /// <summary>
    /// Random spawn pozisyonu.
    /// </summary>
    private Vector3 GetRandomSpawnPosition()
    {
        Vector3 playerPos = transform.position;
        Vector2 randomCircle = Random.insideUnitCircle * _data.spawnRadius;
        return playerPos + new Vector3(randomCircle.x, 0, randomCircle.y);
    }

    private void RemoveOldestPatch()
    {
        if (_activePatches.Count == 0) return;

        DangerPatch oldest = _activePatches[0];
        RemovePatch(oldest);
        _activePatches.RemoveAt(0);
    }

    private void RemovePatch(DangerPatch patch)
    {
        if (patch.visualObject != null && SimpleObjectPool.Instance != null)
        {
            patch.visualObject.transform.localScale = Vector3.one; // Scale sıfırla
            SimpleObjectPool.Instance.ReturnToPool(patch.visualObject);
        }
    }

    public override void Tick()
    {
        base.Tick(); // Cooldown management

        // Patch'leri güncelle (backwards iteration for safe removal)
        for (int i = _activePatches.Count - 1; i >= 0; i--)
        {
            DangerPatch patch = _activePatches[i];

            // Süre doldu mu?
            if (Time.time >= patch.endTime)
            {
                RemovePatch(patch);
                _activePatches.RemoveAt(i);
                continue;
            }

            // Hasar tick zamanı mı?
            if (Time.time >= patch.nextTickTime)
            {
                ApplyPatchDamage(patch);
                patch.nextTickTime = Time.time + patch.tickRate;
            }
        }
    }

    /// <summary>
    /// ULTRA-OPTIMIZED: SpatialGrid kullanarak patch içindeki düşmanlara hasar ver.
    /// Collider gerektirmez - O(1) spatial query.
    /// </summary>
    // GPU proxy sorgu sonuclari (GC-friendly)
    private List<EnemyProxy> _gpuProxyResults = new List<EnemyProxy>(64);

    private void ApplyPatchDamage(DangerPatch patch)
    {
        // CPU düşmanları (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(patch.position, patch.radius);
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    Enemy enemy = enemies[i];
                    if (enemy != null && !enemy.IsDead)
                    {
                        enemy.TakeDamage(patch.damagePerTick);
                    }
                }
            }
        }

        // GPU düşmanları
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyResults.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(patch.position, patch.radius, _gpuProxyResults);
            for (int i = 0; i < _gpuProxyResults.Count; i++)
            {
                var proxy = _gpuProxyResults[i];
                if (proxy != null && !proxy.isDead)
                {
                    proxy.TakeDamage(patch.damagePerTick);
                }
            }
        }
    }

    private System.Collections.IEnumerator ReturnToPoolAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null && SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(obj);
        }
    }

    /// <summary>
    /// Danger Patch data structure (value type for performance).
    /// </summary>
    private class DangerPatch
    {
        public Vector3 position;
        public float radius;
        public float damagePerTick;
        public float tickRate;
        public float duration;
        public GameObject visualObject;
        public float nextTickTime;
        public float endTime;
    }

    /*#region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Pattern'e göre önizleme
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);

        switch (_data.spawnPattern)
        {
            case AreaDenialAttackData.SpawnPattern.Random:
                // Spawn alanını göster
                Gizmos.DrawWireSphere(transform.position, _data.spawnRadius);
                break;

            case AreaDenialAttackData.SpawnPattern.Circle:
                // Circle pattern'i önizle
                for (int i = 0; i < _data.maxActivePatchCount; i++)
                {
                    float angle = (i * 360f / _data.maxActivePatchCount) * Mathf.Deg2Rad;
                    float x = Mathf.Cos(angle) * _data.circleRadius;
                    float z = Mathf.Sin(angle) * _data.circleRadius;
                    Vector3 patchPos = transform.position + new Vector3(x, 0, z);
                    Gizmos.DrawWireSphere(patchPos, _data.patchRadius);
                }
                break;

            case AreaDenialAttackData.SpawnPattern.Line:
                // Line pattern'i önizle (ScriptableObject ayarları)
                for (int i = 0; i < _data.maxActivePatchCount; i++)
                {
                    float startOffset = _data.lineStartOffset;
                    float distance = startOffset + (i * _data.patchRadius * _data.lineSpacing);
                    Vector3 patchPos = transform.position + transform.forward * distance;
                    Gizmos.DrawWireSphere(patchPos, _data.patchRadius);
                }
                break;
        }

        // Aktif patch'leri göster (runtime)
        if (Application.isPlaying)
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
            foreach (var patch in _activePatches)
            {
                Gizmos.DrawSphere(patch.position, patch.radius);
            }
        }
    }

    #endregion*/
} 