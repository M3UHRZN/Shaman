using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Sol-alt çanta ikonu + popup slot bar.
/// Hem Button click hem ToggleInventory input action TogglePanel()'i çağırır.
/// PlayerInventory.OnItemChanged (static event) ile slotlar refresh olur.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Button _bagButton;
    [SerializeField] private RectTransform _bagButtonRect;
    [SerializeField] private CanvasGroup _slotsPanel;
    [SerializeField] private Transform _slotsContainer;
    [SerializeField] private InventorySlotUI _slotPrefab;

    [Header("Settings")]
    [SerializeField, Range(1, 12)] private int _slotCount = 6;
    [SerializeField, Min(0.05f)] private float _fadeDuration = 0.2f;

    [Header("Bag Feedback")]
    [SerializeField] private float _bagPunchScale = 0.2f;
    [SerializeField] private float _bagPunchDuration = 0.18f;

    private readonly List<InventorySlotUI> _slots = new List<InventorySlotUI>();
    private bool _isOpen;
    private bool _subscribed;

    private PlayerInput _playerInput;
    private InputAction _toggleAction;

    private void Awake()
    {
        // Awake'de input action bul (OnEnable Start'tan önce gelir)
        _playerInput = FindFirstObjectByType<PlayerInput>();
        if (_playerInput != null)
        {
            var playerMap = _playerInput.actions.FindActionMap("Player");
            if (playerMap != null)
                _toggleAction = playerMap.FindAction("ToggleInventory");
        }

        if (_bagButton != null)
            _bagButton.onClick.AddListener(TogglePanel);
    }

    private void OnEnable()
    {
        if (_toggleAction != null)
        {
            _toggleAction.performed += OnTogglePressed;
            if (!_toggleAction.enabled) _toggleAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (_toggleAction != null)
            _toggleAction.performed -= OnTogglePressed;
    }

    private void Start()
    {
        BuildSlots();
        SetPanelOpen(false, instant: true);

        // Static event — OnDestroy'da unsubscribe ZORUNLU (CLAUDE.md gotcha)
        PlayerInventory.OnItemChanged += HandleItemChanged;
        _subscribed = true;

        Refresh();
    }

    private void OnDestroy()
    {
        if (_subscribed)
        {
            PlayerInventory.OnItemChanged -= HandleItemChanged;
            _subscribed = false;
        }
        if (_bagButton != null)
            _bagButton.onClick.RemoveListener(TogglePanel);

        _slotsPanel?.DOKill();
        if (_bagButtonRect != null) _bagButtonRect.DOKill();
    }

    private void BuildSlots()
    {
        if (_slotPrefab == null || _slotsContainer == null) return;

        // Editor'da test için var olan child'ları temizle
        for (int i = _slotsContainer.childCount - 1; i >= 0; i--)
            Destroy(_slotsContainer.GetChild(i).gameObject);

        _slots.Clear();
        for (int i = 0; i < _slotCount; i++)
        {
            var slot = Instantiate(_slotPrefab, _slotsContainer);
            slot.Clear();
            _slots.Add(slot);
        }
    }

    private void OnTogglePressed(InputAction.CallbackContext ctx)
    {
        TogglePanel();
    }

    public void TogglePanel()
    {
        SetPanelOpen(!_isOpen, instant: false);
    }

    private void SetPanelOpen(bool open, bool instant)
    {
        _isOpen = open;
        if (_slotsPanel == null) return;

        _slotsPanel.blocksRaycasts = open;
        _slotsPanel.interactable = open;

        _slotsPanel.DOKill();
        if (instant)
        {
            _slotsPanel.alpha = open ? 1f : 0f;
        }
        else
        {
            _slotsPanel.DOFade(open ? 1f : 0f, _fadeDuration).SetEase(Ease.OutCubic);
        }

        if (open && _bagButtonRect != null)
        {
            _bagButtonRect.DOKill(true);
            _bagButtonRect.DOPunchScale(Vector3.one * _bagPunchScale, _bagPunchDuration, 1, 0.5f);
        }
    }

    private void HandleItemChanged(ItemData item, int count)
    {
        Refresh();

        // Açıkken hafif feedback — kapalıyken bag icon'da pulse
        if (!_isOpen && _bagButtonRect != null)
        {
            _bagButtonRect.DOKill(true);
            _bagButtonRect.DOPunchScale(Vector3.one * _bagPunchScale * 0.6f, _bagPunchDuration, 1, 0.5f);
        }
    }

    private void Refresh()
    {
        if (_slots.Count == 0 || PlayerInventory.Instance == null) return;

        var items = PlayerInventory.Instance.GetAllItems();
        int slotIndex = 0;
        foreach (var kvp in items)
        {
            if (slotIndex >= _slots.Count) break;
            if (kvp.Key == null || kvp.Value <= 0) continue;
            _slots[slotIndex].Bind(kvp.Key, kvp.Value);
            slotIndex++;
        }
        for (int i = slotIndex; i < _slots.Count; i++)
            _slots[i].Clear();
    }
}
