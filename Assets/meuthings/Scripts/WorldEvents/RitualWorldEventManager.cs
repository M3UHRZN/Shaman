using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Yardıma muhtaç NPC ile başlayan ritual event akışını yönetir.
/// Akış: NPC spawn -> E ile başlat -> hazırlık süresi -> NPC yanında channel -> wave'ler.
/// </summary>
public class RitualWorldEventManager : MonoBehaviour
{
    [System.Serializable]
    public class RitualWave
    {
        [Min(1)] public int waveNumber = 1;
        [Min(1)] public int enemyCount = 8;
        [Min(0f)] public float intermissionDuration = 10f;
    }

    private enum RitualState
    {
        Inactive,
        WaitingForInteract,
        Preparation,
        Channeling,
        WaveCombat,
        Completed
    }

    [Header("NPC Spawn")]
    [SerializeField] private GameObject ritualNpcPrefab;
    [SerializeField] private Vector2 mapCenter = Vector2.zero;
    [SerializeField] private Vector2 mapSize = new Vector2(80f, 80f);
    [SerializeField] private float npcGroundY = 0f;

    [Header("Interaction")]
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private string promptText = "Yardıma muhtaç biri bulundu! Ayini başlatmak için [E]";

    [Header("Arena")]
    [SerializeField] private Transform arenaCenter;
    [SerializeField] private float arenaRadius = 14f;
    [SerializeField] private GameObject arenaBlockerRoot;

    [Header("Preparation")]
    [SerializeField] private float preparationDuration = 25f;
    [SerializeField] private string preparationText = "Ayin hazırlığı: Kulelerini yerleştir.";

    [Header("Channel")]
    [SerializeField] private float channelDuration = 2.5f;
    [SerializeField] private float npcApproachStopDistance = 1.4f;
    [SerializeField] private string channelingText = "Ayin başlıyor...";

    [Header("Wave Plan")]
    [SerializeField] private List<RitualWave> waves = new List<RitualWave>
    {
        new RitualWave{ waveNumber = 1, enemyCount = 8, intermissionDuration = 10f },
        new RitualWave{ waveNumber = 2, enemyCount = 12, intermissionDuration = 10f },
        new RitualWave{ waveNumber = 3, enemyCount = 18, intermissionDuration = 0f }
    };

