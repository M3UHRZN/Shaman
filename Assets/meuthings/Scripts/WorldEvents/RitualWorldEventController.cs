using System.Collections;
using UnityEngine;

/// <summary>
/// Ritual world event state akışını tek noktadan yönetir.
/// </summary>
public class RitualWorldEventController : MonoBehaviour
{
    public enum RitualWorldEventState
    {
        Idle,
        NpcSpawned,
        Preparation,
        MoveToNpc,
        Channeling,
        WaveCombat,
        Intermission,
        Completed,
        Failed
    }

    [Header("Ritual Referansları")]
    [SerializeField] private Transform npcTransform;
    [SerializeField] private IsometricCharacterController playerController;
    [SerializeField] private RitualUIController ritualUIController;
    [SerializeField] private RitualBoundaryController ritualBoundaryController;

    [Header("Süreler")]
    [SerializeField] private float preparationDuration = 10f;
    [SerializeField] private float channelingDuration = 3f;
    [SerializeField] private float intermissionDuration = 5f;

    [Header("Wave Ayarları")]
    [SerializeField] private int totalWaveCount = 3;
    [SerializeField] private int baseEnemyCount = 4;
    [SerializeField] private int enemyIncreasePerWave = 2;
    [SerializeField] private float npcArrivalDistance = 2.25f;

    private EnemySpawner _enemySpawner;
    private BuildingManager _buildingManager;
    private RitualWorldEventState _currentState = RitualWorldEventState.Idle;
    private Coroutine _stateRoutine;
    private int _currentWave;

    public RitualWorldEventState CurrentState => _currentState;
    public int CurrentWave => _currentWave;

    private void Awake()
    {
        _enemySpawner = EnemySpawner.Instance;
        _buildingManager = BuildingManager.Instance;

        if (playerController == null)
        {
            playerController = FindFirstObjectByType<IsometricCharacterController>();
        }

        if (ritualUIController == null)
        {
            ritualUIController = FindFirstObjectByType<RitualUIController>();
        }

        if (ritualBoundaryController == null)
        {
            ritualBoundaryController = FindFirstObjectByType<RitualBoundaryController>();
        }

        ApplyStateSideEffects(_currentState);
    }

    private void Update()
    {
        if (_currentState == RitualWorldEventState.MoveToNpc && npcTransform != null && playerController != null)
        {
            float distance = Vector3.Distance(playerController.transform.position, npcTransform.position);
            if (distance <= npcArrivalDistance)
            {
                StartChannelingAndCombat();
            }
        }

        if ((_currentState == RitualWorldEventState.Channeling || _currentState == RitualWorldEventState.WaveCombat) &&
            ritualBoundaryController != null &&
            playerController != null &&
            !ritualBoundaryController.IsInsideBoundary(playerController.transform.position))
        {
            MarkFailed();
        }
    }

    /// <summary>
    /// NPC spawn olduktan sonra çağrılır.
    /// </summary>
    public void NotifyNpcSpawned(Transform spawnedNpc)
    {
        npcTransform = spawnedNpc;
        SetState(RitualWorldEventState.NpcSpawned);
    }

    /// <summary>
    /// NPC ile etkileşimde preparation state'ini başlatır.
    /// </summary>
    public void NotifyNpcInteracted()
    {
        if (_currentState != RitualWorldEventState.NpcSpawned) return;

        SetState(RitualWorldEventState.Preparation);

        if (_stateRoutine != null)
        {
            StopCoroutine(_stateRoutine);
        }

        _stateRoutine = StartCoroutine(PreparationRoutine());
    }

    /// <summary>
    /// Wave tamamlandığında dış sistemlerden çağrılır.
    /// </summary>
    public void NotifyWaveCompleted()
    {
        if (_currentState != RitualWorldEventState.WaveCombat) return;

        if (_enemySpawner != null && _enemySpawner.ActiveEnemyCount > 0) return;

        if (_currentWave >= totalWaveCount)
        {
            SetState(RitualWorldEventState.Completed);
            return;
        }

        SetState(RitualWorldEventState.Intermission);

        if (_stateRoutine != null)
        {
            StopCoroutine(_stateRoutine);
        }

        _stateRoutine = StartCoroutine(IntermissionRoutine());
    }

