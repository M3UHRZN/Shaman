using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Her rewardInterval level'de oyuncuya 3 random reward kartı gösteren manager.
/// PlayerStats.OnLevelUp'a subscribe olur, pause/resume akışını yönetir.
/// Birden fazla level tek AddXP çağrısında atlandıysa kartları sıraya alır.
/// </summary>
[DefaultExecutionOrder(0)]
public class LevelRewardManager : MonoBehaviour
{
    public static LevelRewardManager Instance { get; private set; }

    [Header("Configuration")]
    [SerializeField] private LevelRewardPoolData pool;
    [SerializeField] private LevelRewardUI ui;

    [Header("Trigger")]
    [Tooltip("Her X level'de bir reward tetiklenir (5 = level 5, 10, 15...)")]
    [SerializeField] private int rewardInterval = 5;

    [Tooltip("Her seferinde gösterilecek kart sayısı")]
    [SerializeField] private int choicesPerReward = 3;

    [Header("Rarity Ağırlıkları (weighted random)")]
    [SerializeField] private int commonWeight = 10;
    [SerializeField] private int rareWeight = 3;
    [SerializeField] private int epicWeight = 1;

    // Aynı AddXP çağrısında birden fazla reward level'ı atlanırsa pending'e koy
    private readonly Queue<int> _pendingRewardLevels = new Queue<int>();
    private bool _isShowingReward;

    // Reward açıldığı sırada oyun hangi state'teydi — kapandığında aynı state'e dön
    private GameState _stateBeforeReward;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        // PlayerStats ExecOrder -100, LevelRewardManager 0 → PlayerStats.Awake önce çalışır,
        // o yüzden burada Instance null olmaz. Yine de defensive kontrol.
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnLevelUp += HandleLevelUp;
    }

    private void OnDisable()
    {
        if (PlayerStats.Instance != null)
            PlayerStats.Instance.OnLevelUp -= HandleLevelUp;
    }

    private void HandleLevelUp(int newLevel)
    {
        if (rewardInterval <= 0) return;
        if (newLevel % rewardInterval != 0) return;
        if (pool == null || ui == null) return;

        _pendingRewardLevels.Enqueue(newLevel);
        TryShowNext();
    }

    private void TryShowNext()
    {
        if (_isShowingReward) return;
        if (_pendingRewardLevels.Count == 0) return;

        int level = _pendingRewardLevels.Dequeue();
        List<LevelRewardData> choices = PickChoices(level);

        // Havuz boşsa (hiç entry yok veya hepsi minLevel üstünde) sessizce geç
        if (choices.Count == 0)
        {
            TryShowNext();
            return;
        }

        _isShowingReward = true;
        _stateBeforeReward = GameStateManager.Instance != null
            ? GameStateManager.Instance.CurrentState
            : GameState.FreeRoam;

        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(GameState.Paused);

        ui.Show(choices, HandlePicked);
    }

    private void HandlePicked(LevelRewardData picked)
    {
        if (picked != null && PlayerStats.Instance != null)
            picked.Apply(PlayerStats.Instance);

        ui.Hide();

        // Reward açılmadan önceki state'e dön (Ritual_Wave içindeyken seviye atladıysa wave'e geri)
        if (GameStateManager.Instance != null)
            GameStateManager.Instance.ChangeState(_stateBeforeReward);

        _isShowingReward = false;
        TryShowNext();
    }

    /// <summary>
    /// Havuzdan minLevel filtresi + weighted random ile choicesPerReward kadar farklı reward seç.
    /// </summary>
    private List<LevelRewardData> PickChoices(int level)
    {
        var filtered = new List<LevelRewardData>();
        foreach (var entry in pool.entries)
        {
            if (entry != null && entry.minLevel <= level)
                filtered.Add(entry);
        }

        var result = new List<LevelRewardData>();
        int count = Mathf.Min(choicesPerReward, filtered.Count);

        for (int i = 0; i < count; i++)
        {
            LevelRewardData pick = WeightedPick(filtered);
            if (pick == null) break;
            result.Add(pick);
            filtered.Remove(pick);
        }

        return result;
    }

    private LevelRewardData WeightedPick(List<LevelRewardData> items)
    {
        if (items.Count == 0) return null;

        int totalWeight = 0;
        for (int i = 0; i < items.Count; i++)
            totalWeight += GetWeight(items[i].rarity);

        if (totalWeight <= 0) return items[0];

        int roll = UnityEngine.Random.Range(0, totalWeight);
        for (int i = 0; i < items.Count; i++)
        {
            int w = GetWeight(items[i].rarity);
            if (roll < w) return items[i];
            roll -= w;
        }
        return items[items.Count - 1];
    }

    private int GetWeight(RewardRarity rarity)
    {
        switch (rarity)
        {
            case RewardRarity.Common: return commonWeight;
            case RewardRarity.Rare: return rareWeight;
            case RewardRarity.Epic: return epicWeight;
            default: return 1;
        }
    }
}
