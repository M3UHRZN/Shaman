using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;

/// <summary>
/// GPU-driven dusman sistemi ana yoneticisi.
/// Compute shader dispatch, buffer yonetimi, spawn/despawn free-list,
/// CPU↔GPU senkronizasyon (AsyncGPUReadback).
/// </summary>
[DefaultExecutionOrder(-80)]
public class EnemyGPUManager : MonoBehaviour
{
    public static EnemyGPUManager Instance { get; private set; }

    public const uint OBSTACLE_SHAPE_SPHERE = 0u;
    public const uint OBSTACLE_SHAPE_BOX = 1u;
    public const uint OBSTACLE_SHAPE_HARD_SPHERE = 2u;

    [Header("Compute Shader")]
    [SerializeField] private ComputeShader _computeShader;

    [Header("Renderer")]
    [SerializeField] private EnemyGPURenderer _renderer;

    [Header("Ayarlar")]
    [SerializeField] private int _maxEnemies = 8192;
    [SerializeField] private float _cellSize = 10f;
    [SerializeField] private int _gridDimension = 64;
    [SerializeField] private float _groundY = 0f;
    [SerializeField] private float _knockbackDecay = 5f;

    [Header("Readback")]
    [SerializeField] private int _readbackInterval = 1; // Her N frame'de bir (1 = her frame, akici hareket)

    [Header("Dusman Tipleri (Texture2DArray icin)")]
    [Tooltip("Spawn edilecek tum EnemyData SO'larini buraya ekle — sprite sheet'lerden Texture2DArray olusturulur")]
    [SerializeField] private EnemyData[] _enemyTypes;

    // Dusman olumunde tetiklenir (mevcut sistemle uyumlu)
    public static event Action<EnemyProxy> OnEnemyGPUDeath;

    // Per-frame Texture2DArray: her slice = tek bir sprite frame
    // EnemyData → ilk frame'in slice index'i (baseSlice)
    private Dictionary<EnemyData, uint> _baseSliceMap = new Dictionary<EnemyData, uint>();

    // GPU Buffers
    private ComputeBuffer _enemyBuffer;
    private ComputeBuffer _gridCellBuffer;
    private ComputeBuffer _cellOffsetBuffer;
    private ComputeBuffer _obstacleBuffer;
    private ComputeBuffer _targetBuffer;

    // CPU tarafindaki veri
    private EnemyGPUData[] _enemyDataCPU;

    // Proxy sistemi
    private EnemyProxy[] _proxies;
    private Stack<int> _freeList;
    private List<int> _activeIndices; // Aktif proxy index'leri (O(n) yerine O(activeCount) iterasyon)
    private int _activeCount;
    private int _bufferHighWaterMark; // Compute shader dispatch icin en yuksek aktif buffer index+1

    // Obstacle ve target listeleri
    private List<ObstacleData> _obstacles = new List<ObstacleData>(64);
    private List<TargetData> _targets = new List<TargetData>(64);
    private int _hardObstacleCount;
    private bool _obstaclesDirty = true;
    private bool _targetsDirty = true;

    // CellOffset buffer sifirlama dizisi (BUG FIX: uint2Zero bos metot)
    private uint[] _zeroCellOffsets;

    // Command buffer — CPU mutasyonlari _EnemyBuffer'a full-struct SetData yerine
    // kucuk parcali SetData ile gider; stale-position teleport bug'ini engeller.
    private ComputeBuffer _commandBuffer;
    private EnemyCommand[] _commandsCPU;
    private HashSet<int> _commandDirtyIndices = new HashSet<int>();

    // Kernel ID'leri
    private int _kernelApplyCommands;
    private int _kernelGridHash;
    private int _kernelBitonicSort;
    private int _kernelBuildCellOffsets;
    private int _kernelSeparation;
    private int _kernelObstacleAvoidance;
    private int _kernelTargetAndMove;
    private int _kernelHardObstacleConstraint;

    // Shader property ID'leri
    private static readonly int EnemyCountID = Shader.PropertyToID("_EnemyCount");
    private static readonly int ObstacleCountID = Shader.PropertyToID("_ObstacleCount");
    private static readonly int TargetCountID = Shader.PropertyToID("_TargetCount");
    private static readonly int DeltaTimeID = Shader.PropertyToID("_DeltaTime");
    private static readonly int TimeID = Shader.PropertyToID("_Time");
    private static readonly int CellSizeID = Shader.PropertyToID("_CellSize");
    private static readonly int GridDimensionID = Shader.PropertyToID("_GridDimension");
    private static readonly int TotalCellsID = Shader.PropertyToID("_TotalCells");
    private static readonly int GroundYID = Shader.PropertyToID("_GroundY");
    private static readonly int KnockbackDecayID = Shader.PropertyToID("_KnockbackDecay");
    private static readonly int SortStageJID = Shader.PropertyToID("_SortStageJ");
    private static readonly int SortStageKID = Shader.PropertyToID("_SortStageK");

    // Readback state
    private int _frameCounter;
    private bool _readbackPending;
    private int _readbackRequestFrame; // Readback istendigindeki Time.frameCount (race condition fix)

    // Thread group boyutu (compute shader ile eslesmeli)
    private const int THREAD_GROUP_SIZE = 256;

    // GPU struct — compute shader'daki EnemyGPUData ile bire bir eslesmeli
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct EnemyGPUData
    {
        public Vector3 position;
        public Vector3 velocity;
        public Vector3 separationForce;
        public Vector3 avoidanceForce;
        public Vector3 knockbackVelocity;
        public float speed;
        public float currentHP;
        public float maxHP;
        public float attackRange;
        public float attackSpeed;
        public float separationRadius;
        public float separationStrength;
        public float lastAttackTime;
        public uint state;
        public uint targetType;
        public uint enemyTypeIndex;
        public float towerDetectionRange;
        public float speedMultiplier;
        public uint behaviorType;       // 0=PlayerOnly, 1=Smart
        public float groundYOffset;     // Buyuk dusmanlar icin zemin Y ofseti
        public float aggroRange;        // 0 = her zaman aggrolu
        public uint isAggroed;          // GPU-authoritative aggro bayragi
        public Vector3 wanderTarget;    // Hedefsizken yuruyecegi nokta
        public float wanderTimer;       // Yeni hedef secme sayaci
    }

    // CPU → GPU command struct — compute shader'daki EnemyCommand ile bire bir.
    // Knockback/hp/state/speedMult/attackRange mutasyonlari tam-struct SetData
    // yerine bu kucuk buffer ile gider → stale-position teleport bug'i biter.
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct EnemyCommand
    {
        public Vector3 knockbackAdd;
        public float hpSet;
        public float speedMultSet;
        public float attackRangeSet;
        public uint stateSet;
        public uint forceAggroSet;   // 0xFFFFFFFF = yoksay, 1 = force aggro
    }

