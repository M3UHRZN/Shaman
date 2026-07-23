using System;
using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

/// <summary>
/// Yıldız reçete kataloğunu ve açılmış fusion kilitlerini yönetir.
/// </summary>
public class FusionUnlockManager : MonoBehaviour
{
    public static FusionUnlockManager Instance { get; private set; }

    /// <summary>
    /// Fusion açıldığında tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// </summary>
    public static event Action<TowerFusionData> OnFusionUnlocked;

    /// <summary>
    /// Taban totem acildiginda tetiklenir.
    /// UYARI: Static event - memory leak onlemek icin OnDisable/OnDestroy'da unsubscribe yapin!
    /// </summary>
    public static event Action<TowerData> OnTotemUnlocked;

    /// <summary>
    /// Kat izni acildiginda tetiklenir (2 veya 3).
    /// UYARI: Static event - memory leak onlemek icin OnDisable/OnDestroy'da unsubscribe yapin!
    /// </summary>
    public static event Action<int> OnStackPermissionUnlocked;

    [Header("Yıldız Reçete Kataloğu")]
    [SerializeField] private List<TowerFusionData> _allFusionRecipes = new();

    [Header("Başlangıç")]
    [Tooltip("Oyun basinda acik gelen taban totem (Kartal) — agacta dugumu yoktur")]
    [SerializeField] private TowerData _startingTotem;

    private readonly List<RecipeDef> _recipeDefinitions = new();
    private readonly Dictionary<string, TowerData> _resultByKey = new();
    private readonly Dictionary<string, TowerFusionData> _recipeByKey = new();
    private ProgressionState _progression;

    /// <summary>Verilen stack yüksekliğine çıkma izni açık mı?</summary>
    public bool IsStackHeightUnlocked(int height)
        => _progression != null && _progression.IsStackHeightUnlocked(height);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Baslangic totemi atanmazsa hicbir totem acilmaz; BuildingManager her
        // StartBuilding cagrisini reddeder ve oyuncu hicbir sey insa edemez.
        // Sessiz soft-lock yerine acik uyari ver.
        if (_startingTotem == null)
            Debug.LogError("FusionUnlockManager: _startingTotem atanmamis! " +
                           "Hicbir taban totem acik olmayacak, insa edilemeyecek.", this);

