using UnityEngine;

/// <summary>
/// Animasyonlu bir entity'nin sprite child'ına eklenir.
/// Update/LateUpdate YOK — SpriteAnimationManager merkezi döngüsünde tick alır.
/// Havuz uyumlu: OnEnable/OnDisable ile register/unregister.
/// </summary>
public class SpriteAnimationEntity : MonoBehaviour
{
    // ── Runtime State (public — manager doğrudan erişir, property overhead yok) ──

    [HideInInspector] public SpriteAnimationData animData;
    [HideInInspector] public SpriteRenderer spriteRenderer;

    [HideInInspector] public int currentClipIndex = -1;
    [HideInInspector] public int currentFrameIndex;
    [HideInInspector] public int currentDirection;
    [HideInInspector] public float frameTimer;

    [HideInInspector] public bool isPlaying;
    [HideInInspector] public bool isFinished;   // Loop olmayan klip bitti mi (ör. Death)
    [HideInInspector] public bool isVisible;    // Frustum culling sonucu (manager yazar)
    [HideInInspector] public bool skipLOD;      // true → her zaman tam frame rate (oyuncu)

    // Billboard için bu transform (sprite child) kullanılır
    [HideInInspector] public Transform spriteTransform;

    // ── Awake ──

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteTransform = transform;
    }

    // ── Pool / Enable-Disable ──

    private void OnEnable()
    {
        if (SpriteAnimationManager.Instance != null)
            SpriteAnimationManager.Instance.Register(this);
    }

    private void OnDisable()
    {
        if (SpriteAnimationManager.Instance != null)
            SpriteAnimationManager.Instance.Unregister(this);
    }

    // ── Public API ──

    /// <summary>
    /// Entity'yi verilen animasyon verisiyle başlatır.
    /// Enemy.Initialize() veya player setup'ından çağrılır.
    /// </summary>
    public void Initialize(SpriteAnimationData data)
    {
        animData = data;
        ResetState();
    }

    /// <summary>
    /// Belirtilen klibe geç. Zaten o klip oynuyorsa hiçbir şey yapmaz.
    /// </summary>
    public void PlayAnimation(string clipName)
    {
        if (animData == null) return;

        int idx = animData.GetClipIndex(clipName);
        if (idx < 0) return;

        // Zaten bu klip oyunuyorsa ve bitmemişse tekrar başlatma
        if (idx == currentClipIndex && isPlaying && !isFinished) return;

        currentClipIndex = idx;
        currentFrameIndex = 0;
        frameTimer = 0f;
        isPlaying = true;
        isFinished = false;

        // İlk frame'i hemen göster
        ApplyCurrentFrame();
    }

    /// <summary>
    /// Yön indeksini ayarla (0-based). directionCount'a göre clamp yapılır.
    /// </summary>
    public void SetDirection(int dir)
    {
        if (animData == null) return;
        if (currentClipIndex < 0 || currentClipIndex >= animData.clips.Length) return;

        int maxDir = animData.clips[currentClipIndex].directionCount;
        int clamped = (maxDir > 1) ? Mathf.Clamp(dir, 0, maxDir - 1) : 0;

        if (clamped != currentDirection)
        {
            currentDirection = clamped;
            ApplyCurrentFrame();
        }
    }

    /// <summary>
    /// Dünya uzayı hareket vektörünü kameraya göre yön indeksine çevirir.
    /// directionCount'a göre 1/2/4/8 yön desteklenir.
    /// SpriteRenderer.flipX ile sol/sağ ayrımı yapılır.
    /// </summary>
    public void SetMovementDirection(Vector3 worldDir, Transform cameraTransform)
    {
        if (animData == null) return;
        if (currentClipIndex < 0 || currentClipIndex >= animData.clips.Length) return;

        int dirCount = animData.clips[currentClipIndex].directionCount;
        if (dirCount <= 1) return; // Yönsüz klip

        // Kamera düzlemine göre ileriye ve sağa bileşenler
        Vector3 camFwd = cameraTransform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude < 0.001f) return;
        camFwd.Normalize();

        Vector3 camRight = cameraTransform.right;
        camRight.y = 0f;
        camRight.Normalize();

        float fwdDot   = Vector3.Dot(worldDir, camFwd);     // + uzaklaşıyor, - yaklaşıyor
        float rightDot = Vector3.Dot(worldDir, camRight);   // + sağ, - sol

        int dir = 0;

        switch (dirCount)
        {
            case 2:
                // 0 = Ön (kameraya doğru), 1 = Arka (kameradan uzak)
                dir = (fwdDot >= 0f) ? 1 : 0;
                // Sol/sağ ayrımı flipX ile
                if (spriteRenderer != null)
                    spriteRenderer.flipX = (rightDot < -0.1f);
                break;

            case 3:
                // 0 = Ön, 1 = Yan (ShamanLeft frame), 2 = Arka
                // Baskın eksen: |rightDot| > |fwdDot| → Yan
                if (Mathf.Abs(rightDot) > Mathf.Abs(fwdDot))
                {
                    dir = 1;
                    // Sağa gidiyorsa sol sprite'ı yatay aynala
                    if (spriteRenderer != null)
                        spriteRenderer.flipX = (rightDot > 0f);
                }
                else
                {
                    dir = (fwdDot >= 0f) ? 2 : 0; // Arka : Ön
                    if (spriteRenderer != null)
                        spriteRenderer.flipX = false;
                }
                break;

            case 4:
            {
                // Dört kadran: 0=Aşağı(ön), 1=Sağ, 2=Yukarı(arka), 3=Sol
                float angle = Mathf.Atan2(rightDot, -fwdDot) * Mathf.Rad2Deg;
                if (angle < 0f) angle += 360f;
                dir = Mathf.RoundToInt(angle / 90f) % 4;
                break;
            }

            case 8:
            {
                // Sekiz dilim
                float angle = Mathf.Atan2(rightDot, -fwdDot) * Mathf.Rad2Deg;
                if (angle < 0f) angle += 360f;
                dir = Mathf.RoundToInt(angle / 45f) % 8;
                break;
            }
        }

        SetDirection(dir);
    }

    /// <summary>
    /// Havuza dönünce çağrılır — tüm state'i sıfırlar.
    /// </summary>
    public void ResetState()
    {
        currentClipIndex = -1;
        currentFrameIndex = 0;
        currentDirection = 0;
        frameTimer = 0f;
        isPlaying = false;
        isFinished = false;
        isVisible = false;

        if (spriteRenderer != null)
            spriteRenderer.flipX = false;
    }

    // ── Internal ──

    /// <summary>
    /// Mevcut frame'i SpriteRenderer'a uygula.
    /// </summary>
    internal void ApplyCurrentFrame()
    {
        if (animData == null || spriteRenderer == null) return;
        if (currentClipIndex < 0 || currentClipIndex >= animData.clips.Length) return;

        Sprite s = animData.clips[currentClipIndex].GetFrame(currentDirection, currentFrameIndex);
        if (s != null) spriteRenderer.sprite = s;
    }
}
