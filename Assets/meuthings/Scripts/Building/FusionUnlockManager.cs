using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(0)]
public class FusionUnlockManager : MonoBehaviour
{
    public static FusionUnlockManager Instance { get; private set; }

    private readonly HashSet<TowerFusionData> _unlockedFusions = new HashSet<TowerFusionData>();

    public static event Action<TowerFusionData> OnFusionUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public bool UnlockFusion(TowerFusionData fusion)
    {
        if (fusion == null) return false;
        if (_unlockedFusions.Contains(fusion)) return false;

        _unlockedFusions.Add(fusion);
        OnFusionUnlocked?.Invoke(fusion);
        return true;
    }

    public bool IsFusionUnlocked(TowerFusionData fusion)
    {
        if (fusion == null) return false;
        return _unlockedFusions.Contains(fusion);
    }

    public FusionUnlockSaveData GetSaveData()
    {
        FusionUnlockSaveData data = new FusionUnlockSaveData();
        foreach (var fusion in _unlockedFusions)
        {
            if (fusion != null)
            {
                data.unlockedFusionNames.Add(fusion.name);
            }
        }

        return data;
    }

    public void LoadSaveData(FusionUnlockSaveData data)
    {
        _unlockedFusions.Clear();
        if (data?.unlockedFusionNames == null) return;

        foreach (var fusionName in data.unlockedFusionNames)
        {
            TowerFusionData fusion = Resources.Load<TowerFusionData>($"TowerFusions/{fusionName}");
            if (fusion != null)
            {
                _unlockedFusions.Add(fusion);
            }
        }
    }
}
