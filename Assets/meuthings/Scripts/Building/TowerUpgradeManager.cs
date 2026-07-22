using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using TMPro;

public class TowerUpgradeManager : MonoBehaviour
{
    public static TowerUpgradeManager Instance { get; private set; }

    [Header("Available Upgrades")]
    [SerializeField] private List<TowerUpgradeData> _availableUpgrades = new List<TowerUpgradeData>();

    [Header("UI References")]
    [SerializeField] private GameObject _upgradePanel;
    [SerializeField] private Transform _upgradeButtonContainer;
    [SerializeField] private GameObject _upgradeButtonPrefab;
    [SerializeField] private TMP_Text _towerInfoText;

    [Header("Selection")]
    [SerializeField] private LayerMask _towerLayer;
    [SerializeField] private float _raycastDistance = 100f;

    private Tower _selectedTower;
    private Camera _mainCamera;
    private List<GameObject> _spawnedButtons = new List<GameObject>();
    private ShamanInput _input;

    public static event Action<Tower, TowerUpgradeData> OnTowerUpgraded;
    public static event Action<Tower> OnTowerSelected;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            _mainCamera = Camera.main;
            _input = new ShamanInput();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        Tower.OnAnyEffectiveIdentityChanged += HandleEffectiveIdentityChanged;
        if (_input == null) return;
        
        _input.Building.Enable();
        _input.UI.Enable();
        
