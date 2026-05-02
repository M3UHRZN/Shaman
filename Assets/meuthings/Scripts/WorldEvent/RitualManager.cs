using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Ayin (Ritual) dünya olayı yöneticisi.
/// NPC spawn, state machine, dalga yönetimi ve tüm ritual akışını kontrol eder.
/// ChangeState() pattern ile tüm state geçişleri tek noktadan yönetilir.
///
/// Sistem kontrolü (hareket, build, saldırı, spawner) GameStateManager profilleri
/// tarafından yapılır. RitualManager sadece ritual-spesifik mantığı yönetir.
/// </summary>
public class RitualManager : MonoBehaviour
{
    public static RitualManager Instance { get; private set; }

    public enum RitualState
    {
        INACTIVE,
        NPC_SPAWNED,
        RITUAL_STARTING,
        PREPARATION,
        PLAYER_LOCKED,
        WAVE_ACTIVE,
        WAVE_COMPLETE,
        RITUAL_COMPLETE
    }

    [Header("Ritual Verisi")]
    [SerializeField] private RitualData _ritualData;

    [Header("NPC Spawn Ayarları")]
    [Tooltip("NPC spawn kontrol aralığı (saniye)")]
    [SerializeField] private float _npcSpawnInterval = 60f;

    [Tooltip("Her kontrolde NPC spawn olma şansı (0-1)")]
    [SerializeField] [Range(0f, 1f)] private float _npcSpawnChance = 0.3f;

    [Tooltip("NPC prefab'ı (RitualNPC component'li)")]
    [SerializeField] private GameObject _npcPrefab;

    [Header("Harita Sınırları")]
    [SerializeField] private Vector2 _mapCenter = Vector2.zero;
    [SerializeField] private Vector2 _mapSize = new Vector2(100f, 100f);

    [Header("UI")]
    [SerializeField] private RitualUI _ritualUI;

    [Header("Hover Efekti")]
    [Tooltip("Oyuncunun NPC'nin kaç metre üstünde uçacağı")]
    [SerializeField] private float _hoverHeight = 2.5f;

    [Tooltip("Yukarı-aşağı salınım mesafesi")]
    [SerializeField] private float _hoverAmplitude = 0.3f;

    [Tooltip("Salınım hızı (Hz)")]
    [SerializeField] private float _hoverFrequency = 1.5f;

    // Runtime state
    private RitualState _currentState = RitualState.INACTIVE;
    private float _nextNPCSpawnCheck;
    private RitualNPC _activeNPC;
    private Vector3 _ritualCenter;
    private int _currentWave;
    private float _stateTimer;
    private bool _isFirstPreparation;
    private IsometricCharacterController _playerController;

    // Dalga
    private float _waveTimer;
    private Coroutine _waveSpawnCoroutine;

    // Hover efekti
    private bool _isPlayerHovering;
    private CharacterController _playerCharacterController;
    private float _hoverStartTime;

    public RitualState CurrentState => _currentState;
    public bool IsRitualActive => _currentState != RitualState.INACTIVE && _currentState != RitualState.NPC_SPAWNED;

    // ============================================================
    // LIFECYCLE
    // ============================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        _playerController = FindFirstObjectByType<IsometricCharacterController>();
        _nextNPCSpawnCheck = Time.time + _npcSpawnInterval;

        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnPlayerDeath += OnPlayerDeath;

