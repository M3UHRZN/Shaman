using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tüm sprite animasyonlarını, billboard rotasyonlarını, LOD throttling ve
/// frustum culling'i tek bir Update/LateUpdate döngüsünde yönetir.
///
/// 1000+ entity için optimize edilmiştir:
///   - Tek Update: frustum cull + LOD + animasyon tick
///   - Tek LateUpdate: billboard rotasyon (tüm entity'ler aynı rotasyonu alır)
///   - sqrMagnitude ile mesafe hesabı (sqrt yok)
/// </summary>
[DefaultExecutionOrder(-50)]
public class SpriteAnimationManager : MonoBehaviour
{
    public static SpriteAnimationManager Instance { get; private set; }

    // ── LOD Ayarları ──

    [Header("LOD Mesafe Eşikleri (metre)")]
    [Tooltip("Bu mesafeye kadar tam frame rate")]
    [SerializeField] private float _lodNearDist  = 25f;
    [Tooltip("Bu mesafeye kadar yarı frame rate")]
    [SerializeField] private float _lodMidDist   = 50f;
    [Tooltip("Bu mesafeye kadar çeyrek frame rate")]
    [SerializeField] private float _lodFarDist   = 75f;
    [Tooltip("Bu mesafeden uzakta animasyon dondurulur (billboard güncellenir)")]
    [SerializeField] private float _lodCullDist  = 100f;

    // Kareler (sqrt yok)
    private float _sqNear, _sqMid, _sqFar, _sqCull;

    // ── Dahili ──

    private readonly List<SpriteAnimationEntity> _entities = new List<SpriteAnimationEntity>(256);
    private readonly List<SpriteAnimationEntity> _toRemove = new List<SpriteAnimationEntity>(16);
    private readonly HashSet<SpriteAnimationEntity> _entitySet = new HashSet<SpriteAnimationEntity>();

    private Camera _mainCamera;
    private Transform _cameraTransform;
    private Plane[]  _frustumPlanes = new Plane[6];
    private Quaternion _billboardRotation;

    // Billboard'u her frame güncellemek yerine LOD'a göre atlıyoruz
    private int _frameCounter;

