using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level-up reward card'ları için havuz SO. LevelRewardManager buradan filter + weighted pick yapar.
/// Her entry bir LevelRewardData alt sınıfı (ör. StatBuffRewardData).
/// </summary>
[CreateAssetMenu(fileName = "NewRewardPool", menuName = "Player/Level Reward Pool")]
public class LevelRewardPoolData : ScriptableObject
{
    [Tooltip("Level-up sırasında rastgele seçilebilecek reward havuzu")]
    public List<LevelRewardData> entries = new List<LevelRewardData>();
}
