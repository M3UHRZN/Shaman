using UnityEngine;

/// <summary>
/// Ritual event UI güncellemeleri için basit köprü sınıfı.
/// </summary>
public class RitualUIController : MonoBehaviour
{
    [SerializeField] private GameObject root;

    public void SetVisible(bool isVisible)
    {
        if (root != null)
        {
            root.SetActive(isVisible);
        }
    }

    public void UpdateState(RitualWorldEventController.RitualWorldEventState state)
    {
        #if UNITY_EDITOR
        Debug.Log($"[RitualUIController] State: {state}");
        #endif
    }

    public void UpdateWaveInfo(int currentWave, int totalWave)
    {
        #if UNITY_EDITOR
        Debug.Log($"[RitualUIController] Wave: {currentWave}/{totalWave}");
        #endif
    }

    public void UpdatePreparationTimer(float remainingSeconds)
    {
        // Placeholder: TMP/Text binding burada yapılacak.
    }

    public void UpdateIntermissionTimer(float remainingSeconds)
    {
        // Placeholder: TMP/Text binding burada yapılacak.
    }
}