    // ── Unity ──

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Kare mesafeleri hesapla
        _sqNear = _lodNearDist  * _lodNearDist;
        _sqMid  = _lodMidDist   * _lodMidDist;
        _sqFar  = _lodFarDist   * _lodFarDist;
        _sqCull = _lodCullDist  * _lodCullDist;
    }

    private void Start()
    {
        _mainCamera      = Camera.main;
        _cameraTransform = _mainCamera != null ? _mainCamera.transform : null;
    }

    private void Update()
    {
        if (_mainCamera == null)
        {
            _mainCamera      = Camera.main;
            _cameraTransform = _mainCamera != null ? _mainCamera.transform : null;
            if (_mainCamera == null) return;
        }

        _frameCounter++;

        // 1. Frustum plane'leri bir kez hesapla
        GeometryUtility.CalculateFrustumPlanes(_mainCamera, _frustumPlanes);

        // 2. Billboard rotasyonunu bir kez hesapla (izometrik: tüm sprite'lar aynı)
        _billboardRotation = _cameraTransform.rotation;

        Vector3 camPos = _cameraTransform.position;
        float dt = Time.deltaTime;

        // 3. Tüm entity'leri iterate et
        for (int i = 0; i < _entities.Count; i++)
        {
            SpriteAnimationEntity entity = _entities[i];

            if (entity == null || !entity.isActiveAndEnabled)
            {
                _toRemove.Add(entity);
                continue;
            }

            // ── a) Frustum Cull ──
            bool visible = IsVisible(entity);
            entity.isVisible = visible;
            if (!visible) continue;

            // ── b) LOD Tier ──
            float distSqr = (entity.transform.position - camPos).sqrMagnitude;
            float lodMult = entity.skipLOD ? 1f : GetLODMultiplier(distSqr);

            if (lodMult <= 0f) continue; // Frozen — billboard LateUpdate'te güncellenir

            // ── c) Animasyon Tick ──
            if (!entity.isPlaying || entity.isFinished) continue;
            if (entity.animData == null) continue;

            ref SpriteAnimClip clip = ref entity.animData.clips[entity.currentClipIndex];
            if (clip.frames == null || clip.frames.Length == 0) continue;

            float effectiveInterval = (clip.frameRate * lodMult > 0f)
                ? 1f / (clip.frameRate * lodMult)
                : float.MaxValue;

            entity.frameTimer += dt;

            if (entity.frameTimer >= effectiveInterval)
            {
                entity.frameTimer -= effectiveInterval;

                int fpd = clip.FramesPerDirection;
                if (fpd <= 0) continue;

                entity.currentFrameIndex++;

                if (entity.currentFrameIndex >= fpd)
                {
                    if (clip.loop)
                    {
                        entity.currentFrameIndex = 0;
                    }
                    else
                    {
                        // Non-loop klip bitti (ör. Death)
                        entity.currentFrameIndex = fpd - 1;
                        entity.isFinished = true;
                        entity.isPlaying  = false;
                    }
                }

                // ── d) Sadece frame değiştiyse sprite güncelle ──
                Sprite s = clip.GetFrame(entity.currentDirection, entity.currentFrameIndex);
                if (s != null && entity.spriteRenderer != null)
                    entity.spriteRenderer.sprite = s;
            }
        }

        // Null/devre dışı entity'leri temizle
        if (_toRemove.Count > 0)
        {
            for (int i = 0; i < _toRemove.Count; i++)
                _entities.Remove(_toRemove[i]);
            _toRemove.Clear();
        }
    }

    private void LateUpdate()
    {
        // Tüm görünür entity'lere tek seferde billboard rotasyonu uygula.
        // İzometrik kamerada CameraForward modu → tüm sprite'lar aynı quaternion'ı alır.
        // 1000x LateUpdate yerine 1x LateUpdate + 1000 assignment.
        for (int i = 0; i < _entities.Count; i++)
        {
            SpriteAnimationEntity entity = _entities[i];
            if (entity == null || entity.spriteTransform == null) continue;

            if (!entity.isVisible)
            {
                // Uzak entity'leri daha seyrek güncelle
                if ((_frameCounter & 3) != 0) continue; // Her 4. frame
            }

            entity.spriteTransform.rotation = _billboardRotation;
        }
    }

    // ── Register / Unregister ──

    /// <summary>
    /// Entity'yi manager'a kaydet. SpriteAnimationEntity.OnEnable'dan çağrılır.
    /// </summary>
    public void Register(SpriteAnimationEntity entity)
    {
        if (_entitySet.Add(entity))
            _entities.Add(entity);
    }

    /// <summary>
    /// Entity'yi manager'dan çıkar. SpriteAnimationEntity.OnDisable'dan çağrılır.
    /// </summary>
    public void Unregister(SpriteAnimationEntity entity)
    {
        _entitySet.Remove(entity);
        if (!_toRemove.Contains(entity))
            _toRemove.Add(entity);
    }

    // ── Yardımcı Metodlar ──

    /// <summary>
    /// sqrMagnitude tabanlı LOD çarpanı döndür (sqrt yok).
    /// </summary>
    private float GetLODMultiplier(float distSqr)
    {
        if (distSqr < _sqNear) return 1.00f;
        if (distSqr < _sqMid)  return 0.50f;
        if (distSqr < _sqFar)  return 0.25f;
        if (distSqr < _sqCull) return 0.00f; // Frozen
        return 0.00f;                         // Culled
    }

    /// <summary>
    /// Entity'nin SpriteRenderer bounds'unu frustum ile test et.
    /// </summary>
    private bool IsVisible(SpriteAnimationEntity entity)
    {
        if (entity.spriteRenderer == null) return false;
        return GeometryUtility.TestPlanesAABB(_frustumPlanes, entity.spriteRenderer.bounds);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