        RitualNPC.OnNPCDeath += OnNPCDeath;
    }

    private void OnDestroy()
    {
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnPlayerDeath -= OnPlayerDeath;

        RitualNPC.OnNPCDeath -= OnNPCDeath;
    }

    // ============================================================
    // STATE MACHINE
    // ============================================================

    private void Update()
    {
        switch (_currentState)
        {
            case RitualState.INACTIVE:
                UpdateInactive();
                break;
            case RitualState.PREPARATION:
                UpdatePreparation();
                break;
            case RitualState.WAVE_ACTIVE:
                UpdateWaveActive();
                break;
        }
    }

    private void ChangeState(RitualState newState)
    {
        if (_currentState == newState) return;

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: {_currentState} → {newState}");
        #endif

        _currentState = newState;
        EnterState(newState);
    }

    private void EnterState(RitualState state)
    {
        switch (state)
        {
            case RitualState.RITUAL_STARTING:  DoRitualStarting();     break;
            case RitualState.PREPARATION:      DoEnterPreparation();   break;
            case RitualState.PLAYER_LOCKED:    DoEnterPlayerLocked();  break;
            case RitualState.WAVE_ACTIVE:      DoEnterWaveActive();    break;
            case RitualState.WAVE_COMPLETE:    DoWaveComplete();       break;
            case RitualState.RITUAL_COMPLETE:  DoRitualComplete();     break;
        }
    }

    // ============================================================
    // STATE: INACTIVE
    // ============================================================

    private void UpdateInactive()
    {
        if (Time.time < _nextNPCSpawnCheck) return;
        _nextNPCSpawnCheck = Time.time + _npcSpawnInterval;

        if (_activeNPC != null) return;

        if (Random.value <= _npcSpawnChance)
            SpawnNPC();
    }

    private void SpawnNPC()
    {
        if (_npcPrefab == null)
        {
            #if UNITY_EDITOR
            Debug.LogWarning("RitualManager: NPC prefab atanmamış!");
            #endif
            return;
        }

        float x = Random.Range(_mapCenter.x - _mapSize.x / 2f, _mapCenter.x + _mapSize.x / 2f);
        float z = Random.Range(_mapCenter.y - _mapSize.y / 2f, _mapCenter.y + _mapSize.y / 2f);

        GameObject npcObj = Instantiate(_npcPrefab, new Vector3(x, 0f, z), Quaternion.identity);
        _activeNPC = npcObj.GetComponent<RitualNPC>();

        if (_activeNPC == null)
        {
            #if UNITY_EDITOR
            Debug.LogError("RitualManager: NPC prefab'ında RitualNPC component'i yok!");
            #endif
            Destroy(npcObj);
            return;
        }

        if (_ritualData != null)
            _activeNPC.SetMaxHP(_ritualData.npcMaxHP);

        ChangeState(RitualState.NPC_SPAWNED);
    }

    // ============================================================
    // PUBLIC: RitualNPC tarafından çağrılır
    // ============================================================

    public void StartRitual(Vector3 npcPosition)
    {
        if (IsRitualActive) return;

        if (_ritualData == null)
        {
            #if UNITY_EDITOR
            Debug.LogError("RitualManager: RitualData atanmamış!");
            #endif
            return;
        }

        if (_ritualData.enemyTypes == null || _ritualData.enemyTypes.Length == 0)
        {
            #if UNITY_EDITOR
            Debug.LogError("RitualManager: RitualData'da düşman tipi tanımlı değil!");
            #endif
            return;
        }

        if (_playerController == null)
            _playerController = FindFirstObjectByType<IsometricCharacterController>();

        _ritualCenter = npcPosition;
        _currentWave = 0;
        _isFirstPreparation = true;

        ChangeState(RitualState.RITUAL_STARTING);
    }

    // ============================================================
    // STATE: RITUAL_STARTING
    // ============================================================

    private void DoRitualStarting()
    {
        // Yakın düşmanları aggro'ya al
        if (EnemyGPUManager.Instance != null)
        {
            var aggroBuffer = new List<EnemyProxy>();
            EnemyGPUManager.Instance.GetEnemiesInRadius(_ritualCenter, _ritualData.boundaryRadius, aggroBuffer);
            foreach (var proxy in aggroBuffer)
                EnemyGPUManager.Instance.ForceAggro(proxy.gpuIndex);
        }

        if (_ritualUI != null)
            _ritualUI.ShowAnnouncement("Ayin Başladı!", 3f);

        if (_activeNPC != null)
            _activeNPC.SetTargetable(true);

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Ritual_Preparation);

        ChangeState(RitualState.PREPARATION);
    }

    // ============================================================
    // STATE: PREPARATION
    // ============================================================

    private void DoEnterPreparation()
    {
        _stateTimer = _isFirstPreparation
            ? _ritualData.firstPreparationTime
            : _ritualData.preparationTime;

        _isFirstPreparation = false;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Ritual_Preparation);

        string message = _currentWave == 0 ? "Kulelerinizi yerleştirin!" : "Sonraki dalgaya hazırlanın!";

        if (_ritualUI != null)
            _ritualUI.ShowPreparationUI(true, message);
    }

    private void UpdatePreparation()
    {
        _stateTimer -= Time.deltaTime;

        if (_ritualUI != null)
            _ritualUI.UpdatePreparationTimer(_stateTimer);

        if (_stateTimer <= 0f)
        {
            if (_ritualUI != null)
                _ritualUI.ShowPreparationUI(false);

            ChangeState(RitualState.PLAYER_LOCKED);
        }
    }

    // ============================================================
    // STATE: PLAYER_LOCKED
    // ============================================================

    private void DoEnterPlayerLocked()
    {
        // NOT: GameState.Ritual_Wave'e gecisi NPC'ye ulasinca yapiyoruz
        // Cunku Ritual_Wave durumunda karakterin hareket yetenegi kesilir (movementEnabled = false)
        // Eger burada kapatirsak, MoveToTarget komutu calismaz.

        if (_playerController != null)
        {
            // Oyuncu zaten ritual center'ına yakınsa (hover'dan yeni indi) direkt geç
            float dist = Vector3.Distance(_playerController.transform.position, _ritualCenter);
            if (dist <= 2.5f)
            {
                OnPlayerReachedNPC();
                return;
            }
            _playerController.MoveToTarget(_ritualCenter, 1.5f, OnPlayerReachedNPC);
        }
        else
            OnPlayerReachedNPC();
    }

    private void OnPlayerReachedNPC()
    {
        if (_currentState != RitualState.PLAYER_LOCKED) return;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Ritual_Wave);

        _currentWave++;

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: Oyuncu NPC'ye ulaştı - Dalga {_currentWave} başlatılıyor!");
        #endif

        ChangeState(RitualState.WAVE_ACTIVE);
    }

    // ============================================================
    // STATE: WAVE_ACTIVE
    // ============================================================

    private void DoEnterWaveActive()
    {
        _waveTimer = _ritualData.waveDuration;

        if (_ritualUI != null)
        {
            _ritualUI.ShowWaveInfo(true);
            _ritualUI.UpdateWaveInfo(_currentWave, _ritualData.totalWaves, Mathf.CeilToInt(_waveTimer));
        }

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: Dalga {_currentWave}/{_ritualData.totalWaves} - {_ritualData.waveDuration}s");
        #endif

        StartPlayerHover();

        // Dalga düşmanlarını spawn etmeye başla
        _waveSpawnCoroutine = StartCoroutine(SpawnRitualWaveEnemies());
    }

    private IEnumerator SpawnRitualWaveEnemies()
    {
        if (_ritualData == null || EnemyGPUManager.Instance == null) yield break;

        int enemyCount = _ritualData.CalculateEnemyCount(_currentWave, Time.time);
        
        #if UNITY_EDITOR
        Debug.Log($"RitualManager: Dalga {_currentWave} için {enemyCount} düşman spawn ediliyor.");
        #endif

        for (int i = 0; i < enemyCount; i++)
        {
            if (_currentState != RitualState.WAVE_ACTIVE) yield break;

            // Eğer max kapasiteye ulaşıldıysa biraz bekle (GPU buffer güvenliği vs.)
            while (EnemyGPUManager.Instance.ActiveCount >= EnemyGPUManager.Instance.MaxEnemies - 10)
            {
                if (_currentState != RitualState.WAVE_ACTIVE) yield break;
                yield return new WaitForSeconds(1f);
            }

            EnemyData enemyData = _ritualData.enemyTypes[Random.Range(0, _ritualData.enemyTypes.Length)];
            
            // Spawn pozisyonu: ritual alanı sınırında rastgele bir açıda
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = _ritualData.boundaryRadius;
            Vector3 spawnPos = _ritualCenter + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

            EnemyGPUManager.Instance.SpawnEnemy(enemyData, spawnPos);
            
            // Çok küçük bir gecikme ekleyerek oyunun donmasını (spike) engelle
            // Paralel ajanlar mantığına benzer, coroutine ile akıcı spawn sağlanır
            yield return new WaitForSeconds(0.1f); 
        }
    }

    private void StopRitualSpawning()
    {
        if (_waveSpawnCoroutine != null)
        {
            StopCoroutine(_waveSpawnCoroutine);
            _waveSpawnCoroutine = null;
        }
    }

    private void UpdateWaveActive()
    {
        _waveTimer -= Time.deltaTime;

        if (_ritualUI != null)
            _ritualUI.UpdateWaveInfo(_currentWave, _ritualData.totalWaves, Mathf.CeilToInt(_waveTimer));

        UpdatePlayerHover();

        if (_waveTimer <= 0f)
            ChangeState(RitualState.WAVE_COMPLETE);
    }

    // ============================================================
    // STATE: WAVE_COMPLETE
    // ============================================================

    private void DoWaveComplete()
    {
        StopPlayerHover();
        StopRitualSpawning();

        if (_ritualUI != null)
            _ritualUI.ShowWaveInfo(false);

        if (_currentWave >= _ritualData.totalWaves)
            ChangeState(RitualState.RITUAL_COMPLETE);
        else
            ChangeState(RitualState.PREPARATION);
    }

    // ============================================================
    // STATE: RITUAL_COMPLETE
    // ============================================================

    private void DoRitualComplete()
    {
        #if UNITY_EDITOR
        Debug.Log("RitualManager: Ayin tamamlandı!");
        #endif

        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.AddGold(_ritualData.goldReward);
            PlayerStats.Instance.AddSoul(_ritualData.soulReward);
            PlayerStats.Instance.AddXP(_ritualData.xpReward);
        }

        if (_ritualData.completionLootTable != null && PlayerInventory.Instance != null)
        {
            foreach (var entry in _ritualData.completionLootTable.entries)
            {
                if (entry.item == null) continue;
                if (Random.value > entry.dropChance) continue;

                int amount = Random.Range(entry.minAmount, entry.maxAmount + 1);
                if (amount > 0)
                    PlayerInventory.Instance.AddItem(entry.item, amount);
            }
        }

        if (_ritualUI != null)
        {
            _ritualUI.ShowCompletion(
                $"Ayin Tamamlandı!\n+{_ritualData.goldReward} Altın  +{_ritualData.soulReward} Ruh  +{_ritualData.xpReward} XP",
                5f
            );
        }

        CleanupRitual();
    }

    // ============================================================
    // BAŞARISIZLIK
    // ============================================================

    private void OnPlayerDeath()
    {
        if (!IsRitualActive) return;

        #if UNITY_EDITOR
        Debug.Log("RitualManager: Oyuncu öldü - Ayin iptal!");
        #endif

        HandleRitualFailure("Oyuncu Öldü! Ayin Başarısız!");
    }

    private void OnNPCDeath(RitualNPC npc)
    {
        if (!IsRitualActive) return;

        #if UNITY_EDITOR
        Debug.Log("RitualManager: NPC öldü - Ayin başarısız!");
        #endif

        HandleRitualFailure("NPC Öldü! Ayin Başarısız!");
    }

    private void HandleRitualFailure(string message)
    {
        if (_ritualUI != null)
            _ritualUI.ShowAnnouncement(message, 3f);

        if (PlayerStats.Instance != null)
            PlayerStats.Instance.ModifyMana(-PlayerStats.Instance.CurrentMana);

        DestroyAllTowers();
        CleanupRitual();
    }

    private void DestroyAllTowers()
    {
        if (GridSystem.Instance == null) return;

        foreach (Tower tower in GridSystem.Instance.GetAllTowers())
        {
            if (tower == null) continue;

            Vector2Int gridPos = GridSystem.Instance.WorldToGrid(tower.transform.position);
            GridSystem.Instance.RemoveTower(gridPos);

            if (SpatialGrid.Instance != null)
                SpatialGrid.Instance.RemoveTower(tower);

            Destroy(tower.gameObject);
        }
    }

    // ============================================================
    // TEMİZLİK
    // ============================================================

    private void CleanupRitual()
    {
        StopPlayerHover();
        StopRitualSpawning();

        if (_playerController != null)
            _playerController.CancelAutoMove();

        if (_activeNPC != null)
        {
            _activeNPC.SetTargetable(false);
            Destroy(_activeNPC.gameObject);
            _activeNPC = null;
        }

        if (_ritualUI != null)
            _ritualUI.HideAll();

        // Hayatta kalan tüm düşmanları aggro'da tut (ritual bitince sıfırlanmasın)
        if (EnemyGPUManager.Instance != null)
            EnemyGPUManager.Instance.ForceAggroAll();

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.FreeRoam);

        _currentState = RitualState.INACTIVE;
        _nextNPCSpawnCheck = Time.time + _npcSpawnInterval;
    }

    // ============================================================
    // HOVER EFEKTİ
    // ============================================================

    private void StartPlayerHover()
    {
        if (_playerController == null || _activeNPC == null) return;
        if (_isPlayerHovering) return;

        _isPlayerHovering = true;
        _hoverStartTime = Time.time;

        _playerCharacterController = _playerController.Controller;
        if (_playerCharacterController != null)
            _playerCharacterController.enabled = false;

        Vector3 npcPos = _activeNPC.transform.position;
        _playerController.transform.position = new Vector3(npcPos.x, npcPos.y + _hoverHeight, npcPos.z);
    }

    private void UpdatePlayerHover()
    {
        if (!_isPlayerHovering || _playerController == null || _activeNPC == null) return;

        float elapsed = Time.time - _hoverStartTime;
        float sineOffset = Mathf.Sin(elapsed * _hoverFrequency * 2f * Mathf.PI) * _hoverAmplitude;

        Vector3 npcPos = _activeNPC.transform.position;
        _playerController.transform.position = new Vector3(
            npcPos.x,
            npcPos.y + _hoverHeight + sineOffset,
            npcPos.z
        );
    }

    private void StopPlayerHover()
    {
        if (!_isPlayerHovering) return;
        _isPlayerHovering = false;

        if (_playerCharacterController != null)
        {
            if (_playerController != null)
            {
                Vector3 landPos = _playerController.transform.position;
                landPos.y = 0f;
                _playerController.transform.position = landPos;
            }

            _playerCharacterController.enabled = true;
            _playerCharacterController = null;
        }
    }

    // ============================================================
    // GIZMOS
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(
            new Vector3(_mapCenter.x, 0f, _mapCenter.y),
            new Vector3(_mapSize.x, 1f, _mapSize.y)
        );

        if (IsRitualActive && _ritualData != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(_ritualCenter, _ritualData.boundaryRadius);
        }
    }
}
