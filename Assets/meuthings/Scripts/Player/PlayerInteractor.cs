using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Oyuncu üzerinde durur. InteractPress, InteractHold inputlarını dinler,
/// menzildeki en yakın IInteractable'a iletir.
/// InteractPress (Press) → Interact() — anlık tepki (kule aktifleştirme, skill tree vb.)
/// InteractHold (Hold)   → InteractHold() — basılı tutma (mana transfer, ayin başlatma)
/// Prompt: Canvas olmadan dünya uzayında TextMeshPro ile objenin üstünde gösterilir.
/// </summary>
[DefaultExecutionOrder(-50)]
public class PlayerInteractor : MonoBehaviour
{
    [Header("World-Space Prompt")]
    [Tooltip("Obje üzerindeki prompt'un Y offset'i")]
    [SerializeField] private float _promptYOffset = 2.5f;
    [Tooltip("Prompt yazı boyutu")]
    [SerializeField] private float _promptFontSize = 5f;
    [Tooltip("Prompt rengi")]
    [SerializeField] private Color _promptColor = Color.white;

    private PlayerInput _playerInput;
    private InputAction _interactPressAction;
    private InputAction _interactHoldAction;

    // Menzildeki tüm aktif interactable'lar (kendileri Register/Unregister yapar)
    private static readonly List<IInteractable> _registered = new List<IInteractable>();

    private IInteractable _currentTarget;

    // Hold durumu — tuş basılı tutulduğu sürece true
    private bool _isHolding;
    private IInteractable _holdTarget;

    // World-space prompt objesi (runtime oluşturulur)
    private GameObject _promptObj;
    private TextMeshPro _promptTMP;
    private Camera _mainCam;

    // ── Static API ─────────────────────────────────────────────────────────────
    public static void Register(IInteractable i)
    {
        if (!_registered.Contains(i)) _registered.Add(i);
    }

    public static void Unregister(IInteractable i)
    {
        _registered.Remove(i);
    }
    // ───────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        CreateWorldPrompt();

        // Action'ları Awake'de bul — OnEnable'dan önce hazır olmalı
        if (_playerInput != null)
        {
            _interactPressAction = _playerInput.actions.FindAction("InteractPress");
            _interactHoldAction = _playerInput.actions.FindAction("InteractHold");
        }

        if (_interactPressAction == null)
            Debug.LogWarning("PlayerInteractor: 'InteractPress' action bulunamadı!");
        if (_interactHoldAction == null)
            Debug.LogWarning("PlayerInteractor: 'InteractHold' action bulunamadı!");
    }

    private void Start()
    {
        _mainCam = Camera.main;
    }

    private void OnEnable()
    {
        if (_interactHoldAction != null)
        {
            _interactHoldAction.performed += OnInteractHoldPerformed;
            _interactHoldAction.canceled += OnInteractHoldCanceled;
        }
    }

    private void OnDisable()
    {
        if (_interactHoldAction != null)
        {
            _interactHoldAction.performed -= OnInteractHoldPerformed;
            _interactHoldAction.canceled -= OnInteractHoldCanceled;
        }

        StopHold();
    }

    private void Update()
    {
        // Paused durumda prompt gösterme ve interact'ı engelle
        if (GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Paused)
        {
            StopHold();
            HidePrompt();
            return;
        }

        _currentTarget = FindClosestInRange();

        // Hold devam ediyorsa ama hedef değiştiyse veya menzil dışına çıktıysa durdur
        if (_isHolding && (_holdTarget == null || _holdTarget != _currentTarget))
        {
            StopHold();
        }

        // Sürekli hold — her frame InteractHold çağır (mana transfer gibi)
        if (_isHolding && _holdTarget != null)
        {
            _holdTarget.InteractHold();
        }

        // Prompt göster/gizle
        if (_currentTarget != null)
        {
            ShowPromptAboveTarget(_currentTarget);
        }
        else
        {
            HidePrompt();
        }

        // Press — anlık tepki (kule aktifleştirme, skill tree vb.)
        if (_currentTarget != null && _interactPressAction != null
            && _interactPressAction.WasPerformedThisFrame())
        {
            _currentTarget.Interact();
            HidePrompt();
        }
    }

    // ── Hold Callbacks ────────────────────────────────────────────────────────

    private void OnInteractHoldPerformed(InputAction.CallbackContext ctx)
    {
        if (GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Paused)
            return;

        if (_currentTarget != null && _currentTarget.SupportsHold)
        {
            _isHolding = true;
            _holdTarget = _currentTarget;
            _holdTarget.InteractHold();
        }
    }

    private void OnInteractHoldCanceled(InputAction.CallbackContext ctx)
    {
        StopHold();
    }

    private void StopHold()
    {
        if (_isHolding && _holdTarget is TowerInteractable tower)
        {
            tower.StopHolding();
        }
        _isHolding = false;
        _holdTarget = null;
    }

    private void LateUpdate()
    {
        // Billboard — prompt'u her zaman kameraya döndür
        if (_promptObj != null && _promptObj.activeSelf && _mainCam != null)
        {
            _promptObj.transform.rotation = _mainCam.transform.rotation;
        }
    }

    // ── World-Space Prompt ──────────────────────────────────────────────────────

    private void CreateWorldPrompt()
    {
        _promptObj = new GameObject("InteractPrompt_World");
        _promptObj.transform.SetParent(null);
        DontDestroyOnLoad(_promptObj);

        _promptTMP = _promptObj.AddComponent<TextMeshPro>();
        _promptTMP.alignment = TextAlignmentOptions.Center;
        _promptTMP.fontSize = _promptFontSize;
        _promptTMP.color = _promptColor;
        _promptTMP.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        _promptTMP.overflowMode = TextOverflowModes.Overflow;
        _promptTMP.sortingOrder = 100;

        _promptObj.SetActive(false);
    }

    private void ShowPromptAboveTarget(IInteractable target)
    {
        if (_promptObj == null || _promptTMP == null) return;

        var mono = target as MonoBehaviour;
        if (mono == null) return;

        Vector3 targetPos = mono.transform.position;
        targetPos.y += _promptYOffset;

        _promptObj.transform.position = targetPos;
        _promptTMP.text = target.PromptText;

        if (!_promptObj.activeSelf)
            _promptObj.SetActive(true);
    }

    private void HidePrompt()
    {
        if (_promptObj != null && _promptObj.activeSelf)
            _promptObj.SetActive(false);
    }

    // ── Arama ────────────────────────────────────────────────────────────────────

    private IInteractable FindClosestInRange()
    {
        IInteractable closest = null;
        float closestDistSqr = float.MaxValue;

        for (int i = _registered.Count - 1; i >= 0; i--)
        {
            var candidate = _registered[i];

            if (candidate is MonoBehaviour mb && mb == null)
            {
                _registered.RemoveAt(i);
                continue;
            }

            if (!candidate.CanInteract()) continue;

            var mono = candidate as MonoBehaviour;
            if (mono == null) continue;

            float distSqr = (mono.transform.position - transform.position).sqrMagnitude;
            float rangeSqr = candidate.InteractRange * candidate.InteractRange;

            if (distSqr <= rangeSqr && distSqr < closestDistSqr)
            {
                closestDistSqr = distSqr;
                closest = candidate;
            }
        }

        return closest;
    }

    private void OnDestroy()
    {
        if (_promptObj != null)
            Destroy(_promptObj);
    }
}