    [Header("UI")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text timerText;

    private RitualState _state = RitualState.Inactive;
    private GameObject _spawnedNpc;
    private Transform _player;
    private IsometricCharacterController _playerController;
    private EnemySpawner _enemySpawner;
    private PlayerInput _playerInput;
    private InputAction _interactAction;
    private Coroutine _flowRoutine;

    private void Start()
    {
        _enemySpawner = EnemySpawner.Instance;
        _playerController = FindFirstObjectByType<IsometricCharacterController>();
        _player = _playerController != null ? _playerController.transform : null;

        if (arenaCenter == null)
        {
            arenaCenter = transform;
        }

        BindInput();
        SpawnNpc();

        if (_spawnedNpc == null)
        {
            Debug.LogWarning("RitualWorldEventManager: NPC spawn edilemedi.");
            return;
        }

        if (arenaBlockerRoot != null)
        {
            arenaBlockerRoot.SetActive(false);
        }

        SetState(RitualState.WaitingForInteract, promptText, string.Empty);
    }

    private void OnDestroy()
    {
        if (_interactAction != null)
        {
            _interactAction.performed -= OnInteract;
        }

        if (_enemySpawner != null)
        {
            _enemySpawner.SetSpawnPaused(false);
        }

        if (_playerController != null)
        {
            _playerController.SetMovementLocked(false);
        }
    }

    private void Update()
    {
        if (_player == null || _state == RitualState.Inactive || _state == RitualState.Completed)
        {
            return;
        }

        if (_state != RitualState.WaitingForInteract)
        {
            ConstrainPlayerToArena();
        }
    }

    private void BindInput()
    {
        _playerInput = FindFirstObjectByType<PlayerInput>();
        if (_playerInput == null)
        {
            Debug.LogWarning("RitualWorldEventManager: PlayerInput bulunamadı.");
            return;
        }

        var playerMap = _playerInput.actions.FindActionMap("Player");
        if (playerMap == null)
        {
            Debug.LogWarning("RitualWorldEventManager: Player action map bulunamadı.");
            return;
        }

        _interactAction = playerMap.FindAction("Interact");
        if (_interactAction == null)
        {
            Debug.LogWarning("RitualWorldEventManager: Interact action bulunamadı.");
            return;
        }

        _interactAction.performed += OnInteract;
        _interactAction.Enable();
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (_state != RitualState.WaitingForInteract || _player == null || _spawnedNpc == null)
        {
            return;
        }

        float distance = Vector3.Distance(_player.position, _spawnedNpc.transform.position);
        if (distance > interactDistance)
        {
            SetUi(promptText, $"NPC'ye yaklaş: {distance:0.0}m");
            return;
        }

        BeginRitual();
    }

    private void BeginRitual()
    {
        if (_flowRoutine != null)
        {
            StopCoroutine(_flowRoutine);
        }

        _flowRoutine = StartCoroutine(RitualFlowRoutine());
    }

    private IEnumerator RitualFlowRoutine()
    {
        if (_enemySpawner != null)
        {
            _enemySpawner.SetSpawnPaused(true);
            _enemySpawner.ClearAllEnemies();
        }

        if (arenaBlockerRoot != null)
        {
            arenaBlockerRoot.SetActive(true);
        }

        SetState(RitualState.Preparation, preparationText, preparationDuration.ToString("0"));
        yield return Countdown(preparationDuration, preparationText);

        if (_playerController != null && _spawnedNpc != null)
        {
            SetState(RitualState.Channeling, channelingText, channelDuration.ToString("0.0"));
            bool autoMoveDone = false;
            _playerController.MoveToTarget(_spawnedNpc.transform.position, npcApproachStopDistance, () => autoMoveDone = true);

            float moveTimeout = 8f;
            while (!autoMoveDone && moveTimeout > 0f)
            {
                moveTimeout -= Time.deltaTime;
                yield return null;
            }

            _playerController.SetMovementLocked(true);
            yield return Countdown(channelDuration, channelingText);
            _playerController.SetMovementLocked(false);
        }

        for (int i = 0; i < waves.Count; i++)
        {
            RitualWave wave = waves[i];
            SetState(RitualState.WaveCombat, $"Dalga {wave.waveNumber} başladı!", string.Empty);

            if (_enemySpawner != null)
            {
                _enemySpawner.StartWave(wave.waveNumber, wave.enemyCount);
            }

            yield return WaitWaveComplete();

            bool isLastWave = i >= waves.Count - 1;
            if (!isLastWave && wave.intermissionDuration > 0f)
            {
                SetState(RitualState.Preparation, $"Dalga {wave.waveNumber} tamamlandı. Yeni hazırlık penceresi.", wave.intermissionDuration.ToString("0"));
                yield return Countdown(wave.intermissionDuration, "Yeni dalga öncesi hazırlık");
            }
        }

        if (_enemySpawner != null)
        {
            _enemySpawner.SetSpawnPaused(false);
        }

        if (arenaBlockerRoot != null)
        {
            arenaBlockerRoot.SetActive(false);
        }

        SetState(RitualState.Completed, "Ayin başarıyla tamamlandı!", string.Empty);
    }

    private IEnumerator WaitWaveComplete()
    {
        if (_enemySpawner == null)
        {
            yield break;
        }

        while (_enemySpawner.ActiveEnemyCount > 0)
        {
            SetUi($"Kalan düşman: {_enemySpawner.ActiveEnemyCount}", string.Empty);
            yield return null;
        }
    }

    private IEnumerator Countdown(float duration, string title)
    {
        float remaining = duration;
        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            SetUi(title, Mathf.CeilToInt(Mathf.Max(0f, remaining)).ToString());
            yield return null;
        }

        SetUi(title, "0");
    }

    private void ConstrainPlayerToArena()
    {
        if (_player == null || arenaCenter == null)
        {
            return;
        }

        Vector3 playerPos = _player.position;
        Vector3 centerPos = arenaCenter.position;
        Vector3 flatDelta = playerPos - centerPos;
        flatDelta.y = 0f;

        if (flatDelta.sqrMagnitude <= arenaRadius * arenaRadius)
        {
            return;
        }

        Vector3 clamped = centerPos + flatDelta.normalized * arenaRadius;
        clamped.y = playerPos.y;
        _player.position = clamped;
    }

    private void SpawnNpc()
    {
        if (ritualNpcPrefab == null)
        {
            Debug.LogWarning("RitualWorldEventManager: ritualNpcPrefab atanmamış.");
            return;
        }

        float randomX = Random.Range(mapCenter.x - mapSize.x / 2f, mapCenter.x + mapSize.x / 2f);
        float randomZ = Random.Range(mapCenter.y - mapSize.y / 2f, mapCenter.y + mapSize.y / 2f);
        Vector3 spawnPos = new Vector3(randomX, npcGroundY, randomZ);
        _spawnedNpc = Instantiate(ritualNpcPrefab, spawnPos, Quaternion.identity);
    }

    private void SetState(RitualState nextState, string message, string timer)
    {
        _state = nextState;
        SetUi(message, timer);
    }

    private void SetUi(string message, string timer)
    {
        if (messageText != null)
        {
            messageText.text = message;
        }

        if (timerText != null)
        {
            timerText.text = timer;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 mapSpawnCenter = new Vector3(mapCenter.x, npcGroundY, mapCenter.y);
        Gizmos.DrawWireCube(mapSpawnCenter, new Vector3(mapSize.x, 0.5f, mapSize.y));

        if (arenaCenter != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(arenaCenter.position, arenaRadius);
        }
    }
}
