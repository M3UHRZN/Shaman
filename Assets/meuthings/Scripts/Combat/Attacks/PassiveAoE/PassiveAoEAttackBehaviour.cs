using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pasif AoE aura davranışı.
/// Oyuncu etrafında sürekli aktif, tick bazlı alan hasarı.
/// </summary>
public class PassiveAoEAttackBehaviour : AttackBehaviour
{
    private PassiveAoEAttackData _data;
    private GameObject _activeVFX;
    private float _nextTickTime;

    // Frost slow reset icin: onceki tick'te slow uygulanan GPU proxy index'leri
    private HashSet<int> _previouslySlowedGPU = new HashSet<int>();
    private HashSet<int> _currentlySlowedGPU = new HashSet<int>();

    public override AttackData BaseData => _data;

    public void SetData(PassiveAoEAttackData data)
    {
        _data = data;
        Initialize(data);
        _nextTickTime = 0f;

        // VFX'i burada oluştur (_data artık set edildi)
        SpawnAuraVFX();
    }

    private void OnEnable()
    {
        // VFX SetData()'da oluşturuluyor, burada sadece yeniden aktifleştirilmesi gerekirse
        // (örn: disable/enable döngüsü sonrası)
        if (_data != null && _activeVFX == null)
        {
            SpawnAuraVFX();
        }
    }

    private void OnDisable()
    {
        // VFX'i kaldır
        DespawnAuraVFX();
    }

    /// <summary>
    /// PassiveAoE cooldown bazlı saldırı kullanmaz, her tick'te çalışır.
    /// Bu metod abstract olduğu için override edilmeli ama içi boş.
    /// </summary>
    protected override void TryAttack()
    {
        // PassiveAoE sürekli aktif, Tick() içinde yönetilir
    }

    /// <summary>
    /// Pasif aura her tick'te çalışır, cooldown beklemez.
    /// </summary>
    public override void Tick()
    {
        if (_data == null) return;

        // Tick zamanı geldi mi?
        if (Time.time >= _nextTickTime)
        {
            ApplyAuraEffect();
            _nextTickTime = Time.time + _data.tickRate;
        }

        // VFX pozisyonunu güncelle (oyuncuyu takip et)
        UpdateVFXPosition();
    }

    // GPU proxy gecici listesi
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(64);

    /// <summary>
    /// Aura efektini uygula - tüm yakın düşmanlara hasar ve özel efektler.
    /// </summary>
    private void ApplyAuraEffect()
    {
        Vector3 center = transform.position;
        float radius = _data.auraRadius;
        float damage = _data.damagePerTick * GetDamageMultiplier();

        // CPU dusmanlar (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, radius);
            foreach (Enemy enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                enemy.TakeDamage(damage);
                ApplySpecialEffects(enemy);
            }
        }

        // GPU dusmanlar
        _currentlySlowedGPU.Clear();
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                var proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                proxy.TakeDamage(damage);
                ApplySpecialEffectsGPU(proxy);
            }
        }

        // Frost slow reset: onceki tick'te slow olup bu tick'te aura disinda kalan GPU dusmanlar
        if (_data.auraType == AuraType.Frost && _data.slowPercentage > 0)
        {
            foreach (int gpuIndex in _previouslySlowedGPU)
            {
                if (!_currentlySlowedGPU.Contains(gpuIndex))
                {
                    // Aura disina cikti — hizi normale dondur
                    if (EnemyGPUManager.Instance != null)
                        EnemyGPUManager.Instance.SetSpeedMultiplier(gpuIndex, 1f);
                }
            }

            // Swap: mevcut set → onceki set
            var temp = _previouslySlowedGPU;
            _previouslySlowedGPU = _currentlySlowedGPU;
            _currentlySlowedGPU = temp;
        }
    }

    /// <summary>
    /// Aura tipine göre özel efektleri uygula (CPU Enemy).
    /// </summary>
    private void ApplySpecialEffects(Enemy enemy)
    {
        switch (_data.auraType)
        {
            case AuraType.Frost:
                if (_data.slowPercentage > 0)
                    enemy.ApplySlow(_data.slowPercentage, _data.slowDuration);
                break;
            case AuraType.Electric:
                if (_data.stunChance > 0 && Random.value < _data.stunChance)
                    enemy.ApplyStun(_data.stunDuration);
                break;
            case AuraType.Burn:
                break;
        }
    }

    /// <summary>
    /// GPU proxy icin ozel efektler (slow/stun destegi).
    /// </summary>
    private void ApplySpecialEffectsGPU(EnemyProxy proxy)
    {
        switch (_data.auraType)
        {
            case AuraType.Frost:
                if (_data.slowPercentage > 0)
                {
                    proxy.SetSpeedMultiplier(1f - _data.slowPercentage);
                    _currentlySlowedGPU.Add(proxy.gpuIndex);
                }
                break;
            case AuraType.Electric:
                if (_data.stunChance > 0 && Random.value < _data.stunChance)
                    proxy.Stun();
                break;
            case AuraType.Burn:
                break;
        }
    }

    /// <summary>
    /// Hasar çarpanını al (global upgrade dahil).
    /// </summary>
    private float GetDamageMultiplier()
    {
        if (PlayerAttackManager.Instance != null)
        {
            return PlayerAttackManager.Instance.GlobalDamageMultiplier;
        }
        return 1f;
    }

    #region VFX Management

    private void SpawnAuraVFX()
    {
        if (_data == null || _data.auraVFXPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        _activeVFX = SimpleObjectPool.Instance.SpawnFromPool(
            _data.auraVFXPrefab,
            transform.position,
            Quaternion.identity
        );

        if (_activeVFX != null)
        {
            // VFX scale'i Data'dan al (Inspector'dan ayarlanabilir)
            _activeVFX.transform.localScale = _data.vfxScale;
        }
    }

    private void DespawnAuraVFX()
    {
        if (_activeVFX != null && SimpleObjectPool.Instance != null)
        {
            _activeVFX.transform.localScale = Vector3.one;
            SimpleObjectPool.Instance.ReturnToPool(_activeVFX);
            _activeVFX = null;
        }
    }

    private void UpdateVFXPosition()
    {
        if (_activeVFX != null)
        {
            _activeVFX.transform.position = transform.position;
        }
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Aura tipine göre renk belirle
        switch (_data.auraType)
        {
            case AuraType.Burn:
                Gizmos.color = new Color(1f, 0.3f, 0f, 0.5f); // Turuncu
                break;
            case AuraType.Frost:
                Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.5f); // Açık mavi
                break;
            case AuraType.Electric:
                Gizmos.color = new Color(1f, 1f, 0f, 0.5f); // Sarı
                break;
        }

        Gizmos.DrawWireSphere(transform.position, _data.auraRadius);
    }

    #endregion
}
