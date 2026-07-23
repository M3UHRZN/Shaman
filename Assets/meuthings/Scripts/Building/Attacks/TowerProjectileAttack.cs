using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerProjectileAttack : TowerAttackBehaviour
{
    private TowerProjectileData _data;

    public override TowerAttackData BaseData => _data;

    public void Initialize(TowerProjectileData data)
    {
        _data = data;
    }

    protected override void TryAttack()
    {
        if (_data == null) return;

        // Upgrade range bonus dahil
        float effectiveRange = GetEffectiveRange();
        Transform target = FindNearestEnemy(effectiveRange);
        if (target != null)
        {
            // Multi-target kontrolü
            if (TotalBonusTargets > 0)
            {
                StartCoroutine(PerformMultiTargetAttack(target, effectiveRange));
            }
            else
            {
                StartCoroutine(PerformAttackRoutine(target));
            }
            currentCooldown = GetEffectiveCooldown();
        }
        else if (_lastTargetProxy != null && !_lastTargetProxy.isDead)
        {
            // GPU dusman — proxy pozisyonuna ates et
            EnemyProxy capturedProxy = _lastTargetProxy;
            if (TotalBonusTargets > 0)
            {
                StartCoroutine(PerformMultiTargetAttackGPU(capturedProxy, effectiveRange));
            }
            else
            {
                // Mana harcamasi CPU dalindaki (PerformAttackRoutine) ve GPU multi-target
                // dalindaki ile ayni: once kontrol, sonra harca, sonra ates et.
                // FireProjectileAtProxy'nin ICINE konulamaz — multi-target ek hedefler
                // icin de cagriliyor ve orada mana zaten birincil hedefte harcaniyor.
                if (CanAttack())
                {
                    ConsumeResource();
                    FireProjectileAtProxy(capturedProxy);
                }
            }
            currentCooldown = GetEffectiveCooldown();
        }
    }

    private IEnumerator PerformAttackRoutine(Transform target)
    {
        for (int i = 0; i < _data.projectileCount; i++)
        {
            if (target == null) break;

            // Ateş etmeden önce mana harca
            if (CanAttack())
            {
                ConsumeResource();
                FireProjectile(target);
            }
            else
            {
                // Mana bittiyse dur
                yield break;
            }

            if (_data.projectileCount > 1)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots);
            }
        }
    }

    /// <summary>
    /// GPU primary hedef icin multi-target saldiri.
    /// </summary>
    private IEnumerator PerformMultiTargetAttackGPU(EnemyProxy primaryProxy, float range)
    {
        // Birincil hedef
        if (CanAttack())
        {
            ConsumeResource();
            FireProjectileAtProxy(primaryProxy);
        }
        else
        {
            yield break;
        }

        // Ek hedefler (CPU + GPU destekli)
        List<Transform> additionalTargets = new List<Transform>();
        List<EnemyProxy> additionalProxies = new List<EnemyProxy>();
        FindAdditionalTargets(null, range, TotalBonusTargets, additionalTargets, additionalProxies);

        // CPU hedefler
        foreach (Transform target in additionalTargets)
        {
            if (target == null) continue;
            if (_data.delayBetweenShots > 0)
                yield return new WaitForSeconds(_data.delayBetweenShots * 0.5f);
            FireProjectile(target, true);
        }

        // GPU hedefler
        foreach (EnemyProxy proxy in additionalProxies)
        {
            if (proxy == null || proxy.isDead) continue;
            if (_data.delayBetweenShots > 0)
                yield return new WaitForSeconds(_data.delayBetweenShots * 0.5f);
            FireProjectileAtProxy(proxy, true);
        }
    }

    private IEnumerator PerformMultiTargetAttack(Transform primaryTarget, float range)
    {
        // Birincil hedef
        if (CanAttack())
        {
            ConsumeResource();
            FireProjectile(primaryTarget);
        }
        else
        {
            yield break;
        }

        // Ek hedefler (CPU + GPU destekli)
        List<Transform> additionalTargets = new List<Transform>();
        List<EnemyProxy> additionalProxies = new List<EnemyProxy>();
        FindAdditionalTargets(primaryTarget, range, TotalBonusTargets, additionalTargets, additionalProxies);

        // CPU hedefler
        foreach (Transform target in additionalTargets)
        {
            if (target == null) continue;

            if (_data.delayBetweenShots > 0)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots * 0.5f);
            }

            // Ek hedefler için mana harcamıyoruz (zaten primary için harcandı)
            FireProjectile(target, true); // Split damage için true
        }

        // GPU hedefler
        foreach (EnemyProxy proxy in additionalProxies)
        {
            if (proxy == null || proxy.isDead) continue;

            if (_data.delayBetweenShots > 0)
            {
                yield return new WaitForSeconds(_data.delayBetweenShots * 0.5f);
            }

            FireProjectileAtProxy(proxy, true);
        }
    }

    private void FindAdditionalTargets(Transform primary, float range, int count, List<Transform> cpuTargets, List<EnemyProxy> gpuTargets)
    {
        int totalFound = 0;

        // CPU dusmanlar (SpatialGrid)
        if (SpatialGrid.Instance != null)
        {
            var enemies = SpatialGrid.Instance.GetEnemiesInRadius(transform.position, range);
            foreach (var enemy in enemies)
            {
                if (totalFound >= count) break;
                if (enemy == null || enemy.IsDead) continue;
                if (enemy.transform == primary) continue;

                cpuTargets.Add(enemy.transform);
                totalFound++;
            }
        }

        // GPU dusmanlar (kalan slot'lar icin)
        if (totalFound < count && EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(transform.position, range, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                if (totalFound >= count) break;
                var proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                // Primary hedef GPU proxy ise onu atla
                if (_lastTargetProxy != null && proxy.gpuIndex == _lastTargetProxy.gpuIndex) continue;

                gpuTargets.Add(proxy);
                totalFound++;
            }
        }
    }

    /// <summary>
    /// Toplam ek hedef sayısı: upgrade kaynaklı multi-target + yıldız kimliği (Kök Böri).
    /// </summary>
    private int TotalBonusTargets
    {
        get
        {
            int fromUpgrade = (ownerTower != null && ownerTower.HasMultiTarget)
                ? ownerTower.AdditionalTargets : 0;
            int fromStar = _data != null ? _data.starBonusTargets : 0;
            return fromUpgrade + fromStar;
        }
    }

    /// <summary>
    /// Ek hedeflere giden hasar oranı.
    ///
    /// DIKKAT (regresyon tuzagi): yildiz orani YALNIZ yildiz mekanigi etkinken
    /// (starBonusTargets > 0) hesaba katilir. Aksi halde
    /// starBonusTargetDamageMultiplier varsayilani (0.6), mevcut multi-target
    /// upgrade'lerinin SplitDamageMultiplier varsayilanini (0.75) sessizce
    /// dusurur — yildiz olmayan her kule hasar kaybeder.
    /// </summary>
    private float BonusTargetDamageMultiplier
    {
        get
        {
            bool starActive = _data != null && _data.starBonusTargets > 0;
            float fromStar = starActive ? _data.starBonusTargetDamageMultiplier : 1f;

            if (ownerTower == null || !ownerTower.HasMultiTarget) return fromStar;
            if (!starActive) return ownerTower.SplitDamageMultiplier;

            // Ikisi de etkin — kucugu alinir (yildiz upgrade'i guclendirmez)
            return Mathf.Min(fromStar, ownerTower.SplitDamageMultiplier);
        }
    }

    private void FireProjectile(Transform target, bool isBonusTarget = false)
    {
        // Kuleye dönme eylemi (Basit)
        Vector3 dir = (target.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        // Hasar hesapla (upgrade multiplier dahil)
        float damage = GetEffectiveDamage();
        if (isBonusTarget)
        {
            damage *= BonusTargetDamageMultiplier;
        }

        // Damage Coordinator: Hasar rezerve et
        Enemy targetEnemy = target.GetComponent<Enemy>();
        bool claimGranted = false;
        float reservedDamage = damage;
        
        if (TowerDamageCoordinator.Instance != null && targetEnemy != null)
        {
            reservedDamage = TowerDamageCoordinator.Instance.ReserveDamage(targetEnemy, damage, out claimGranted);
            
            // Eğer hiç hasar rezerve edilemezse (hedef zaten ölecek), ateş etme
            if (reservedDamage <= 0f)
            {
                return;
            }
        }

        // Fire point (yoksa transform)
        Vector3 startPos = transform.position + Vector3.up * 1.5f; 
        
        // Predictive Targeting: Düşmanın OLACAĞI konuma ateşle
        Vector3 predictedPos = GetPredictedPosition(target, _data.baseSpeed);
        Vector3 targetPos = predictedPos + Vector3.up * 0.5f;

        // Görsel oluştur
        if (_data.visualPrefab == null) return;
        if (SimpleObjectPool.Instance == null) return;

        GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);
        
        ArcProjectileController arcController = visual.GetComponent<ArcProjectileController>();
        
        if (arcController != null)
        {
            // Veriyi Generic Config formatına çevir
            ArcProjectileController.ArcConfig config = new ArcProjectileController.ArcConfig
            {
                baseSpeed = _data.baseSpeed,
                speedCurve = _data.speedCurve,
                trajectoryCurve = _data.trajectoryCurve,
                arcHeight = _data.arcHeight,
                scaleArcWithDistance = _data.scaleArcWithDistance
            };

            // Callback için damage değerini capture et
            float finalDamage = damage;
            Enemy capturedEnemy = targetEnemy;

            // Callback (Mermi çarpınca)
            bool capturedIsBonus = isBonusTarget;
            System.Action onImpact = () =>
            {
                HandleImpact(target, finalDamage, capturedEnemy, capturedIsBonus);
            };

            arcController.Fire(startPos, targetPos, config, onImpact);
        }
        else
        {
            Debug.LogError($"Tower Projectile prefabında 'ArcProjectileController' eksik: {visual.name}");
            SimpleObjectPool.Instance.ReturnToPool(visual);
            
            // Claim'i geri ver
            if (TowerDamageCoordinator.Instance != null && targetEnemy != null && claimGranted)
            {
                TowerDamageCoordinator.Instance.ReleaseClaim(targetEnemy);
            }
        }
    }

    /// <summary>
    /// CPU Enemy impact. isBonusTarget GPU yolundaki ile AYNI anlamda —
    /// ek hedefte frenzy sayilmaz, Huma manasi odenmez, Semruk patlamasi olmaz.
    /// </summary>
    private void HandleImpact(Transform target, float damage, Enemy cachedEnemy = null,
        bool isBonusTarget = false)
    {
        Enemy primaryEnemy = cachedEnemy ?? (target != null ? target.GetComponent<Enemy>() : null);

        // Coordinator: Claim'i serbest bırak
        if (TowerDamageCoordinator.Instance != null && primaryEnemy != null)
        {
            TowerDamageCoordinator.Instance.ReleaseClaim(primaryEnemy);
        }

        if (primaryEnemy == null || primaryEnemy.IsDead) return;

        // Primary hedef hasarı
        primaryEnemy.TakeDamage(damage);

        // Enemy.TakeDamage de senkron: IsDead hemen guncellenir.
        bool killedByThisHit = primaryEnemy.IsDead;

        // Frenzy YALNIZ ana hedefte sayilir — ek hedefler (Kok Bori) yigin uretmez.
        if (!isBonusTarget) ownerTower.NotifyAttackDamageDealt();

        // Slow (CPU dusman) — Enemy.ApplySlow zaten en-guclu-kazanir + sure yenileme yapiyor
        float slowPctCpu = GetEffectiveSlowOnHit();
        if (slowPctCpu > 0f && !killedByThisHit)
        {
            primaryEnemy.ApplySlow(slowPctCpu, GetEffectiveSlowDuration());
        }

        // Coordinator: Hasarı onayla (rezervasyondan düş)
        if (TowerDamageCoordinator.Instance != null)
        {
            TowerDamageCoordinator.Instance.ConfirmDamage(primaryEnemy, damage);
        }

        // Huma: olduren vurusta mana iadesi. Ek hedefte YOK.
        // NOT: CPU dusmanda kanama (Asena) UYGULANMAZ — EnemyDotSystem GPU-only.
        // Sahnede CPU dusman uretilmiyor (EnemySpawner tamamen GPU), bu yuzden
        // pratikte erisilmeyen bir sinir.
        if (!isBonusTarget && _data.starManaOnKill > 0f && killedByThisHit)
        {
            ownerTower.AddMana(_data.starManaOnKill);
        }

        // Mana Siphon kontrolü
        if (ownerTower.HasManaSiphon && killedByThisHit)
        {
            ownerTower.AddMana(ownerTower.ManaPerKill);
        }

        // Semrük: AoE patlama. Ek hedefte tetiklenmez.
        if (!isBonusTarget && _data.starAoeRadius > 0f)
        {
            ApplySplashDamage(target.position, damage * _data.starAoeDamageMultiplier, _data.starAoeRadius);
        }

        // Splash damage kontrolü
        if (ownerTower.HasSplash && ownerTower.SplashRadius > 0)
        {
            ApplySplashDamage(target.position, damage * ownerTower.SplashDamageMultiplier, ownerTower.SplashRadius);
        }

        // Pierce kontrolü
        if (ownerTower.HasPierce && ownerTower.PierceCount > 0)
        {
            // Pierce, projectile devam ediyor gibi ek hedeflere de vurur
            // Burada basit versiyon: yakındaki diğer düşmanlara da vur
            ApplyPierceDamage(target.position, damage * ownerTower.PierceDamageMultiplier, ownerTower.PierceCount);
        }
    }

    // GPU proxy targeting icin gecici liste (GC-friendly)
    private static readonly List<EnemyProxy> _gpuProxyBuffer = new List<EnemyProxy>(64);

    /// <summary>
    /// GPU dusman icin: proxy pozisyonuna mermi firlat (Transform gerektirmez).
    /// </summary>
    private void FireProjectileAtProxy(EnemyProxy proxy, bool isBonusTarget = false)
    {
        if (proxy == null || proxy.isDead) return;

        // Kuleye donme
        Vector3 dir = (proxy.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);

        float damage = GetEffectiveDamage();
        if (isBonusTarget) damage *= BonusTargetDamageMultiplier;

        Vector3 startPos = transform.position + Vector3.up * 1.5f;
        Vector3 targetPos = proxy.position + Vector3.up * 0.5f;

        if (_data.visualPrefab == null || SimpleObjectPool.Instance == null) return;

        GameObject visual = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, startPos, Quaternion.identity);
        ArcProjectileController arcController = visual.GetComponent<ArcProjectileController>();

        if (arcController != null)
        {
            ArcProjectileController.ArcConfig config = new ArcProjectileController.ArcConfig
            {
                baseSpeed = _data.baseSpeed,
                speedCurve = _data.speedCurve,
                trajectoryCurve = _data.trajectoryCurve,
                arcHeight = _data.arcHeight,
                scaleArcWithDistance = _data.scaleArcWithDistance
            };

            float finalDamage = damage;
            EnemyProxy capturedProxy = proxy;
            bool capturedIsBonus = isBonusTarget;

            System.Action onImpact = () =>
            {
                HandleProxyImpact(capturedProxy, finalDamage, capturedIsBonus);
            };

            arcController.Fire(startPos, targetPos, config, onImpact);
        }
        else
        {
            SimpleObjectPool.Instance.ReturnToPool(visual);
        }
    }

    /// <summary>
    /// GPU proxy impact: hasar + slow/kanama/mana + yıldız AoE + splash/pierce.
    /// isBonusTarget: Kök Böri ek hedefi — mana iadesi ve AoE yalnız ana hedefte işler.
    /// </summary>
    private void HandleProxyImpact(EnemyProxy proxy, float damage, bool isBonusTarget = false)
    {
        if (proxy == null || proxy.isDead) return;

        Vector3 impactPos = proxy.position;
        proxy.TakeDamage(damage);

        // TakeDamage senkron: isDead hemen guncellenir — oldurme atfi burada kesin.
        bool killedByThisHit = proxy.isDead;

        // Frenzy YALNIZ ana hedefte sayilir — ek hedefler (Kok Bori) yigin uretmez.
        if (!isBonusTarget) ownerTower.NotifyAttackDamageDealt();

        // Slow (Umay tabanı / Umay küpü) — hasar sonrası, ölmediyse
        float slowPct = GetEffectiveSlowOnHit();
        if (slowPct > 0f && !killedByThisHit)
        {
            EnemySlowSystem.ApplySlow(proxy, slowPct, GetEffectiveSlowDuration());
        }

        // Asena: kanama (DoT). SlowTable kaynak-agnostiktir, DoT kendi defterini tutar.
        if (_data.starBleedDps > 0f && _data.starBleedDuration > 0f && !killedByThisHit)
        {
            EnemyDotSystem.ApplyDot(proxy, Shaman.FusionCore.DotChannel.Bleed,
                _data.starBleedDps, _data.starBleedDuration);
        }

        // Hüma: yalniz SON VURUSU bu saldirinin yaptigi olumde mana iadesi.
        // Ek hedeflerde uygulanmaz — mermi basina tek iade.
        if (!isBonusTarget && _data.starManaOnKill > 0f && killedByThisHit)
        {
            ownerTower.AddMana(_data.starManaOnKill);
        }

        // Mana Siphon (upgrade kaynakli — yildiz mekaniginden bagimsiz)
        if (ownerTower.HasManaSiphon && killedByThisHit)
        {
            ownerTower.AddMana(ownerTower.ManaPerKill);
        }

        // Semrük: vurus noktasinda AoE patlama. Ek hedeflerde tetiklenmez.
        if (!isBonusTarget && _data.starAoeRadius > 0f)
        {
            ApplySplashDamage(impactPos, damage * _data.starAoeDamageMultiplier, _data.starAoeRadius);
        }

        // Splash (upgrade kaynakli)
        if (ownerTower.HasSplash && ownerTower.SplashRadius > 0)
        {
            ApplySplashDamage(impactPos, damage * ownerTower.SplashDamageMultiplier, ownerTower.SplashRadius);
        }

        // Pierce
        if (ownerTower.HasPierce && ownerTower.PierceCount > 0)
        {
            ApplyPierceDamage(impactPos, damage * ownerTower.PierceDamageMultiplier, ownerTower.PierceCount);
        }
    }

    private void ApplySplashDamage(Vector3 center, float damage, float radius)
    {
        if (radius <= 0) return;

        // CPU dusmanlar
        if (SpatialGrid.Instance != null)
        {
            var enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, radius);
            if (enemies != null)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy == null || enemy.IsDead) continue;
                    float distSqr = (enemy.transform.position - center).sqrMagnitude;
                    float dist = Mathf.Sqrt(distSqr);
                    float falloff = 1f - (dist / radius) * 0.5f;
                    enemy.TakeDamage(damage * falloff);
                }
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
                float dist = Mathf.Sqrt((proxy.position - center).sqrMagnitude);
                float effectiveDist = Mathf.Max(0f, dist - proxy.hitRadius);
                float falloff = 1f - (effectiveDist / radius) * 0.5f;
                proxy.TakeDamage(damage * falloff);
            }
        }
    }

    private void ApplyPierceDamage(Vector3 origin, float damage, int pierceCount)
    {
        if (pierceCount <= 0) return;

        float pierceRange = Mathf.Max(GetEffectiveRange() * 0.5f, 3f);
        int hitCount = 0;

        // CPU dusmanlar
        if (SpatialGrid.Instance != null)
        {
            var enemies = SpatialGrid.Instance.GetEnemiesInRadius(origin, pierceRange);
            if (enemies != null)
            {
                foreach (var enemy in enemies)
                {
                    if (hitCount >= pierceCount) break;
                    if (enemy == null || enemy.IsDead) continue;
                    enemy.TakeDamage(damage);
                    hitCount++;
                    if (ownerTower.HasManaSiphon && enemy.IsDead)
                        ownerTower.AddMana(ownerTower.ManaPerKill);
                }
            }
        }

        // GPU dusmanlar (kalan pierce slotlari ile)
        if (hitCount < pierceCount && EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            _gpuProxyBuffer.Clear();
            EnemyGPUManager.Instance.GetEnemiesInRadius(origin, pierceRange, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                if (hitCount >= pierceCount) break;
                var proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                proxy.TakeDamage(damage);
                hitCount++;
            }
        }
    }

    /// <summary>
    /// Upgrade uygulandığında çağrılır.
    /// </summary>
    public override void OnTowerUpgraded(TowerUpgradeData upgrade)
    {
        base.OnTowerUpgraded(upgrade);
        
        // Gerekirse özel efektler veya davranış değişiklikleri burada yapılabilir
        // Örneğin chain lightning, slow effect vb.
    }
}
