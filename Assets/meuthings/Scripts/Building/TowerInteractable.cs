using UnityEngine;

/// <summary>
/// Kulelere IInteractable desteği ekler.
/// Hold (E basılı tut) → Oyuncudan kuleye mana transfer eder (tick bazlı, tam sayı).
/// Press (E) → Pasif moddaki kuleyi aktifleştirir.
/// Tower component'ı ile aynı GO üzerinde durur.
/// PlayerInteractor hold süresince her frame InteractHold() çağırır.
/// </summary>
public class TowerInteractable : MonoBehaviour, IInteractable
{
    [Header("Mana Transfer")]
    [Tooltip("Her tick'te transfer edilecek mana (tam sayı)")]
    [SerializeField] private int _manaPerTick = 4;
    [Tooltip("Transfer aralığı (saniye)")]
    [SerializeField] private float _tickInterval = 0.2f;

    private Tower _tower;
    private float _tickTimer;

    // ── IInteractable ─────────────────────────────────────────────────────
    public float InteractRange => _tower != null ? _tower.ManaTransferRange : 0f;

    public string PromptText
    {
        get
        {
            if (_tower == null) return "";

            string action;
            if (_tower.IsPassive)
                action = "[E] Aktifleştir | [E Basılı Tut] Mana Ver";
            else if (_tower.ManaPercent < 1f)
                action = "[E Basılı Tut] Mana Ver";
            else
                return "";

            string identityName = _tower.EffectiveData != null
                ? _tower.EffectiveData.towerName
                : "Kule";
            string dormant = _tower.HasDormantStarPotential
                ? "\nUyanmamış yıldız: ?"
                : "";
            return identityName + dormant + "\n" + action;
        }
    }

    public bool CanInteract()
    {
        if (_tower == null || _tower.IsDead) return false;
        return _tower.IsPassive || _tower.ManaPercent < 1f;
    }

    public void Interact()
    {
        // Press — sadece pasif moddayken aktifleştir
        if (_tower == null || !_tower.IsPassive) return;
        if (PlayerStats.Instance == null) return;

        // 1 mana transfer edip kuleyi aktifleştir
        float transferred = PlayerStats.Instance.TransferMana(1f);
        if (transferred > 0f)
        {
            _tower.AddMana(Mathf.Floor(transferred));
        }
    }

    public bool SupportsHold => true;

    /// <summary>
    /// PlayerInteractor tarafından hold süresince her frame çağrılır.
    /// Tick bazlı çalışır — her _tickInterval'da _manaPerTick kadar tam sayı transfer.
    /// </summary>
    public void InteractHold()
    {
        if (_tower == null || _tower.IsDead) return;
        if (PlayerStats.Instance == null) return;
        if (_tower.ManaPercent >= 1f) return;

        _tickTimer += Time.deltaTime;
        if (_tickTimer < _tickInterval) return;
        _tickTimer -= _tickInterval;

        // Kuleye ne kadar mana sığar (tam sayı)
        int spaceInTower = Mathf.FloorToInt(_tower.MaxMana - _tower.CurrentMana);
        int amount = Mathf.Min(_manaPerTick, spaceInTower);

        if (amount <= 0) return;

        float transferred = PlayerStats.Instance.TransferMana(amount);
        if (transferred > 0f)
        {
            // Tam sayı olarak ekle
            _tower.AddMana(Mathf.Floor(transferred));
        }
    }

    /// <summary>
    /// Hold bırakıldığında PlayerInteractor tarafından çağrılır.
    /// </summary>
    public void StopHolding()
    {
        _tickTimer = 0f;
    }
    // ──────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        _tower = GetComponent<Tower>();

        if (_tower == null)
        {
            Debug.LogError("TowerInteractable: Tower component bulunamadı!");
            enabled = false;
            return;
        }

        PlayerInteractor.Register(this);
    }

    private void OnDestroy()
    {
        PlayerInteractor.Unregister(this);
    }
}