        _input.Building.ToggleUpgradeMenu.performed += OnToggleUpgradeMenu;
        _input.UI.Cancel.performed += OnCancel;
    }

    private void OnDisable()
    {
        Tower.OnAnyEffectiveIdentityChanged -= HandleEffectiveIdentityChanged;
        if (_input == null) return;
        
        _input.Building.ToggleUpgradeMenu.performed -= OnToggleUpgradeMenu;
        _input.UI.Cancel.performed -= OnCancel;
        
        _input.Building.Disable();
        _input.UI.Disable();
    }

    private void Update()
    {
        // UI üzerinde tıklanıyorsa raycast atma
        if (UnityEngine.EventSystems.EventSystem.current != null && 
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }
        
        // Sol tıklama ile kule seçimi (building mode değilken)
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && 
            (BuildingManager.Instance == null || !BuildingManager.Instance.IsBuildingModeActive))
        {
            TrySelectTower();
        }

        // Sağ tık ile panel kapatma
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            CloseUpgradePanel();
        }
    }

    private void OnToggleUpgradeMenu(InputAction.CallbackContext context)
    {
        if (_upgradePanel != null)
        {
            if (_upgradePanel.activeSelf)
                CloseUpgradePanel();
            else if (_selectedTower != null)
                ShowUpgradePanel(_selectedTower);
        }
    }

    private void OnCancel(InputAction.CallbackContext context)
    {
        CloseUpgradePanel();
    }

    private void TrySelectTower()
    {
        Ray ray = _mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        
        // Layer mask olmadan da dene
        if (Physics.Raycast(ray, out RaycastHit hit, _raycastDistance))
        {
            Tower tower = hit.collider.GetComponent<Tower>();
            if (tower == null)
                tower = hit.collider.GetComponentInParent<Tower>();
                
            if (tower != null && !tower.IsPassive)
            {
                Debug.Log($"<color=green>Tower seçildi: {tower.Data?.towerName}</color>");
                SelectTower(tower);
            }
            else
            {
                Debug.Log($"Hit: {hit.collider.name}, Tower component yok");
            }
        }
    }

    public void SelectTower(Tower tower)
    {
        _selectedTower = tower;
        OnTowerSelected?.Invoke(tower);
        ShowUpgradePanel(tower);
    }

    public void ShowUpgradePanel(Tower tower)
    {
        if (_upgradePanel == null) return;

        _selectedTower = tower;
        _upgradePanel.SetActive(true);

        // Tower bilgisini güncelle
        UpdateTowerInfo();
        
        // Mevcut butonları temizle
        ClearUpgradeButtons();

        // Uygun upgrade'leri göster
        PopulateUpgradeButtons();
    }

    private void UpdateTowerInfo()
    {
        if (_towerInfoText == null || _selectedTower == null) return;

        string baseName = _selectedTower.Data != null ? _selectedTower.Data.towerName : "Unknown";
        string effectiveName = _selectedTower.EffectiveData != null
            ? _selectedTower.EffectiveData.towerName
            : baseName;
        string dormant = _selectedTower.HasDormantStarPotential ? "\nUyanmamış yıldız: ?" : "";
        _towerInfoText.text = $"{effectiveName}\nTaban: {baseName} | Kat: {_selectedTower.StackHeight}/3" +
                              $"\nLevel: {_selectedTower.UpgradeLevel}" +
                              $"\nHP: {_selectedTower.CurrentHP:F0}/{_selectedTower.MaxHP:F0}{dormant}";
    }

    private void HandleEffectiveIdentityChanged(Tower tower, TowerData previous,
        TowerData current, bool playFeedback)
    {
        if (tower == _selectedTower) UpdateTowerInfo();
    }

    private void ClearUpgradeButtons()
    {
        foreach (var btn in _spawnedButtons)
        {
            Destroy(btn);
        }
        _spawnedButtons.Clear();
    }

    private void PopulateUpgradeButtons()
    {
        Debug.Log($"PopulateUpgradeButtons - Container: {_upgradeButtonContainer != null}, Prefab: {_upgradeButtonPrefab != null}, Upgrades: {_availableUpgrades?.Count ?? 0}");
        
        if (_upgradeButtonContainer == null || _upgradeButtonPrefab == null)
        {
            Debug.LogWarning("Container veya Prefab null!");
            return;
        }

        if (_availableUpgrades == null || _availableUpgrades.Count == 0)
        {
            Debug.LogWarning("Available upgrades listesi boş!");
            return;
        }

        int shownCount = 0;
        foreach (var upgrade in _availableUpgrades)
        {
            if (upgrade == null) continue;
            
            if (CanShowUpgrade(upgrade))
            {
                GameObject btnObj = Instantiate(_upgradeButtonPrefab, _upgradeButtonContainer);
                _spawnedButtons.Add(btnObj);

                // TowerUpgradeButton component'i varsa initialize et
                TowerUpgradeButton btn = btnObj.GetComponent<TowerUpgradeButton>();
                if (btn != null)
                {
                    btn.Initialize(upgrade, CanAffordUpgrade(upgrade), () => TryPurchaseUpgrade(upgrade));
                }
                shownCount++;
            }
        }
        Debug.Log($"Gösterilen upgrade sayısı: {shownCount}");
    }

    private bool CanShowUpgrade(TowerUpgradeData upgrade)
    {
        if (_selectedTower == null) return false;

        // Tower level kontrolü
        if (_selectedTower.UpgradeLevel < upgrade.requiredTowerLevel) return false;

        // Prerequisite kontrolü
        if (upgrade.prerequisiteUpgrade != null && !_selectedTower.HasUpgrade(upgrade.prerequisiteUpgrade))
            return false;

        // Stack kontrolü
        if (!upgrade.isStackable && _selectedTower.HasUpgrade(upgrade)) return false;
        if (upgrade.isStackable && _selectedTower.GetUpgradeStackCount(upgrade) >= upgrade.maxStacks) return false;

        return true;
    }

    private bool CanAffordUpgrade(TowerUpgradeData upgrade)
    {
        if (PlayerStats.Instance == null) return false;
        return PlayerStats.Instance.Gold >= upgrade.goldCost && 
               PlayerStats.Instance.Soul >= upgrade.soulCost;
    }

    public bool TryPurchaseUpgrade(TowerUpgradeData upgrade)
    {
        Debug.Log($"TryPurchaseUpgrade çağrıldı: {upgrade?.upgradeName}");
        
        if (_selectedTower == null || upgrade == null)
        {
            Debug.LogWarning("SelectedTower veya upgrade null!");
            return false;
        }

        // Son kontroller
        if (!CanShowUpgrade(upgrade))
        {
            Debug.LogWarning("CanShowUpgrade false döndü");
            return false;
        }
        
        if (!CanAffordUpgrade(upgrade))
        {
            Debug.LogWarning($"Para yetmiyor! Gold: {PlayerStats.Instance?.Gold}, Gerekli: {upgrade.goldCost}");
            return false;
        }

        // Para kes
        if (!PlayerStats.Instance.TrySpendGold(upgrade.goldCost))
        {
            Debug.LogWarning("Gold harcama başarısız");
            return false;
        }
        
        if (upgrade.soulCost > 0 && !PlayerStats.Instance.TrySpendSoul(upgrade.soulCost))
        {
            // Soul yetmediyse gold'u geri ver
            PlayerStats.Instance.AddGold(upgrade.goldCost);
            Debug.LogWarning("Soul harcama başarısız");
            return false;
        }

        // Upgrade'i uygula
        bool success = _selectedTower.ApplyUpgrade(upgrade);
        Debug.Log($"Upgrade uygulandı: {success}");
        
        if (success)
        {
            OnTowerUpgraded?.Invoke(_selectedTower, upgrade);
            
            // UI'yi yenile
            UpdateTowerInfo();
            ClearUpgradeButtons();
            PopulateUpgradeButtons();
            
            Debug.Log($"Purchased upgrade: {upgrade.upgradeName} for {_selectedTower.Data?.towerName}");
        }

        return success;
    }

    public void CloseUpgradePanel()
    {
        if (_upgradePanel != null)
        {
            _upgradePanel.SetActive(false);
        }
        _selectedTower = null;
        ClearUpgradeButtons();
    }

    public Tower SelectedTower => _selectedTower;
    public List<TowerUpgradeData> AvailableUpgrades => _availableUpgrades;
}
