using UnityEngine;

/// <summary>
/// Spread/Shotgun saldırı verisi.
/// Mermiler yolda karşılaştıkları ilk düşmana vurur (gerçek shotgun davranışı).
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Spread Attack")]
public class SpreadAttackData : AttackData
{
    [Header("Spread Settings")]
    [Tooltip("Yayılmadaki toplam mermi sayısı")]
    [Range(2, 12)]
    public int projectileCount = 5;

    [Tooltip("Toplam yayılma açısı (derece)")]
    [Range(10f, 120f)]
    public float spreadAngle = 45f;

    [Tooltip("Yayılma tipi")]
    public SpreadPatternType spreadPattern = SpreadPatternType.Shotgun;

    [Tooltip("Her atışta hafif rastgele sapma ekle")]
    public bool randomizeAngles = true;

    [Tooltip("Rastgele sapma miktarı (derece)")]
    [Range(0f, 10f)]
    public float randomVariance = 3f;

    [Header("Projectile Settings")]
    [Tooltip("Mermi hızı")]
    public float projectileSpeed = 20f;

    [Tooltip("Mermi ömrü (saniye) - bu süre sonunda yok olur")]
    public float projectileLifetime = 1.5f;

    [Tooltip("Mermi çarpışma yarıçapı")]
    public float projectileRadius = 0.3f;

    [Header("Visuals")]
    [Tooltip("Mermi prefab'ı (Rigidbody veya transform-based hareket)")]
    public GameObject projectilePrefab;

    [Tooltip("Mermi VFX ölçeği")]
    public Vector3 projectileVFXScale = Vector3.one;

    [Tooltip("Çarpma efekti")]
    public GameObject impactVFXPrefab;

    [Tooltip("Impact VFX ölçeği")]
    public Vector3 impactVFXScale = Vector3.one;

    [Tooltip("Impact VFX süresi")]
    public float impactVFXDuration = 1.5f;
}

public enum SpreadPatternType
{
    Fan,        // Eşit açı dağılımı (örn: 5 mermi: -22.5°, -11.25°, 0°, +11.25°, +22.5°)
    Shotgun,    // Rastgele koni yayılımı
    Burst       // Hepsi aynı yönde, hafif random
}
