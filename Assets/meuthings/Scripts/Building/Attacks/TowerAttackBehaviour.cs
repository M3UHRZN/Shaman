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
            ownerTower.TryUseMana(BaseData.manaCost);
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
        }
        return range;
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
                _currentTarget = bestEnemy.transform;
                return _currentTarget;
            }
            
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

        // Coordinator yoksa eski davranış
        Enemy nearestEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range, (int)TargetLayerMask, validateTagFallback, tagFallback);
        
        if (nearestEnemy != null)
        {
            _currentTarget = nearestEnemy.transform;
            return _currentTarget;
        }
        return null;
    }

    /// <summary>
    /// Coordinator ile en iyi düşmanı bul (saldırmaya değer ve en yakın).
    /// Eğer saldırmaya değer düşman bulunamazsa, claimlenmiş en yakın düşmanı döndür (fallback).
    /// </summary>
    private Enemy FindBestEnemyWithCoordinator(float range, int layerMask, bool validateTag, string tag)
    {
        // SpatialGrid'den range içindeki düşmanları al
        List<Enemy> neighbors = new List<Enemy>();
        SpatialGrid.Instance.GetNeighbors(transform.position, range, neighbors);

        Enemy bestEnemy = null;
        float bestDistSqr = float.MaxValue;
        
        // Fallback için: claim limiti aşılmış ama yaşayan en yakın düşman
        Enemy fallbackEnemy = null;
        float fallbackDistSqr = float.MaxValue;

        foreach (var enemy in neighbors)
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