    public void MarkFailed()
    {
        SetState(RitualWorldEventState.Failed);
    }

    private IEnumerator PreparationRoutine()
    {
        float timer = preparationDuration;
        while (timer > 0f)
        {
            ritualUIController?.UpdatePreparationTimer(timer);
            timer -= Time.deltaTime;
            yield return null;
        }

        SetState(RitualWorldEventState.MoveToNpc);
        MovePlayerToNpc();
    }

    private IEnumerator ChannelingRoutine()
    {
        float timer = channelingDuration;
        while (timer > 0f)
        {
            ritualUIController?.UpdatePreparationTimer(timer);
            timer -= Time.deltaTime;
            yield return null;
        }

        BeginWaveCombat();
    }

    private IEnumerator IntermissionRoutine()
    {
        float timer = intermissionDuration;
        while (timer > 0f)
        {
            ritualUIController?.UpdateIntermissionTimer(timer);
            timer -= Time.deltaTime;
            yield return null;
        }

        StartChannelingAndCombat();
    }

    private void MovePlayerToNpc()
    {
        if (npcTransform == null || playerController == null)
        {
            MarkFailed();
            return;
        }

        playerController.MoveToTarget(npcTransform.position, npcArrivalDistance, StartChannelingAndCombat);
    }

    private void StartChannelingAndCombat()
    {
        if (_currentState != RitualWorldEventState.MoveToNpc && _currentState != RitualWorldEventState.Intermission)
        {
            return;
        }

        SetState(RitualWorldEventState.Channeling);

        if (_stateRoutine != null)
        {
            StopCoroutine(_stateRoutine);
        }

        _stateRoutine = StartCoroutine(ChannelingRoutine());
    }

    private void BeginWaveCombat()
    {
        _currentWave++;
        SetState(RitualWorldEventState.WaveCombat);

        int enemyCount = Mathf.Max(1, baseEnemyCount + ((_currentWave - 1) * enemyIncreasePerWave));
        ritualUIController?.UpdateWaveInfo(_currentWave, totalWaveCount);

        if (_enemySpawner != null)
        {
            _enemySpawner.StartWave(_currentWave, enemyCount);
        }
    }

    private void SetState(RitualWorldEventState newState)
    {
        if (_currentState == newState) return;

        RitualWorldEventState oldState = _currentState;
        _currentState = newState;

        ApplyStateSideEffects(newState);

        #if UNITY_EDITOR
        Debug.Log($"[RitualWorldEventController] State Transition: {oldState} -> {newState}");
        #endif
    }

    private void ApplyStateSideEffects(RitualWorldEventState state)
    {
        bool ritualLocked = state == RitualWorldEventState.Channeling ||
                            state == RitualWorldEventState.WaveCombat ||
                            state == RitualWorldEventState.Intermission;

        _buildingManager?.SetPlacementInputLocked(ritualLocked);
        ritualBoundaryController?.SetBoundaryActive(ritualLocked);
        ritualUIController?.SetVisible(state != RitualWorldEventState.Idle && state != RitualWorldEventState.Failed);
        ritualUIController?.UpdateState(state);

        if (state == RitualWorldEventState.Completed || state == RitualWorldEventState.Failed)
        {
            if (_stateRoutine != null)
            {
                StopCoroutine(_stateRoutine);
                _stateRoutine = null;
            }

            playerController?.CancelAutoMove();
            _buildingManager?.SetPlacementInputLocked(false);
            ritualBoundaryController?.SetBoundaryActive(false);
        }

        if (state == RitualWorldEventState.NpcSpawned)
        {
            _currentWave = 0;
            ritualUIController?.UpdateWaveInfo(_currentWave, totalWaveCount);
        }
    }
}
