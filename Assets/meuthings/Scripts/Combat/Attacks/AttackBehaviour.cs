using UnityEngine;

public abstract class AttackBehaviour : MonoBehaviour
{
    protected float currentCooldown;
    
    // Abstract Properties that concrete classes must implement
    public abstract AttackData BaseData { get; }

    public virtual void Initialize(AttackData data)
    {
        // Setup initial values
        currentCooldown = 0f;
    }

    public virtual void Tick()
    {
        if (currentCooldown > 0f)
        {
            currentCooldown -= Time.deltaTime;
        }
        else
        {
            TryAttack();
        }
    }

    protected abstract void TryAttack();

    protected Transform FindNearestEnemy(float range)
    {
        // En yakın düşmanı bul (OverlapSphere kullanarak)
        Collider[] hits = Physics.OverlapSphere(transform.position, range);
        Transform bestTarget = null;
        float closestDistSqr = Mathf.Infinity;

        foreach (var hit in hits)
        {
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
        return bestTarget;
    }
}
