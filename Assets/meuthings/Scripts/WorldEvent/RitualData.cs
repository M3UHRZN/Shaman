using UnityEngine;

/// <summary>
/// Ayin (Ritual) dünya olayı için yapılandırma verisi.
/// </summary>
[CreateAssetMenu(fileName = "New Ritual Data", menuName = "Shaman/Ritual Data")]
public class RitualData : ScriptableObject
{
    [Header("Dalga Ayarları")]
    [Tooltip("Toplam dalga sayısı")]
    public int totalWaves = 3;

    [Tooltip("İlk dalga temel düşman sayısı")]
    public int baseEnemiesPerWave = 10;

    [Tooltip("Zorluk artış formülü")]
    public EnemySpawner.WaveScalingType scalingType = EnemySpawner.WaveScalingType.Linear;

    [Tooltip("LINEAR: Her dalga eklenecek düşman")]
    public int linearIncrease = 5;

    [Tooltip("POLYNOMIAL: Kuvvet çarpanı")]
    public float polynomialPower = 1.5f;

    [Tooltip("EXPONENTIAL: Çarpım katsayısı")]
    public float exponentialFactor = 1.3f;

    [Header("Düşman Tipleri")]
    [Tooltip("Bu ritual için kullanılacak düşman tipleri")]
    public EnemyData[] enemyTypes;

    [Header("Süre Ayarları")]
    [Tooltip("İlk hazırlık süresi (saniye) - daha uzun")]
    public float firstPreparationTime = 30f;

    [Tooltip("Dalgalar arası hazırlık süresi (saniye)")]
    public float preparationTime = 20f;

    [Tooltip("Her dalganın aktif süresi (saniye) — süre dolunca dalga biter")]
    public float waveDuration = 60f;

    [Header("NPC Ayarları")]
    [Tooltip("NPC'nin maksimum canı")]
    public float npcMaxHP = 200f;

    [Header("Sınır")]
    [Tooltip("Ayin alanı yarıçapı")]
    public float boundaryRadius = 15f;

    [Header("Zorluk Ölçeklendirmesi")]
    [Tooltip("Oyun süresine göre zorluk çarpanı (saniye). Ör: 300 = her 5dk +%100 düşman")]
    public float timeScalingFactor = 300f;

    [Header("Item Ödülleri")]
    [Tooltip("Ritual bitince verilecek itemlar (null ise item ödülü yok)")]
    public LootTableData completionLootTable;

    [Header("Ödüller")]
    [Tooltip("Tamamlama altın ödülü")]
    public int goldReward = 100;

    [Tooltip("Tamamlama ruh ödülü")]
    public int soulReward = 20;

    [Tooltip("Tamamlama XP ödülü")]
    public float xpReward = 200f;

    /// <summary>
    /// Belirtilen dalga için düşman sayısını hesaplar (zaman çarpanı dahil).
    /// </summary>
    public int CalculateEnemyCount(int wave, float gameTime)
    {
        if (wave <= 1)
        {
            float timeMultiplier = 1f + (gameTime / timeScalingFactor);
            return Mathf.Max(1, Mathf.RoundToInt(baseEnemiesPerWave * timeMultiplier));
        }

        int waveIndex = wave - 1;
        float result = baseEnemiesPerWave;

        switch (scalingType)
        {
            case EnemySpawner.WaveScalingType.Linear:
                result = baseEnemiesPerWave + (waveIndex * linearIncrease);
                break;

            case EnemySpawner.WaveScalingType.Polynomial:
                float multiplier = Mathf.Max(1f, baseEnemiesPerWave / 5f);
                result = baseEnemiesPerWave + (Mathf.Pow(waveIndex, polynomialPower) * multiplier);
                break;

            case EnemySpawner.WaveScalingType.Exponential:
                result = baseEnemiesPerWave * Mathf.Pow(exponentialFactor, waveIndex);
                break;
        }

        // Oyun süresine göre çarpan
        float timeMult = 1f + (gameTime / timeScalingFactor);
        result *= timeMult;

        return Mathf.Max(1, Mathf.RoundToInt(result));
    }
}
