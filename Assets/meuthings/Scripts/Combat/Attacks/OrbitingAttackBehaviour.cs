using System.Collections.Generic;
using UnityEngine;

public class OrbitingAttackBehaviour : AttackBehaviour
{
    private OrbitingAttackData _data;
    private List<GameObject> _activeOrbs = new List<GameObject>();
    private float _rotationAngle = 0f;
    
    public override AttackData BaseData => _data;

    public void SetData(OrbitingAttackData data)
    {
        _data = data;
        Initialize(data);
        RefreshOrbs();
    }

    private void RefreshOrbs()
    {
        // Eski orbları temizle
        foreach (var orb in _activeOrbs)
        {
            if (SimpleObjectPool.Instance != null && orb != null)
                SimpleObjectPool.Instance.ReturnToPool(orb);
            else if (orb != null)
                Destroy(orb);
        }
        _activeOrbs.Clear();

        if (_data == null || _data.visualPrefab == null) return;

        if (SimpleObjectPool.Instance == null)
        {
            Debug.LogError("SimpleObjectPool Instance is null! Sahneye SimpleObjectPool eklediğinden emin ol.");
            return;
        }

        // Yeni orbları spawna
        for (int i = 0; i < _data.orbCount; i++)
        {
            // Pozisyon Update'de ayarlanacak
            GameObject orb = SimpleObjectPool.Instance.SpawnFromPool(_data.visualPrefab, transform.position, Quaternion.identity);
            
            // --- FİZİK AYARLARI (Otomatik) ---
            // 1. Collider Var mı?
            Collider col = orb.GetComponent<Collider>();
            if (col == null) 
            {
                col = orb.AddComponent<SphereCollider>();
                (col as SphereCollider).radius = 0.5f; // Varsayılan boyut
            }
            col.isTrigger = true; // Hasar için Trigger olmalı

            // 2. Rigidbody Var mı? (Trigger'ın çalışması için gerekli)
            Rigidbody rb = orb.GetComponent<Rigidbody>();
            if (rb == null) rb = orb.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true; // Fizik motoru değil biz hareket ettiriyoruz
            
            // Orb'a hasar verici script ekle
            OrbDamageDealer dealer = orb.GetComponent<OrbDamageDealer>();
            if (dealer == null) dealer = orb.AddComponent<OrbDamageDealer>();

            // Upgrade multiplier dahil hasar
            float effectiveDamage = GetEffectiveDamage();
            dealer.Initialize(effectiveDamage, _data.hitCooldown);

            _activeOrbs.Add(orb);
        }
    }

    public override void Tick()
    {
        // Orbit always active logic? Or cooldown based?
        // Genelde Orbit hep döner, hasar vurma aralığı vardır.
        // Basitlik için: Orblar hep döner ve çarptığına vurur. Cooldown damage tick rate olsun.
        
        base.Tick(); // Cooldown hasar vurma sıklığını yönetir
        
        if (_data == null) return;

        // Dönme hareketi
        _rotationAngle += _data.rotationSpeed * Time.deltaTime;
        if (_rotationAngle >= 360f) _rotationAngle -= 360f;

        float angleStep = 360f / _activeOrbs.Count;

        for (int i = 0; i < _activeOrbs.Count; i++)
        {
            if (_activeOrbs[i] == null) continue;

            float currentAngle = _rotationAngle + (angleStep * i);
            float rad = currentAngle * Mathf.Deg2Rad;

            Vector3 offset = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad)) * _data.orbitRadius;
            _activeOrbs[i].transform.position = transform.position + offset + Vector3.up * 1.0f;
            _activeOrbs[i].transform.rotation = Quaternion.AngleAxis(-currentAngle, Vector3.up); // Yüze bakması için
        }
    }

    protected override void TryAttack()
    {
        // Burada özel bir şey yapmaya gerek yok, hasar çarpışma ile verilecek.
        // Ancak belki hasar resetlemek için kullanılabilir.
    }

    /// <summary>
    /// Global upgrade uygulandığında orbları yenile (hasar güncellemesi için).
    /// </summary>
    public override void OnGlobalUpgradeApplied(PlayerAttackUpgradeData upgrade)
    {
        base.OnGlobalUpgradeApplied(upgrade);

        // Orbların hasarını güncelle
        float effectiveDamage = GetEffectiveDamage();

        foreach (var orb in _activeOrbs)
        {
            if (orb == null) continue;

            OrbDamageDealer dealer = orb.GetComponent<OrbDamageDealer>();
            if (dealer != null)
            {
                dealer.Initialize(effectiveDamage, _data.hitCooldown);
            }
        }
    }

    #region Gizmos

    private void OnDrawGizmosSelected()
    {
        if (_data == null) return;

        // Orbit yarıçapını göster
        Gizmos.color = Color.magenta;

        // Orbit dairesi (XZ düzleminde)
        int segments = 36;
        float angleStep = 360f / segments;
        Vector3 prevPoint = transform.position + new Vector3(_data.orbitRadius, 1f, 0);

        for (int i = 1; i <= segments; i++)
        {
            float angle = angleStep * i * Mathf.Deg2Rad;
            Vector3 point = transform.position + new Vector3(
                Mathf.Cos(angle) * _data.orbitRadius,
                1f,
                Mathf.Sin(angle) * _data.orbitRadius
            );
            Gizmos.DrawLine(prevPoint, point);
            prevPoint = point;
        }

        // Orb pozisyonlarını göster
        if (_data.orbCount > 0)
        {
            float orbAngleStep = 360f / _data.orbCount;
            for (int i = 0; i < _data.orbCount; i++)
            {
                float angle = orbAngleStep * i * Mathf.Deg2Rad;
                Vector3 orbPos = transform.position + new Vector3(
                    Mathf.Cos(angle) * _data.orbitRadius,
                    1f,
                    Mathf.Sin(angle) * _data.orbitRadius
                );
                Gizmos.DrawWireSphere(orbPos, 0.3f);
            }
        }
    }

    #endregion
}
    

