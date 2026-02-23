using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// İki yetenek ağacı node'u arasındaki bağlantı çizgisi.
/// UI Image (çizgi) ile iki node'u birbirine bağlar.
/// </summary>
public class SkillTreeConnectionLine : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Image _lineImage;

    [Header("Renkler")]
    [SerializeField] private Color _lockedColor = new Color(0.4f, 0.4f, 0.4f, 0.5f);
    [SerializeField] private Color _unlockedColor = new Color(0.2f, 0.8f, 0.3f, 0.8f);

    /// <summary>
    /// İki RectTransform arasına çizgi çek.
    /// </summary>
    public void Initialize(RectTransform from, RectTransform to, bool isUnlocked)
    {
        if (_lineImage == null)
        {
            _lineImage = GetComponent<Image>();
            if (_lineImage == null)
            {
                _lineImage = gameObject.AddComponent<Image>();
            }
        }

        // İki nokta arasına çizgi çiz
        Vector2 fromPos = from.anchoredPosition;
        Vector2 toPos = to.anchoredPosition;

        Vector2 direction = toPos - fromPos;
        float distance = direction.magnitude;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        RectTransform rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = fromPos + direction * 0.5f;
            rt.sizeDelta = new Vector2(distance, 2f);
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        SetUnlocked(isUnlocked);
    }

    /// <summary>
    /// Çizgi rengini güncelle.
    /// </summary>
    public void SetUnlocked(bool unlocked)
    {
        if (_lineImage != null)
        {
            _lineImage.color = unlocked ? _unlockedColor : _lockedColor;
        }
    }
}
