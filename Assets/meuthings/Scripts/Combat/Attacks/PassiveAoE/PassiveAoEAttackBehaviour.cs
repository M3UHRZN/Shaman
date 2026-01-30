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

    /// <summary>
    /// Aura efektini uygula - tüm yakın düşmanlara hasar ve özel efektler.
    /// </summary>
    private void ApplyAuraEffect()
    {
        Vector3 center = transform.position;
        float radius = _data.auraRadius;
        float damage = _data.damagePerTick * GetDamageMultiplier();

        // CRITICAL: SpatialGrid kullan, Physics.OverlapSphere DEĞİL!
        if (SpatialGrid.Instance == null)
        {
            Debug.LogWarning("SpatialGrid bulunamadı! Passive AoE çalışamaz.");
            return;
        }

        List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, radius);

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            // Hasar uygula
            enemy.TakeDamage(damage);

            // Aura tipine göre özel efektler
            ApplySpecialEffects(enemy);
        }
    }

    /// <summary>
    /// Aura tipine göre özel efektleri uygula.
    /// </summary>
    private void ApplySpecialEffects(Enemy enemy)
    {
        switch (_data.auraType)
        {
            case AuraType.Frost:
                // Yavaşlatma uygula
                if (_data.slowPercentage > 0)
                {
                    enemy.ApplySlow(_data.slowPercentage, _data.slowDuration);
                }
                break;

            case AuraType.Electric:
                // Sersemletme şansı
                if (_data.stunChance > 0 && Random.value < _data.stunChance)
                {
                    enemy.ApplyStun(_data.stunDuration);
                }
                break;

            case AuraType.Burn:
                // Burn sadece hasar verir, ekstra efekt yok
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
