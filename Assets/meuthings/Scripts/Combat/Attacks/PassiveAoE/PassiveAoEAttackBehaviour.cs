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

    /// <summary>
    /// Tick basina yeniden uygulanan slow'un suresi. tickRate'ten UZUN olmali —
    /// aksi halde tick'ler arasinda slow bir an icin duser ve dusman hizlanip yavaslar.
    /// Dusman auradan ciktiginda bu sure kadar gecikmeyle normale doner (kabul edilen tolerans).
    /// </summary>
    private const float SLOW_REAPPLY_DURATION = 0.75f;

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
        float damage = GetEffectiveDamage(_data.damagePerTick);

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

        // Elle slow reset defteri YOK: kayitlar kisa sureli oldugu icin dusman
        // auradan cikinca kendiliginden suresi doler ve EnemySlowSystem.Tick()
        // hizi yeniden hesaplar.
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
                    // Surekli aura, tick basina KISA SURELI apply olarak yazilir.
                    // Dusman auradan cikinca kayit kendiliginden suresi doler ve
                    // EnemySlowSystem.Tick() hizi yeniden hesaplar — elle reset yok.
                    // AYRI KANAL: aura'nin surekli yenilenmesi kule slow'unun
                    // omrunu uzatmasin (SlowTable buyukluk/omru kanal basina tutar).
                    // ApplySlow cap'lenmis NIHAI deger bekler.
                    float capped = Mathf.Min(_data.slowPercentage, Shaman.FusionCore.ModifierMath.SLOW_CAP);
                    EnemySlowSystem.ApplySlow(proxy, Shaman.FusionCore.SlowChannel.PlayerAura,
                        capped, SLOW_REAPPLY_DURATION);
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
