using System.Collections.Generic;
using Shaman.FusionCore;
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

    // PromptText her frame okunur — yeniden kullanılan tamponlar (GC yok)
    private readonly List<string> _cubeNameScratch = new List<string>(2);
    private readonly List<ModifierContribution> _modifierScratch = new List<ModifierContribution>(2);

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

            return BuildStackHeader() + "\n" + action;
        }
    }

    /// <summary>
    /// "Kartal ▸ +Kurt +Umay → Tulpar (+yavaşlatma)" — uyanmamış yıldız reçete adını
    /// sızdırmaz (?). Stack API'sinden okunur; per-frame GC üretmez.
    /// </summary>
    private string BuildStackHeader()
    {
        string baseName = _tower.Data != null ? _tower.Data.towerName : null;

        _cubeNameScratch.Clear();
        var uppers = _tower.UpperLayers;
        for (int i = 0; i < uppers.Count; i++)
            _cubeNameScratch.Add(uppers[i] != null ? uppers[i].towerName : null);

        // Sonuç yalnız kimlik tabandan farklıysa gösterilir; uyanmamış yıldız gizli
        bool hidden = _tower.HasDormantStarPotential;
        string resultName = null;
        if (!hidden && _tower.IsStar && _tower.EffectiveData != null)
            resultName = _tower.EffectiveData.towerName;

        string line = FusionTooltip.BuildStackLine(baseName, _cubeNameScratch, resultName, hidden);

        // Üst küp modifier özeti (yalnız açık kimlikte anlamlı; gizli yıldızda da zararsız)
        _modifierScratch.Clear();
        for (int i = 0; i < uppers.Count; i++)
            if (uppers[i] != null) _modifierScratch.Add(uppers[i].upperModifier);
        ResolvedModifiers resolved = ModifierMath.Accumulate(_modifierScratch);

        return line + FusionTooltip.ModifierSuffix(resolved);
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
