using UnityEngine;

[CreateAssetMenu(fileName = "TowerUpgrade", menuName = "Building/Tower Upgrade")]
public class TowerUpgradeData : ScriptableObject
{
    [Header("Identity")]
    public string upgradeName;
    public Sprite icon;
    [TextArea(3, 5)] public string description;

    [Header("Requirements")]
    public int requiredTowerLevel = 0;
    public TowerUpgradeData prerequisiteUpgrade; // Null if no prerequisite
    public int goldCost = 100;
    public int soulCost = 0;
    public bool isStackable = false;
    public int maxStacks = 1;


    [Header("Item Maliyeti (Yetenek Ağacı)")]
    public System.Collections.Generic.List<ItemCost> itemCosts = new System.Collections.Generic.List<ItemCost>();

    [System.Serializable]
    public class ItemCost
    {
        public ItemData item;
        public int amount;
    }

    [Header("Tower Stat Bonuses")]
    public float hpBonus = 0f;
    public float hpMultiplier = 1f;
    public float manaCapacityBonus = 0f;
    public float manaCapacityMultiplier = 1f;
    public float manaEfficiencyMultiplier = 1f; // 0.75 = -25% cost

    [Header("Attack Stat Bonuses")]
    public float damageMultiplier = 1f; // 1.3 = +30%
    public float cooldownMultiplier = 1f; // 0.8 = -20%
    public float rangeBonus = 0f;

    [Header("Special Effects")]
    public bool enablePierce = false;
    public int pierceCount = 0;
    public float pierceDamageMultiplier = 0.8f; // Each pierce hit deals 80%

    public bool enableSplash = false;
    public float splashRadius = 0f;
    public float splashDamageMultiplier = 0.5f; // Splash deals 50%

    public bool enableMultiTarget = false;
    public int additionalTargets = 0;
    public float splitDamageMultiplier = 0.75f;

    public bool enableSlowEffect = false;
    public float slowPercentage = 0f; // 0.3 = 30% slow
    public float slowDuration = 0f;

    public bool enableManaSiphon = false;
    public float manaPerKill = 0f;

    public bool enableChainLightning = false;
    public int chainCount = 0;
    public float chainRange = 3f;
    public float chainDamageMultiplier = 0.6f;

    public bool enableCriticalStrike = false;
    public float criticalChance = 0f; // 0.25 = 25%
    public float criticalMultiplier = 2f;

    public bool enableHealthRegen = false;
    public float healthRegenPerSecond = 0f;

    public bool enableManaRegen = false;
    public float manaRegenPerSecond = 0f;

    [Header("Visual Effects")]
    public GameObject upgradeParticleEffect;
    public Color towerGlowColor = Color.white;
    public float glowIntensity = 0f;
}