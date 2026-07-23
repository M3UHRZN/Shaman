using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Alt-orta dinamik tower hotbar.
/// BuildingManager.availableTowers'a göre slotları üretir,
/// seçili kuleyi outline'lar, mana yetmezse grey-out yapar.
/// Build mode'da fade in, kapanınca fade out.
/// </summary>
public class TowerHotbarUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TowerHotbarSlotUI _slotPrefab;
    [SerializeField] private Transform _slotContainer;
    [SerializeField] private CanvasGroup _root;

    [Header("Visibility")]
    [Tooltip("Build mode kapalıyken de hotbar görünür mü?")]
    [SerializeField] private bool _alwaysVisible = false;
    [SerializeField, Min(0.05f)] private float _fadeDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float _idleAlpha = 0.5f;

    private readonly List<TowerHotbarSlotUI> _slots = new List<TowerHotbarSlotUI>();
    private BuildingManager _building;
    private PlayerStats _stats;

    private void Start()
    {
        _building = BuildingManager.Instance;
        _stats = PlayerStats.Instance;

        if (_building == null)
        {
            Debug.LogWarning("TowerHotbarUI: BuildingManager.Instance null!");
            return;
        }

        BuildSlots();

        FusionUnlockManager.OnTotemUnlocked += HandleTotemUnlocked;
        _building.OnSelectedTowerChanged += HandleSelectedTowerChanged;
        _building.OnBuildingStateChanged += HandleBuildingStateChanged;

        if (_stats != null)
            _stats.OnManaChanged += HandleManaChanged;

        // İlk sync
        HandleBuildingStateChanged(_building.IsBuilding);
        HandleSelectedTowerChanged(_building.SelectedTower);
        RefreshLockStates();
        if (_stats != null)
            HandleManaChanged(_stats.CurrentMana, _stats.MaxMana);
    }

    private void OnDestroy()
    {
        FusionUnlockManager.OnTotemUnlocked -= HandleTotemUnlocked;

        if (_building != null)
        {
            _building.OnSelectedTowerChanged -= HandleSelectedTowerChanged;
            _building.OnBuildingStateChanged -= HandleBuildingStateChanged;
        }
        if (_stats != null)
            _stats.OnManaChanged -= HandleManaChanged;

        _root?.DOKill();
    }

    private void BuildSlots()
    {
        if (_slotPrefab == null || _slotContainer == null || _building == null) return;

        for (int i = _slotContainer.childCount - 1; i >= 0; i--)
            Destroy(_slotContainer.GetChild(i).gameObject);
        _slots.Clear();

        var towers = _building.AvailableTowers;
        for (int i = 0; i < towers.Count; i++)
        {
            var slot = Instantiate(_slotPrefab, _slotContainer);
            slot.Bind(towers[i], i + 1); // hotkey 1-based
            _slots.Add(slot);
        }
    }

    private void HandleSelectedTowerChanged(TowerData selected)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            bool isSelected = selected != null && _slots[i].Data == selected;
            _slots[i].SetSelected(isSelected);
        }
    }

    private void HandleBuildingStateChanged(bool isBuilding)
    {
        if (_root == null) return;

        float targetAlpha = isBuilding ? 1f : (_alwaysVisible ? _idleAlpha : 0f);
        bool blocks = isBuilding;

        _root.blocksRaycasts = blocks;
        _root.DOKill();
        _root.DOFade(targetAlpha, _fadeDuration).SetEase(Ease.OutCubic);
    }

    private void HandleTotemUnlocked(TowerData totem)
    {
        RefreshLockStates();
    }

    private void RefreshLockStates()
    {
        if (FusionUnlockManager.Instance == null) return;

        for (int i = 0; i < _slots.Count; i++)
        {
            TowerData data = _slots[i].Data;
            if (data == null) continue;
            _slots[i].SetLocked(!FusionUnlockManager.Instance.IsTotemUnlocked(data));
        }
    }

    private void HandleManaChanged(float current, float max)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var data = _slots[i].Data;
            if (data == null) continue;
            _slots[i].SetAffordable(current >= data.placementManaCost);
        }
    }
}
