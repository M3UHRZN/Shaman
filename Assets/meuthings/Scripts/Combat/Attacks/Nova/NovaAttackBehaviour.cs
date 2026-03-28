using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Nova saldırısı davranışı.
/// Denizaltı sonarı gibi genişleyen pulse dalgası.
/// Dalga düşmanlara ulaştığında hasar verir - görsel ile tam senkronize.
/// Birden fazla pulse aynı anda aktif olabilir.
/// </summary>
public class NovaAttackBehaviour : AttackBehaviour
{
    private NovaAttackData _data;

    // Aktif pulse'ların listesi (birden fazla olabilir)
    private List<ActivePulse> _activePulses = new List<ActivePulse>();

    public override AttackData BaseData => _data;

    /// <summary>
    /// Aktif bir pulse'ın durumunu tutar.
    /// </summary>
    private class ActivePulse
    {
        public GameObject vfx;
        public NovaPulseController controller;
        public HashSet<int> hitEnemies = new HashSet<int>();
        public Coroutine coroutine;
    }

    public void SetData(NovaAttackData data)
    {
        _data = data;
        Initialize(data);
    }

    protected override void TryAttack()
    {
        if (_data == null)
        {
            Debug.LogWarning($"Nova Data hatalı! ({gameObject.name})");
            return;
        }

        // Yeni pulse başlat (limit yok - birden fazla olabilir)
        ActivePulse pulse = new ActivePulse();
        pulse.coroutine = StartCoroutine(PerformNovaPulseCoroutine(pulse));
        _activePulses.Add(pulse);

        // Cooldown'u sıfırla
        currentCooldown = GetEffectiveCooldown();
    }

    /// <summary>
    /// Nova pulse coroutine - dalga genişlerken hasar ver.
    /// Her pulse kendi state'ini taşır.
    /// </summary>
    private IEnumerator PerformNovaPulseCoroutine(ActivePulse pulse)
    {
        float maxRadius = _data.pulseRadius;
        float duration = _data.pulseDuration;
        float effectiveDamage = GetEffectiveDamage();

        // VFX spawn et (karaktere parent'lı)
        SpawnPulseVFX(pulse, maxRadius, duration);

        // Pulse ses efekti
        PlayPulseSound();

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / duration);

            // Mevcut dalga yarıçapı
            float currentRadius = progress * maxRadius;

            // Karakterin mevcut pozisyonundan hasar ver (pulse takip ediyor)
            Vector3 pulseCenter = transform.position;

            // Dalganın ulaştığı tüm düşmanlara hasar ver (henüz vurulmamışlarsa)
            DealDamageInRadius(pulse, pulseCenter, currentRadius, effectiveDamage, maxRadius);

