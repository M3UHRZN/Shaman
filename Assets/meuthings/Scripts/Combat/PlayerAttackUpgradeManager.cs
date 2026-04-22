using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;

public class PlayerAttackUpgradeManager : MonoBehaviour
{
    public static PlayerAttackUpgradeManager Instance { get; private set; }

    [Header("Available Upgrades")]
    [SerializeField] private List<PlayerAttackUpgradeData> _availableUpgrades;

    [Header("UI")]
    [SerializeField] private GameObject _upgradeMenuPanel;

    // Her attack type için hangi tier'a kadar unlock edilmiş
    private Dictionary<string, int> _attackUpgradeTiers = new Dictionary<string, int>();
    private ShamanInput _input;

    public static event Action<string, int> OnAttackUpgraded; // attackName, newTier

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        _input = new ShamanInput();
    }

    private void OnEnable()
    {
        if (_input == null) _input = new ShamanInput(); // Null check (OnEnable Awake'den önce çağrılabilir)
        _input.Building.Enable();
        _input.Building.ToggleUpgradeMenu.performed += OnToggleMenu;
    }

    private void OnDisable()
    {
        if (_input != null) // Null check
        {
            _input.Building.ToggleUpgradeMenu.performed -= OnToggleMenu;
            _input.Building.Disable();
        }
    }

    private void OnToggleMenu(InputAction.CallbackContext context)
    {
        ToggleUpgradeMenu();
    }

    public void ToggleUpgradeMenu()
    {
        _upgradeMenuPanel.SetActive(!_upgradeMenuPanel.activeSelf);
        if (_upgradeMenuPanel.activeSelf)
        {
            RefreshUpgradeMenu();
        }
    }

    private void RefreshUpgradeMenu()
    {
        // UI'yi populate et - her attack type için mevcut tier ve satın alınabilir next tier
    }

    public bool TryUpgradeAttack(string attackName, int targetTier)
    {
        var upgrade = _availableUpgrades.Find(u =>
            u.targetAttackName == attackName && u.tier == targetTier);

        if (upgrade == null) return false;

        // Requirement kontrolleri
        if (PlayerStats.Instance.Level < upgrade.requiredPlayerLevel) return false;

        int currentTier = GetAttackTier(attackName);
        if (currentTier != upgrade.requiredPreviousTier) return false;

        // Para kontrolü
        if (!PlayerStats.Instance.TrySpendGold(upgrade.goldCost)) return false;
        if (!PlayerStats.Instance.TrySpendSoul(upgrade.soulCost))
        {
            PlayerStats.Instance.AddGold(upgrade.goldCost);
            return false;
        }

        // Upgrade uygula
        _attackUpgradeTiers[attackName] = targetTier;

        // PlayerAttackManager'a bildir - aktif attack instance'larını güncelle
        PlayerAttackManager.Instance.ApplyGlobalUpgrade(upgrade);

        OnAttackUpgraded?.Invoke(attackName, targetTier);

        Debug.Log($"{attackName} upgraded to tier {targetTier}");
        return true;
    }

    public int GetAttackTier(string attackName)
    {
        return _attackUpgradeTiers.TryGetValue(attackName, out int tier) ? tier : 0;
    }

    public PlayerAttackUpgradeData GetUpgradeData(string attackName, int tier)
    {
        return _availableUpgrades.Find(u => u.targetAttackName == attackName && u.tier == tier);
    }

    /// <summary>
    /// Skill tree node'u tarafından doğrudan çağrılır — maliyet kontrolü yapılmaz.
    /// </summary>
    public void ApplyUpgrade(PlayerAttackUpgradeData upgrade)
    {
        if (upgrade == null) return;
        int currentTier = GetAttackTier(upgrade.targetAttackName);
        if (upgrade.tier <= currentTier) return; // Zaten uygulanmış

        _attackUpgradeTiers[upgrade.targetAttackName] = upgrade.tier;
        PlayerAttackManager.Instance.ApplyGlobalUpgrade(upgrade);
        OnAttackUpgraded?.Invoke(upgrade.targetAttackName, upgrade.tier);
    }

    // Save/Load
    public Dictionary<string, int> GetSaveData()
    {
        return new Dictionary<string, int>(_attackUpgradeTiers);
    }

    public void LoadSaveData(Dictionary<string, int> data)
    {
        _attackUpgradeTiers = new Dictionary<string, int>(data);

        // Tüm upgrade'leri aktif attack'lara uygula
        foreach (var kvp in _attackUpgradeTiers)
        {
            for (int tier = 1; tier <= kvp.Value; tier++)
            {
                var upgrade = GetUpgradeData(kvp.Key, tier);
                if (upgrade != null)
                {
                    PlayerAttackManager.Instance.ApplyGlobalUpgrade(upgrade);
                }
            }
        }
    }
}
