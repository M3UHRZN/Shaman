using UnityEngine;

/// <summary>
/// Deterministik eğri tabanlı mermi kontrolcüsü.
/// Verilerini direkt ProjectileAttackData'dan alır.
/// </summary>
public class ArcProjectileController : MonoBehaviour, IProjectileTick, IPoolable
{
    // IProjectileTick
    public bool IsActive => isInitialized;
    [System.Serializable]
    public struct ArcConfig
    {
        public float baseSpeed;
        public AnimationCurve speedCurve;
        public AnimationCurve trajectoryCurve;
        public float arcHeight;
        public bool scaleArcWithDistance;
        public float homingStrength; // 0 = no homing, 1 = full homing
    }

    private ArcConfig _config;
    [SerializeField] private Transform shadowTransform; // Gölge objesi
    [SerializeField] private Transform visualTransform; // Görsel obje (Model)

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private Vector3 originalTargetPosition; // İlk hedef pozisyonu (arc hesabı için)
    private Transform targetTransform; // Homing için hedef referansı
    private float timeElapsed;
    private float totalDuration;
    private bool isInitialized = false;
    private System.Action onCompleteCallback;

    private void OnEnable()
    {
        if (ProjectileManager.Instance != null)
            ProjectileManager.Instance.Register(this);
    }

    private void OnDisable()
    {
        isInitialized = false;
        if (ProjectileManager.Instance != null)
            ProjectileManager.Instance.Unregister(this);
    }

    public void OnSpawnFromPool()
    {
        isInitialized = false;
        timeElapsed = 0f;
        startPosition = Vector3.zero;
        targetPosition = Vector3.zero;
        originalTargetPosition = Vector3.zero;
        targetTransform = null;
        onCompleteCallback = null;
    }

    public void OnReturnToPool()
    {
        isInitialized = false;
        onCompleteCallback = null;
        targetTransform = null;
    }

    /// <summary>
    /// Player System Overload (Backward Compatibility)
    /// </summary>
    public void Fire(Vector3 start, Vector3 end, ProjectileAttackData data, System.Action onComplete, Transform target = null, float homingStrength = 0.5f)
    {
        ArcConfig config = new ArcConfig
        {
            baseSpeed = data.baseSpeed,
            speedCurve = data.speedCurve,
            trajectoryCurve = data.trajectoryCurve,
            arcHeight = data.arcHeight,
            scaleArcWithDistance = data.scaleArcWithDistance,
            homingStrength = homingStrength
        };
        Fire(start, end, config, onComplete, target);
    }

    /// <summary>
    /// Generic Fire Method (Tower & Player)
    /// </summary>
    public void Fire(Vector3 start, Vector3 end, ArcConfig config, System.Action onComplete, Transform target = null)
    {
        // Geçersiz giriş (NaN/Inf) varsa mermiyi havuza geri ver — transform.position = NaN yazmayız
        if (!IsFinite(start) || !IsFinite(end))
        {
            Debug.LogWarning($"[ArcProjectileController] Geçersiz Fire(start={start}, end={end}) — mermi iptal, callback çağrılmıyor.");
            isInitialized = false;
            // onComplete ÇAĞIRILMAZ — bozuk hedefe hasar/VFX taşımak NaN DamageNumber üretiyor.
            if (SimpleObjectPool.Instance != null) SimpleObjectPool.Instance.ReturnToPool(gameObject);
            return;
        }

        this.startPosition = start;
        this.targetPosition = end;
        this.originalTargetPosition = end; // Arc hesabı için orijinal hedef
        this.targetTransform = target; // Homing referansı
        this._config = config;
        this.onCompleteCallback = onComplete;

        // Hız ve Süre Hesabı
        float distance = Vector3.Distance(start, end);
        float speed = Mathf.Max(_config.baseSpeed, 0.1f);

        // totalDuration = 0 olursa linearT = dt/0 = Inf ve speedCurve.Evaluate(Inf) NaN dönebilir.
        // Minimum bir-iki frame garantile ki bölme patolojisi olmasın.
        this.totalDuration = Mathf.Max(distance / speed, 0.033f);

        this.timeElapsed = 0f;
        this.isInitialized = true;

        UpdatePosition(0f);
    }

    private static bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
              || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
    }

    /// <summary>
    /// ProjectileManager tarafından çağrılır — Update() yerine merkezi tick.
    /// </summary>
    public void Tick(float deltaTime)
    {
        if (!isInitialized) return;

        // Homing: Hedef hala yaşıyorsa pozisyonunu güncelle
        if (targetTransform != null && _config.homingStrength > 0f)
        {
            Vector3 newTargetPos = targetTransform.position + Vector3.up * 0.5f;
            // Bozuk target pozisyonu → targetPosition'ı koru (NaN bulaşmasın)
            if (IsFinite(newTargetPos))
            {
                targetPosition = Vector3.Lerp(targetPosition, newTargetPos, _config.homingStrength * deltaTime * 10f);
            }
        }

        timeElapsed += deltaTime;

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
        // 1. Lineer İlerleme (güncel hedef pozisyonuna)
        Vector3 basePos = Vector3.Lerp(startPosition, targetPosition, t);

        // 2. Kavis Yüksekliği (orijinal mesafeye göre hesapla - tutarlılık için)
        float heightOffset = 0f;
        if (_config.trajectoryCurve != null && _config.trajectoryCurve.length > 0)
        {
            // Arc scale orijinal hedefe göre hesaplanır (homing sırasında arc değişmesin)
            float originalDistance = Vector3.Distance(startPosition, originalTargetPosition);
            float arcScale = _config.scaleArcWithDistance 
                ? originalDistance * 0.3f 
                : _config.arcHeight;

            heightOffset = _config.trajectoryCurve.Evaluate(t) * arcScale;
        }

        // 3. Final Pozisyon
        Vector3 finalPos = basePos;
        finalPos.y += heightOffset;

        // Son savunma: upstream'de kaçan NaN varsa transform'u yakma, mermiyi düşür
        if (!IsFinite(finalPos))
        {
            Debug.LogWarning($"[ArcProjectileController] NaN/Inf pozisyon yakalandi — mermi iptal. t={t}");
            HandleImpact();
            return;
        }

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

        if (moveDirection != Vector3.zero && IsFinite(moveDirection))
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
