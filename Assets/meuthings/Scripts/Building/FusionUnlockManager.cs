using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Fusion kilidi yöneticisi.
/// Fusion'lar yetenek ağacından açılmadan kullanılamaz.
/// </summary>
public class FusionUnlockManager : MonoBehaviour
{
    public static FusionUnlockManager Instance { get; private set; }

    /// <summary>
    /// Fusion açıldığında tetiklenir.
    /// UYARI: Static event - memory leak önlemek için OnDisable'da unsubscribe yapın!
    /// </summary>
    public static event Action<TowerFusionData> OnFusionUnlocked;

    private HashSet<TowerFusionData> _unlockedFusions = new HashSet<TowerFusionData>();

    [Header("Kat İzinleri — Faz 5'te skill tree düğümüne bağlanacak (geçici debug)")]
    [SerializeField] private bool _debugAllowHeight2 = true;
    [SerializeField] private bool _debugAllowHeight3 = true;

    /// <summary>Verilen stack yüksekliğine çıkma izni açık mı? (FUSION_DESIGN §9 kilit zinciri)</summary>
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
    }

    /// <summary>
    /// Fusion kilidini aç.
    /// </summary>
    public void UnlockFusion(TowerFusionData fusion)
    {
        if (fusion == null) return;
        if (_unlockedFusions.Contains(fusion)) return;

        _unlockedFusions.Add(fusion);
        OnFusionUnlocked?.Invoke(fusion);

        #if UNITY_EDITOR
        Debug.Log($"Fusion açıldı: {fusion.tower1?.towerName} + {fusion.tower2?.towerName} → {fusion.resultTower?.towerName}");
        #endif
    }

    /// <summary>
    /// Fusion açık mı?
    /// </summary>
    public bool IsFusionUnlocked(TowerFusionData fusion)
    {
        if (fusion == null) return false;
        return _unlockedFusions.Contains(fusion);
    }

    /// <summary>
    /// Kayıt verisi oluştur.
    /// </summary>
    public FusionUnlockSaveData GetSaveData()
    {
        var data = new FusionUnlockSaveData
        {
            unlockedFusionNames = new List<string>()
        };

        foreach (var fusion in _unlockedFusions)
        {
            if (fusion != null)
                data.unlockedFusionNames.Add(fusion.name);
        }

        return data;
    }

    /// <summary>
    /// Kayıttan veri yükle.
    /// </summary>
    public void LoadSaveData(FusionUnlockSaveData data)
    {
        _unlockedFusions.Clear();

        if (data == null || data.unlockedFusionNames == null) return;

        foreach (var fusionName in data.unlockedFusionNames)
        {
            TowerFusionData fusion = Resources.Load<TowerFusionData>($"FusionData/{fusionName}");
            if (fusion != null)
            {
                _unlockedFusions.Add(fusion);
            }
            else
            {
                Debug.LogWarning($"Fusion verisi bulunamadı: {fusionName}");
            }
        }
    }
}
