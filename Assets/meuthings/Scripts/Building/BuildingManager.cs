using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;

/// <summary>
/// Kule yerleştirme ve fusion sistemini yönetir.
/// PlayerInput komponenti ile çalışır - ShamanInput Building map kullanır.
/// </summary>
[DefaultExecutionOrder(-50)] // Core sistemlerden sonra başlat
public class BuildingManager : MonoBehaviour
{
    public static BuildingManager Instance { get; private set; }
    
    [Header("Yerleştirme Ayarları")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float maxRayDistance = 100f;
    [SerializeField] private float buildRange = 4f; // İnşa mesafesi
    
    [Header("Mevcut Kuleler")]
    [SerializeField] private List<TowerData> availableTowers = new List<TowerData>();
    
    [Header("Ghost Ayarları")]
    [SerializeField] private Material ghostMaterial;
    
    [Header("Mana Ayarları")]
    [Tooltip("Yetersiz mana durumunda ghost rengi")]
    [SerializeField] private Color insufficientManaColor = new Color(1f, 0f, 0f, 0.5f);
    
    private PlayerInput _playerInput;
    private PlayerStats _playerStats;
    private IsometricCharacterController _playerController;
    
    private InputAction _buildAction;
    private InputAction _placeAction;
    private InputAction _cancelAction;
    private InputAction _selectTowerAction;
    
    private TowerData _selectedTower;
    private GameObject _ghostObject;
    private TowerGhostIdentityPreview _ghostIdentityPreview;
    private Tower _previewTower;
    private TowerData _previewPendingLayer;
    private int _previewStackHeight = -1;
    private bool _isBuilding;
    private bool _canPlace;
    private Vector2Int _targetGridPos;
    private Camera _mainCamera;
    private int _currentTowerIndex = 0;

    // Hızlı tıklama koruması - yerleştirme kilidi
    private bool _placementLocked; // true ise yerleştirme yapılamaz (mouse bırakılana kadar)

    // Ritual sistemi tarafından kullanılır - build modu tamamen kilitlenir
    private bool _isBuildingLocked;

    public bool IsBuilding => _isBuilding;
    public bool IsBuildingModeActive => _isBuilding; // For TowerUpgradeManager compatibility
    public TowerData SelectedTower => _selectedTower;

    /// <summary>
    /// Mevcut hotbar listesi (UI bunu okur).
    /// </summary>
    public IReadOnlyList<TowerData> AvailableTowers => availableTowers;

    /// <summary>
    /// Build modu kilitli mi? (UI feedback için)
    /// </summary>
    public bool IsBuildingLocked => _isBuildingLocked;

    // UI binding için event'ler
    /// <summary>Seçili kule değiştiğinde tetiklenir (null da olabilir).</summary>
    public event Action<TowerData> OnSelectedTowerChanged;
    /// <summary>Build modu açılıp kapandığında tetiklenir.</summary>
    public event Action<bool> OnBuildingStateChanged;
    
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
        _mainCamera = Camera.main;
        
        // PlayerStats'ı bul
        _playerStats = PlayerStats.Instance;
        if (_playerStats == null)
        {
            _playerStats = FindFirstObjectByType<PlayerStats>();
        }

        // IsometricCharacterController'ı bul
        _playerController = FindFirstObjectByType<IsometricCharacterController>();
        
        if (_playerStats == null)
        {
            Debug.LogWarning("BuildingManager: PlayerStats bulunamadı! Mana kontrolü çalışmayacak.");
        }
        
        // PlayerInput'u otomatik bul
        _playerInput = FindFirstObjectByType<PlayerInput>();
        
        if (_playerInput != null)
        {
            // Building action map'inden action'ları al
            var buildMap = _playerInput.actions.FindActionMap("Building");
            if (buildMap != null)
            {
                _buildAction = buildMap.FindAction("Build");
                _placeAction = buildMap.FindAction("Place");
                _cancelAction = buildMap.FindAction("Cancel");
                _selectTowerAction = buildMap.FindAction("SelectTower");
                
                // Event'leri bağla
                if (_buildAction != null) _buildAction.performed += OnBuildPressed;
                if (_placeAction != null) _placeAction.performed += OnPlacePressed;
                if (_cancelAction != null) _cancelAction.performed += OnCancelPressed;
                if (_selectTowerAction != null) _selectTowerAction.performed += OnSelectTower;
                
                // Build map'i aktif et
                buildMap.Enable();

                #if UNITY_EDITOR
                Debug.Log("Building action map aktif edildi");
                #endif
            }
            else
            {
                Debug.LogWarning("Building action map bulunamadı!");
            }
        }
        else
        {
            Debug.LogWarning("PlayerInput bulunamadı!");
        }
    }
    
