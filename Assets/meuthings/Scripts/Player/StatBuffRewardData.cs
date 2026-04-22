using UnityEngine;

/// <summary>
/// Reward card concrete tipi: oyuncuya kalıcı flat stat bonusu verir.
/// Hepsi opsiyonel — designer sadece ilgili alanı doldurur, gerisi 0 kalır.
/// Çarpanlar için 0.10 = +%10 (damage/attackSpeed multiplier'a eklenir).
/// </summary>
[CreateAssetMenu(fileName = "NewStatBuff", menuName = "Player/Rewards/Stat Buff")]
public class StatBuffRewardData : LevelRewardData
{
    [Header("Bonus Değerler")]
    [Tooltip("Max HP'ye eklenen flat değer")]
    public float bonusMaxHealth;

    [Tooltip("Max Mana'ya eklenen flat değer")]
    public float bonusMaxMana;

    [Tooltip("Damage multiplier'a eklenen değer (0.10 = +%10)")]
    public float bonusDamageMultiplier;

    [Tooltip("Attack speed multiplier'a eklenen değer (0.10 = +%10)")]
    public float bonusAttackSpeedMultiplier;

    [Tooltip("Move speed'e eklenen flat değer")]
    public float bonusMoveSpeed;

    public override void Apply(PlayerStats stats)
    {
        if (stats == null) return;
        stats.AddPermanentBonus(
            bonusMaxHealth,
            bonusMaxMana,
            bonusDamageMultiplier,
            bonusAttackSpeedMultiplier,
            bonusMoveSpeed
        );
    }
}
