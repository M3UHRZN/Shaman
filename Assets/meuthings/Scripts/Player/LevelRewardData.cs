using UnityEngine;

/// <summary>
/// Reward card nadirlik seviyesi — weighted random pick için ağırlık kaynağı.
/// </summary>
public enum RewardRarity
{
    Common,
    Rare,
    Epic
}

/// <summary>
/// Level-up reward card'larının temel SO tipi. Concrete tipler Apply()'ı override eder
/// (ör. StatBuffRewardData PlayerStats.AddPermanentBonus'a forward eder).
/// Yeni reward tipi eklemek için bu sınıftan türet ve Apply() yaz.
/// </summary>
public abstract class LevelRewardData : ScriptableObject
{
    [Header("Gösterim")]
    public string displayName;

    [TextArea]
    public string description;

    public Sprite icon;

    [Header("Havuz Filtresi")]
    [Tooltip("Reward havuzda görünmeye başladığı minimum oyuncu level'ı")]
    public int minLevel = 1;

    [Tooltip("Seçim ağırlığı — Common > Rare > Epic (gerçek ağırlıklar LevelRewardManager'da)")]
    public RewardRarity rarity = RewardRarity.Common;

    /// <summary>
    /// Reward seçilince oyuncuya uygulanır. Alt sınıflar override eder.
    /// </summary>
    public abstract void Apply(PlayerStats stats);
}
