using UnityEngine;

/// <summary>
/// Oyuncu base değerleri - ScriptableObject.
/// Inspector'dan tasarım zamanında ayarlanır.
/// </summary>
[CreateAssetMenu(fileName = "PlayerData", menuName = "Shaman/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float healthRegen = 1f; // per second
    
    [Header("Mana")]
    public float maxMana = 200f;
    public float manaRegen = 5f; // per second
    
    [Header("Currency")]
    public int startingGold = 0;
    public int startingSoul = 0;
    
    [Header("Level")]
    public int startingLevel = 1;
    public float baseXPToNextLevel = 100f;
    public float xpMultiplierPerLevel = 1.2f; // Her level %20 daha fazla XP gerektirir
    
    [Header("Combat")]
    public float baseDamageMultiplier = 1f;
    public float baseAttackSpeedMultiplier = 1f;
    
    [Header("Movement")]
    public float baseMoveSpeed = 5f;
    
    /// <summary>
    /// Belirli level için gereken XP hesapla.
    /// </summary>
    public float GetXPForLevel(int level)
    {
        return baseXPToNextLevel * Mathf.Pow(xpMultiplierPerLevel, level - 1);
    }
}
