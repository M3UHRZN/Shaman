using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// İki UI node arasında prosedürel Bezier eğri çizen MaskableGraphic.
/// Prefab gerektirmez — runtime'da oluşturulur.
/// Animasyonlu renk geçişi ve yapılandırılabilir eğrilik/kalınlık.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class SkillTreeBezierLine : MaskableGraphic
{
    // Runtime'da SkillTreeUI tarafından set edilir
    private float _lineWidth = 3f;
    private int _segmentCount = 20;
    private float _curvature = 0.5f;

    // Renkler
    private Color _lockedColor = new Color(0.35f, 0.35f, 0.35f, 0.5f);
    private Color _unlockedColor = new Color(0.3f, 0.9f, 0.4f, 0.9f);

    private RectTransform _from;
    private RectTransform _to;
    private bool _isUnlocked;

    // Animasyon
    private float _animPhase; // 0-1 arası pulse fazı
    private float _pulseSpeed = 1.5f;
    private float _pulseIntensity = 0.3f; // Unlocked çizgilerdeki parlaklık değişimi

    // Hesaplanan noktalar
    private readonly List<Vector2> _points = new List<Vector2>();

    /// <summary>
    /// Çizgi ayarlarını yapılandır (ScriptableObject'tan gelen değerler).
    /// </summary>
    public void Configure(float curvature, float lineWidth, Color lockedColor, Color unlockedColor)
    {
        _curvature = curvature;
        _lineWidth = lineWidth;
        _lockedColor = lockedColor;
        _unlockedColor = unlockedColor;
        SetVerticesDirty();
    }

    /// <summary>
    /// Çizgiyi iki RectTransform arasına bağla.
    /// </summary>
    public void SetEndpoints(RectTransform from, RectTransform to, bool isUnlocked)
    {
        _from = from;
        _to = to;
        _isUnlocked = isUnlocked;
        UpdateColor();
        SetVerticesDirty();
    }

    /// <summary>
    /// Unlock durumunu güncelle.
    /// </summary>
    public void SetUnlocked(bool unlocked)
    {
        if (_isUnlocked == unlocked) return;
        _isUnlocked = unlocked;
        _animPhase = 0f; // Yeni durumda animasyonu sıfırla
        UpdateColor();
        SetVerticesDirty();
    }

    private void UpdateColor()
    {
        color = _isUnlocked ? _unlockedColor : _lockedColor;
    }

    private void Update()
    {
        if (_from == null || _to == null) return;

        // Animasyon — unlocked çizgiler için pulse efekti
        if (_isUnlocked)
        {
            _animPhase += Time.deltaTime * _pulseSpeed;
            if (_animPhase > 1f) _animPhase -= 1f;

            // Sinüs dalgası ile parlaklık değişimi
            float pulse = Mathf.Sin(_animPhase * Mathf.PI * 2f) * _pulseIntensity;
            Color baseColor = _unlockedColor;
            color = new Color(
                Mathf.Clamp01(baseColor.r + pulse),
                Mathf.Clamp01(baseColor.g + pulse),
                Mathf.Clamp01(baseColor.b + pulse),
                baseColor.a
            );
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (_from == null || _to == null) return;

        RectTransform thisRT = rectTransform;

        Vector2 fromLocal = GetLocalPosition(thisRT, _from);
        Vector2 toLocal = GetLocalPosition(thisRT, _to);

        CalculateBezierPoints(fromLocal, toLocal);

        if (_points.Count < 2) return;

        float halfWidth = _lineWidth * 0.5f;

        for (int i = 0; i < _points.Count - 1; i++)
        {
            Vector2 p0 = _points[i];
            Vector2 p1 = _points[i + 1];

            Vector2 dir = (p1 - p0).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * halfWidth;

            int idx = vh.currentVertCount;

            float t0 = (float)i / (_points.Count - 1);
            float t1 = (float)(i + 1) / (_points.Count - 1);

            // Uçlarda fade + unlocked ise enerji akışı efekti
            float alpha0 = Mathf.SmoothStep(0.5f, 1f, Mathf.Min(t0 * 4f, (1f - t0) * 4f));
            float alpha1 = Mathf.SmoothStep(0.5f, 1f, Mathf.Min(t1 * 4f, (1f - t1) * 4f));

            // Unlocked çizgilerde enerji akışı (flowing light)
            if (_isUnlocked)
            {
                float flow0 = Mathf.Sin((t0 - _animPhase) * Mathf.PI * 4f) * 0.15f + 0.85f;
                float flow1 = Mathf.Sin((t1 - _animPhase) * Mathf.PI * 4f) * 0.15f + 0.85f;
                alpha0 *= flow0;
                alpha1 *= flow1;
            }

            Color c0 = new Color(color.r, color.g, color.b, color.a * alpha0);
            Color c1 = new Color(color.r, color.g, color.b, color.a * alpha1);

            vh.AddVert(p0 + perp, c0, Vector4.zero);
            vh.AddVert(p0 - perp, c0, Vector4.zero);
            vh.AddVert(p1 + perp, c1, Vector4.zero);
            vh.AddVert(p1 - perp, c1, Vector4.zero);

            vh.AddTriangle(idx, idx + 2, idx + 1);
            vh.AddTriangle(idx + 1, idx + 2, idx + 3);
        }
    }

    /// <summary>
    /// Kübik Bezier eğrisi noktalarını hesapla.
    /// </summary>
    private void CalculateBezierPoints(Vector2 start, Vector2 end)
    {
        _points.Clear();

        if (_curvature < 0.01f)
        {
            // Düz çizgi
            _points.Add(start);
            _points.Add(end);
            return;
        }

        float dy = Mathf.Abs(end.y - start.y);
        float dx = Mathf.Abs(end.x - start.x);
        float offset = Mathf.Max(dy, dx) * _curvature;

        Vector2 cp1 = start + new Vector2(0f, -offset);
        Vector2 cp2 = end + new Vector2(0f, offset);

        for (int i = 0; i <= _segmentCount; i++)
        {
            float t = (float)i / _segmentCount;
            _points.Add(CubicBezier(start, cp1, cp2, end, t));
        }
    }

    private static Vector2 CubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        return uu * u * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + tt * t * p3;
    }

    private static Vector2 GetLocalPosition(RectTransform thisRT, RectTransform target)
    {
        Vector3 localPos = thisRT.InverseTransformPoint(target.position);
        return new Vector2(localPos.x, localPos.y);
    }
}