            yield return null;
        }

        // VFX'i belli süre sonra temizle (fade out için)
        if (pulse.vfx != null)
        {
            yield return new WaitForSeconds(0.3f);
            ReturnVFXToPool(pulse.vfx);
        }

        // Pulse'ı listeden kaldır
        _activePulses.Remove(pulse);
    }

    /// <summary>
    /// Dalganın ulaştığı tüm düşmanlara hasar ver.
    /// Her pulse kendi hit tracking'ini kullanır.
    /// </summary>
    private void DealDamageInRadius(ActivePulse pulse, Vector3 center, float currentRadius, float baseDamage, float maxRadius)
    {
        float currentRadiusSqr = currentRadius * currentRadius;

        // CPU düşmanları (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, currentRadius);
            foreach (Enemy enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;

                int enemyId = enemy.GetInstanceID();
                if (pulse.hitEnemies.Contains(enemyId)) continue;

                float distSqr = (center - enemy.transform.position).sqrMagnitude;
                if (distSqr <= currentRadiusSqr)
                {
                    float damage = baseDamage;
                    float distance = Mathf.Sqrt(distSqr);
                    if (_data.useDamageFalloff)
                    {
                        float falloffPercent = 1f - (distance / maxRadius) * (1f - _data.minDamageFalloff);
                        damage *= Mathf.Clamp01(falloffPercent);
                    }

                    enemy.TakeDamage(damage);

                    if (_data.applyKnockback && _data.knockbackForce > 0f)
                    {
                        ApplyKnockbackToPosition(enemy.transform.position, center, distance, maxRadius, enemy, null);
                    }

                    pulse.hitEnemies.Add(enemyId);
                }
            }
        }

        // GPU düşmanları (EnemyGPUManager)
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyResults.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, currentRadius, _gpuProxyResults);

            foreach (var proxy in _gpuProxyResults)
            {
                if (proxy == null || proxy.isDead) continue;

                // GPU proxy icin negatif ID kullan (CPU ile cakisma onleme)
                int proxyId = -(proxy.gpuIndex + 1);
                if (pulse.hitEnemies.Contains(proxyId)) continue;

                float distSqr = (center - proxy.position).sqrMagnitude;
                float effectiveRadius = currentRadius + proxy.hitRadius;
                if (distSqr <= effectiveRadius * effectiveRadius)
                {
                    float distance = Mathf.Sqrt(distSqr);
                    // Efektif mesafe: merkezden dusmanin kenarına
                    float effectiveDistance = Mathf.Max(0f, distance - proxy.hitRadius);
                    float damage = baseDamage;
                    if (_data.useDamageFalloff)
                    {
                        float falloffPercent = 1f - (effectiveDistance / maxRadius) * (1f - _data.minDamageFalloff);
                        damage *= Mathf.Clamp01(falloffPercent);
                    }

                    proxy.TakeDamage(damage);

                    if (_data.applyKnockback && _data.knockbackForce > 0f)
                    {
                        ApplyKnockbackToPosition(proxy.position, center, effectiveDistance, maxRadius, null, proxy);
                    }

                    pulse.hitEnemies.Add(proxyId);
                }
            }
        }
    }

    // GPU proxy sorgu sonuclari (GC-friendly)
    private List<EnemyProxy> _gpuProxyResults = new List<EnemyProxy>(64);

    /// <summary>
    /// Düşmana knockback kuvveti uygula — hem CPU Enemy hem GPU EnemyProxy.
    /// </summary>
    private void ApplyKnockbackToPosition(Vector3 enemyPos, Vector3 center, float distance, float maxRadius, Enemy enemy, EnemyProxy proxy)
    {
        Vector3 direction = enemyPos - center;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
        {
            direction = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        }

        direction = direction.normalized;

        // Kuvvet hesapla
        float force = _data.knockbackForce;

        // Mesafeye göre kuvvet azaltma (merkeze yakın = daha güçlü itme)
        if (_data.useKnockbackFalloff)
        {
            float falloffPercent = 1f - (distance / maxRadius) * (1f - _data.minKnockbackFalloff);
            force *= Mathf.Clamp01(falloffPercent);
        }

        // Yukarı doğru kuvvet ekle (varsa)
        if (_data.knockbackUpward > 0f)
        {
            direction.y = _data.knockbackUpward / force; // Normalize edilmiş Y bileşeni
            direction = direction.normalized;
        }

        // Knockback uygula — CPU veya GPU düşman
        if (enemy != null)
            enemy.ApplyKnockback(direction, force);
        else if (proxy != null)
            proxy.ApplyKnockback(direction, force);
    }

    /// <summary>
    /// Pulse VFX'i spawn et ve karaktere parent'la.
    /// </summary>
    private void SpawnPulseVFX(ActivePulse pulse, float maxRadius, float duration)
    {
        if (_data.pulseVFXPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        // Yere yatık spawn (XZ düzleminde)
        Quaternion rotation = Quaternion.Euler(90f, 0f, 0f);

        pulse.vfx = SimpleObjectPool.Instance.SpawnFromPool(
            _data.pulseVFXPrefab,
            transform.position,
            rotation
        );

        if (pulse.vfx != null)
        {
            // VFX'i karakterin child'ı yap - hareket ederken takip etsin
            pulse.vfx.transform.SetParent(transform);
            pulse.vfx.transform.localPosition = Vector3.zero;
            pulse.vfx.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Scale'i hesapla: maxRadius * 2 (çap) * baseScale
            float diameter = maxRadius * 2f;
            Vector3 scale = new Vector3(
                _data.vfxBaseScale.x * diameter,
                _data.vfxBaseScale.y * diameter,
                _data.vfxBaseScale.z * diameter
            );
            pulse.vfx.transform.localScale = scale;

            // Pulse controller'ı al ve konfigüre et
            pulse.controller = pulse.vfx.GetComponent<NovaPulseController>();
            if (pulse.controller != null)
            {
                pulse.controller.Configure(
                    _data.pulseColor,
                    _data.coreColor,
                    _data.intensity,
                    _data.ringWidth
                );
                pulse.controller.StartPulse(duration);
            }
        }
    }

    /// <summary>
    /// VFX'i havuza geri gönder.
    /// </summary>
    private void ReturnVFXToPool(GameObject vfx)
    {
        if (vfx == null || SimpleObjectPool.Instance == null) return;

        // Controller'ı sıfırla
        NovaPulseController controller = vfx.GetComponent<NovaPulseController>();
        if (controller != null)
        {
            controller.Reset();
        }

        // Parent'ı kaldır ve scale'i sıfırla
        vfx.transform.SetParent(null);
        vfx.transform.localScale = Vector3.one;
        SimpleObjectPool.Instance.ReturnToPool(vfx);
    }

    /// <summary>
    /// Pulse ses efektini çal.
    /// </summary>
    private void PlayPulseSound()
    {
        if (_data.pulseSound == null) return;

        AudioSource.PlayClipAtPoint(_data.pulseSound, transform.position, _data.soundVolume);
    }

    private void OnDisable()
    {
        // Tüm aktif pulse'ları temizle
        foreach (var pulse in _activePulses)
        {
            if (pulse.coroutine != null)
            {
                StopCoroutine(pulse.coroutine);
            }

            if (pulse.vfx != null)
            {
                ReturnVFXToPool(pulse.vfx);
            }
        }

        _activePulses.Clear();
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Nova pulse radius'unu göster
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, _data.pulseRadius);

        // İç halka (görselleştirme)
        Gizmos.color = new Color(0f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, _data.pulseRadius * 0.5f);
    }

    #endregion
}
