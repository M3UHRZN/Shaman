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

    [Header("Sınır Sistemi")]
    [Tooltip("Duvar prefab'ı (BoxCollider'lı, Assets'ten sürükle)")]
    [SerializeField] private GameObject _wallPrefab;

    [Header("UI")]
    [SerializeField] private RitualUI _ritualUI;

    [Header("Düşman Spawn")]
    [Tooltip("Düşmanlar arası spawn gecikmesi")]
    [SerializeField] private float _enemySpawnInterval = 0.3f;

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
        // 1. Ritual-spesifik: Mevcut düşmanları temizle + ana spawner dalga durdur
        if (EnemySpawner.Instance != null)
        {
            EnemySpawner.Instance.StopActiveWave();
            EnemySpawner.Instance.ClearAllEnemies();
        }

        // 2. Duyuru göster
        if (_ritualUI != null)
        {
            _ritualUI.ShowAnnouncement("Ayin Başladı!", 3f);
        }

        // 3. NPC'yi hedef alınabilir yap (düşmanlar artık saldırabilir)
        if (_activeNPC != null)
            _activeNPC.SetTargetable(true);

        // 4. Sınır oluştur
        SpawnBoundary();

        // 5. GameStateManager → Preparation profili (hareket ON, build ON, saldırı OFF, spawner OFF)
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Ritual_Preparation);

        // 6. Hemen hazırlık fazına geç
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

        // GSM profili zaten hareket ve build'i açıyor (Ritual_Preparation)
        // Dalgalar arası tekrar Preparation'a dönüldüğünde profili tekrar uygula
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Ritual_Preparation);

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
        // GSM profili: hareket OFF, build OFF, saldırı OFF, spawner OFF
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Ritual_Wave);

        if (_playerController != null)
        {
            // Auto-move başlat (movementEnabled kapalı olsa bile çalışır)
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

        // Hover efektini başlat - oyuncu NPC üstünde uçar
        StartPlayerHover();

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

        // Hover efektini güncelle (sine wave)
        UpdatePlayerHover();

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
        // Hover efektini durdur - oyuncu zemine iner
        StopPlayerHover();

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

        // Item ödüllerini ver
        if (_ritualData.completionLootTable != null && PlayerInventory.Instance != null)
        {
            foreach (var entry in _ritualData.completionLootTable.entries)
            {
                if (entry.item == null) continue;
                if (Random.value > entry.dropChance) continue;

                int amount = Random.Range(entry.minAmount, entry.maxAmount + 1);
                if (amount > 0)
                {
                    PlayerInventory.Instance.AddItem(entry.item, amount);
                }
            }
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

        HandleRitualFailure("Oyuncu Öldü! Ayin Başarısız!");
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

        // 2. Hover efektini durdur (güvenlik - CC'yi geri aç)
        StopPlayerHover();

        // 3. Auto-move'u iptal et (phantom wave önleme)
        if (_playerController != null)
        {
            _playerController.CancelAutoMove();
        }

        // 4. Sınırı kaldır
        if (_activeBoundary != null)
        {
            _activeBoundary.Cleanup();
            _activeBoundary = null;
        }

        // 5. NPC'yi hedef alınamaz yap ve yok et
        if (_activeNPC != null)
        {
            _activeNPC.SetTargetable(false);
            Destroy(_activeNPC.gameObject);
            _activeNPC = null;
        }

        // 6. UI temizle
        if (_ritualUI != null)
        {
            _ritualUI.HideAll();
        }

        // 7. GameStateManager → FreeRoam profili (her şeyi normale döndür)
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.FreeRoam);

        // 8. State → INACTIVE (ChangeState kullanmıyoruz çünkü cleanup zaten çalışıyor)
        _currentState = RitualState.INACTIVE;

        // 9. Yeni NPC spawn kontrolünü ertele
        _nextNPCSpawnCheck = Time.time + _npcSpawnInterval;
    }

    // ============================================================
    // HOVER EFEKTİ
    // ============================================================

    /// <summary>
    /// Oyuncuyu NPC'nin üstüne taşı ve hover moduna al.
    /// CharacterController devre dışı bırakılır (transform.position doğrudan ayarlanır).
    /// </summary>
    private void StartPlayerHover()
    {
        if (_playerController == null || _activeNPC == null) return;
        if (_isPlayerHovering) return;

        _isPlayerHovering = true;
        _hoverStartTime = Time.time;

        // CharacterController'ı devre dışı bırak (yoksa transform.position değişmez)
        _playerCharacterController = _playerController.Controller;
        if (_playerCharacterController != null)
            _playerCharacterController.enabled = false;

        // Oyuncuyu NPC'nin üstüne taşı
        Vector3 npcPos = _activeNPC.transform.position;
        _playerController.transform.position = new Vector3(
            npcPos.x,
            npcPos.y + _hoverHeight,
            npcPos.z
        );

        #if UNITY_EDITOR
        Debug.Log("RitualManager: Hover efekti başladı");
        #endif
    }

    /// <summary>
    /// Sine wave ile yukarı-aşağı salınım uygula.
    /// WAVE_ACTIVE Update'inde her frame çağrılır.
    /// </summary>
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

    /// <summary>
    /// Hover modunu kapat. Oyuncuyu zemine indir ve CharacterController'ı geri aç.
    /// </summary>
    private void StopPlayerHover()
    {
        if (!_isPlayerHovering) return;
        _isPlayerHovering = false;

        // CharacterController'ı geri aç
        if (_playerCharacterController != null)
        {
            // Oyuncuyu zemine indir (NPC pozisyonunun yanına)
            if (_playerController != null)
            {
                Vector3 landPos = _playerController.transform.position;
                landPos.y = 0f;
                _playerController.transform.position = landPos;
            }

            _playerCharacterController.enabled = true;
            _playerCharacterController = null;
        }

        #if UNITY_EDITOR
        Debug.Log("RitualManager: Hover efekti bitti");
        #endif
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

        HandleRitualFailure("NPC Öldü! Ayin Başarısız!");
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


/// <summary>
    /// Ayin başarısızlık ortak mantığı. Oyuncu ölümü veya NPC ölümünde çağrılır.
    /// </summary>
/// <summary>
    /// Ayin başarısızlık ortak mantığı. Oyuncu ölümü veya NPC ölümünde çağrılır.
    /// </summary>
    private void HandleRitualFailure(string message)
    {
        // UI duyurusu
        if (_ritualUI != null)
            _ritualUI.ShowAnnouncement(message, 3f);

        // Mana sıfırla
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.ModifyMana(-PlayerStats.Instance.CurrentMana);

        // Tüm kuleleri yok et
        DestroyAllTowers();

        // Düşmanlar sahnede kalır, sadece listeden çıkar
        _ritualEnemies.Clear();

        CleanupRitual();
    }
}
