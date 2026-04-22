using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class PlayerAttackManager : MonoBehaviour
{
    public static PlayerAttackManager Instance { get; private set; }

    [Header("Starting Attacks")]
    [SerializeField] private List<AttackData> initialAttacks;
    
    [Header("Runtime")]
    [SerializeField] private List<AttackBehaviour> activeAttacks = new List<AttackBehaviour>();

    // Aktif saldırıları dışarıdan okumak için
    public List<AttackBehaviour> ActiveAttacks => activeAttacks;

    // Ritual gibi sistemler tarafından kullanılır - saldırıları tamamen durdurur
    private bool _attacksEnabled = true;

    /// <summary>
    /// Oyuncu saldırılarını aç/kapa. Ritual gibi sistemler tarafından kullanılır.
    /// </summary>
    public void SetAttacksEnabled(bool enabled) => _attacksEnabled = enabled;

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
        // Başlangıç saldırılarını ekle
        if (initialAttacks != null)
        {
            Debug.Log($"[PlayerAttackManager] Başlangıç saldırıları yükleniyor: {initialAttacks.Count} adet");

            for (int i = 0; i < initialAttacks.Count; i++)
            {
                var data = initialAttacks[i];
                Debug.Log($"[PlayerAttackManager] [{i + 1}/{initialAttacks.Count}] Ekleniyor: {(data != null ? data.attackName : "NULL")}");
                AddAttack(data);
            }

            Debug.Log($"[PlayerAttackManager] Yükleme tamamlandı. Aktif saldırı sayısı: {activeAttacks.Count}");
        }
    }

    private void Update()
    {
        if (!_attacksEnabled) return;

        // Tüm aktif saldırıları güncelle
        for (int i = activeAttacks.Count - 1; i >= 0; i--)
        {
            if (activeAttacks[i] != null)
            {
                activeAttacks[i].Tick();
            }
        }
    }

    /// <summary>
    /// Yeni bir saldırı yeteneği ekler veya varsa upgrade eder.
    /// Factory Pattern kullanarak attack behaviour oluşturur.
    /// </summary>
    public void AddAttack(AttackData data)
    {
        if (data == null)
        {
            Debug.LogWarning("[PlayerAttackManager] AddAttack: data NULL!");
            return;
        }

        // Zaten bu saldırı var mı? (Aynı ScriptableObject instance kontrolü)
        var existing = activeAttacks.FirstOrDefault(a => a.BaseData == data);
        if (existing != null)
        {
            Debug.LogWarning($"[PlayerAttackManager] DUPLICATE: '{data.name}' zaten ekli, atlanıyor.");
            return;
        }

        // Factory Pattern ile behaviour oluştur
        IAttackFactory factory = AttackFactoryRegistry.GetFactory(data);
        if (factory == null)
        {
            Debug.LogError($"[PlayerAttackManager] FACTORY YOK: {data.GetType().Name} için factory bulunamadı!");
            return;
        }

        try
        {
            AttackBehaviour newBehaviour = factory.CreateBehaviour(gameObject, data);

            if (newBehaviour != null)
            {
                activeAttacks.Add(newBehaviour);
                Debug.Log($"[PlayerAttackManager] OK: '{data.attackName}' eklendi. (Toplam: {activeAttacks.Count})");
            }
            else
            {
                Debug.LogError($"[PlayerAttackManager] HATA: Factory behaviour döndürmedi: {data.attackName}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[PlayerAttackManager] EXCEPTION: {data.attackName} - {ex.Message}");
        }
    }

    /// <summary>
    /// Spesifik bir saldırıyı upgrade et.
    /// </summary>
    public void UpgradeAttack(string attackName)
    {
        // Şimdilik placeholder. İleride AttackBehaviour içine level/multiplier ekleyip burada artıracağız.
        #if UNITY_EDITOR
        Debug.Log($"Upgrade istendi: {attackName}");
        #endif
    }

    #region Global Upgrade System

    // Global upgrade state
    private float _globalDamageMultiplier = 1f;
    private float _globalCooldownMultiplier = 1f;
    private float _globalRangeBonus = 0f;
    private int _globalProjectileBonus = 0;

    // Special effects
    private bool _hasPierce = false;
    private int _pierceCount = 0;
    private float _pierceDamagePercent = 0.75f;
    private bool _hasSplash = false;
    private float _splashRadius = 0f;
    private float _splashDamagePercent = 0.5f;
    private bool _hasChain = false;
    private int _chainCount = 0;
    private float _chainRange = 3f;
    private float _chainDamagePercent = 0.5f;

    // Public getters
    public float GlobalDamageMultiplier => _globalDamageMultiplier;
    public float GlobalCooldownMultiplier => _globalCooldownMultiplier;
    public float GlobalRangeBonus => _globalRangeBonus;
    public int GlobalProjectileBonus => _globalProjectileBonus;
    public bool HasPierce => _hasPierce;
    public int PierceCount => _pierceCount;
    public float PierceDamagePercent => _pierceDamagePercent;
    public bool HasSplash => _hasSplash;
    public float SplashRadius => _splashRadius;
    public float SplashDamagePercent => _splashDamagePercent;
    public bool HasChain => _hasChain;
    public int ChainCount => _chainCount;
    public float ChainRange => _chainRange;
    public float ChainDamagePercent => _chainDamagePercent;

    /// <summary>
    /// Global upgrade uygula (PlayerAttackUpgradeManager tarafından çağrılır).
    /// </summary>
    public void ApplyGlobalUpgrade(PlayerAttackUpgradeData upgrade)
    {
        if (upgrade == null) return;

        bool isPerAttack = !string.IsNullOrEmpty(upgrade.targetAttackName);

        if (isPerAttack)
        {
            // Per-attack upgrade: sadece ilgili behaviour'a dispatch et, global'lere dokunma
            foreach (var attack in activeAttacks)
                attack?.OnGlobalUpgradeApplied(upgrade);

            #if UNITY_EDITOR
            Debug.Log($"[AttackUpgrade] Per-attack: '{upgrade.targetAttackName}' → {upgrade.upgradeName}");
            #endif
            return;
        }

        // Truly global upgrade (targetAttackName boş): tüm saldırıları etkiler
        _globalDamageMultiplier   *= upgrade.damageMultiplier;
        _globalCooldownMultiplier *= upgrade.cooldownMultiplier;
        _globalRangeBonus         += upgrade.rangeBonus;
        _globalProjectileBonus    += upgrade.projectileCountBonus;

        if (upgrade.unlockPierce)
        {
            _hasPierce = true;
            _pierceCount = Mathf.Max(_pierceCount, upgrade.pierceCount);
            _pierceDamagePercent = upgrade.pierceDamagePercent;
        }
        if (upgrade.unlockSplash)
        {
            _hasSplash = true;
            _splashRadius = Mathf.Max(_splashRadius, upgrade.splashRadius);
            _splashDamagePercent = upgrade.splashDamagePercent;
        }
        if (upgrade.unlockChain)
        {
            _hasChain = true;
            _chainCount = Mathf.Max(_chainCount, upgrade.chainCount);
            _chainRange = Mathf.Max(_chainRange, upgrade.chainRange);
            _chainDamagePercent = upgrade.chainDamagePercent;
        }

        foreach (var attack in activeAttacks)
            attack?.OnGlobalUpgradeApplied(upgrade);

        #if UNITY_EDITOR
        Debug.Log($"[AttackUpgrade] Global: {upgrade.upgradeName}");
        #endif
    }

    /// <summary>
    /// Upgrade state'i sıfırla (yeni oyun başlangıcı için).
    /// </summary>
    public void ResetUpgradeState()
    {
        _globalDamageMultiplier = 1f;
        _globalCooldownMultiplier = 1f;
        _globalRangeBonus = 0f;
        _globalProjectileBonus = 0;
        _hasPierce = false;
        _pierceCount = 0;
        _pierceDamagePercent = 0.75f;
        _hasSplash = false;
        _splashRadius = 0f;
        _splashDamagePercent = 0.5f;
        _hasChain = false;
        _chainCount = 0;
        _chainRange = 3f;
        _chainDamagePercent = 0.5f;
    }

    #endregion
}