    private void OnDestroy()
    {
        if (_buildAction != null) _buildAction.performed -= OnBuildPressed;
        if (_placeAction != null) _placeAction.performed -= OnPlacePressed;
        if (_cancelAction != null) _cancelAction.performed -= OnCancelPressed;
        if (_selectTowerAction != null) _selectTowerAction.performed -= OnSelectTower;
    }
    
    private void Update()
    {
        if (!_isBuilding) return;

        // Yerleştirme kilidi: Mouse bırakıldığında kilidi aç
        if (_placementLocked)
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame)
            {
                _placementLocked = false;
            }
        }

        UpdateGhostPosition();
    }
    
    private void OnBuildPressed(InputAction.CallbackContext context)
    {
        // Ritual sırasında build modu kilitli
        if (_isBuildingLocked) return;

        if (_isBuilding)
        {
            CancelBuilding();
        }
        else if (availableTowers.Count > 0)
        {
            StartBuilding(availableTowers[_currentTowerIndex]);
        }

        #if UNITY_EDITOR
        Debug.Log($"Build tuşu - IsBuilding: {_isBuilding}");
        #endif
    }
    
    private void OnPlacePressed(InputAction.CallbackContext context)
    {
        if (!_isBuilding || !_canPlace) return;

        // Yerleştirme kilidi aktifse (mouse henüz bırakılmadı) reddet
        if (_placementLocked) return;

        _canPlace = false;
        HandlePlacementInput();
    }
    
    private void OnCancelPressed(InputAction.CallbackContext context)
    {
        if (_isBuilding)
        {
            CancelBuilding();
            if (_playerController != null) _playerController.CancelAutoMove(); // İptal edilirse yürümeyi de durdur

            #if UNITY_EDITOR
            Debug.Log("Build iptal edildi");
            #endif
        }
    }
    
    private void OnSelectTower(InputAction.CallbackContext context)
    {
        // 1-9 tuşu -> 1-9 değeri döner, index için -1
        int towerNumber = Mathf.RoundToInt(context.ReadValue<float>());
        int index = towerNumber - 1;
        
        if (index >= 0 && index < availableTowers.Count)
        {
            _currentTowerIndex = index;
            if (_isBuilding)
            {
                StartBuilding(availableTowers[index]);
            }

            #if UNITY_EDITOR
            Debug.Log($"Kule {towerNumber} seçildi: {availableTowers[index].towerName}");
            #endif
        }
    }
    
    public void StartBuilding(TowerData tower)
    {
        if (_isBuildingLocked) return;

        if (tower == null || tower.prefab == null)
        {
            Debug.LogWarning("Tower veya prefab null!");
            return;
        }

        bool wasBuilding = _isBuilding;
        _selectedTower = tower;
        _isBuilding = true;
        CreateGhost();

        OnSelectedTowerChanged?.Invoke(_selectedTower);
        if (!wasBuilding)
            OnBuildingStateChanged?.Invoke(true);

        #if UNITY_EDITOR
        Debug.Log($"Build mode başladı: {tower.towerName}");
        #endif
    }

    public void CancelBuilding()
    {
        bool wasBuilding = _isBuilding;
        _isBuilding = false;
        _selectedTower = null;

        if (_ghostObject != null)
        {
            Destroy(_ghostObject);
            _ghostObject = null;
        }
        _ghostIdentityPreview = null;
        ResetGhostIdentityPreviewCache();

        OnSelectedTowerChanged?.Invoke(null);
        if (wasBuilding)
            OnBuildingStateChanged?.Invoke(false);
    }

    public void SelectTower(int index)
    {
        if (index >= 0 && index < availableTowers.Count)
        {
            _currentTowerIndex = index;
            StartBuilding(availableTowers[index]);
        }
    }

    /// <summary>
    /// Build modunu kilitle/aç. Ritual gibi sistemler tarafından kullanılır.
    /// Kilitlendiğinde B tuşu ile build moduna girilemez ve mevcut build iptal edilir.
    /// </summary>
    public void SetBuildingLocked(bool locked)
    {
        _isBuildingLocked = locked;

        if (locked && _isBuilding)
        {
            CancelBuilding();
        }
    }

    private void CreateGhost()
    {
        if (_ghostObject != null)
        {
            Destroy(_ghostObject);
        }
        
        _ghostObject = Instantiate(_selectedTower.prefab);
        _ghostObject.name = "TowerGhost";
        
        foreach (var col in _ghostObject.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }
        
        var tower = _ghostObject.GetComponent<Tower>();
        if (tower != null)
        {
            Destroy(tower);
        }

        _ghostIdentityPreview = _ghostObject.GetComponent<TowerGhostIdentityPreview>();
        if (_ghostIdentityPreview == null)
            _ghostIdentityPreview = _ghostObject.AddComponent<TowerGhostIdentityPreview>();
        ResetGhostIdentityPreviewCache();
        
        ApplyGhostMaterial(_ghostObject, _selectedTower.validPlacementColor);
    }
    
    private void ApplyGhostMaterial(GameObject obj, Color color)
    {
        foreach (var renderer in obj.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = new Material[renderer.materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                if (ghostMaterial != null)
                {
                    materials[i] = new Material(ghostMaterial);
                }
                else
                {
                    materials[i] = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    materials[i].SetFloat("_Surface", 1);
                    materials[i].SetFloat("_Blend", 0);
                    materials[i].renderQueue = 3000;
                }
                materials[i].color = color;
            }
            renderer.materials = materials;
        }
    }
    
    private void UpdateGhostPosition()
    {
        if (_ghostObject == null || _mainCamera == null) return;
        if (GridSystem.Instance == null)
        {
            Debug.LogWarning("GridSystem.Instance null!");
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        Ray ray = _mainCamera.ScreenPointToRay(mouse.position.ReadValue());

        _canPlace = false;
        bool hasEnoughMana = HasEnoughManaForPlacement();
        bool hasIdentityPreview = false;

        if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, groundLayer))
        {
            _targetGridPos = GridSystem.Instance.WorldToGrid(hit.point);

            if (GridSystem.Instance.IsValidPosition(_targetGridPos))
            {
                Vector3 worldPos = GridSystem.Instance.GridToWorld(_targetGridPos);
                _ghostObject.transform.position = worldPos;

                // Yerleştirme kilidi aktifken yeni yerleştirme izni verme
                if (_placementLocked)
                {
                    _canPlace = false;
                }
                else if (GridSystem.Instance.IsCellEmpty(_targetGridPos))
                {
                    _canPlace = hasEnoughMana;
                }
                else
                {
                    Tower existingTower = GridSystem.Instance.GetTower(_targetGridPos);
                    if (existingTower != null && existingTower.CanAddLayer())
                    {
                        UpdateGhostIdentityPreview(existingTower);
                        hasIdentityPreview = true;
                    }
                    if (existingTower != null && CanAddLayerTo(existingTower))
                    {
                        bool canAffordLayer = _playerStats == null ||
                                              _playerStats.CurrentMana >= GetLayerCost(existingTower);
                        _canPlace = canAffordLayer;
                        hasEnoughMana = canAffordLayer;

                        // Ghost'u eklenecek katın yüksekliğine kaldır (kat ekleme önizlemesi)
                        float segH = existingTower.Data != null ? existingTower.Data.towerHeight : 2f;
                        _ghostObject.transform.position = worldPos + Vector3.up * segH * existingTower.StackHeight;
                    }
                }
            }
        }

        if (!hasIdentityPreview) HideGhostIdentityPreview();

        // Ghost rengini belirle
        Color ghostColor;
        if (!hasEnoughMana)
        {
            ghostColor = insufficientManaColor;
        }
        else if (_canPlace)
        {
            ghostColor = _selectedTower.validPlacementColor;
        }
        else
        {
            ghostColor = _selectedTower.invalidPlacementColor;
        }

        ApplyGhostMaterial(_ghostObject, ghostColor);
    }

    private void UpdateGhostIdentityPreview(Tower existingTower)
    {
        if (_ghostIdentityPreview == null || existingTower == null || _selectedTower == null) return;
        if (_previewTower == existingTower && _previewPendingLayer == _selectedTower &&
            _previewStackHeight == existingTower.StackHeight) return;

        _previewTower = existingTower;
        _previewPendingLayer = _selectedTower;
        _previewStackHeight = existingTower.StackHeight;
        _ghostIdentityPreview.Show(existingTower.PreviewAddLayer(_selectedTower));
    }

    private void HideGhostIdentityPreview()
    {
        if (_ghostIdentityPreview != null) _ghostIdentityPreview.Hide();
        ResetGhostIdentityPreviewCache();
    }

    private void ResetGhostIdentityPreviewCache()
    {
        _previewTower = null;
        _previewPendingLayer = null;
        _previewStackHeight = -1;
    }
    
    /// <summary>
    /// Yerleştirme için yeterli mana var mı?
    /// </summary>
    private bool HasEnoughManaForPlacement()
    {
        if (_selectedTower == null) return false;
        if (_playerStats == null) return true; // PlayerStats yoksa kontrol etme
        
        return _playerStats.CurrentMana >= _selectedTower.placementManaCost;
    }
    
    private void PlaceTower(Vector2Int gridPos)
    {
        if (_selectedTower == null || GridSystem.Instance == null) return;
        if (!GridSystem.Instance.IsValidPosition(gridPos)) return;

        // Yerleştirme kilidi - aynı çağrı frame'inde ikinci yerleştirmeyi engelle
        if (_placementLocked) return;

        // Hücre durumunu TAM ŞUANDA kontrol et
        Tower existingTower = GridSystem.Instance.GetTower(gridPos);

        if (existingTower != null)
        {
            // Kat ekleme (FUSION_DESIGN §1 — dolu hücreye küp = kat)
            if (!CanAddLayerTo(existingTower)) return;

            float layerCost = GetLayerCost(existingTower);
            if (_playerStats != null)
            {
                if (!_playerStats.TrySpendMana(layerCost))
                {
                    Debug.LogWarning($"Yetersiz mana! Gerekli: {layerCost}, Mevcut: {_playerStats.CurrentMana}");
                    return;
                }
            }

            // KİLİTLE - bundan sonra başka yerleştirme yapılamaz
            _placementLocked = true;
            _canPlace = false;

            existingTower.AddLayer(_selectedTower);

            #if UNITY_EDITOR
            Debug.Log($"Kat eklendi: {existingTower.Data.towerName} stack={existingTower.StackHeight}");
            #endif
        }
        else
        {
            // Mana kontrolü
            if (_playerStats != null)
            {
                if (!_playerStats.TrySpendMana(_selectedTower.placementManaCost))
                {
                    Debug.LogWarning($"Yetersiz mana! Gerekli: {_selectedTower.placementManaCost}, Mevcut: {_playerStats.CurrentMana}");
                    return;
                }
            }

            // KİLİTLE
            _placementLocked = true;
            _canPlace = false;

            // Tower'ı oluştur
            Vector3 worldPos = GridSystem.Instance.GridToWorld(gridPos);
            GameObject newTowerObj = Instantiate(_selectedTower.prefab, worldPos, Quaternion.identity);
            Tower newTower = newTowerObj.GetComponent<Tower>();
            if (newTower == null) newTower = newTowerObj.AddComponent<Tower>();
            newTower.Initialize(_selectedTower, gridPos);

            // ATOMİK YERLEŞTIRME: Hücre hâlâ boş mu kontrol et VE yerleştir
            if (!GridSystem.Instance.TryPlaceTower(gridPos, newTower))
            {
                // Hücre artık dolu - geri al
                Destroy(newTowerObj);
                if (_playerStats != null)
                {
                    _playerStats.ModifyMana(_selectedTower.placementManaCost);
                }
                _placementLocked = false;
                Debug.LogWarning("Yerleştirme başarısız: Hücre zaten dolu!");
                return;
            }

            #if UNITY_EDITOR
            Debug.Log($"Kule yerleştirildi: {_selectedTower.towerName}");
            #endif
        }
    }
    
    private void SpawnTower(TowerData data, Vector2Int gridPos)
    {
        Vector3 worldPos = GridSystem.Instance.GridToWorld(gridPos);

        GameObject newTowerObj = Instantiate(data.prefab, worldPos, Quaternion.identity);
        Tower newTower = newTowerObj.GetComponent<Tower>();

        if (newTower == null)
        {
            newTower = newTowerObj.AddComponent<Tower>();
        }

        newTower.Initialize(data, gridPos);
        GridSystem.Instance.PlaceTower(gridPos, newTower);
    }

    /// <summary>
    /// Upgrade'leri transfer ederek yeni tower spawn et.
    /// </summary>
    private Tower SpawnTowerWithUpgrades(TowerData data, Vector2Int gridPos, List<TowerUpgradeData> upgradesToTransfer)
    {
        Vector3 worldPos = GridSystem.Instance.GridToWorld(gridPos);

        GameObject newTowerObj = Instantiate(data.prefab, worldPos, Quaternion.identity);
        Tower newTower = newTowerObj.GetComponent<Tower>();

        if (newTower == null)
        {
            newTower = newTowerObj.AddComponent<Tower>();
        }

        newTower.Initialize(data, gridPos);
        GridSystem.Instance.PlaceTower(gridPos, newTower);

        // Upgrade'leri transfer et
        if (upgradesToTransfer != null && upgradesToTransfer.Count > 0)
        {
            foreach (var upgrade in upgradesToTransfer)
            {
                if (upgrade != null)
                {
                    newTower.ApplyUpgrade(upgrade);
                }
            }

            #if UNITY_EDITOR
            Debug.Log($"<color=cyan>{upgradesToTransfer.Count} upgrade transfer edildi: {data.towerName}</color>");
            #endif
        }

        return newTower;
    }
    
    /// <summary>Bu kuleye seçili küple kat eklenebilir mi? (fiziksel sınır + kat izni)</summary>
    public bool CanAddLayerTo(Tower target)
    {
        if (target == null || _selectedTower == null) return false;
        if (!target.CanAddLayer()) return false;

        int resultingHeight = target.StackHeight + 1;
        if (FusionUnlockManager.Instance != null &&
            !FusionUnlockManager.Instance.IsStackHeightUnlocked(resultingHeight))
            return false;

        return true;
    }

    /// <summary>Kat ekleme maliyeti: eklenen küpün maliyeti × kat çarpanı (§11 — Umay indirimi uygulanmaz).</summary>
    public float GetLayerCost(Tower target)
    {
        if (_selectedTower == null || target == null) return float.MaxValue;
        return _selectedTower.placementManaCost * FusionBalance.LayerCostMultiplier(target.StackHeight + 1);
    }
    private void HandlePlacementInput()
    {
        // Yerleştirme kilidi aktifse reddet
        if (_placementLocked) return;

        // Tıklama anındaki pozisyonu kopyala (Capture)
        Vector2Int targetGridPos = _targetGridPos;

        if (_playerController == null)
        {
            // Kontrolcü yoksa direkt koy
            PlaceTower(targetGridPos);
            return;
        }

        Vector3 targetWorldPos = GridSystem.Instance.GridToWorld(targetGridPos);
        float dist = Vector3.Distance(_playerController.transform.position, targetWorldPos);

        if (dist <= buildRange)
        {
            // Menzildeyiz, hemen koy
            PlaceTower(targetGridPos);
        }
        else
        {
            // Uzaktayız, oraya yürü
            #if UNITY_EDITOR
            Debug.Log($"Menzil dışı ({dist:F1} > {buildRange}), oraya gidiliyor...");
            #endif

            _playerController.MoveToTarget(targetWorldPos, buildRange - 0.5f, () =>
            {
                // Hedefe varınca hala build modundaysak
                if (_isBuilding)
                {
                    // PlaceTower içinde IsCellEmpty + cooldown kontrolü var
                    PlaceTower(targetGridPos);
                }
            });
        }
    }
}
