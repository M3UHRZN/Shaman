using UnityEngine;

/// <summary>
/// Deterministik eğri tabanlı mermi kontrolcüsü.
/// Verilerini direkt ProjectileAttackData'dan alır.
/// </summary>
public class ArcProjectileController : MonoBehaviour
{
    [System.Serializable]
    public struct ArcConfig
    {
        public float baseSpeed;
        public AnimationCurve speedCurve;
        public AnimationCurve trajectoryCurve;
        public float arcHeight;
        public bool scaleArcWithDistance;
    }

    private ArcConfig _config;
    [SerializeField] private Transform shadowTransform; // Gölge objesi
    [SerializeField] private Transform visualTransform; // Görsel obje (Model)

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float timeElapsed;
    private float totalDuration;
    private bool isInitialized = false;
    private System.Action onCompleteCallback;

    private void OnDisable()
    {
        isInitialized = false;
    }

    /// <summary>
    /// Player System Overload (Backward Compatibility)
    /// </summary>
    public void Fire(Vector3 start, Vector3 end, ProjectileAttackData data, System.Action onComplete)
    {
        ArcConfig config = new ArcConfig
        {
            baseSpeed = data.baseSpeed,
            speedCurve = data.speedCurve,
            trajectoryCurve = data.trajectoryCurve,
            arcHeight = data.arcHeight,
            scaleArcWithDistance = data.scaleArcWithDistance
        };
        Fire(start, end, config, onComplete);
    }

    /// <summary>
    /// Generic Fire Method (Tower & Player)
    /// </summary>
    public void Fire(Vector3 start, Vector3 end, ArcConfig config, System.Action onComplete)
    {
        this.startPosition = start;
        this.targetPosition = end;
        this._config = config;
        this.onCompleteCallback = onComplete;
        
        // Hız ve Süre Hesabı
        float distance = Vector3.Distance(start, end);
        float speed = Mathf.Max(_config.baseSpeed, 0.1f); 
        
        this.totalDuration = distance / speed;

        this.timeElapsed = 0f;
        this.isInitialized = true;
        
        UpdatePosition(0f);
    }

    void Update()
    {
        if (!isInitialized) return;

        timeElapsed += Time.deltaTime;
        
        // Normalleştirilmiş zaman (0 ile 1 arası)
        float linearT = timeElapsed / totalDuration;

        // Easing / Hız Eğrisi Uygulaması
        float curveT = linearT;
        if (_config.speedCurve != null && _config.speedCurve.length > 0)
        {
            curveT = _config.speedCurve.Evaluate(linearT);
        }

        // Hedefe vardı mı?
        if (linearT >= 1f)
        {
            UpdatePosition(1f);
            HandleImpact();
            return;
        }

        UpdatePosition(curveT);
    }

    private void UpdatePosition(float t)
    {
        // 1. Lineer İlerleme
        Vector3 basePos = Vector3.Lerp(startPosition, targetPosition, t);

        // 2. Kavis Yüksekliği
        float heightOffset = 0f;
        if (_config.trajectoryCurve != null && _config.trajectoryCurve.length > 0) // Curve check updated
        {
            float arcScale = _config.scaleArcWithDistance 
                ? Vector3.Distance(startPosition, targetPosition) * 0.3f 
                : _config.arcHeight;

            heightOffset = _config.trajectoryCurve.Evaluate(t) * arcScale;
        }

        // 3. Final Pozisyon
        Vector3 finalPos = basePos;
        finalPos.y += heightOffset;
        transform.position = finalPos;

        // 4. Rotasyon (Dinamik - Kavis Yönüne Bak)
        // Bir sonraki adımdaki pozisyonu tahmin et (t + ufak bir değer)
        float futureT = t + 0.05f;
        if (futureT > 1f) futureT = 1f;

        Vector3 futureBase = Vector3.Lerp(startPosition, targetPosition, futureT);
        float futureHeight = 0f;
        
        if (_config.trajectoryCurve != null && _config.trajectoryCurve.length > 0)
        {
             float arcScale = _config.scaleArcWithDistance 
                ? Vector3.Distance(startPosition, targetPosition) * 0.3f 
                : _config.arcHeight;
             futureHeight = _config.trajectoryCurve.Evaluate(futureT) * arcScale;
        }

        Vector3 futurePos = futureBase;
        futurePos.y += futureHeight;

        Vector3 moveDirection = (futurePos - finalPos).normalized;

        if (moveDirection != Vector3.zero)
        {
            if (visualTransform != null)
                visualTransform.rotation = Quaternion.LookRotation(moveDirection);
            else
                transform.rotation = Quaternion.LookRotation(moveDirection);
        }

        // 5. Gölge
        if (shadowTransform != null)
        {
            shadowTransform.position = new Vector3(finalPos.x, basePos.y + 0.05f, finalPos.z);
            float s = Mathf.Lerp(1.2f, 0.6f, heightOffset); 
            shadowTransform.localScale = Vector3.one * s;
        }
    }

    private void HandleImpact()
    {
        isInitialized = false;
        onCompleteCallback?.Invoke();
        
        if (SimpleObjectPool.Instance != null)
        {
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
