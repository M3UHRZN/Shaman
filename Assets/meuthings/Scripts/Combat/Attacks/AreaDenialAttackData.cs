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

    [Header("Line Pattern Settings")]
    [Tooltip("Line pattern için başlangıç ofseti (player'dan ne kadar ileride başlar)")]
    public float lineStartOffset = 3f;

    [Tooltip("Line pattern için patch'ler arası mesafe çarpanı (patchRadius * bu değer)")]
    public float lineSpacing = 2.2f;

    [Tooltip("Line pattern için patch'ler arası spawn gecikmesi (saniye)")]
    public float lineSpawnDelay = 0.15f;

    [Header("Visual")]
    [Tooltip("Tehlike bölgesi görsel prefabı (VFX, decal, vs.)")]
    public GameObject patchVisualPrefab;

    [Tooltip("Patch VFX ölçeği (Inspector'dan manuel ayarla)")]
    public Vector3 patchVFXScale = Vector3.one;

    [Tooltip("Spawn anı efekti (opsiyonel)")]
    public GameObject spawnEffectPrefab;

    [Tooltip("Spawn VFX ölçeği")]
    public Vector3 spawnVFXScale = Vector3.one;

    public enum SpawnPattern
    {
        Random,     // Player etrafında rastgele
        Circle,     // Player etrafında daire şeklinde
        Line        // Player'ın baktığı yönde çizgi
    }
}
