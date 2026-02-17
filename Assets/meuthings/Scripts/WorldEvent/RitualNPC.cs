using UnityEngine;
using UnityEngine.InputSystem;
using System;

/// <summary>
/// Ayin NPC'si. Haritada rastgele bir yerde belirir.
/// Oyuncu yaklaşıp E tuşuna basınca ayini başlatır.
/// Düşmanlar tarafından hedef alınabilir ve öldürülebilir.
/// </summary>
public class RitualNPC : MonoBehaviour
{
    /// <summary>
    /// Aktif Ritual NPC referansı. Düşman hedefleme sistemi tarafından kullanılır.
    /// NPC yok edildiğinde veya ritual bittiğinde null olur.
    /// </summary>
    public static RitualNPC ActiveInstance { get; private set; }

    /// <summary>
    /// NPC öldüğünde tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDestroy'da unsubscribe yapın!
    /// </summary>
    public static event Action<RitualNPC> OnNPCDeath;

    [Header("Etkileşim")]
    [Tooltip("Oyuncunun etkileşim yapabileceği maksimum mesafe")]
    [SerializeField] private float _interactionRange = 3f;

    [Header("Görsel")]
    [Tooltip("'E tuşuna bas' prompt objesi (world-space canvas)")]
    [SerializeField] private GameObject _interactPrompt;

    [Header("Can")]
    [Tooltip("NPC'nin maksimum canı")]
    [SerializeField] private float _maxHP = 100f;

    private float _currentHP;
    private bool _isDead;

    private Transform _playerTransform;
    private bool _isPlayerInRange;
    private bool _isInteracted;

    // Properties
    public float CurrentHP => _currentHP;
    public float MaxHP => _maxHP;
    public float HPPercent => _maxHP > 0 ? _currentHP / _maxHP : 0f;
    public bool IsDead => _isDead;

    private void OnDisable()
    {
        if (ActiveInstance == this)
            ActiveInstance = null;
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this)
            ActiveInstance = null;
    }

    /// <summary>
    /// NPC'yi düşmanlar tarafından hedef alınabilir/alınamaz yap.
    /// Sadece ritual aktifken true yapılmalı.
    /// </summary>
    public void SetTargetable(bool targetable)
    {
        ActiveInstance = targetable ? this : null;
    }

    private void Start()
    {
        _currentHP = _maxHP;
        _isDead = false;

        // Oyuncuyu bul
        var playerController = FindFirstObjectByType<IsometricCharacterController>();
        if (playerController != null)
            _playerTransform = playerController.transform;

        if (_interactPrompt != null)
            _interactPrompt.SetActive(false);
    }

    private void Update()
    {
        if (_isInteracted || _isDead || _playerTransform == null) return;

        // Mesafe kontrolü
        float distanceSqr = (transform.position - _playerTransform.position).sqrMagnitude;
        _isPlayerInRange = distanceSqr <= _interactionRange * _interactionRange;

        // Prompt göster/gizle
        if (_interactPrompt != null)
            _interactPrompt.SetActive(_isPlayerInRange);

        // E tuşu kontrolü (ShamanManaTransfer ile aynı pattern)
        if (_isPlayerInRange)
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                OnInteract();
            }
        }
    }

    private void OnInteract()
    {
        _isInteracted = true;

        if (_interactPrompt != null)
            _interactPrompt.SetActive(false);

        // RitualManager'a ayini başlat
        if (RitualManager.Instance != null)
        {
            RitualManager.Instance.StartRitual(transform.position);
        }
        #if UNITY_EDITOR
        else
        {
            Debug.LogWarning("RitualNPC: RitualManager.Instance bulunamadı!");
        }
        #endif
    }

    /// <summary>
    /// RitualManager tarafından RitualData'dan HP ayarlamak için çağrılır.
    /// </summary>
    public void SetMaxHP(float maxHP)
    {
        _maxHP = maxHP;
        _currentHP = maxHP;
    }

    /// <summary>
    /// NPC'ye hasar ver. Düşmanlar tarafından çağrılır.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (_isDead) return;

        _currentHP -= damage;

        if (_currentHP <= 0)
        {
            _currentHP = 0;
            Die();
        }
    }

    private void Die()
    {
        if (_isDead) return;
        _isDead = true;

        if (_interactPrompt != null)
            _interactPrompt.SetActive(false);

        OnNPCDeath?.Invoke(this);

        #if UNITY_EDITOR
        Debug.Log("RitualNPC: NPC öldü!");
        #endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _interactionRange);
    }
}
