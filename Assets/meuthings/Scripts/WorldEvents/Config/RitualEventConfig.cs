using System;
using UnityEngine;

[CreateAssetMenu(fileName = "RitualEventConfig", menuName = "World Events/Ritual Event Config")]
public class RitualEventConfig : ScriptableObject
{
    [Serializable]
    public class RitualWave
    {
        [Min(1)] public int enemyCount = 5;
        [Tooltip("0 veya altıysa EnemySpawner varsayılan spawnInterval değeri kullanılır.")]
        public float spawnIntervalOverride = -1f;
        public EnemyData[] enemyTypeSet;
        [Min(0f)] public float waveStartDelay = 0f;
        [Tooltip("1 = nötr. Her wave için ek çarpan.")]
        [Min(0.1f)] public float waveDifficultyMultiplier = 1f;
    }

    [Header("NPC Spawn Alanı")]
    public Vector3 npcSpawnCenter = Vector3.zero;
    public Vector3 npcSpawnSize = new Vector3(10f, 0f, 10f);

    [Header("Süreler")]
    [Min(0f)] public float preparationDuration = 10f;
    [Tooltip("0 ise bu faz atlanır.")]
    [Min(0f)] public float moveToNpcDuration = 0f;
    [Min(0f)] public float intermissionDuration = 5f;

    [Header("Wave Ayarları")]
    public RitualWave[] waves;
    public bool singleWaveMode = false;

    [Header("Zorluk")]
    [Tooltip("Aktifse her wave için difficultyCurve(waveIndex) değeri kullanılır.")]
    public bool useDifficultyCurve = true;
    public AnimationCurve difficultyCurve = AnimationCurve.Linear(0f, 1f, 5f, 2f);

    public float GetDifficultyMultiplier(int waveIndex)
    {
        if (useDifficultyCurve)
        {
            return Mathf.Max(0.1f, difficultyCurve.Evaluate(waveIndex));
        }

        if (waves == null || waveIndex < 0 || waveIndex >= waves.Length)
        {
            return 1f;
        }

        return Mathf.Max(0.1f, waves[waveIndex].waveDifficultyMultiplier);
    }
}
