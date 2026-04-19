using UnityEngine;

/// <summary>
/// Oyuncu yetenek ağacı StatPerk node'u için kalıcı bonus SO'su.
/// PlayerSkillTreeManager, node unlock edilince Apply()'ı çağırır.
/// Çarpanlar için 0.10 = +%10 (damage/attackSpeed multiplier'a eklenir).
/// </summary>
[CreateAssetMenu(fileName = "NewPerk", menuName = "Player/Perk Data")]
public class PlayerPerkData : ScriptableObject
{
    [Header("Gösterim")]
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;

    [Header("Bonus Değerler (kalıcı, flat eklenir)")]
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

    public void Apply(PlayerStats stats)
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
