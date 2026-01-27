using UnityEngine;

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
        
        // Mana kontrolü
        if (ownerTower.CurrentMana < BaseData.manaCost) return false;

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

    private Transform _currentTarget;
    private const int MAX_COLLIDERS = 512; // 350+ düşman için garanti limit (RAM etkisi minimal)
    private Collider[] _hitBuffer = new Collider[MAX_COLLIDERS];
    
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
        // Hedefimiz zaten varsa ve hala geçerliyse (menzilde ve yaşıyor), tekrar arama
        if (IsTargetValid(_currentTarget, range))
        {
            return _currentTarget;
        }
        
        // 1. Spatial Grid varsa onu kullan (En hızlı yöntem)
        if (SpatialGrid.Instance != null)
        {
            // Tag validasyonu açık mı?
            bool validateTag = false;
            string tag = "";
            if (CombatManager.Instance != null && CombatManager.Instance.validateEnemyTag)
            {
                validateTag = true;
                tag = CombatManager.Instance.enemyTag;
            }

            Enemy bestEnemy = SpatialGrid.Instance.GetNearestEnemy(transform.position, range, (int)TargetLayerMask, validateTag, tag);
            
            if (bestEnemy != null)
            {
                _currentTarget = bestEnemy.transform;
                return _currentTarget;
            }
            return null;
        }

        // 2. Grid yoksa eski fizik yöntemine fallback (Yavaş ama güvenli)
        // Garbage Collector dostu NonAlloc kullanımı
        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, range, _hitBuffer, (int)TargetLayerMask);
        
        Transform bestTarget = null;
        float closestDistSqr = Mathf.Infinity;

        for (int i = 0; i < hitCount; i++)
        {
            var hit = _hitBuffer[i];
            
            // Tag Kontrolü (Opsiyonel)
            if (CombatManager.Instance != null && CombatManager.Instance.validateEnemyTag)
            {
                if (!hit.CompareTag(CombatManager.Instance.enemyTag)) continue;
            }

            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                float distSqr = (hit.transform.position - transform.position).sqrMagnitude;
                if (distSqr < closestDistSqr)
                {
                    closestDistSqr = distSqr;
                    bestTarget = enemy.transform;
                }
            }
        }
        
        _currentTarget = bestTarget;
        return _currentTarget;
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
}