    // Sentinel "no-op" komutu — tum override alanlari pasif.
    private static readonly EnemyCommand EmptyCommand = new EnemyCommand
    {
        knockbackAdd = Vector3.zero,
        hpSet = -1f,
        speedMultSet = -1f,
        attackRangeSet = -1f,
        stateSet = 0xFFFFFFFFu,
        forceAggroSet = 0xFFFFFFFFu
    };

    // CPU obstacle struct — Sphere, Box (AABB) ve sert Sphere destegi
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct ObstacleData
    {
        public Vector3 position;
        public float radius;            // Sphere yaricapi (shapeType=0 veya 2)
        public Vector3 halfExtents;     // Box yari boyutlari xyz (shapeType=1)
        public uint shapeType;          // 0=Sphere, 1=Box, 2=HardSphere
    }

    // CPU target struct
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct TargetData
    {
        public Vector3 position;
        public float hp;
        public uint targetType;
    }

    // Grid cell struct (sort icin)
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct GridCell
    {
        public uint hash;
        public uint index;
    }

    public int ActiveCount => _activeCount;
    public int MaxEnemies => _maxEnemies;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Debug.Log($"[EnemyGPUManager] Awake basliyor. ComputeShader: {(_computeShader != null ? _computeShader.name : "NULL")}, Renderer: {(_renderer != null ? "OK" : "NULL")}, EnemyTypes: {(_enemyTypes != null ? _enemyTypes.Length.ToString() : "NULL")}");

        InitializeBuffers();
        InitializeKernels();
        BuildTextureArray();

