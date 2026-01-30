using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class OrbDamageDealer : MonoBehaviour
{
    private float _damage;
    private float _hitCooldown = 0.5f;
    private Dictionary<Enemy, float> _hitCooldowns = new Dictionary<Enemy, float>();

    public void Initialize(float dmg, float hitCooldown = 0.5f)
    {
        _damage = dmg;
        _hitCooldown = hitCooldown;
    }
    
    private void Update()
    {
        // Cooldown temizleme
        List<Enemy> toRemove = new List<Enemy>();
        foreach (var kvp in _hitCooldowns)
        {
            if (Time.time >= kvp.Value) toRemove.Add(kvp.Key);
        }
        foreach (var e in toRemove) _hitCooldowns.Remove(e);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Collider bazen child objede olabilir, parent'a da bak
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null && !enemy.IsDead)
        {
            // Hasar ver (saniyede 2 vuruş limiti mesela 0.5f)
            if (!_hitCooldowns.ContainsKey(enemy))
            {
                enemy.TakeDamage(_damage);
                _hitCooldowns[enemy] = Time.time + _hitCooldown;
            }
        }
    }
}
