using UnityEngine;

/// <summary>
/// Nova saldırısı verisi.
/// Denizaltı sonarı gibi genişleyen pulse dalgası.
/// Dalga düşmanlara ulaştığında hasar verir (görsel ile senkronize).
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Nova Attack")]
public class NovaAttackData : AttackData
{
    [Header("Nova Settings")]
    [Tooltip("Pulse'ın maksimum yarıçapı (metre)")]
    public float pulseRadius = 8.0f;

    [Tooltip("Pulse'ın merkeden kenara ulaşma süresi (saniye)")]
    [Range(0.2f, 3f)]
    public float pulseDuration = 0.8f;

    [Tooltip("Mesafeye göre hasar azalsın mı? (merkez %100, kenar azalır)")]
    public bool useDamageFalloff = true;

    [Tooltip("Minimum hasar yüzdesi kenarda")]
    [Range(0.1f, 1f)]
    public float minDamageFalloff = 0.5f;

    [Header("Pulse Visual Settings")]
    [Tooltip("Pulse VFX prefab'ı (NovaPulseController ile Quad mesh)")]
    public GameObject pulseVFXPrefab;

    [Tooltip("Pulse halka rengi")]
    public Color pulseColor = new Color(0f, 0.8f, 1f, 1f);

    [Tooltip("Pulse iç parlaklık rengi")]
    public Color coreColor = Color.white;

    [Tooltip("Parlaklık şiddeti")]
    [Range(0.5f, 5f)]
    public float intensity = 2f;

    [Tooltip("Halka kalınlığı (0-1 arası, pulse boyutuna göre)")]
    [Range(0.02f, 0.3f)]
    public float ringWidth = 0.08f;

    [Header("Scale Settings")]
    [Tooltip("VFX'in maksimum ölçeği (pulse radius ile çarpılır)")]
    public Vector3 vfxBaseScale = new Vector3(2f, 2f, 2f);

    [Header("Knockback Settings")]
    [Tooltip("Düşmanları itmek için kuvvet uygulansın mı?")]
    public bool applyKnockback = true;

    [Tooltip("İtme kuvveti")]
    [Range(0f, 50f)]
    public float knockbackForce = 10f;

    [Tooltip("Yukarı doğru kuvvet (havaya kaldırma)")]
    [Range(0f, 20f)]
    public float knockbackUpward = 2f;

    [Tooltip("Mesafeye göre kuvvet azalsın mı? (merkez max, kenar min)")]
    public bool useKnockbackFalloff = true;

    [Tooltip("Minimum kuvvet yüzdesi kenarda")]
    [Range(0.1f, 1f)]
    public float minKnockbackFalloff = 0.3f;

    [Header("Audio (Optional)")]
    [Tooltip("Pulse ses efekti")]
    public AudioClip pulseSound;

    [Range(0f, 1f)]
    public float soundVolume = 0.5f;
}
