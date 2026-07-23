using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Kule saldırılarının temel davranışı.
/// Tower referansını doğrudan tutar ve mana kontrolünü kendisi yapar.
/// </summary>
[RequireComponent(typeof(Tower))]
public abstract class TowerAttackBehaviour : MonoBehaviour
{
    protected Tower ownerTower;
    protected float currentCooldown;

    public abstract TowerAttackData BaseData { get; }

    protected virtual void Awake()
    {
        ownerTower = GetComponent<Tower>();
    }

    public virtual void Tick()
    {
        if (currentCooldown > 0f)
        {
            currentCooldown -= Time.deltaTime;
        }
        else
        {
            // Mana ve diğer şartlar uygunsa saldır
            if (CanAttack())
            {
                TryAttack();
            }
        }
    }

    protected virtual bool CanAttack()
    {
        if (ownerTower == null) return false;
        
        // Pasif mod kontrolü Tower tarafından yapılır ama burada da double-check edebiliriz
        if (ownerTower.IsPassive) return false;
        
        // Mana kontrolü (efficiency multiplier dahil)
        if (ownerTower.CurrentMana < GetEffectiveManaCost()) return false;

        return true;
    }

    protected abstract void TryAttack();

    /// <summary>
    /// Kaynaktan (Tower) mana düşer.
    /// </summary>
    protected void ConsumeResource()
    {
        if (ownerTower != null)
        {
            // Stack indirimi burada uygulanır; TryUseMana içinde upgrade verimliliği + ceil uygulanır
            ownerTower.TryUseMana(BaseData.manaCost * ownerTower.StackManaCostMultiplier);
        }
    }

    #region Effective Stats (with Upgrade Multipliers)

    /// <summary>
    /// Upgrade multiplier'ları dahil efektif hasar.
    /// </summary>
    protected float GetEffectiveDamage()
    {
        float baseDmg = BaseData.baseDamage;
        if (ownerTower != null)
        {
            baseDmg *= ownerTower.DamageMultiplier;
            baseDmg *= ownerTower.StackDamageMultiplier;   // Totem stack: kat çarpanı × (1+Σbonus)
            baseDmg *= ownerTower.IdentityDamageMultiplier;  // Bozkurt/Kam kimlik buff'ı

            // Critical strike kontrolü
            if (ownerTower.HasCritical && Random.value < ownerTower.CriticalChance)
            {
                baseDmg *= ownerTower.CriticalMultiplier;
                // TODO: Critical visual effect spawn edebiliriz
            }
        }
        return baseDmg;
    }

    /// <summary>
    /// Upgrade multiplier'ları dahil efektif cooldown.
    /// </summary>
    protected float GetEffectiveCooldown()
    {
        float cd = BaseData.baseCooldown;
        if (ownerTower != null)
        {
            cd *= ownerTower.CooldownMultiplier;
            cd *= ownerTower.StackCooldownMultiplier;      // Totem stack: saldırı hızı bonusu (cap'li)
            cd *= ownerTower.IdentityCooldownMultiplier;     // Bozkurt frenzy / Kam ritual
        }
        return cd;
    }

    /// <summary>
    /// Upgrade multiplier'ları dahil efektif mana maliyeti.
    /// </summary>
    protected float GetEffectiveManaCost()
    {
        float cost = BaseData.manaCost;
        if (ownerTower != null)
        {
            cost *= ownerTower.ManaEfficiencyMultiplier;
            cost *= ownerTower.StackManaCostMultiplier;    // Umay küpü: saldırı mana indirimi (cap'li)
        }
        return cost;
    }

    /// <summary>
    /// Upgrade bonus dahil efektif menzil.
    /// </summary>
    protected float GetEffectiveRange()
    {
        float range = BaseData.baseRange;
        if (ownerTower != null)
        {
            range += ownerTower.RangeBonus;
            range *= ownerTower.StackRangeMultiplier;      // Kartal küpü: +%25 menzil (yüzde)
        }
        return range;
    }

    /// <summary>
    /// Taban slow + üst küp slow'u, tek noktada cap'lenir (§5, Omurga #4).
    /// Umay küpü Kartal tabanlı bir kuleye de slow kazandırır — bu yüzden
    /// baseSlowOnHit == 0 olsa bile stack bonusu hesaba katılır.
    /// </summary>
    protected float GetEffectiveSlowOnHit()
    {
        float baseSlow = BaseData != null ? BaseData.baseSlowOnHit : 0f;
        if (ownerTower == null) return baseSlow;
        return Shaman.FusionCore.ModifierMath.EffectiveSlow(baseSlow, ownerTower.StackModifiers);
    }

