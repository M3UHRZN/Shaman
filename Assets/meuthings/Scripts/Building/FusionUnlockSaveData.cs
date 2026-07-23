using System.Collections.Generic;

/// <summary>
/// Fusion / progression kilit kayit verisi.
/// </summary>
[System.Serializable]
public class FusionUnlockSaveData
{
    public List<string> unlockedFusionNames = new List<string>();
    public List<string> unlockedTotemNames = new List<string>();
    public bool stackHeight2Unlocked;
    public bool stackHeight3Unlocked;
}
