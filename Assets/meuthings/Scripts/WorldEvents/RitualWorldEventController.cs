using System.Collections;
using UnityEngine;

public class RitualWorldEventController : MonoBehaviour
{
    public enum RitualPhase
    {
        Idle,
        Preparation,
        MoveToNpc,
        Wave,
        Intermission,
        Completed
    }

    [Header("Referanslar")]
    [SerializeField] private RitualEventConfig config;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private RitualUIController ritualUI;

    [Header("Runtime")]
    [SerializeField] private RitualPhase currentPhase = RitualPhase.Idle;

    private Coroutine _eventRoutine;

    public RitualPhase CurrentPhase => currentPhase;

    private void Awake()
    {
        if (enemySpawner == null)
        {
            enemySpawner = EnemySpawner.Instance;
        }
    }

    public void StartRitualEvent()
    {
        if (_eventRoutine != null)
        {
            StopCoroutine(_eventRoutine);
        }

        if (config == null || config.waves == null || config.waves.Length == 0)
        {
            Debug.LogWarning("RitualWorldEventController: Config veya wave bilgisi eksik.");
            return;
        }

        if (enemySpawner == null)
        {
            Debug.LogWarning("RitualWorldEventController: EnemySpawner referansı eksik.");
            return;
        }

        _eventRoutine = StartCoroutine(RunRitualEvent());
    }

    private IEnumerator RunRitualEvent()
    {
        yield return RunTimedPhase(RitualPhase.Preparation, config.preparationDuration, "Ayine Hazırlan");

        if (config.moveToNpcDuration > 0f)
        {
            yield return RunTimedPhase(RitualPhase.MoveToNpc, config.moveToNpcDuration, "NPC'ye Git");
        }

        int waveCount = config.singleWaveMode ? 1 : config.waves.Length;

        for (int waveIndex = 0; waveIndex < waveCount; waveIndex++)
        {
            RitualEventConfig.RitualWave wave = config.waves[waveIndex];
            SetPhase(RitualPhase.Wave, $"Dalga {waveIndex + 1} Başlıyor");

            if (wave.waveStartDelay > 0f)
            {
                yield return RunCountdown(wave.waveStartDelay);
            }

            float difficultyMultiplier = config.GetDifficultyMultiplier(waveIndex);
            int scaledEnemyCount = Mathf.Max(1, Mathf.RoundToInt(wave.enemyCount * difficultyMultiplier));

            enemySpawner.StartWave(
                waveIndex + 1,
                scaledEnemyCount,
                wave.spawnIntervalOverride,
                wave.enemyTypeSet,
                config.npcSpawnCenter,
                config.npcSpawnSize);

            ritualUI?.SetBottomText($"Dalga {waveIndex + 1} devam ediyor...");

            yield return new WaitUntil(() => !enemySpawner.IsSpawningWave && enemySpawner.ActiveEnemyCount <= 0);

            if (waveIndex < waveCount - 1 && config.intermissionDuration > 0f)
            {
                yield return RunTimedPhase(RitualPhase.Intermission, config.intermissionDuration, "Dalga Arası");
            }
        }

        SetPhase(RitualPhase.Completed, "Ayin Tamamlandı");
        ritualUI?.SetBottomText("0.0s");
        _eventRoutine = null;
    }

    private IEnumerator RunTimedPhase(RitualPhase phase, float duration, string phaseText)
    {
        SetPhase(phase, phaseText);
        yield return RunCountdown(duration);
    }

    private IEnumerator RunCountdown(float duration)
    {
        float timer = duration;
        while (timer > 0f)
        {
            ritualUI?.SetBottomText($"{timer:0.0}s");
            timer -= Time.deltaTime;
            yield return null;
        }

        ritualUI?.SetBottomText("0.0s");
    }

    private void SetPhase(RitualPhase phase, string phaseText)
    {
        currentPhase = phase;
        ritualUI?.SetPhaseFromState(phase, phaseText);
    }
}
