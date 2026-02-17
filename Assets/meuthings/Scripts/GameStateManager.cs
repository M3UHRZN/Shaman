using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Oyun durumu enum'u. Tüm oyun geneli state'leri tanımlar.
/// Yeni state eklemek: 1) Buraya enum ekle 2) InitializeProfiles'a profil ekle
/// </summary>
public enum GameState
{
    FreeRoam,              // Varsayılan: Tüm sistemler aktif
    Ritual_Preparation,    // Hareket ON, Build ON, Saldırı OFF, Spawner OFF
    Ritual_Wave,           // Hareket OFF, Build OFF, Saldırı OFF, Spawner OFF
    Ritual_Complete,       // Kısa ödül state'i
    Paused                 // TimeScale=0, sadece UI input
}

/// <summary>
/// Her state için hangi sistemlerin açık/kapalı olduğunu tanımlayan profil.
/// </summary>
[System.Serializable]
public struct GameStateProfile
{
    public bool movementEnabled;
    public bool buildingEnabled;
    public bool attacksEnabled;
    public bool spawnerPaused;
    public float timeScale;
}

/// <summary>
/// Merkezi oyun durumu yöneticisi.
/// Profil tabanlı state yönetimi: state değişince ilgili sistemler otomatik yapılandırılır.
/// Yeni state eklemek için sadece enum + profil satırı yeterli.
/// </summary>
[DefaultExecutionOrder(-200)]
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    /// <summary>
    /// State değiştiğinde tetiklenir (eski state, yeni state).
    /// Profil uygulandıktan SONRA ateşlenir.
    /// </summary>
    public static event Action<GameState, GameState> OnGameStateChanged;

    [Header("Debug")]
    [SerializeField] private GameState _currentState = GameState.FreeRoam;

    // Sistem referansları (lazy-init)
    private IsometricCharacterController _playerController;
    private BuildingManager _buildingManager;
    private PlayerAttackManager _attackManager;
    private EnemySpawner _enemySpawner;

    // Profil tablosu
    private Dictionary<GameState, GameStateProfile> _profiles;

    // Önceki state (geri dönmek için)
    private GameState _previousState;

    // Properties
    public GameState CurrentState => _currentState;
    public GameState PreviousState => _previousState;
    public bool IsRitualActive => _currentState == GameState.Ritual_Preparation
                               || _currentState == GameState.Ritual_Wave
                               || _currentState == GameState.Ritual_Complete;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeProfiles();
    }

    private void Start()
    {
        CacheSystemReferences();
        // Başlangıç state'ini uygula
        ApplyProfile(_currentState);
    }

    /// <summary>
    /// Sistem referanslarını bul ve cache'le.
    /// </summary>
    private void CacheSystemReferences()
    {
        _playerController = FindFirstObjectByType<IsometricCharacterController>();
        _buildingManager = BuildingManager.Instance;
        _attackManager = PlayerAttackManager.Instance;
        _enemySpawner = EnemySpawner.Instance;
    }

    /// <summary>
    /// Lazy init - referans yoksa tekrar bul.
    /// </summary>
    private void EnsureReferences()
    {
        if (_playerController == null)
            _playerController = FindFirstObjectByType<IsometricCharacterController>();
        if (_buildingManager == null)
            _buildingManager = BuildingManager.Instance;
        if (_attackManager == null)
            _attackManager = PlayerAttackManager.Instance;
        if (_enemySpawner == null)
            _enemySpawner = EnemySpawner.Instance;
    }

    /// <summary>
    /// Profil tablosunu oluştur.
    /// Yeni state eklemek için buraya satır ekle.
    /// </summary>
    private void InitializeProfiles()
    {
        _profiles = new Dictionary<GameState, GameStateProfile>
        {
            [GameState.FreeRoam] = new GameStateProfile
            {
                movementEnabled = true,
                buildingEnabled = true,
                attacksEnabled = true,
                spawnerPaused = false,
                timeScale = 1f
            },
            [GameState.Ritual_Preparation] = new GameStateProfile
            {
                movementEnabled = true,
                buildingEnabled = true,
                attacksEnabled = false,
                spawnerPaused = true,
                timeScale = 1f
            },
            [GameState.Ritual_Wave] = new GameStateProfile
            {
                movementEnabled = false,
                buildingEnabled = false,
                attacksEnabled = false,
                spawnerPaused = true,
                timeScale = 1f
            },
            [GameState.Ritual_Complete] = new GameStateProfile
            {
                movementEnabled = true,
                buildingEnabled = false,
                attacksEnabled = false,
                spawnerPaused = true,
                timeScale = 1f
            },
            [GameState.Paused] = new GameStateProfile
            {
                movementEnabled = false,
                buildingEnabled = false,
                attacksEnabled = false,
                spawnerPaused = true,
                timeScale = 0f
            }
        };
    }

    /// <summary>
    /// Oyun durumunu değiştir. Profili otomatik uygular ve event ateşler.
    /// </summary>
    public void ChangeState(GameState newState)
    {
        if (_currentState == newState) return;

        GameState oldState = _currentState;
        _previousState = oldState;
        _currentState = newState;

        #if UNITY_EDITOR
        Debug.Log($"[GameStateManager] {oldState} → {newState}");
        #endif

        ApplyProfile(newState);

        // Event'leri ateşle (profil uygulandıktan SONRA)
        OnGameStateChanged?.Invoke(oldState, newState);
    }

    /// <summary>
    /// Önceki state'e geri dön (Pause/Unpause için ideal).
    /// </summary>
    public void ReturnToPreviousState()
    {
        ChangeState(_previousState);
    }

    /// <summary>
    /// Profili ilgili sistemlere uygula.
    /// </summary>
    private void ApplyProfile(GameState state)
    {
        if (!_profiles.TryGetValue(state, out GameStateProfile profile))
        {
            #if UNITY_EDITOR
            Debug.LogWarning($"[GameStateManager] Profil bulunamadı: {state}");
            #endif
            return;
        }

        EnsureReferences();

        // 1. Hareket kontrolü
        if (_playerController != null)
            _playerController.SetMovementEnabled(profile.movementEnabled);

        // 2. Build sistemi (SetBuildingLocked ters mantık: locked = !enabled)
        if (_buildingManager != null)
            _buildingManager.SetBuildingLocked(!profile.buildingEnabled);

        // 3. Saldırı sistemi
        if (_attackManager != null)
            _attackManager.SetAttacksEnabled(profile.attacksEnabled);

        // 4. Düşman spawner
        if (_enemySpawner != null)
            _enemySpawner.SetPaused(profile.spawnerPaused);

        // 5. Zaman ölçeği
        Time.timeScale = profile.timeScale;
    }

    /// <summary>
    /// Belirli bir state'in profilini sorgula (UI için).
    /// </summary>
    public GameStateProfile GetProfile(GameState state)
    {
        return _profiles.TryGetValue(state, out var p) ? p : default;
    }

    /// <summary>
    /// State kontrolü kolaylaştırıcılar.
    /// </summary>
    public bool IsInState(GameState state) => _currentState == state;
}