    /// <summary>
    /// Slow süresi: taban ile üst küp süresinin BÜYÜĞÜ (§5 — yığılmaz, yenilenir).
    /// </summary>
    protected float GetEffectiveSlowDuration()
    {
        float baseDur = BaseData != null ? BaseData.baseSlowDuration : 0f;
        if (ownerTower == null) return baseDur;
        return Mathf.Max(baseDur, ownerTower.StackModifiers.slowDuration);
    }

    #endregion

    #region Upgrade Callbacks

    /// <summary>
    /// Tower upgrade edildiğinde çağrılır. Subclass'lar override edebilir.
    /// </summary>
    public virtual void OnTowerUpgraded(TowerUpgradeData upgrade)
    {
        // Subclass'lar override edebilir
        // Örneğin pierce, splash gibi special effect'leri etkinleştir
    }

    #endregion

    #region Target Finding

    private Transform _currentTarget;
    
    protected LayerMask TargetLayerMask 
    {
        get
        {
            // 1. Data dosyasında özel bir layer seçili mi?
            if (BaseData != null && (int)BaseData.targetLayer != 0)
            {
                return BaseData.targetLayer;
            }
            // 2. Hayırsa, Global CombatManager'daki varsayılan layer'ı kullan.
            if (CombatManager.Instance != null && (int)CombatManager.Instance.defaultEnemyLayer != 0)
            {
                return CombatManager.Instance.defaultEnemyLayer;
            }
            // 3. O da yoksa güvenli bir fallback.
            return LayerMask.GetMask("Enemy");
        }
    }

    protected Transform FindNearestEnemy(float range)
    {
        // Coordinator varsa: Her zaman en iyi hedefi ara (unclaimed öncelikli)
        if (TowerDamageCoordinator.Instance != null && SpatialGrid.Instance != null)
        {
            // Tag validasyonu
            bool validateTag = false;
            string tag = "";
            if (CombatManager.Instance != null && CombatManager.Instance.validateEnemyTag)
            {
                validateTag = true;
                tag = CombatManager.Instance.enemyTag;
            }

            Enemy bestEnemy = FindBestEnemyWithCoordinator(range, (int)TargetLayerMask, validateTag, tag);

            if (bestEnemy != null)
            {
                _lastTargetProxy = null;
                _currentTarget = bestEnemy.transform;
                return _currentTarget;
            }

            // CPU dusman bulunamadi — GPU kontrol et (coordinator CPU-only, GPU'yu atliyor)
            if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
            {
                EnemyProxy gpuEnemy = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
                if (gpuEnemy != null)
                {
                    _lastTargetProxy = gpuEnemy;
                    _currentTarget = null;
                    return null; // Transform yok ama _lastTargetProxy set
                }
            }

            _lastTargetProxy = null;
            _currentTarget = null;
            return null;
        }

        // Coordinator yoksa eski davranış: hedef geçerliyse değiştirme
        if (IsTargetValid(_currentTarget, range))
        {
            return _currentTarget;
        }
        
        // SpatialGrid ZORUNLU - Physics fallback kaldırıldı
        if (SpatialGrid.Instance == null)
        {
            Debug.LogWarning("SpatialGrid.Instance null! Kule hedef bulamıyor.");
            return null;
        }

        // Tag validasyonu açık mı?
        bool validateTagFallback = false;
        string tagFallback = "";
        if (CombatManager.Instance != null && CombatManager.Instance.validateEnemyTag)
        {
            validateTagFallback = true;
            tagFallback = CombatManager.Instance.enemyTag;
        }

        // CPU düşmanları (SpatialGrid)
        Enemy nearestEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range, (int)TargetLayerMask, validateTagFallback, tagFallback);

        if (nearestEnemy != null)
        {
            // GPU düşman varsa mesafe karşılaştır
            if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
            {
                EnemyProxy gpuEnemy = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
                if (gpuEnemy != null)
                {
                    float cpuDist = (nearestEnemy.transform.position - transform.position).sqrMagnitude;
                    float gpuDist = (gpuEnemy.position - transform.position).sqrMagnitude;
                    if (gpuDist < cpuDist)
                    {
                        // GPU düşman daha yakın — proxy'yi kaydet, pozisyona ateş et
                        _lastTargetProxy = gpuEnemy;
                        _currentTarget = null;
                        return null; // Transform yok ama _lastTargetProxy set
                    }
                }
            }
            _lastTargetProxy = null;
            _currentTarget = nearestEnemy.transform;
            return _currentTarget;
        }

