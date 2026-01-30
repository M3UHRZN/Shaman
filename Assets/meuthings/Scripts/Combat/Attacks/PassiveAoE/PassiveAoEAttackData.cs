using UnityEngine;

/// <summary>
/// Pasif AoE aura saldırısı verisi.
/// Oyuncunun etrafında sürekli aktif alan hasarı.
/// 3 Varyant: Burning Aura, Frost Field, Electric Field
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Passive AoE")]
public class PassiveAoEAttackData : AttackData
{
    [Header("Aura Settings")]
    [Tooltip("Aura tipi")]
    public AuraType auraType = AuraType.Burn;
    
    [Tooltip("Aura yarıçapı (metre)")]
    public float auraRadius = 4f;
    
    [Tooltip("Tick arası süre (saniye)")]
    public float tickRate = 0.5f;
    
    [Tooltip("Her tick'te verilen hasar")]
    public float damagePerTick = 2f;
    
    [Header("Special Effects")]
    [Tooltip("Yavaşlatma yüzdesi (Frost için, 0.3 = %30)")]
    [Range(0f, 0.9f)]
    public float slowPercentage = 0f;
    
    [Tooltip("Yavaşlatma süresi (saniye)")]
    public float slowDuration = 1f;
    
    [Tooltip("Sersemletme şansı (Electric için, 0.1 = %10)")]
    [Range(0f, 1f)]
    public float stunChance = 0f;
    
    [Tooltip("Sersemletme süresi (saniye)")]
    public float stunDuration = 0.5f;
    
    [Header("Visual")]
    [Tooltip("Aura VFX prefab'ı (sürekli aktif efekt)")]
    public GameObject auraVFXPrefab;

    [Tooltip("VFX ölçeği (Inspector'dan manuel ayarla)")]
    public Vector3 vfxScale = Vector3.one;
}

public enum AuraType
{
    Burn,      // Ateş DoT, hızlı tick
    Frost,     // Buz hasarı + yavaşlatma
    Electric   // Şimşek hasarı + sersemletme şansı
}
