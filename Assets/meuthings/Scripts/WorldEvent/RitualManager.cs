using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Ayin (Ritual) dünya olayı yöneticisi.
/// NPC spawn, state machine, dalga yönetimi ve tüm ritual akışını kontrol eder.
/// ChangeState() pattern ile tüm state geçişleri tek noktadan yönetilir.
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

    [Header("Sınır Sistemi")]
    [Tooltip("Duvar prefab'ı (BoxCollider'lı, Assets'ten sürükle)")]
    [SerializeField] private GameObject _wallPrefab;

    [Header("UI")]
    [SerializeField] private RitualUI _ritualUI;

    [Header("Düşman Spawn")]
    [Tooltip("Düşmanlar arası spawn gecikmesi")]
    [SerializeField] private float _enemySpawnInterval = 0.3f;

    // Runtime state
    private RitualState _currentState = RitualState.INACTIVE;
    private float _nextNPCSpawnCheck;
    private RitualNPC _activeNPC;
    private RitualBoundary _activeBoundary;
    private Vector3 _ritualCenter;
    private int _currentWave;
    private float _stateTimer;
    private bool _isFirstPreparation;
    private IsometricCharacterController _playerController;

    // Düşman takibi
    private readonly List<Enemy> _ritualEnemies = new List<Enemy>();
    private bool _isSpawningWave;
    private Coroutine _waveCoroutine;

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

        // Event abonelikleri
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnPlayerDeath += OnPlayerDeath;

        Enemy.OnEnemyDeath += OnEnemyDeath;
        RitualNPC.OnNPCDeath += OnNPCDeath;
    }

    private void OnDestroy()
    {
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnPlayerDeath -= OnPlayerDeath;

        Enemy.OnEnemyDeath -= OnEnemyDeath;
        RitualNPC.OnNPCDeath -= OnNPCDeath;
    }

    // ============================================================
    // STATE MACHINE - Update sadece sürekli güncelleme gerekenleri çalıştırır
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
            // Diğer state'ler: EnterState/ExitState ile yönetilir, Update'de iş yok
        }
    }

    /// <summary>
    /// State geçişi - TEK BİR YERDE YÖNETİLİR.
    /// Enter mantığı burada çalışır (her frame değil, sadece geçiş anında).
    /// </summary>
    private void ChangeState(RitualState newState)
    {
        if (_currentState == newState) return;

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: {_currentState} → {newState}");
        #endif

        _currentState = newState;
        EnterState(newState);
    }

    /// <summary>
    /// State'e giriş mantığı. TEK SEFER çalışır.
    /// </summary>
    private void EnterState(RitualState state)
    {
        switch (state)
        {
            case RitualState.RITUAL_STARTING:
                DoRitualStarting();
                break;
            case RitualState.PREPARATION:
                DoEnterPreparation();
                break;
            case RitualState.PLAYER_LOCKED:
                DoEnterPlayerLocked();
                break;
            case RitualState.WAVE_ACTIVE:
                DoEnterWaveActive();
                break;
            case RitualState.WAVE_COMPLETE:
                DoWaveComplete();
                break;
            case RitualState.RITUAL_COMPLETE:
                DoRitualComplete();
                break;
        }
    }

    // ============================================================
    // STATE: INACTIVE - NPC spawn kontrolü
    // ============================================================

    private void UpdateInactive()
    {
        if (Time.time < _nextNPCSpawnCheck) return;
        _nextNPCSpawnCheck = Time.time + _npcSpawnInterval;

        // Zaten NPC varsa spawn etme (Unity null check - destroyed obje de null döner)
        if (_activeNPC != null) return;

        if (Random.value <= _npcSpawnChance)
        {
            SpawnNPC();
        }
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

        // Harita içinde rastgele konum
        float x = Random.Range(_mapCenter.x - _mapSize.x / 2f, _mapCenter.x + _mapSize.x / 2f);
        float z = Random.Range(_mapCenter.y - _mapSize.y / 2f, _mapCenter.y + _mapSize.y / 2f);
        Vector3 spawnPos = new Vector3(x, 0f, z);

        GameObject npcObj = Instantiate(_npcPrefab, spawnPos, Quaternion.identity);
        _activeNPC = npcObj.GetComponent<RitualNPC>();

        // Prefab'da RitualNPC yoksa → dead state önleme
        if (_activeNPC == null)
        {
            #if UNITY_EDITOR
            Debug.LogError("RitualManager: NPC prefab'ında RitualNPC component'i yok!");
            #endif
            Destroy(npcObj);
            return; // State INACTIVE kalır, tekrar denenir
        }

        // RitualData'dan NPC HP ayarla
        if (_ritualData != null)
        {
            _activeNPC.SetMaxHP(_ritualData.npcMaxHP);
        }

        ChangeState(RitualState.NPC_SPAWNED);

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: NPC spawn edildi - Konum: {spawnPos}, HP: {_ritualData?.npcMaxHP ?? 100}");
        #endif
    }

    // ============================================================
    // PUBLIC: RitualNPC tarafından çağrılır
    // ============================================================

    /// <summary>
    /// Ayini başlat. RitualNPC tarafından E tuşuna basıldığında çağrılır.
    /// </summary>
    public void StartRitual(Vector3 npcPosition)
    {
        if (IsRitualActive) return;

        // Zorunlu referans kontrolleri
        if (_ritualData == null)
        {
            #if UNITY_EDITOR
            Debug.LogError("RitualManager: RitualData atanmamış! Ayin başlatılamaz.");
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

        // PlayerController'ı garantile
        if (_playerController == null)
        {
            _playerController = FindFirstObjectByType<IsometricCharacterController>();
        }

        _ritualCenter = npcPosition;
        _currentWave = 0;
        _isFirstPreparation = true;

        ChangeState(RitualState.RITUAL_STARTING);
    }

    // ============================================================
    // STATE: RITUAL_STARTING (enter - tek sefer)
    // ============================================================

    private void DoRitualStarting()
    {
        // 1. Tüm mevcut düşmanları temizle + ana spawner'ı durdur
        if (EnemySpawner.Instance != null)
        {
            EnemySpawner.Instance.StopActiveWave();
            EnemySpawner.Instance.ClearAllEnemies();
            EnemySpawner.Instance.SetPaused(true);
        }

        // 2. Duyuru göster
        if (_ritualUI != null)
        {
            _ritualUI.ShowAnnouncement("Ayin Başladı!", 3f);
        }

        // 3. NPC'yi hedef alınabilir yap (düşmanlar artık saldırabilir)
        if (_activeNPC != null)
            _activeNPC.SetTargetable(true);

        // 4. Oyuncu saldırılarını kapat
        if (PlayerAttackManager.Instance != null)
            PlayerAttackManager.Instance.SetAttacksEnabled(false);

        // 4. Sınır oluştur
        SpawnBoundary();

        // 4. Hemen hazırlık fazına geç
        ChangeState(RitualState.PREPARATION);
    }

    private void SpawnBoundary()
    {
        // Dinamik oluştur (sahne objesi referansı kullanma)
        GameObject boundaryObj = new GameObject("RitualBoundary");
        _activeBoundary = boundaryObj.AddComponent<RitualBoundary>();

        if (_wallPrefab != null)
        {
            _activeBoundary.SetWallPrefab(_wallPrefab);
        }

        _activeBoundary.Initialize(_ritualCenter, _ritualData.boundaryRadius);
    }

    // ============================================================
    // STATE: PREPARATION (enter + update)
    // ============================================================

    private void DoEnterPreparation()
    {
        // İlk hazırlık daha uzun
        _stateTimer = _isFirstPreparation
            ? _ritualData.firstPreparationTime
            : _ritualData.preparationTime;

        _isFirstPreparation = false;

        // Oyuncu serbest (dalgalar arası tekrar gelince de)
        if (_playerController != null)
        {
            _playerController.SetMovementEnabled(true);
        }

        // Build modunu aç (hazırlık fazında inşa serbest)
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.SetBuildingLocked(false);

        string message = _currentWave == 0
            ? "Kulelerinizi yerleştirin!"
            : "Sonraki dalgaya hazırlanın!";

        if (_ritualUI != null)
        {
            _ritualUI.ShowPreparationUI(true, message);
        }
    }

    private void UpdatePreparation()
    {
        _stateTimer -= Time.deltaTime;

        if (_ritualUI != null)
        {
            _ritualUI.UpdatePreparationTimer(_stateTimer);
        }

        if (_stateTimer <= 0f)
        {
            if (_ritualUI != null)
            {
                _ritualUI.ShowPreparationUI(false);
            }

            ChangeState(RitualState.PLAYER_LOCKED);
        }
    }

    // ============================================================
    // STATE: PLAYER_LOCKED (enter - oyuncu NPC'ye yürüyor)
    // ============================================================

    private void DoEnterPlayerLocked()
    {
        // Build modunu kilitle (kule yerleştirme engelle)
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.SetBuildingLocked(true);

        if (_playerController != null)
        {
            // ÖNCE hareketi kapat → WASD auto-move'u iptal edemez
            _playerController.SetMovementEnabled(false);

            // SONRA auto-move başlat (movementEnabled kapalı olsa bile çalışır)
            _playerController.MoveToTarget(_ritualCenter, 1.5f, OnPlayerReachedNPC);
        }
        else
        {
            // Controller yoksa direkt dalga başlat
            OnPlayerReachedNPC();
        }
    }

    private void OnPlayerReachedNPC()
    {
        // Ritual cleanup sırasında callback gelebilir - güvenlik kontrolü
        if (_currentState != RitualState.PLAYER_LOCKED) return;

        // Dalga başlat
        _currentWave++;

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: Oyuncu NPC'ye ulaştı - Dalga {_currentWave} başlatılıyor!");
        #endif

        ChangeState(RitualState.WAVE_ACTIVE);
    }

    // ============================================================
    // STATE: WAVE_ACTIVE (enter + update)
    // ============================================================

    private void DoEnterWaveActive()
    {
        int enemyCount = _ritualData.CalculateEnemyCount(_currentWave, Time.timeSinceLevelLoad);

        if (_ritualUI != null)
        {
            _ritualUI.ShowWaveInfo(true);
            _ritualUI.UpdateWaveInfo(_currentWave, _ritualData.totalWaves, enemyCount);
        }

        #if UNITY_EDITOR
        Debug.Log($"RitualManager: Dalga {_currentWave}/{_ritualData.totalWaves} - {enemyCount} düşman");
        #endif

        _waveCoroutine = StartCoroutine(SpawnWaveCoroutine(enemyCount));
    }

    private IEnumerator SpawnWaveCoroutine(int count)
    {
        _isSpawningWave = true;

        EnemyData[] enemyTypes = _ritualData.enemyTypes;

        for (int i = 0; i < count; i++)
        {
            SpawnRitualEnemy(enemyTypes);
            yield return new WaitForSeconds(_enemySpawnInterval);
        }

        _isSpawningWave = false;
    }

    private void SpawnRitualEnemy(EnemyData[] enemyTypes)
    {
        EnemyData enemyData = enemyTypes[Random.Range(0, enemyTypes.Length)];
        if (enemyData.prefab == null || SimpleObjectPool.Instance == null) return;

        // Sınır kenarında rastgele konum
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float spawnRadius = _ritualData.boundaryRadius * 0.9f;

        Vector3 spawnPos = new Vector3(
            _ritualCenter.x + Mathf.Cos(angle) * spawnRadius,
            0f,
            _ritualCenter.z + Mathf.Sin(angle) * spawnRadius
        );

        GameObject enemyObj = SimpleObjectPool.Instance.SpawnFromPool(
            enemyData.prefab, spawnPos, Quaternion.identity
        );

        Enemy enemy = enemyObj.GetComponent<Enemy>();
        if (enemy == null)
            enemy = enemyObj.AddComponent<Enemy>();

        enemy.Initialize(enemyData);
        _ritualEnemies.Add(enemy);
    }

    private void UpdateWaveActive()
    {
        // Ölü/null düşmanları temizle
        _ritualEnemies.RemoveAll(e => e == null || e.IsDead);

        // UI güncelle
        if (_ritualUI != null)
        {
            _ritualUI.UpdateWaveInfo(_currentWave, _ritualData.totalWaves, _ritualEnemies.Count);
        }

        // Tüm düşmanlar öldü mü?
        if (!_isSpawningWave && _ritualEnemies.Count == 0)
        {
            ChangeState(RitualState.WAVE_COMPLETE);
        }
    }

    // ============================================================
    // STATE: WAVE_COMPLETE (enter - tek sefer, hemen geçiş yapar)
    // ============================================================

    private void DoWaveComplete()
    {
        if (_ritualUI != null)
        {
            _ritualUI.ShowWaveInfo(false);
        }

        if (_currentWave >= _ritualData.totalWaves)
        {
            // Son dalga bitti → ritual tamamlandı
            ChangeState(RitualState.RITUAL_COMPLETE);
        }
        else
        {
            // Daha dalga var → hazırlık fazı
            ChangeState(RitualState.PREPARATION);
        }
    }

    // ============================================================
    // STATE: RITUAL_COMPLETE (enter - tek sefer)
    // ============================================================

    private void DoRitualComplete()
    {
        #if UNITY_EDITOR
        Debug.Log("RitualManager: Ayin tamamlandı!");
        #endif

        // Ödülleri ver (TEK SEFER - ChangeState sayesinde)
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.AddGold(_ritualData.goldReward);
            PlayerStats.Instance.AddSoul(_ritualData.soulReward);
            PlayerStats.Instance.AddXP(_ritualData.xpReward);
        }

        // UI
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
    // BAŞARISIZLIK: Oyuncu Ölürse
    // ============================================================

    private void OnPlayerDeath()
    {
        if (!IsRitualActive) return;

        #if UNITY_EDITOR
        Debug.Log("RitualManager: Oyuncu öldü - Ayin iptal!");
        #endif

        // Mana sıfırla
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.ModifyMana(-PlayerStats.Instance.CurrentMana);
        }

        // Tüm kuleleri yok et
        DestroyAllTowers();

        // Düşmanlar kalır (temizlemiyoruz), sadece ritual listesinden çıkar
        _ritualEnemies.Clear();

        CleanupRitual();
    }

    private void DestroyAllTowers()
    {
        if (GridSystem.Instance == null) return;

        List<Tower> allTowers = GridSystem.Instance.GetAllTowers();
        foreach (Tower tower in allTowers)
        {
            if (tower != null)
            {
                Vector2Int gridPos = GridSystem.Instance.WorldToGrid(tower.transform.position);
                GridSystem.Instance.RemoveTower(gridPos);

                if (SpatialGrid.Instance != null)
                    SpatialGrid.Instance.RemoveTower(tower);

                Destroy(tower.gameObject);
            }
        }
    }

    // ============================================================
    // TEMİZLİK
    // ============================================================

    private void CleanupRitual()
    {
        // 1. Dalga coroutine'ini durdur
        if (_waveCoroutine != null)
        {
            StopCoroutine(_waveCoroutine);
            _waveCoroutine = null;
        }
        _isSpawningWave = false;

        // 2. Auto-move'u iptal et (phantom wave önleme)
        if (_playerController != null)
        {
            _playerController.CancelAutoMove();
            _playerController.SetMovementEnabled(true);
        }

        // 3. Sınırı kaldır
        if (_activeBoundary != null)
        {
            _activeBoundary.Cleanup();
            _activeBoundary = null;
        }

        // 4. NPC'yi hedef alınamaz yap ve yok et
        if (_activeNPC != null)
        {
            _activeNPC.SetTargetable(false);
            Destroy(_activeNPC.gameObject);
            _activeNPC = null;
        }

        // 5. UI temizle
        if (_ritualUI != null)
        {
            _ritualUI.HideAll();
        }

        // 6. Build kilidini aç + Oyuncu saldırılarını aç
        if (BuildingManager.Instance != null)
            BuildingManager.Instance.SetBuildingLocked(false);
        if (PlayerAttackManager.Instance != null)
            PlayerAttackManager.Instance.SetAttacksEnabled(true);

        // 7. Ana spawner'ı devam ettir
        if (EnemySpawner.Instance != null)
        {
            EnemySpawner.Instance.SetPaused(false);
        }

        // 8. State → INACTIVE (ChangeState kullanmıyoruz çünkü cleanup zaten çalışıyor)
        _currentState = RitualState.INACTIVE;

        // 9. Yeni NPC spawn kontrolünü ertele
        _nextNPCSpawnCheck = Time.time + _npcSpawnInterval;
    }

    // ============================================================
    // EVENT HANDLERS
    // ============================================================

    private void OnEnemyDeath(Enemy enemy)
    {
        _ritualEnemies.Remove(enemy);
    }

    private void OnNPCDeath(RitualNPC npc)
    {
        if (!IsRitualActive) return;

        #if UNITY_EDITOR
        Debug.Log("RitualManager: NPC öldü - Ayin başarısız!");
        #endif

        // UI duyurusu
        if (_ritualUI != null)
        {
            _ritualUI.ShowAnnouncement("NPC Öldü! Ayin Başarısız!", 3f);
        }

        // Ritual düşmanlarını temizle (pool'a geri dön)
        foreach (var enemy in _ritualEnemies)
        {
            if (enemy != null && !enemy.IsDead)
            {
                if (SimpleObjectPool.Instance != null)
                    SimpleObjectPool.Instance.ReturnToPool(enemy.gameObject);
                else
                    Destroy(enemy.gameObject);
            }
        }
        _ritualEnemies.Clear();

        CleanupRitual();
    }

    // ============================================================
    // GIZMOS
    // ============================================================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 center = new Vector3(_mapCenter.x, 0f, _mapCenter.y);
        Vector3 size = new Vector3(_mapSize.x, 1f, _mapSize.y);
        Gizmos.DrawWireCube(center, size);

        if (IsRitualActive && _ritualData != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(_ritualCenter, _ritualData.boundaryRadius);
        }
    }
}
