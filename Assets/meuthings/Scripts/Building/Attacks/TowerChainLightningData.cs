using UnityEngine;

/// <summary>
/// Tengri zincir yıldırımı (FUSION_DESIGN §8, satır 1).
/// Normal saldırı cooldown'ından BAĞIMSIZ, kendi periyoduyla tetiklenir.
/// baseCooldown alanı kullanılmaz — periyot chainPeriod'dur.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Tower/Attacks/Chain Lightning")]
public class TowerChainLightningData : TowerAttackData
{
    [Header("Chain Lightning")]
    [Tooltip("Yıldırımın tetiklenme periyodu (saniye).")]
    public float chainPeriod = 3f;

    [Tooltip("İlk hedeften sonraki sıçrama sayısı.")]
    [Min(0)]
    public int chainJumps = 3;

    [Tooltip("Bir hedeften sonrakine sıçrayabileceği azami mesafe.")]
    public float jumpRange = 6f;

    [Tooltip("Her sıçramada hasarın çarpıldığı oran (0.7 = her sıçramada %30 kayıp).")]
    [Range(0.1f, 1f)]
    public float damageFalloffPerJump = 0.7f;

    [Tooltip("Sıçrama başına spawn edilen VFX prefabı (HAVUZLANIR — IPoolable + kendini havuza iade eden bir bileşen gerektirir). ZORUNLU: boşsa yıldırım görünmez.")]
    public GameObject jumpVFXPrefab;

    [Header("Hedef Arama")]
    [Tooltip("Menzilde hedef yokken yeni hedef arama aralığı (saniye). Her frame taramayı önler.")]
    public float targetScanInterval = 0.25f;
}
