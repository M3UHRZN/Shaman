using UnityEngine;

/// <summary>
/// Zincir/Bounce saldırısı verisi.
/// Düşmanlar arasında zıplayarak hasar veren saldırı.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Chain Attack")]
public class ChainAttackData : AttackData
{
    [Header("Chain Settings")]
    
    [Tooltip("Maksimum zincir/bounce sayısı")]
    [Range(1, 10)]
    public int chainCount = 3;
    
    [Tooltip("Her zincir için maksimum arama mesafesi (metre)")]
    public float chainRange = 4f;
    
    [Tooltip("Her zincirde hasar azalma çarpanı (0.7 = %70 hasar)")]
    [Range(0.1f, 1f)]
    public float damageDecayPerChain = 0.7f;
    
    [Tooltip("Zincirler arası görsel gecikme (saniye)")]
    public float chainDelay = 0.1f;
    
    [Header("Initial Target")]
    [Tooltip("İlk hedefi bulmak için menzil")]
    public float initialRange = 10f;
    
    [Header("Visual")]
    [Tooltip("Zincir VFX prefab'ı (Lightning arc, bounce trail vb.)")]
    public GameObject chainVFXPrefab;

    [Tooltip("Karakter için VFX başlangıç ofseti (göğüs hizası vb.)")]
    public Vector3 playerVFXOffset = new Vector3(0f, 1f, 0f);

    [Tooltip("Düşmanlar için VFX ofseti")]
    public Vector3 enemyVFXOffset = new Vector3(0f, 1f, 0f);

    [Tooltip("VFX ölçeği (Inspector'dan manuel ayarla)")]
    public Vector3 vfxScale = Vector3.one;

    [Tooltip("VFX süresi (saniye)")]
    public float vfxDuration = 0.3f;
}

// ChainType enum kaldırıldı - Bounce ve Spread ayrı attack tipleri olarak implement edildi
