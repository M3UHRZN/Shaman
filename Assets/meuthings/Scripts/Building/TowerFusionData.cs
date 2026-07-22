using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Totem stack'inden yıldız kuleye dönüşen reçeteyi tanımlar.
/// </summary>
[CreateAssetMenu(fileName = "NewFusion", menuName = "Building/Tower Fusion")]
public class TowerFusionData : ScriptableObject
{
    [Header("Yıldız Reçetesi")]
    public TowerData baseTotem;
    public TowerData upperA;
    [Tooltip("2 kat reçetede null; 3 kat tam yıldızda ikinci üst küp")]
    public TowerData upperB;
    public TowerData resultTower;

    public bool IsValid => baseTotem != null && upperA != null && resultTower != null;

    public Shaman.FusionCore.RecipeDef ToRecipeDef()
    {
        string[] uppers = upperB == null
            ? new[] { upperA != null ? upperA.name : null }
            : new[] { upperA != null ? upperA.name : null, upperB.name };
        return new Shaman.FusionCore.RecipeDef
        {
            recipeKey = name,
            baseKey = baseTotem != null ? baseTotem.name : null,
            upperKeys = uppers,
            resultKey = resultTower != null ? resultTower.name : null
        };
    }

    public bool MatchesStack(TowerData baseData, IReadOnlyList<TowerData> uppers)
    {
        if (!IsValid || baseData != baseTotem || uppers == null) return false;
        int expected = upperB == null ? 1 : 2;
        if (uppers.Count != expected) return false;
        var remaining = new List<TowerData>(uppers);
        if (!remaining.Remove(upperA)) return false;
        if (upperB != null && !remaining.Remove(upperB)) return false;
        return remaining.Count == 0;
    }
}
