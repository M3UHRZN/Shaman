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

    [Header("Yıldız Reçete Kataloğu")]
    [SerializeField] private List<TowerFusionData> _allFusionRecipes = new();
    [SerializeField] private bool _debugUnlockAllRecipes = true;

    private readonly HashSet<TowerFusionData> _unlockedFusions = new();
    private readonly List<RecipeDef> _recipeDefinitions = new();
    private readonly Dictionary<string, TowerData> _resultByKey = new();
    public IReadOnlyList<TowerFusionData> AllFusionRecipes => _allFusionRecipes;

    [Header("Kat İzinleri — Faz 5'te skill tree düğümüne bağlanacak (geçici debug)")]
    [SerializeField] private bool _debugAllowHeight2 = true;
    [SerializeField] private bool _debugAllowHeight3 = true;

    /// <summary>Verilen stack yüksekliğine çıkma izni açık mı?</summary>
    public bool IsStackHeightUnlocked(int height)
    {
        if (height <= 1) return true;
        if (height == 2) return _debugAllowHeight2;
        if (height == 3) return _debugAllowHeight3;
        return false;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        RebuildCatalog();
    }

    private void RebuildCatalog()
    {
        _recipeDefinitions.Clear();
        _resultByKey.Clear();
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
        }
    }

    public HashSet<string> GetUnlockedRecipeKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (_debugUnlockAllRecipes)
        {
            foreach (TowerFusionData recipe in _allFusionRecipes)
                if (recipe != null && recipe.IsValid) keys.Add(recipe.name);
        }
        else
        {
            foreach (TowerFusionData recipe in _unlockedFusions)
                if (recipe != null) keys.Add(recipe.name);
        }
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
        if (fusion == null || !_unlockedFusions.Add(fusion)) return;

        OnFusionUnlocked?.Invoke(fusion);
        ResolveAllPlacedTowers(true);

#if UNITY_EDITOR
        Debug.Log($"Fusion açıldı: {fusion.name} → {fusion.resultTower?.towerName}");
#endif
    }

    public bool IsFusionUnlocked(TowerFusionData fusion)
    {
        if (fusion == null) return false;
        if (_debugUnlockAllRecipes)
            return fusion.IsValid && _allFusionRecipes.Contains(fusion);
        return _unlockedFusions.Contains(fusion);
    }

    public FusionUnlockSaveData GetSaveData()
    {
        var data = new FusionUnlockSaveData
        {
            unlockedFusionNames = new List<string>()
        };

        foreach (TowerFusionData fusion in _unlockedFusions)
            if (fusion != null) data.unlockedFusionNames.Add(fusion.name);

        return data;
    }

    public void LoadSaveData(FusionUnlockSaveData data)
    {
        _unlockedFusions.Clear();

        if (data != null && data.unlockedFusionNames != null)
        {
            foreach (string fusionName in data.unlockedFusionNames)
            {
                TowerFusionData fusion = Resources.Load<TowerFusionData>($"FusionData/{fusionName}");
                if (fusion != null)
                    _unlockedFusions.Add(fusion);
                else
                    Debug.LogWarning($"Fusion verisi bulunamadı: {fusionName}");
            }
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
