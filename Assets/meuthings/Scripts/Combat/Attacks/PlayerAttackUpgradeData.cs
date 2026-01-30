using UnityEngine;

[CreateAssetMenu(fileName = "PlayerAttackUpgrade", menuName = "Shaman/Attacks/Player Attack Upgrade")]
public class PlayerAttackUpgradeData : ScriptableObject
{
    [Header("Identity")]
    public string upgradeName;
    public int tier = 1; // 1-5
    [TextArea(2, 4)] public string description;

    [Header("Requirements")]
    public string targetAttackName; // Hangi attack için
    public int requiredPlayerLevel = 1;
    public int requiredPreviousTier = 0; // 0 = prerequisite yok
    public int goldCost = 100;
    public int soulCost = 0;

    [Header("Stat Bonuses (Cumulative)")]
    public float damageMultiplier = 1f;
    public float cooldownMultiplier = 1f;
    public float rangeBonus = 0f;
    public int projectileCountBonus = 0;

    [Header("Special Effects (Unlock)")]
    public bool unlockPierce = false;
    public int pierceCount = 0;
    [Tooltip("Pierce hasar yüzdesi (0.75 = %75)")]
    [Range(0.1f, 1f)]
    public float pierceDamagePercent = 0.75f;

    public bool unlockSplash = false;
    public float splashRadius = 0f;
    [Tooltip("Splash hasar yüzdesi (0.5 = %50)")]
    [Range(0.1f, 1f)]
    public float splashDamagePercent = 0.5f;

    public bool unlockChain = false;
    public int chainCount = 0;
    public float chainRange = 3f;
    [Tooltip("Chain hasar yüzdesi (0.5 = %50)")]
    [Range(0.1f, 1f)]
    public float chainDamagePercent = 0.5f;
}