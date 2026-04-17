using UnityEngine;

/// <summary>
/// Editörde kapalı tutulan UI panellerini oyun başlayınca aktif eder,
/// sonra panellerin kendi Start/Awake'i onları gizler.
/// Bu script her zaman aktif olan bir parent'a (ör: Canvas) eklenir.
/// </summary>
public class RuntimePanelActivator : MonoBehaviour
{
    [Tooltip("Editörde kapalı tutulup runtime'da aktif edilecek paneller")]
    [SerializeField] private GameObject[] _panelsToActivate;

    private void Awake()
    {
        if (_panelsToActivate == null) return;

        foreach (var panel in _panelsToActivate)
        {
            if (panel != null && !panel.activeSelf)
            {
                panel.SetActive(true);
            }
        }
    }
}
