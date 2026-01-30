using UnityEngine;

/// <summary>
/// Fırlatılabilir mermi saldırısı verisi.
/// Hem saldırı özelliklerini (Hasar, CD) hem de fiziksel yörünge ayarlarını içerir.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Projectile Attack")]
public class ProjectileAttackData : AttackData
{
    [Header("Projectile Settings")]
    public int projectileCount = 1;
    [Tooltip("Çoklu mermi atarken aradaki gecikme (saniye)")]
    public float delayBetweenShots = 0.1f;

    [Header("Trajectory & Physics")]
    [Tooltip("Merminin hız sabiti (Birim/Saniye).")]
    public float baseSpeed = 15f; 
    
    [Tooltip("Merminin yüksekliğini belirleyen eğri (0'dan 1'e).")]
    public AnimationCurve trajectoryCurve = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.5f, 1), new Keyframe(1, 0));
    
    [Tooltip("Maksimum kavis yüksekliği.")]
    public float arcHeight = 2.0f;
    
    [Tooltip("Uzaklığa göre kavis büyüsün mü?")]
    public bool scaleArcWithDistance = true;

    [Header("Speed Modulation")]
    [Tooltip("Zaman içinde hız değişimi (0'dan 1'e). Boş bırakılırsa sabit hız.")]
    public AnimationCurve speedCurve;

    [Header("Homing")]
    [Tooltip("Mermi hareketli hedefleri takip etsin mi?")]
    public bool enableHoming = false;

    [Tooltip("Takip şiddeti. 0 = takip yok, 1 = agresif takip.")]
    [Range(0f, 1f)]
    public float homingStrength = 0.5f;

    [Header("Impact VFX")]
    [Tooltip("Mermi hedefe çarptığında gösterilecek VFX")]
    public GameObject impactVFXPrefab;

    [Tooltip("Impact VFX ölçeği")]
    public Vector3 impactVFXScale = Vector3.one;

    [Tooltip("Impact VFX süresi (saniye)")]
    public float impactVFXDuration = 1.5f;

    // NOT: Spread/Shotgun saldırıları için SpreadAttackData kullanın.
    // Bu sınıf sadece tek hedefli veya çoklu ardışık mermi için.
}
