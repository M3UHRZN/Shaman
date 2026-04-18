using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level-up reward kartlarını gösteren UI — LevelRewardManager tarafından kullanılır.
/// 3 (veya daha az) LevelRewardCardUI instantiate eder, biri seçilince callback tetiklenir.
/// Pause/resume işini manager yönetir; UI sadece panel aç/kapat yapar.
/// </summary>
public class LevelRewardUI : MonoBehaviour
{
    [Header("Referanslar")]
    [Tooltip("Reward seçim ekranının kök panel objesi (aktif/pasif yapılır)")]
    [SerializeField] private GameObject panelRoot;

    [Tooltip("Kart prefab — LevelRewardCardUI component'i taşımalı")]
    [SerializeField] private LevelRewardCardUI cardPrefab;

    [Tooltip("Kartların instantiate edileceği parent transform (HorizontalLayoutGroup vb.)")]
    [SerializeField] private Transform cardContainer;

    private Action<LevelRewardData> _onPicked;
    private readonly List<LevelRewardCardUI> _spawnedCards = new List<LevelRewardCardUI>();

    private void Awake()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void Show(List<LevelRewardData> choices, Action<LevelRewardData> onPicked)
    {
        _onPicked = onPicked;

        ClearCards();

        if (cardPrefab == null || cardContainer == null)
        {
            Debug.LogError("LevelRewardUI: cardPrefab veya cardContainer atanmamış!");
            return;
        }

        foreach (var reward in choices)
        {
            if (reward == null) continue;
            var card = Instantiate(cardPrefab, cardContainer);
            card.Setup(reward, HandleCardClicked);
            _spawnedCards.Add(card);
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
        ClearCards();
        _onPicked = null;
    }

    private void HandleCardClicked(LevelRewardData picked)
    {
        // Çift tıklama guard — callback tüketildikten sonra null'la
        var cb = _onPicked;
        _onPicked = null;
        cb?.Invoke(picked);
    }

    private void ClearCards()
    {
        for (int i = 0; i < _spawnedCards.Count; i++)
        {
            if (_spawnedCards[i] != null)
                Destroy(_spawnedCards[i].gameObject);
        }
        _spawnedCards.Clear();
    }
}
