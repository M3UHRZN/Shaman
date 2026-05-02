using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Ayin (Ritual) UI yöneticisi.
/// Duyuru, sayaç, dalga bilgisi ve tamamlama ekranlarını gösterir.
/// </summary>
public class RitualUI : MonoBehaviour
{
    [Header("Duyuru Paneli")]
    [SerializeField] private GameObject _announcementPanel;
    [SerializeField] private TMP_Text _announcementText;
    [SerializeField] private CanvasGroup _announcementCanvasGroup;

    [Header("Hazırlık Paneli")]
    [SerializeField] private GameObject _preparationPanel;
    [SerializeField] private TMP_Text _preparationMessageText;
    [SerializeField] private TMP_Text _preparationTimerText;

    [Header("Dalga Bilgisi")]
    [SerializeField] private GameObject _waveInfoPanel;
    [SerializeField] private TMP_Text _waveInfoText;

    [Header("Tamamlama Paneli")]
    [SerializeField] private GameObject _completionPanel;
    [SerializeField] private TMP_Text _completionText;
    [SerializeField] private CanvasGroup _completionCanvasGroup;

    [Header("Animasyon")]
    [SerializeField] private float _fadeDuration = 0.5f;

    private Coroutine _announcementCoroutine;
    private Coroutine _completionCoroutine;

    private void Awake()
    {
        HideAll();
    }

    /// <summary>
    /// Tüm UI panellerini gizle.
    /// </summary>
    public void HideAll()
    {
        if (_announcementPanel != null) _announcementPanel.SetActive(false);
        if (_preparationPanel != null) _preparationPanel.SetActive(false);
        if (_waveInfoPanel != null) _waveInfoPanel.SetActive(false);
        if (_completionPanel != null) _completionPanel.SetActive(false);
    }

    /// <summary>
    /// Ekran ortasında duyuru göster (fade in/out).
    /// </summary>
    public void ShowAnnouncement(string message, float duration)
    {
        if (_announcementCoroutine != null)
            StopCoroutine(_announcementCoroutine);

        _announcementCoroutine = StartCoroutine(AnnouncementCoroutine(message, duration));
    }

    private IEnumerator AnnouncementCoroutine(string message, float duration)
    {
        if (_announcementText == null || _announcementPanel == null) yield break;

        _announcementText.text = message;
        _announcementPanel.SetActive(true);

        // Fade in
        if (_announcementCanvasGroup != null)
        {
            _announcementCanvasGroup.alpha = 0f;
            yield return FadeCanvasGroup(_announcementCanvasGroup, 0f, 1f, _fadeDuration);
        }

        yield return new WaitForSeconds(duration);

        // Fade out
        if (_announcementCanvasGroup != null)
        {
            yield return FadeCanvasGroup(_announcementCanvasGroup, 1f, 0f, _fadeDuration);
        }

        _announcementPanel.SetActive(false);
    }

    /// <summary>
    /// Hazırlık panelini göster/gizle.
    /// </summary>
    public void ShowPreparationUI(bool show, string message = "")
    {
        if (_preparationPanel != null)
            _preparationPanel.SetActive(show);

        if (show && _preparationMessageText != null && !string.IsNullOrEmpty(message))
            _preparationMessageText.text = message;
    }

    /// <summary>
    /// Hazırlık sayacını güncelle.
    /// </summary>
    public void UpdatePreparationTimer(float timeRemaining)
    {
        if (_preparationTimerText != null)
            _preparationTimerText.text = Mathf.CeilToInt(timeRemaining).ToString();
    }

    /// <summary>
    /// Dalga bilgisini güncelle.
    /// </summary>
    public void ShowWaveInfo(bool show)
    {
        if (_waveInfoPanel != null)
            _waveInfoPanel.SetActive(show);
    }

    public void UpdateWaveInfo(int currentWave, int totalWaves, int enemiesRemaining)
    {
        if (_waveInfoText != null)
            _waveInfoText.text = $"Dalga {currentWave}/{totalWaves} - Kalan Süre: {enemiesRemaining}";
    }

    /// <summary>
    /// Tamamlama ekranı göster.
    /// </summary>
    public void ShowCompletion(string message, float duration)
    {
        if (_completionCoroutine != null)
            StopCoroutine(_completionCoroutine);

        _completionCoroutine = StartCoroutine(CompletionCoroutine(message, duration));
    }

    private IEnumerator CompletionCoroutine(string message, float duration)
    {
        if (_completionText == null || _completionPanel == null) yield break;

        _completionText.text = message;
        _completionPanel.SetActive(true);

        if (_completionCanvasGroup != null)
        {
            _completionCanvasGroup.alpha = 0f;
            yield return FadeCanvasGroup(_completionCanvasGroup, 0f, 1f, _fadeDuration);
        }

        yield return new WaitForSeconds(duration);

        if (_completionCanvasGroup != null)
        {
            yield return FadeCanvasGroup(_completionCanvasGroup, 1f, 0f, _fadeDuration);
        }

        _completionPanel.SetActive(false);
    }

    /// <summary>
    /// CanvasGroup alpha'sını zamanla değiştirir.
    /// </summary>
    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
    {
        float elapsed = 0f;
        cg.alpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        cg.alpha = to;
    }
}
