using UnityEngine;

/// <summary>
/// Bounce Projectile saldırısı verisi.
/// Hedefler arasında fiziksel olarak zıplayan projectile.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Bounce Projectile")]
public class BounceProjectileData : AttackData
{
    [Header("Bounce Settings")]
    [Tooltip("Maksimum zıplama sayısı")]
    [Range(1, 10)]
    public int bounceCount = 3;
    
    [Tooltip("Her zıplama için maksimum arama mesafesi (metre)")]
    public float bounceRange = 5f;
    
    [Tooltip("Her zıplamada hasar azalma çarpanı (0.8 = %80 hasar)")]
    [Range(0.1f, 1f)]
    public float damageDecayPerBounce = 0.8f;
    
    [Header("Initial Target")]
    [Tooltip("İlk hedefi bulmak için menzil")]
    public float initialRange = 10f;
    
    [Header("Projectile")]
    [Tooltip("Projectile prefab'ı (fiziksel zıplayan top/orb)")]
    public GameObject projectilePrefab;
    
    [Tooltip("Projectile hızı (m/s)")]
    public float projectileSpeed = 15f;
    
    [Tooltip("Projectile ark yüksekliği")]
    public float arcHeight = 1f;

    [Header("Homing (Güdüm)")]
    [Tooltip("Mermi hareketli hedefleri takip etsin mi?")]
    public bool enableHoming = false;

    [Tooltip("Takip şiddeti. 0 = takip yok, 1 = agresif takip.")]
    [Range(0f, 1f)]
    public float homingStrength = 0.5f;

    [Tooltip("Yükseklik eğrisi (0'dan 1'e). Boş bırakılırsa sin eğrisi kullanılır.")]
    public AnimationCurve trajectoryCurve;
    
    [Header("Visual Offsets")]
    [Tooltip("Karakter için projectile başlangıç ofseti")]
    public Vector3 playerOffset = new Vector3(0f, 1f, 0f);
    
    [Tooltip("Düşmanlar için projectile ofseti")]
    public Vector3 enemyOffset = new Vector3(0f, 1f, 0f);
    
    [Header("Impact")]
    [Tooltip("Çarpma VFX prefab'ı")]
    public GameObject impactVFXPrefab;
    
    [Tooltip("Impact VFX süresi")]
    public float impactVFXDuration = 0.5f;
}
