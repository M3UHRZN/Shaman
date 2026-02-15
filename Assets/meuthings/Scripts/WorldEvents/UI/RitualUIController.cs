using TMPro;
using UnityEngine;

public class RitualUIController : MonoBehaviour
{
    [Header("UI Referansları")]
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private TMP_Text timerText;

    public void SetPhaseFromState(RitualWorldEventController.RitualPhase phase, string overrideText = null)
    {
        if (!string.IsNullOrWhiteSpace(overrideText))
        {
            SetPhaseText(overrideText);
            return;
        }

        switch (phase)
        {
            case RitualWorldEventController.RitualPhase.Preparation:
                SetPhaseText("Ayine Hazırlan");
                break;
            case RitualWorldEventController.RitualPhase.MoveToNpc:
                SetPhaseText("NPC'ye Git");
                break;
            case RitualWorldEventController.RitualPhase.Wave:
                SetPhaseText("Dalga Başladı");
                break;
            case RitualWorldEventController.RitualPhase.Intermission:
                SetPhaseText("Dalga Arası");
                break;
            case RitualWorldEventController.RitualPhase.Completed:
                SetPhaseText("Ayin Tamamlandı");
                break;
            default:
                SetPhaseText("Ritual Bekleniyor");
                break;
        }
    }

    public void SetPhaseText(string text)
    {
        if (phaseText != null)
        {
            phaseText.text = text;
        }
    }

    public void SetBottomText(string text)
    {
        if (timerText != null)
        {
            timerText.text = text;
        }
    }
}
