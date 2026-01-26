using UnityEngine;

/// <summary>
/// Kule birleşim kurallarını tanımlar.
/// </summary>
[CreateAssetMenu(fileName = "NewFusion", menuName = "Building/Tower Fusion")]
public class TowerFusionData : ScriptableObject
{
    [Header("Birleşim Kuralı")]
    [Tooltip("İlk kule türü")]
    public TowerData tower1;
    
    [Tooltip("İkinci kule türü")]
    public TowerData tower2;
    
    [Tooltip("Sonuç kule türü")]
    public TowerData resultTower;
    
    /// <summary>
    /// Bu birleşim geçerli mi kontrol et.
    /// Sıra önemli değil (Fire+Ice = Ice+Fire).
    /// </summary>
    public bool Matches(TowerData a, TowerData b)
    {
        if (a == null || b == null) return false;
        
        return (a == tower1 && b == tower2) || (a == tower2 && b == tower1);
    }
}