        _progression = new ProgressionState(_startingTotem != null ? _startingTotem.name : null);
        RebuildCatalog();
    }

    private void RebuildCatalog()
    {
        _recipeDefinitions.Clear();
        _resultByKey.Clear();
        _recipeByKey.Clear();
        var recipeKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (TowerFusionData recipe in _allFusionRecipes)
        {
            if (recipe == null || !recipe.IsValid)
            {
                Debug.LogWarning("Geçersiz yıldız reçetesi katalogdan atlandı.", recipe);
                continue;
            }

            if (!recipeKeys.Add(recipe.name))
            {
                Debug.LogWarning($"Duplicate yıldız reçete anahtarı atlandı: {recipe.name}", recipe);
                continue;
            }

            if (_resultByKey.ContainsKey(recipe.resultTower.name))
            {
                Debug.LogWarning($"Duplicate yıldız sonuç anahtarı atlandı: {recipe.resultTower.name}", recipe);
                continue;
            }

            _recipeDefinitions.Add(recipe.ToRecipeDef());
            _resultByKey.Add(recipe.resultTower.name, recipe.resultTower);
            _recipeByKey.Add(recipe.name, recipe);
        }
    }

    public HashSet<string> GetUnlockedRecipeKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (_progression == null) return keys;

        // Katalogda olmayan (silinmis/gecersiz) recete anahtarlari elenir
        foreach (string key in _progression.UnlockedRecipes)
            if (_recipeByKey.ContainsKey(key)) keys.Add(key);

        return keys;
    }

    public HashSet<string> GetAllRecipeKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (TowerFusionData recipe in _allFusionRecipes)
            if (recipe != null && recipe.IsValid) keys.Add(recipe.name);
        return keys;
    }

    public ResolveResult ResolveStack(TowerData baseData, IReadOnlyList<TowerData> uppers, bool includeLocked)
    {
        var upperKeys = new List<string>();
        if (uppers != null)
        {
            for (int i = 0; i < uppers.Count; i++)
                if (uppers[i] != null) upperKeys.Add(uppers[i].name);
        }

        ISet<string> keys = includeLocked ? GetAllRecipeKeys() : GetUnlockedRecipeKeys();
        return StackResolver.Resolve(baseData != null ? baseData.name : null,
            upperKeys, _recipeDefinitions, keys);
    }

    public TowerData GetResultTower(string effectiveKey)
    {
        if (string.IsNullOrEmpty(effectiveKey)) return null;
        _resultByKey.TryGetValue(effectiveKey, out TowerData result);
        return result;
    }

    public TowerIdentityPreview PreviewStack(TowerData baseData,
        IReadOnlyList<TowerData> uppers, TowerData pendingUpper = null)
    {
        var combined = new List<TowerData>();
        if (uppers != null)
        {
            for (int i = 0; i < uppers.Count; i++) combined.Add(uppers[i]);
        }
        if (pendingUpper != null) combined.Add(pendingUpper);

        ResolveResult current = ResolveStack(baseData, combined, false);
        ResolveResult all = ResolveStack(baseData, combined, true);
        TowerData effective = current.kind == ResolveKind.Derived
            ? baseData
            : GetResultTower(current.effectiveKey);
        bool dormant = all.kind != ResolveKind.Derived &&
                       !string.Equals(all.effectiveKey, current.effectiveKey, StringComparison.Ordinal);
        return new TowerIdentityPreview(effective != null ? effective : baseData,
            current.kind != ResolveKind.Derived, dormant);
    }

    /// <summary>Fusion kilidini aç ve mevcut kuleleri yeniden çözümle.</summary>
    public void UnlockFusion(TowerFusionData fusion)
    {
        if (fusion == null || _progression == null) return;
        if (!_progression.UnlockRecipe(fusion.name)) return;

        OnFusionUnlocked?.Invoke(fusion);
        ResolveAllPlacedTowers(true);

#if UNITY_EDITOR
        Debug.Log($"Fusion açıldı: {fusion.name} → {fusion.resultTower?.towerName}");
#endif
    }

    public bool IsFusionUnlocked(TowerFusionData fusion)
        => fusion != null && _progression != null && _progression.IsRecipeUnlocked(fusion.name);

    public bool IsTotemUnlocked(TowerData totem)
        => totem != null && _progression != null && _progression.IsTotemUnlocked(totem.name);

    /// <summary>Taban totem kilidini aç. Maliyet ÇAĞIRANIN sorumluluğu (SkillTreeUI öder).</summary>
    public void UnlockTotem(TowerData totem)
    {
        if (totem == null || _progression == null) return;
        if (!_progression.UnlockTotem(totem.name)) return;

        OnTotemUnlocked?.Invoke(totem);

#if UNITY_EDITOR
        Debug.Log($"Totem açıldı: {totem.towerName}");
#endif
    }

    /// <summary>Kat iznini aç (2 veya 3). Maliyet ÇAĞIRANIN sorumluluğu.</summary>
    public void UnlockStackHeight(int height)
    {
        if (_progression == null) return;
        if (!_progression.UnlockStackHeight(height)) return;

        OnStackPermissionUnlocked?.Invoke(height);

#if UNITY_EDITOR
        Debug.Log($"Kat izni açıldı: {height}");
#endif
    }

    public FusionUnlockSaveData GetSaveData()
    {
        var data = new FusionUnlockSaveData();
        if (_progression == null) return data;

        foreach (string key in _progression.UnlockedRecipes) data.unlockedFusionNames.Add(key);
        foreach (string key in _progression.UnlockedTotems) data.unlockedTotemNames.Add(key);
        data.stackHeight2Unlocked = _progression.IsHeight2Unlocked;
        data.stackHeight3Unlocked = _progression.IsHeight3Unlocked;

        return data;
    }

    public void LoadSaveData(FusionUnlockSaveData data)
    {
        if (_progression == null) return;

        if (data == null)
        {
            _progression.Reset();
        }
        else
        {
            _progression.LoadFrom(data.unlockedTotemNames, data.unlockedFusionNames,
                data.stackHeight2Unlocked, data.stackHeight3Unlocked);
        }

        ResolveAllPlacedTowers(false);
    }

    public void ResolveAllPlacedTowers(bool playFeedback)
    {
        if (GridSystem.Instance == null) return;
        List<Tower> towers = GridSystem.Instance.GetAllTowers();
        for (int i = 0; i < towers.Count; i++)
        {
            Tower tower = towers[i];
            if (tower != null) tower.RecalculateStack(playFeedback);
        }
    }
}