        Debug.Log($"[EnemyGPUManager] Awake tamamlandi. Buffers OK, ActiveCount: {_activeCount}");
    }

    private void InitializeBuffers()
    {
        int enemyStride = System.Runtime.InteropServices.Marshal.SizeOf(typeof(EnemyGPUData));
        _enemyBuffer = new ComputeBuffer(_maxEnemies, enemyStride);

        _gridCellBuffer = new ComputeBuffer(_maxEnemies, sizeof(uint) * 2);

        int totalCells = _gridDimension * _gridDimension;
        _cellOffsetBuffer = new ComputeBuffer(totalCells, sizeof(uint) * 2);

        _obstacleBuffer = new ComputeBuffer(Mathf.Max(1, 64), System.Runtime.InteropServices.Marshal.SizeOf(typeof(ObstacleData)));
        _targetBuffer = new ComputeBuffer(Mathf.Max(1, 64), System.Runtime.InteropServices.Marshal.SizeOf(typeof(TargetData)));

        // Command buffer — CPU mutasyonlari (knockback/hp/state/speedMult/attackRange)
        // burada birikir, ApplyCommands kernel'i her frame basinda isler + sifirlar.
        int commandStride = System.Runtime.InteropServices.Marshal.SizeOf(typeof(EnemyCommand));
        _commandBuffer = new ComputeBuffer(_maxEnemies, commandStride);
        _commandsCPU = new EnemyCommand[_maxEnemies];
        for (int i = 0; i < _maxEnemies; i++) _commandsCPU[i] = EmptyCommand;
        _commandBuffer.SetData(_commandsCPU);

        // CPU dizileri
        _enemyDataCPU = new EnemyGPUData[_maxEnemies];
        // CellOffset sifirlama dizisi (uint2 = 2 * uint)
        // x = start (0xFFFFFFFF = bos cell, InterlockedMin icin sentinel)
        // y = count (0 = eleman yok)
        int totalCellsForZero = _gridDimension * _gridDimension;
        _zeroCellOffsets = new uint[totalCellsForZero * 2];
        for (int c = 0; c < totalCellsForZero; c++)
        {
            _zeroCellOffsets[c * 2] = 0xFFFFFFFF; // start sentinel
            _zeroCellOffsets[c * 2 + 1] = 0;       // count = 0
        }

        // Proxy ve free-list
        _proxies = new EnemyProxy[_maxEnemies];
        _activeIndices = new List<int>(_maxEnemies);
        _freeList = new Stack<int>(_maxEnemies);
        for (int i = _maxEnemies - 1; i >= 0; i--)
        {
            _freeList.Push(i);
        }
    }

    private void InitializeKernels()
    {
        if (_computeShader == null) return;

        _kernelApplyCommands = _computeShader.FindKernel("ApplyCommands");
        _kernelGridHash = _computeShader.FindKernel("GridHashKernel");
        _kernelBitonicSort = _computeShader.FindKernel("BitonicSort");
        _kernelBuildCellOffsets = _computeShader.FindKernel("BuildCellOffsets");
        _kernelSeparation = _computeShader.FindKernel("Separation");
        _kernelObstacleAvoidance = _computeShader.FindKernel("ObstacleAvoidance");
        _kernelTargetAndMove = _computeShader.FindKernel("TargetAndMove");
        _kernelHardObstacleConstraint = _computeShader.FindKernel("HardObstacleConstraint");

        // Buffer'lari tum kernel'lara bagla
        int[] allKernels = { _kernelApplyCommands, _kernelGridHash, _kernelBitonicSort, _kernelBuildCellOffsets,
                             _kernelSeparation, _kernelObstacleAvoidance, _kernelTargetAndMove };

        foreach (int k in allKernels)
        {
            _computeShader.SetBuffer(k, "_EnemyBuffer", _enemyBuffer);
            _computeShader.SetBuffer(k, "_GridCellBuffer", _gridCellBuffer);
            _computeShader.SetBuffer(k, "_CellOffsetBuffer", _cellOffsetBuffer);
        }

        // Command buffer sadece ApplyCommands kernel'inde kullaniliyor
        _computeShader.SetBuffer(_kernelApplyCommands, "_CommandBuffer", _commandBuffer);

        _computeShader.SetBuffer(_kernelObstacleAvoidance, "_ObstacleBuffer", _obstacleBuffer);
        _computeShader.SetBuffer(_kernelTargetAndMove, "_TargetBuffer", _targetBuffer);
        _computeShader.SetBuffer(_kernelHardObstacleConstraint, "_EnemyBuffer", _enemyBuffer);
        _computeShader.SetBuffer(_kernelHardObstacleConstraint, "_ObstacleBuffer", _obstacleBuffer);

        // Sabit uniforms
        _computeShader.SetFloat(CellSizeID, _cellSize);
        _computeShader.SetInt(GridDimensionID, _gridDimension);
        _computeShader.SetInt(TotalCellsID, _gridDimension * _gridDimension);
        _computeShader.SetFloat(GroundYID, _groundY);
        _computeShader.SetFloat(KnockbackDecayID, _knockbackDecay);
    }

    // ===================================================================
    // PER-FRAME TEXTURE2DARRAY OLUSTURMA
    // Her slice = tek bir sprite frame (sprite sheet degil!)
    // Temiz frame-by-frame animasyon, UV rect yok.
    // ===================================================================

    /// <summary>
    /// Tum dusman tiplerinin tum sprite frame'lerini ayri ayri Texture2DArray slice'larina yazar.
    /// Her slice = bir sprite frame. UV her zaman (0,0)-(1,1).
    /// </summary>
    private void BuildTextureArray()
    {
        if (_enemyTypes == null || _enemyTypes.Length == 0 || _renderer == null)
        {
            Debug.LogWarning("[EnemyGPUManager] BuildTextureArray: enemyTypes veya renderer null!");
            return;
        }

        // 1. Tum sprite frame'leri topla + EnemyData→baseSlice mapping olustur
        var allSprites = new List<Sprite>();

        for (int i = 0; i < _enemyTypes.Length; i++)
        {
            var enemyData = _enemyTypes[i];
            if (enemyData == null) continue;
            if (enemyData.animationData == null || enemyData.animationData.clips == null)
            {
                _baseSliceMap[enemyData] = 0;
                continue;
            }

            // Bu dusman tipinin ilk frame'inin slice index'i
            _baseSliceMap[enemyData] = (uint)allSprites.Count;

            // Tum klip ve frame'leri sirali ekle (Walk, Attack, MeleeWalk, MeleeAttack, ...)
            foreach (var clip in enemyData.animationData.clips)
            {
                if (clip.frames == null) continue;
                for (int f = 0; f < clip.frames.Length; f++)
                    allSprites.Add(clip.frames[f]);
            }
        }

        if (allSprites.Count == 0)
        {
            Debug.LogWarning("[EnemyGPUManager] Hicbir sprite frame bulunamadi!");
            return;
        }

        // 2. En buyuk sprite boyutunu bul (tum slice'lar ayni boyutta olmali)
        int maxW = 1, maxH = 1;
        for (int i = 0; i < allSprites.Count; i++)
        {
            if (allSprites[i] == null) continue;
            Rect r = allSprites[i].rect;
            if ((int)r.width > maxW) maxW = (int)r.width;
            if ((int)r.height > maxH) maxH = (int)r.height;
        }

        // 3. Texture2DArray olustur
        var spriteArray = new Texture2DArray(maxW, maxH, allSprites.Count, TextureFormat.RGBA32, false);
        spriteArray.filterMode = FilterMode.Point;
        spriteArray.wrapMode = TextureWrapMode.Clamp;

        var transparent = new Color32[maxW * maxH]; // Sifir-initialize = tamamen seffaf

        // PERFORMANS: Ayni sprite sheet'ten gelen frame'ler icin texture'i bir kez oku
        var readableCache = new Dictionary<Texture2D, Texture2D>();   // source → readable
        var pixelCache = new Dictionary<Texture2D, Color32[]>();       // source → pixels

        for (int i = 0; i < allSprites.Count; i++)
        {
            Sprite spr = allSprites[i];
            if (spr == null || spr.texture == null)
            {
                spriteArray.SetPixels32(transparent, i);
                continue;
            }

            // Readable texture cache (ayni sheet icin 1 kez MakeReadable)
            Texture2D origTex = spr.texture;
            if (!readableCache.TryGetValue(origTex, out Texture2D srcTex))
            {
                srcTex = MakeReadable(origTex);
                readableCache[origTex] = srcTex;
            }
            if (srcTex == null)
            {
                spriteArray.SetPixels32(transparent, i);
                continue;
            }

            // Pixel data cache (ayni sheet icin 1 kez GetPixels32)
            if (!pixelCache.TryGetValue(origTex, out Color32[] srcPixels))
            {
                srcPixels = srcTex.GetPixels32();
                pixelCache[origTex] = srcPixels;
            }

            Rect sprRect = spr.textureRect;
            int sx = (int)sprRect.x;
            int sy = (int)sprRect.y;
            int sw = (int)sprRect.width;
            int sh = (int)sprRect.height;
            int srcW = srcTex.width;

            var slicePixels = new Color32[maxW * maxH]; // Seffaf baslangic

            // Sprite'i slice'in tam ortasina yaz — boyle yapilmazsa flipX sirasinda
            // bos seffaf kisim diger tarafa gecer ve gorsel kayar.
            int xOff = (maxW - sw) / 2;
            int yOff = (maxH - sh) / 2;

            for (int row = 0; row < sh; row++)
            {
                for (int col = 0; col < sw; col++)
                {
                    int srcIdx = (sy + row) * srcW + (sx + col);
                    int dstIdx = (yOff + row) * maxW + (xOff + col);
                    if (srcIdx >= 0 && srcIdx < srcPixels.Length)
                        slicePixels[dstIdx] = srcPixels[srcIdx];
                }
            }

            spriteArray.SetPixels32(slicePixels, i);
        }

        // Gecici readable texture'leri temizle
        foreach (var kvp in readableCache)
        {
            if (kvp.Value != kvp.Key) Destroy(kvp.Value);
        }
        readableCache.Clear();
        pixelCache.Clear();

        spriteArray.Apply();

        Debug.Log($"[EnemyGPUManager] Per-frame Texture2DArray: {maxW}x{maxH}, {allSprites.Count} slice (frame)");

        _renderer.SetSpriteArray(spriteArray);
    }

    /// <summary>
    /// Read/Write kapali texture'i runtime'da okunabilir hale getirir.
    /// RenderTexture uzerinden GPU→CPU kopyalama yapar.
    /// </summary>
    private Texture2D MakeReadable(Texture2D source)
    {
        if (source == null) return null;
        if (source.isReadable) return source;

        RenderTexture prev = RenderTexture.active;
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;

        Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        readable.Apply();

        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        return readable;
    }

    /// <summary>
    /// EnemyData icin Texture2DArray'deki base slice index'ini dondur.
    /// </summary>
    private uint GetBaseSliceForEnemy(EnemyData data)
    {
        if (_baseSliceMap.TryGetValue(data, out uint baseSlice))
            return baseSlice;
        return 0;
    }

    // ===================================================================
    // SPAWN / DESPAWN
    // ===================================================================

    /// <summary>
    /// Yeni dusman spawn et. Free-list'ten index alir, GPU buffer'a yazar.
    /// </summary>
    public EnemyProxy SpawnEnemy(EnemyData data, Vector3 position)
    {
        if (_freeList.Count == 0)
        {
            Debug.LogWarning("EnemyGPUManager: Maksimum dusman kapasitesine ulasildi!");
            return null;
        }

        int index = _freeList.Pop();

        // High water mark guncelle (compute shader tum aktif slot'lari islesin)
        if (index + 1 > _bufferHighWaterMark)
            _bufferHighWaterMark = index + 1;

        // GPU struct'i doldur
        _enemyDataCPU[index] = new EnemyGPUData
        {
            position = new Vector3(position.x, position.y + data.groundYOffset, position.z),
            velocity = Vector3.zero,
            separationForce = Vector3.zero,
            avoidanceForce = Vector3.zero,
            knockbackVelocity = Vector3.zero,
            speed = data.moveSpeed,
            currentHP = data.maxHP,
            maxHP = data.maxHP,
            attackRange = data.attackRange,
            attackSpeed = data.attackSpeed,
            separationRadius = data.separationRadius,
            separationStrength = data.separationForce,
            lastAttackTime = 0f,
            state = 1, // Moving
            targetType = 0,
            enemyTypeIndex = 0,
            towerDetectionRange = data.towerDetectionRange,
            speedMultiplier = 1f,
            behaviorType = (uint)data.behaviorType,
            groundYOffset = data.groundYOffset,
            aggroRange = data.aggroRange,
            isAggroed = data.aggroRange <= 0f ? 1u : 0u,
            wanderTarget = position,
            wanderTimer = UnityEngine.Random.Range(0f, Mathf.Max(data.wanderInterval, 0.1f))
        };

        // Proxy olustur
        var proxy = new EnemyProxy(index, data);
        proxy.position = position;
        proxy.onDeath = HandleProxyDeath;
        proxy.baseSlice = GetBaseSliceForEnemy(data);
        proxy.PlayAnimation("Walk"); // Varsayilan animasyon
        _proxies[index] = proxy;

        _activeCount++;
        _activeIndices.Add(index);

        // GPU buffer'a tek enemy yaz
        _enemyBuffer.SetData(_enemyDataCPU, index, index, 1);

        return proxy;
    }

    /// <summary>
    /// Dusmani despawn et. Index'i free-list'e geri ver.
    /// </summary>
    public void DespawnEnemy(int index)
    {
        if (index < 0 || index >= _maxEnemies) return;
        if (_proxies[index] == null) return;

        _enemyDataCPU[index].state = 0; // Dead
        // Slow kaydini temizle — index free-list'e donuyor, yeni dusman miras almasin
        EnemySlowSystem.OnEnemyDespawned(index);
        EnemyDotSystem.OnEnemyDespawned(index);

        _proxies[index] = null;
        _freeList.Push(index);
        _activeCount--;

        // Active indices'ten swap-remove O(1)
        int listIdx = _activeIndices.IndexOf(index);
        if (listIdx >= 0)
        {
            int last = _activeIndices.Count - 1;
            _activeIndices[listIdx] = _activeIndices[last];
            _activeIndices.RemoveAt(last);
        }

        // High water mark guncelle (en yuksek aktif index'i bul)
        if (index + 1 == _bufferHighWaterMark)
        {
            _bufferHighWaterMark = 0;
            for (int a = 0; a < _activeIndices.Count; a++)
            {
                if (_activeIndices[a] + 1 > _bufferHighWaterMark)
                    _bufferHighWaterMark = _activeIndices[a] + 1;
            }
        }

        // GPU buffer'a state=dead yaz
        if (_enemyBuffer != null && _enemyDataCPU != null)
            _enemyBuffer.SetData(_enemyDataCPU, index, index, 1);
    }

    /// <summary>
    /// Tum aktif dusmanlari despawn et. ClearAllEnemies icin.
    /// </summary>
    public void DespawnAll()
    {
        // Kopya uzerinden iterate et (DespawnEnemy listeyi degistiriyor)
        var indices = new List<int>(_activeIndices);
        foreach (int idx in indices)
        {
            DespawnEnemy(idx);
        }
    }

    private void HandleProxyDeath(EnemyProxy proxy)
    {
        // Odul ver
        if (PlayerStats.Instance != null)
        {
            PlayerStats.Instance.AddGold(proxy.goldReward);
            PlayerStats.Instance.AddSoul(proxy.soulReward);
            PlayerStats.Instance.AddXP(proxy.xpReward);
        }

        // Event tetikle
        OnEnemyGPUDeath?.Invoke(proxy);

        // Despawn (bir sonraki frame'de)
        DespawnEnemy(proxy.gpuIndex);
    }

    // ===================================================================
    // RANGED / MELEE GECIS VE SALDIRI DISPATCH
    // ===================================================================

    /// <summary>
    /// Readback callback'inde her aktif proxy için çağrılır.
    /// HP eşiği kontrolü ve saldırı zamanlamasını (ranged mermi / melee hasar) yönetir.
    /// </summary>
    private void ProcessEnemyCombat(EnemyProxy proxy, EnemyGPUData gpuData, int index)
    {
        // --- HP esigi: ranged → melee mod gecisi ---
        if (!proxy.isMeleeMode && proxy.data.meleeSwitchHPPercent > 0f)
        {
            float switchThreshold = proxy.data.maxHP * proxy.data.meleeSwitchHPPercent;
            if (gpuData.currentHP > 0f && gpuData.currentHP <= switchThreshold)
            {
                proxy.SwitchToMeleeMode();
                // GPU buffer'daki attackRange'i melee degerine guncelle (command buffer)
                _commandsCPU[index].attackRangeSet = proxy.data.meleeAttackRange;
                _commandDirtyIndices.Add(index);
            }
        }

        // --- Saldiri dispatch (state == 2: hedef menzilde) ---
        if (gpuData.state != 2) return;

        float now = Time.time;
        float attackInterval = proxy.data.attackSpeed > 0f ? 1f / proxy.data.attackSpeed : 1f;

        if (!proxy.isMeleeMode && proxy.data.rangedProjectilePrefab != null)
        {
            // Ranged mod: mermi firlatma
            if (now - proxy.lastRangedAttackTime >= attackInterval)
            {
                proxy.lastRangedAttackTime = now;
                SpawnEnemyProjectile(proxy);
            }
        }
        else
        {
            // Melee mod (veya rangedProjectilePrefab atanmamis): direkt hasar
            if (now - proxy.lastMeleeAttackTime >= attackInterval)
            {
                proxy.lastMeleeAttackTime = now;
                if (PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
                    PlayerStats.Instance.ModifyHealth(-proxy.data.playerDamage);
            }
        }
    }

    /// <summary>
    /// Proxy konumundan oyuncuya doğru mermi fırlatır.
    /// </summary>
    private void SpawnEnemyProjectile(EnemyProxy proxy)
    {
        if (SimpleObjectPool.Instance == null) return;
        if (PlayerStats.Instance == null || PlayerStats.Instance.IsDead) return;

        Vector3 spawnPos = proxy.position + Vector3.up * 0.3f;
        GameObject projObj = SimpleObjectPool.Instance.SpawnFromPool(
            proxy.data.rangedProjectilePrefab, spawnPos, Quaternion.identity);

        if (projObj == null) return;

        var proj = projObj.GetComponent<EnemyProjectile>();
        if (proj != null)
            proj.Fire(proxy.data.playerDamage, proxy.data.rangedProjectileSpeed);
    }

    /// <summary>
    /// Proxy animasyonunu GPU state + isMeleeMode'a göre eşitler.
    /// Melee modda önce "MeleeAttack"/"MeleeWalk" dener, SO'da yoksa "Attack"/"Walk"'a düşer.
    /// PlayAnimation içindeki guard sayesinde aynı klip tekrar tetiklenmez.
    /// </summary>
    private static void SyncProxyAnimation(EnemyProxy proxy)
    {
        if (proxy.animData == null) return;

        if (proxy.state == 2) // Saldiri
        {
            if (proxy.isMeleeMode && proxy.animData.GetClipIndex("MeleeAttack") >= 0)
                proxy.PlayAnimation("MeleeAttack");
            else if (proxy.animData.GetClipIndex("Attack") >= 0)
                proxy.PlayAnimation("Attack");
        }
        else if (proxy.state == 1) // Hareket
        {
            if (proxy.isMeleeMode && proxy.animData.GetClipIndex("MeleeWalk") >= 0)
                proxy.PlayAnimation("MeleeWalk");
            else
                proxy.PlayAnimation("Walk");
        }
    }

    // ===================================================================
    // CPU → GPU YAZIMLARI
    // ===================================================================

    /// <summary>
    /// Index'teki proxy'yi döndür (yoksa null). Slow/efekt sistemleri için okuma erişimi.
    /// </summary>
    public EnemyProxy GetProxy(int index)
    {
        if (index < 0 || index >= _maxEnemies) return null;
        return _proxies[index];
    }

    /// <summary>
    /// GPU buffer'daki HP'yi proxy'nin guncel degerine senkronize et.
    /// EnemyProxy.TakeDamage() zaten HP'yi azaltir — burada sadece GPU'ya yansit.
    /// Not: tam-struct SetData yerine command buffer ile gider → stale-position
    /// teleport bug'i ortadan kalkar.
    /// </summary>
    public void ApplyDamage(int index, float damage)
    {
        if (index < 0 || index >= _maxEnemies) return;
        var proxy = _proxies[index];
        if (proxy == null) return;

        // CPU mirror'i da senkron tut (query'ler icin, readback'e kadar stale kalmasin)
        _enemyDataCPU[index].currentHP = proxy.currentHP;
        if (proxy.isDead)
        {
            _enemyDataCPU[index].currentHP = 0f;
            _enemyDataCPU[index].state = 0;
        }

        // GPU'ya sadece HP degisikligini gonder (pozisyon dokunulmaz)
        _commandsCPU[index].hpSet = proxy.isDead ? 0f : proxy.currentHP;
        _commandDirtyIndices.Add(index);
    }

    public void ApplyKnockback(int index, Vector3 knockback)
    {
        if (index < 0 || index >= _maxEnemies) return;
        if (_proxies[index] == null || _proxies[index].isDead) return;
        // Defansif NaN/Inf guard — GPU pozisyon kalici bozulmasin.
        if (float.IsNaN(knockback.x) || float.IsNaN(knockback.y) || float.IsNaN(knockback.z) ||
            float.IsInfinity(knockback.x) || float.IsInfinity(knockback.y) || float.IsInfinity(knockback.z)) return;
        // Additive: ayni frame'de birden fazla kaynak birikebilir
        _commandsCPU[index].knockbackAdd += knockback;
        _commandDirtyIndices.Add(index);
    }

    public void SetSpeedMultiplier(int index, float multiplier)
    {
        if (index < 0 || index >= _maxEnemies) return;
        // 0 = freeze gecerli; sentinel -1 oldugu icin 0 guvenli
        _commandsCPU[index].speedMultSet = Mathf.Max(0f, multiplier);
        // CPU mirror
        _enemyDataCPU[index].speedMultiplier = multiplier;
        _commandDirtyIndices.Add(index);
    }

    public void SetState(int index, uint state)
    {
        if (index < 0 || index >= _maxEnemies) return;
        _commandsCPU[index].stateSet = state;
        // CPU mirror
        _enemyDataCPU[index].state = state;
        _commandDirtyIndices.Add(index);
    }

    public void ForceAggro(int index)
    {
        if (index < 0 || index >= _maxEnemies) return;
        if (_proxies[index] == null || _proxies[index].isDead) return;
        _commandsCPU[index].forceAggroSet = 1u;
        _commandDirtyIndices.Add(index);
    }

    // ===================================================================
    // OBSTACLE & TARGET YONETIMI
    // ===================================================================

    /// <summary>
    /// Obstacle listesini guncelle (kule yerlestirme/yikilma event'lerinde cagir).
    /// </summary>
    public void SetObstacles(List<ObstacleData> obstacles)
    {
        _obstacles.Clear();
        _obstacles.AddRange(obstacles);
        RecountHardObstacles();
        _obstaclesDirty = true;
    }

    /// <summary>
    /// Tek obstacle ekle.
    /// </summary>
    public void AddObstacle(Vector3 position, float radius)
    {
        _obstacles.Add(new ObstacleData
        {
            position = position,
            radius = radius,
            shapeType = OBSTACLE_SHAPE_SPHERE
        });
        _obstaclesDirty = true;
    }

    /// <summary>
    /// Obstacle kaldir (pozisyon bazli).
    /// </summary>
    public void RemoveObstacle(Vector3 position)
    {
        _obstacles.RemoveAll(o => (o.position - position).sqrMagnitude < 0.1f);
        RecountHardObstacles();
        _obstaclesDirty = true;
    }

    private void RecountHardObstacles()
    {
        _hardObstacleCount = 0;
        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].shapeType == OBSTACLE_SHAPE_HARD_SPHERE)
                _hardObstacleCount++;
        }
    }

    /// <summary>
    /// Target listesini guncelle. Her frame cagirilmali.
    /// </summary>
    private void UpdateTargets()
    {
        _targets.Clear();

        // Player
        if (PlayerStats.Instance != null && !PlayerStats.Instance.IsDead)
        {
            var player = PlayerStats.Instance.transform;
            _targets.Add(new TargetData
            {
                position = player.position,
                hp = PlayerStats.Instance.CurrentHealth,
                targetType = 1
            });
        }

        // Aktif kuleler
        if (GridSystem.Instance != null)
        {
            var towers = GridSystem.Instance.GetAllTowers();
            for (int i = 0; i < towers.Count; i++)
            {
                var tower = towers[i];
                if (tower != null && !tower.IsPassive)
                {
                    _targets.Add(new TargetData
                    {
                        position = tower.transform.position,
                        hp = 1f, // Aktif
                        targetType = 2
                    });
                }
            }
        }

        // Ritual NPC
        if (RitualNPC.ActiveInstance != null)
        {
            _targets.Add(new TargetData
            {
                position = RitualNPC.ActiveInstance.transform.position,
                hp = 1f,
                targetType = 3
            });
        }

        _targetsDirty = true;
    }

    // ===================================================================
    // UPDATE DONGUSU
    // ===================================================================

    private void Update()
    {
        // Slow suresi dolanlari tam hiza dondur — _activeCount kontrolunden ONCE
        EnemySlowSystem.Tick();
        EnemyDotSystem.Tick();

        if (_activeCount <= 0) return;

        _frameCounter++;

        // Render her zaman guncellenir (compute shader olmadan da calisir)
        UpdateRenderData();

        // Compute shader yoksa sadece render yap, hareket/AI yok
        if (_computeShader == null) return;

        // CPU → GPU: degisen komut slot'larini yaz.
        // Not: ApplyCommands kernel'i dispatch sirasinda bu slot'lari _EnemyBuffer'a
        // isleyecek; pozisyon vs. tam-struct SetData yapilmaz → stale teleport yok.
        if (_commandDirtyIndices.Count > 0)
        {
            foreach (int idx in _commandDirtyIndices)
            {
                _commandBuffer.SetData(_commandsCPU, idx, idx, 1);
            }
        }

        // Hedefleri guncelle
        UpdateTargets();

        // Obstacle buffer guncelle (sadece degistiginde)
        if (_obstaclesDirty)
        {
            if (_obstacles.Count > 0)
            {
                // Buffer buyuklugu yetersizse yeniden olustur
                if (_obstacles.Count > _obstacleBuffer.count)
                {
                    _obstacleBuffer.Release();
                    _obstacleBuffer = new ComputeBuffer(_obstacles.Count, System.Runtime.InteropServices.Marshal.SizeOf(typeof(ObstacleData)));
                    _computeShader.SetBuffer(_kernelObstacleAvoidance, "_ObstacleBuffer", _obstacleBuffer);
                    _computeShader.SetBuffer(_kernelHardObstacleConstraint, "_ObstacleBuffer", _obstacleBuffer);
                }
                _obstacleBuffer.SetData(_obstacles);
            }
            _obstaclesDirty = false;
        }

        // Target buffer guncelle
        if (_targetsDirty)
        {
            if (_targets.Count > 0)
            {
                if (_targets.Count > _targetBuffer.count)
                {
                    _targetBuffer.Release();
                    _targetBuffer = new ComputeBuffer(_targets.Count, System.Runtime.InteropServices.Marshal.SizeOf(typeof(TargetData)));
                    _computeShader.SetBuffer(_kernelTargetAndMove, "_TargetBuffer", _targetBuffer);
                }
                _targetBuffer.SetData(_targets);
            }
            _targetsDirty = false;
        }

        // Uniforms — _bufferHighWaterMark kullan (sparse index destegi)
        // _activeCount yerine _bufferHighWaterMark: despawn sonrasi yuksek index'teki
        // dusmanlar da compute shader tarafindan islenir
        _computeShader.SetInt(EnemyCountID, _bufferHighWaterMark);
        _computeShader.SetInt(ObstacleCountID, _obstacles.Count);
        _computeShader.SetInt(TargetCountID, _targets.Count);
        _computeShader.SetFloat(DeltaTimeID, Time.deltaTime);
        _computeShader.SetFloat(TimeID, Time.time);

        int threadGroups = Mathf.CeilToInt((float)_bufferHighWaterMark / THREAD_GROUP_SIZE);
        if (threadGroups <= 0) threadGroups = 1;

        // Cell offset buffer'i sifirla
        uint2Zero(_cellOffsetBuffer);

        // --- COMPUTE DISPATCH ---

        // Kernel: ApplyCommands — CPU'dan gelen komutlari _EnemyBuffer'a isle
        // ve komut slot'larini sifirla. GridHash'ten ONCE calismali ki hareket
        // kernel'leri guncel knockback/HP/state ile hesaplasin.
        _computeShader.Dispatch(_kernelApplyCommands, threadGroups, 1, 1);

        // Dispatch sonrasi CPU mirror'i bos komuta resetle (GPU tarafi sifirlandi)
        if (_commandDirtyIndices.Count > 0)
        {
            foreach (int idx in _commandDirtyIndices)
            {
                _commandsCPU[idx] = EmptyCommand;
            }
            _commandDirtyIndices.Clear();
        }

        // Kernel 0: GridHash
        _computeShader.Dispatch(_kernelGridHash, threadGroups, 1, 1);

        // Kernel 1: BitonicSort
        DispatchBitonicSort(threadGroups);

        // Kernel 2: BuildCellOffsets
        _computeShader.Dispatch(_kernelBuildCellOffsets, threadGroups, 1, 1);

        // Kernel 3: Separation (Boids)
        _computeShader.Dispatch(_kernelSeparation, threadGroups, 1, 1);

        // Kernel 4: ObstacleAvoidance
        if (_obstacles.Count > 0)
        {
            _computeShader.Dispatch(_kernelObstacleAvoidance, threadGroups, 1, 1);
        }

        // Kernel 5: TargetAndMove
        _computeShader.Dispatch(_kernelTargetAndMove, threadGroups, 1, 1);

        // Kernel 6: HardObstacleConstraint — yalnız sert sphere varsa ek dispatch
        if (_hardObstacleCount > 0)
            _computeShader.Dispatch(_kernelHardObstacleConstraint, threadGroups, 1, 1);

        // --- GPU → CPU READBACK ---
        if (_frameCounter % _readbackInterval == 0 && !_readbackPending)
        {
            RequestReadback();
        }

        // Render zaten Update basinda guncellendi
    }

    private void DispatchBitonicSort(int threadGroups)
    {
        // Bitonic merge sort — O(n * log^2(n))
        // P3 fix: _maxEnemies yerine _activeCount kullan (50 dusman = 15 dispatch, 8192 = 91)
        uint n = (uint)Mathf.Max(_activeCount, 2);
        // En yakin 2'nin kuvvetine yuvarla
        uint powerOfTwo = 1;
        while (powerOfTwo < n) powerOfTwo <<= 1;

        for (uint k = 2; k <= powerOfTwo; k <<= 1)
        {
            for (uint j = k >> 1; j > 0; j >>= 1)
            {
                _computeShader.SetInt(SortStageJID, (int)j);
                _computeShader.SetInt(SortStageKID, (int)k);
                _computeShader.Dispatch(_kernelBitonicSort, threadGroups, 1, 1);
            }
        }
    }

    private void uint2Zero(ComputeBuffer buffer)
    {
        buffer.SetData(_zeroCellOffsets);
    }

    private void RequestReadback()
    {
        _readbackPending = true;
        _readbackRequestFrame = Time.frameCount;
        AsyncGPUReadback.Request(_enemyBuffer, OnReadbackComplete);
    }

    // Olum islemini readback iterasyonu disinda yapmak icin gecici liste
    private List<EnemyProxy> _pendingDeaths = new List<EnemyProxy>(32);

    // Contagion aggro — GC baskisi olmadan 2 dalga yayilim
    private List<EnemyProxy> _newlyAggroed = new List<EnemyProxy>(32);
    private List<EnemyProxy> _contagionWave1 = new List<EnemyProxy>(64);
    private List<EnemyProxy> _contagionQueryBuf = new List<EnemyProxy>(64);

    private void OnReadbackComplete(AsyncGPUReadbackRequest request)
    {
        _readbackPending = false;
        if (request.hasError) return;
        // Async callback: buffer destroy edildikten sonra gelebilir
        if (_enemyBuffer == null || _enemyDataCPU == null) return;

        var data = request.GetData<EnemyGPUData>();
        _pendingDeaths.Clear();

        // P2 fix: _activeIndices ile sadece aktif slot'lari iterate et
        for (int a = 0; a < _activeIndices.Count; a++)
        {
            int i = _activeIndices[a];
            var proxy = _proxies[i];
            if (proxy == null) continue;

            // RACE CONDITION FIX: Readback istendikten SONRA spawn edilen dusmanlari atla.
            // Bu readback eski frame'in verisini icerir — yeni dusmanin slot'unda stale/sifir veri olur.
            // Stale state=0 → yanlis olum tetikler, position=0,0,0 → loot 0,0'a duser.
            if (proxy.spawnFrame >= _readbackRequestFrame) continue;

            var gpuData = data[i];

            // Pozisyon guncelle (proxy VE _enemyDataCPU senkronize)
            proxy.position = gpuData.position;
            proxy.currentHP = gpuData.currentHP;
            proxy.state = gpuData.state;

            // CPU dizisini de guncelle (render ve diger sistemler icin)
            _enemyDataCPU[i].position = gpuData.position;
            _enemyDataCPU[i].currentHP = gpuData.currentHP;
            _enemyDataCPU[i].state = gpuData.state;
            _enemyDataCPU[i].velocity = gpuData.velocity;

            // isAggroed sync + yeni aggro tespiti (contagion icin)
            bool wasAggroed = proxy.isAggroed;
            proxy.isAggroed = gpuData.isAggroed == 1u;
            if (!wasAggroed && proxy.isAggroed)
                _newlyAggroed.Add(proxy);

            // Saldiri dispatch ve ranged→melee gecis
            if (gpuData.state != 0)
                ProcessEnemyCombat(proxy, gpuData, i);

            // Olum kontrolu (GPU tarafinda HP <= 0)
            // Olumu hemen isleme — iterasyonu bozar (DespawnEnemy _activeIndices'i degistirir)
            if (gpuData.state == 0 && !proxy.isDead)
            {
                proxy.isDead = true;
                _pendingDeaths.Add(proxy);
            }
        }

        // Olum islemlerini iterasyon disinda yap (_activeIndices'i guvenle degistir)
        for (int d = 0; d < _pendingDeaths.Count; d++)
        {
            _pendingDeaths[d].onDeath?.Invoke(_pendingDeaths[d]);
        }

        // Contagion aggro — 2 dalga yayilim
        if (_newlyAggroed.Count > 0)
        {
            // Dalga 1: yeni aggrolan dusmanlarin cevresini uyar
            for (int n = 0; n < _newlyAggroed.Count; n++)
            {
                var src = _newlyAggroed[n];
                GetEnemiesInRadius(src.position, src.data.aggroContagionRadius, _contagionQueryBuf);
                for (int q = 0; q < _contagionQueryBuf.Count; q++)
                {
                    var nb = _contagionQueryBuf[q];
                    if (!nb.isAggroed && !nb.isDead)
                    {
                        ForceAggro(nb.gpuIndex);
                        nb.isAggroed = true;
                        _contagionWave1.Add(nb);
                    }
                }
            }

            // Dalga 2: dalga 1'in cevresini uyar
            for (int n = 0; n < _contagionWave1.Count; n++)
            {
                var src = _contagionWave1[n];
                GetEnemiesInRadius(src.position, src.data.aggroContagionRadius, _contagionQueryBuf);
                for (int q = 0; q < _contagionQueryBuf.Count; q++)
                {
                    var nb = _contagionQueryBuf[q];
                    if (!nb.isAggroed && !nb.isDead)
                    {
                        ForceAggro(nb.gpuIndex);
                        nb.isAggroed = true;
                    }
                }
            }

            _newlyAggroed.Clear();
            _contagionWave1.Clear();
        }
    }

    private void UpdateRenderData()
    {
        if (_renderer == null) return;

        var renderArr = _renderer.GetRenderDataArray();
        if (renderArr == null) return;
        int count = 0;
        float dt = Time.deltaTime;

        // P2 fix: _activeIndices ile sadece aktif slot'lari iterate et
        for (int a = 0; a < _activeIndices.Count; a++)
        {
            int i = _activeIndices[a];
            var proxy = _proxies[i];
            if (proxy == null || proxy.isDead) continue;

            // --- Animasyon durumunu GPU state'e esitle (Walk / Attack) ---
            SyncProxyAnimation(proxy);

            // --- Animasyon Tick ---
            TickProxyAnimation(proxy, dt);

            // --- Frame slice hesapla (per-frame Texture2DArray) ---
            // Her frame ayri bir slice. baseSlice + frame offset = dogru slice.
            uint frameSlice = proxy.GetCurrentFrameSlice();

            // Scale: sprite boyutuna gore
            Sprite sprite = proxy.GetCurrentSprite();
            float scale = 2f;
            if (sprite != null)
            {
                float spriteWorldHeight = sprite.rect.height / sprite.pixelsPerUnit;
                scale = spriteWorldHeight;
            }
            scale *= proxy.data.visualScale;

            // --- Render Data ---
            renderArr[count].position = proxy.position;
            renderArr[count].scale = scale;
            renderArr[count].textureSlice = frameSlice;
            renderArr[count].flipX = proxy.flipX ? 1u : 0u;
            renderArr[count].color = new Vector4(1f, 1f, 1f, 1f);

            // Hasar flash efekti
            if (_enemyDataCPU[i].currentHP < _enemyDataCPU[i].maxHP * 0.3f)
            {
                renderArr[count].color = new Vector4(1f, 0.3f, 0.3f, 1f);
            }

            count++;
        }

        _renderer.SetActiveCount(count);
    }

    // Kamera transform cache (yon hesaplamasi icin)
    private static Transform _cachedCamTransform;
    private static int _camCacheFrame = -1;

    /// <summary>
    /// Proxy'nin animasyon frame'ini ilerlet + hareket yonune gore direction guncelle.
    /// SpriteAnimationManager LOD mantigi basitlestirilmis hali.
    /// </summary>
    private void TickProxyAnimation(EnemyProxy proxy, float dt)
    {
        if (!proxy.isPlaying || proxy.animData == null) return;
        if (proxy.currentClipIndex < 0 || proxy.currentClipIndex >= proxy.animData.clips.Length) return;

        ref SpriteAnimClip clip = ref proxy.animData.clips[proxy.currentClipIndex];
        if (clip.frames == null || clip.frames.Length == 0) return;

        int fpd = clip.FramesPerDirection;
        if (fpd <= 0) return;

        float interval = clip.frameRate > 0f ? 1f / clip.frameRate : float.MaxValue;
        proxy.frameTimer += dt;

        if (proxy.frameTimer >= interval)
        {
            proxy.frameTimer -= interval;
            proxy.currentFrameIndex++;

            if (proxy.currentFrameIndex >= fpd)
            {
                proxy.currentFrameIndex = clip.loop ? 0 : fpd - 1;
                if (!clip.loop) proxy.isPlaying = false;
            }
        }

        // --- YON + FLIPX GUNCELLEME (velocity bazli, kamera-relative) ---
        Vector3 velocity = _enemyDataCPU[proxy.gpuIndex].velocity;
        velocity.y = 0f;

        if (velocity.sqrMagnitude > 0.01f)
        {
            // Kamera transform'unu frame basina 1 kez cache'le
            if (_camCacheFrame != Time.frameCount)
            {
                _camCacheFrame = Time.frameCount;
                _cachedCamTransform = Camera.main?.transform;
            }

            if (_cachedCamTransform != null)
            {
                Vector3 velNorm = velocity.normalized;
                float rightDot = Vector3.Dot(velNorm, _cachedCamTransform.right);

                if (clip.directionCount >= 4)
                {
                    // 4+ yon: tum yonler ayri frame, flip yok
                    proxy.currentDirection = ComputeDirectionIndex(
                        velNorm, _cachedCamTransform, clip.directionCount);
                }
                else if (clip.directionCount == 2)
                {
                    // 2 yon (on/arka): direction on/arkaya gore, flipX sol/saga gore
                    proxy.currentDirection = ComputeDirectionIndex(
                        velNorm, _cachedCamTransform, 2);
                    proxy.flipX = proxy.data.flipXInvert ? rightDot > 0f : rightDot < 0f;
                }
                else
                {
                    // 1 yon (tek sprite): sadece flipX
                    proxy.flipX = proxy.data.flipXInvert ? rightDot > 0f : rightDot < 0f;
                }
            }
        }
    }

    /// <summary>
    /// Dunya uzayi hareket vektorunu kamera-relative yon indeksine cevir.
    /// SpriteAnimationEntity.SetMovementDirection() mantigi — MonoBehaviour yok.
    /// 2 yon: 0=On, 1=Arka (flipX proxy'de yok, billboard shader handle eder)
    /// 3 yon: 0=On, 1=Yan, 2=Arka
    /// 4 yon: 0=Asagi, 1=Sag, 2=Yukari, 3=Sol
    /// 8 yon: 0-7 saat yonu (asagidan baslayarak)
    /// </summary>
    private static int ComputeDirectionIndex(Vector3 worldDir, Transform camTransform, int dirCount)
    {
        Vector3 camFwd = camTransform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude < 0.001f) return 0;
        camFwd.Normalize();

        Vector3 camRight = camTransform.right;
        camRight.y = 0f;
        camRight.Normalize();

        float fwdDot = Vector3.Dot(worldDir, camFwd);
        float rightDot = Vector3.Dot(worldDir, camRight);

        switch (dirCount)
        {
            case 2:
                return (fwdDot >= 0f) ? 1 : 0;

            case 3:
                if (Mathf.Abs(rightDot) > Mathf.Abs(fwdDot))
                    return 1; // Yan
                return (fwdDot >= 0f) ? 2 : 0; // Arka : On

            case 4:
            {
                float angle = Mathf.Atan2(rightDot, -fwdDot) * Mathf.Rad2Deg;
                if (angle < 0f) angle += 360f;
                return Mathf.RoundToInt(angle / 90f) % 4;
            }

            case 8:
            {
                float angle = Mathf.Atan2(rightDot, -fwdDot) * Mathf.Rad2Deg;
                if (angle < 0f) angle += 360f;
                return Mathf.RoundToInt(angle / 45f) % 8;
            }

            default:
                return 0;
        }
    }

    // ===================================================================
    // SPATIAL GRID ENTEGRASYONU (Tower targeting icin)
    // ===================================================================

    /// <summary>
    /// Belirtilen pozisyona en yakin aktif dusman proxy'sini dondur.
    /// Tower targeting icin kullanilir.
    /// </summary>
    public EnemyProxy GetNearestEnemy(Vector3 position, float range)
    {
        float bestDistSqr = float.MaxValue;
        EnemyProxy best = null;

        // XZ duzleminde mesafe hesapla (hitbox Y=0)
        float posX = position.x;
        float posZ = position.z;

        for (int a = 0; a < _activeIndices.Count; a++)
        {
            var proxy = _proxies[_activeIndices[a]];
            if (proxy == null || proxy.isDead) continue;

            float dx = proxy.position.x - posX;
            float dz = proxy.position.z - posZ;
            float distSqr = dx * dx + dz * dz;

            float effectiveRange = range + proxy.hitRadius;
            if (distSqr < effectiveRange * effectiveRange && distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                best = proxy;
            }
        }

        return best;
    }

    /// <summary>
    /// Belirtilen yaricap icindeki tum aktif dusman proxy'lerini dondur.
    /// Her dusmanin hitRadius'u efektif yaricapa eklenir.
    /// Mesafe XZ duzleminde hesaplanir (hitbox Y=0).
    /// </summary>
    public void GetEnemiesInRadius(Vector3 center, float radius, List<EnemyProxy> results)
    {
        results.Clear();

        float cx = center.x;
        float cz = center.z;

        for (int a = 0; a < _activeIndices.Count; a++)
        {
            var proxy = _proxies[_activeIndices[a]];
            if (proxy == null || proxy.isDead) continue;

            float dx = proxy.position.x - cx;
            float dz = proxy.position.z - cz;
            float distSqr = dx * dx + dz * dz;

            float effectiveRadius = radius + proxy.hitRadius;
            if (distSqr <= effectiveRadius * effectiveRadius)
            {
                results.Add(proxy);
            }
        }
    }

    // ===================================================================
    // TEMIZLIK
    // ===================================================================

    private void OnDestroy()
    {
        EnemySlowSystem.Clear();
        EnemyDotSystem.Clear();

        _enemyBuffer?.Release();
        _enemyBuffer = null;
        _gridCellBuffer?.Release();
        _gridCellBuffer = null;
        _cellOffsetBuffer?.Release();
        _cellOffsetBuffer = null;
        _obstacleBuffer?.Release();
        _obstacleBuffer = null;
        _targetBuffer?.Release();
        _targetBuffer = null;
        _commandBuffer?.Release();
        _commandBuffer = null;

        _enemyDataCPU = null;
        _commandsCPU = null;

        if (Instance == this) Instance = null;
    }
}
