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
            foreach (var data in initialAttacks)
            {
                AddAttack(data); // Zaten unique kontrolü AddAttack içinde
            }
        }
    }

    private void Update()
    {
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
    /// Yeni bir saldırı yeteneği ekler veya varsa upgrade eder (basit mantık).
    /// </summary>
    public void AddAttack(AttackData data)
    {
        if (data == null) return;

        // Zaten bu saldırı var mı?
        var existing = activeAttacks.FirstOrDefault(a => a.BaseData.attackName == data.attackName);
        if (existing != null)
        {
            // Upgrade Logic buraya eklenebilir
            #if UNITY_EDITOR
            Debug.Log($"Attack zaten var: {data.attackName}. Upgrade sistemi henüz aktif değil.");
            #endif
            return;
        }

        AttackBehaviour newBehaviour = null;

        if (data is ProjectileAttackData projData)
        {
            var comp = gameObject.AddComponent<ProjectileAttackBehaviour>();
            comp.SetData(projData);
            newBehaviour = comp;
        }
        else if (data is OrbitingAttackData orbitData)
        {
            var comp = gameObject.AddComponent<OrbitingAttackBehaviour>();
            comp.SetData(orbitData);
            newBehaviour = comp;
        }
        else if (data is AreaDenialAttackData areaDenialData)
        {
            var comp = gameObject.AddComponent<AreaDenialAttackBehaviour>();
            comp.SetData(areaDenialData);
            newBehaviour = comp;
        }

        if (newBehaviour != null)
        {
            activeAttacks.Add(newBehaviour);

            #if UNITY_EDITOR
            Debug.Log($"Saldırı Eklendi: {data.attackName}");
            #endif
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
    private bool _hasSplash = false;
    private float _splashRadius = 0f;
    private float _splashDamagePercent = 0.5f;
    private bool _hasChain = false;
    private int _chainCount = 0;
    private float _chainRange = 3f;

    // Public getters
    public float GlobalDamageMultiplier => _globalDamageMultiplier;
    public float GlobalCooldownMultiplier => _globalCooldownMultiplier;
    public float GlobalRangeBonus => _globalRangeBonus;
    public int GlobalProjectileBonus => _globalProjectileBonus;
    public bool HasPierce => _hasPierce;
    public int PierceCount => _pierceCount;
    public bool HasSplash => _hasSplash;
    public float SplashRadius => _splashRadius;
    public float SplashDamagePercent => _splashDamagePercent;
    public bool HasChain => _hasChain;
    public int ChainCount => _chainCount;
    public float ChainRange => _chainRange;

    /// <summary>
    /// Global upgrade uygula (PlayerAttackUpgradeManager tarafından çağrılır).
    /// </summary>
    public void ApplyGlobalUpgrade(PlayerAttackUpgradeData upgrade)
    {
        if (upgrade == null) return;

        // Stat bonuslarını uygula
        _globalDamageMultiplier *= upgrade.damageMultiplier;
        _globalCooldownMultiplier *= upgrade.cooldownMultiplier;
        _globalRangeBonus += upgrade.rangeBonus;
        _globalProjectileBonus += upgrade.projectileCountBonus;

        // Special effects
        if (upgrade.unlockPierce)
        {
            _hasPierce = true;
            _pierceCount = Mathf.Max(_pierceCount, upgrade.pierceCount);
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
        }

        // Tüm aktif saldırılara bildir
        foreach (var attack in activeAttacks)
        {
            if (attack != null)
            {
                attack.OnGlobalUpgradeApplied(upgrade);
            }
        }

        #if UNITY_EDITOR
        Debug.Log($"Global upgrade uygulandı: {upgrade.upgradeName}");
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
        _hasSplash = false;
        _splashRadius = 0f;
        _splashDamagePercent = 0.5f;
        _hasChain = false;
        _chainCount = 0;
        _chainRange = 3f;
    }

    #endregion
}
