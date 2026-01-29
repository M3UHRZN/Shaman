using UnityEngine;

/// <summary>
/// Alan kontrolü saldırısı: Belirli konumlara tehlikeli bölgeler yerleştirir.
/// </summary>
[CreateAssetMenu(fileName = "NewAreaDenialAttack", menuName = "Shaman/Attacks/Area Denial Attack")]
public class AreaDenialAttackData : AttackData
{
    [Header("Area Denial Settings")]
    [Tooltip("Yerleştirilen tehlike bölgesinin yarıçapı")]
    public float patchRadius = 2f;

    [Tooltip("Bölgenin ne kadar süre kalacağı (saniye)")]
    public float patchDuration = 5f;

    [Tooltip("Hasar verme aralığı (saniye) - 0.2 önerilir")]
    public float damageTickRate = 0.2f;

    [Tooltip("Her tick'te verilecek hasar")]
    public float damagePerTick = 5f;

    [Header("Spawn Settings")]
    [Tooltip("Aynı anda maksimum kaç patch olabilir")]
    public int maxActivePatchCount = 8;

    [Tooltip("Spawn pattern: Random, Circle, Line")]
    public SpawnPattern spawnPattern = SpawnPattern.Random;

    [Tooltip("Player'dan ne kadar uzakta spawn olabilir (Random için)")]
    public float spawnRadius = 8f;

    [Tooltip("Circle pattern için daire yarıçapı")]
    public float circleRadius = 5f;

    [Header("Visual")]
    [Tooltip("Tehlike bölgesi görsel prefabı (VFX, decal, vs.)")]
    public GameObject patchVisualPrefab;

    [Tooltip("Spawn anı efekti (opsiyonel)")]
    public GameObject spawnEffectPrefab;

    public enum SpawnPattern
    {
        Random,     // Player etrafında rastgele
        Circle,     // Player etrafında daire şeklinde
        Line        // Player'ın baktığı yönde çizgi
    }
}