        // CPU düşman yok, GPU düşman kontrol et
        if (EnemyGPUManager.Instance != null && EnemyGPUManager.Instance.ActiveCount > 0)
        {
            EnemyProxy gpuEnemy = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
            if (gpuEnemy != null)
            {
                _lastTargetProxy = gpuEnemy;
                return null; // Transform yok ama _lastTargetProxy set
            }
        }

        _lastTargetProxy = null;
        return null;
    }

    // GPU düşman targeting icin
    [System.NonSerialized] public EnemyProxy _lastTargetProxy;

    /// <summary>
    /// Coordinator ile en iyi düşmanı bul (saldırmaya değer ve en yakın).
    /// Eğer saldırmaya değer düşman bulunamazsa, claimlenmiş en yakın düşmanı döndür (fallback).
    /// </summary>
    private static readonly List<Enemy> _sharedNeighborBuffer = new List<Enemy>(128);

    private Enemy FindBestEnemyWithCoordinator(float range, int layerMask, bool validateTag, string tag)
    {
        // SpatialGrid'den range içindeki düşmanları al (shared buffer — GC alloc yok)
        SpatialGrid.Instance.GetNeighbors(transform.position, range, _sharedNeighborBuffer);

        Enemy bestEnemy = null;
        float bestDistSqr = float.MaxValue;
        
        // Fallback için: claim limiti aşılmış ama yaşayan en yakın düşman
        Enemy fallbackEnemy = null;
        float fallbackDistSqr = float.MaxValue;

        foreach (var enemy in _sharedNeighborBuffer)
        {
            if (enemy == null || enemy.IsDead) continue;

            // Layer kontrolü
            if ((layerMask & (1 << enemy.gameObject.layer)) == 0) continue;

            // Tag kontrolü
            if (validateTag && !enemy.CompareTag(tag)) continue;

            float distSqr = (enemy.transform.position - transform.position).sqrMagnitude;

            // Coordinator kontrolü: saldırmaya değer mi?
            if (TowerDamageCoordinator.Instance.IsWorthAttacking(enemy))
            {
                // Saldırmaya değer düşman bulundu
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestEnemy = enemy;
                }
            }
            else
            {
                // Claim limiti aşılmış ama fallback için kaydet
                if (distSqr < fallbackDistSqr)
                {
                    fallbackDistSqr = distSqr;
                    fallbackEnemy = enemy;
                }
            }
        }

        // Saldırmaya değer düşman varsa onu döndür, yoksa fallback
        return bestEnemy ?? fallbackEnemy;
    }

    /// <summary>
    /// Prediktif hedefleme: Düşmanın gelecek pozisyonunu hesaplar.
    /// Mermi uçuş süresine göre düşmanın nerede olacağını tahmin eder.
    /// </summary>
    /// <param name="target">Hedef düşman</param>
    /// <param name="projectileSpeed">Mermi hızı</param>
    /// <returns>Tahmin edilen çarpışma noktası</returns>
    protected Vector3 GetPredictedPosition(Transform target, float projectileSpeed)
    {
        if (target == null) return Vector3.zero;
        
        Enemy enemy = target.GetComponent<Enemy>();
        if (enemy == null || enemy.IsDead)
        {
            return target.position; // Fallback: mevcut pozisyon
        }

        Vector3 enemyPos = target.position;
        Vector3 enemyVelocity = enemy.Velocity;
        
        // Düşman hareket etmiyorsa doğrudan pozisyonunu döndür
        if (enemyVelocity.sqrMagnitude < 0.01f)
        {
            return enemyPos;
        }

        // Mesafe ve uçuş süresi hesabı
        float distance = Vector3.Distance(transform.position, enemyPos);
        float flightTime = distance / Mathf.Max(projectileSpeed, 1f);
        
        // Tahmin edilen pozisyon: pos + velocity * time
        Vector3 predictedPos = enemyPos + enemyVelocity * flightTime;
        
        return predictedPos;
    }

    private bool IsTargetValid(Transform target, float range)
    {
        if (target == null) return false;
        
        // Obje yok olduysa
        if (!target.gameObject.activeInHierarchy) return false;

        // Tag Kontrolü (CombatManager'dan)
        if (CombatManager.Instance != null && CombatManager.Instance.validateEnemyTag)
        {
            if (!target.CompareTag(CombatManager.Instance.enemyTag)) return false;
        }

        // Düşman öldü mü?
        Enemy enemy = target.GetComponent<Enemy>();
        if (enemy == null || enemy.IsDead) return false;

        // Menzil dışına çıktı mı? (+ biraz tolerans eklenebilir)
        float distSqr = (target.position - transform.position).sqrMagnitude;
        if (distSqr > range * range) return false;

        return true;
    }

    #endregion
}
