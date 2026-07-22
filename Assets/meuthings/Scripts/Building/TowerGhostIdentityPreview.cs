using TMPro;
using UnityEngine;

/// <summary>
/// Yerleştirme ghost'unda aktif veya uyanmamış yıldız kimliğini recipe adını sızdırmadan gösterir.
/// </summary>
public class TowerGhostIdentityPreview : MonoBehaviour
{
    private TextMeshPro _label;

    private void Awake()
    {
        EnsureLabel();
        Hide();
    }

    private void LateUpdate()
    {
        if (_label == null || !_label.gameObject.activeSelf || Camera.main == null) return;
        _label.transform.rotation = Camera.main.transform.rotation;
    }

    public void Show(TowerIdentityPreview preview)
    {
        if (preview.IsStar && preview.EffectiveData != null)
            SetText("★ " + preview.EffectiveData.towerName, new Color(1f, 0.78f, 0.18f));
        else if (preview.HasDormantStar)
            SetText("☆ ?", new Color(0.55f, 0.58f, 0.62f));
        else
            Hide();
    }

    public void Hide()
    {
        if (_label != null) _label.gameObject.SetActive(false);
    }

    private void SetText(string value, Color color)
    {
        EnsureLabel();
        _label.text = value;
        _label.color = color;
        _label.gameObject.SetActive(true);
    }

    private void EnsureLabel()
    {
        if (_label != null) return;

        var labelObject = new GameObject("IdentityPreviewLabel");
        labelObject.transform.SetParent(transform, false);
        labelObject.transform.localPosition = Vector3.up * 2.8f;
        _label = labelObject.AddComponent<TextMeshPro>();
        _label.alignment = TextAlignmentOptions.Center;
        _label.fontSize = 2.2f;
        _label.fontStyle = FontStyles.Bold;
        _label.enableWordWrapping = false;
        _label.outlineWidth = 0.18f;
        _label.outlineColor = new Color32(18, 12, 8, 220);
        _label.rectTransform.sizeDelta = new Vector2(8f, 2f);
    }
}
