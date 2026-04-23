using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// GPU Instanced Rendering — DrawMeshInstancedIndirect ile tum dusmanlari tek draw call'da cizer.
/// EnemyGPUManager tarafindan yonetilir. Bagimsiz olarak da test edilebilir.
/// [ExecuteAlways]: Edit modunda da buffer'i bagli tutar, D3D12 unbound resource hatasini onler.
///
/// SpriteAtlas KALDIRILDI — custom animation sistemiyle uyumlu UV rect tabanli rendering.
/// Texture2DArray: her slice bir dusman tipinin sprite sheet texture'i.
/// </summary>
[ExecuteAlways]
public class EnemyGPURenderer : MonoBehaviour
{
    [Header("Render Ayarlari")]
    [SerializeField] private Material _instancedMaterial;
    [SerializeField] private ShadowCastingMode _shadowCasting = ShadowCastingMode.Off;
    [SerializeField] private bool _receiveShadows = false;

    private Material _runtimeMaterial;
    private MaterialPropertyBlock _drawProperties;
    private int _runtimeMaterialSourceId;

    [Header("Kapasite")]
    [Tooltip("EnemyGPUManager ile ayni deger olmali")]
    [SerializeField] private int _maxEnemies = 8192;

    // GPU Buffers
    private ComputeBuffer _renderBuffer;
    private ComputeBuffer _argsBuffer;
    private ComputeBuffer _fallbackRenderBuffer;
    private uint[] _args = new uint[5];

    // Quad mesh (billboard)
    private Mesh _quadMesh;

    // CPU tarafinda render verisi
    private RenderData[] _renderDataCPU;
    private int _activeCount;
    private bool _bufferDirty;

    // Texture2DArray (her slice = bir dusman tipinin sprite sheet'i)
    private Texture2DArray _spriteArray;
    private bool _useTextureArray;
    private bool _loggedMissingRenderBuffer;

    // Shader property ID'leri
    private static readonly int RenderBufferID = Shader.PropertyToID("_RenderBuffer");
    private static readonly int CameraRightID = Shader.PropertyToID("_CameraRight");
    private static readonly int CameraUpID = Shader.PropertyToID("_CameraUp");
    private static readonly int SpriteArrayID = Shader.PropertyToID("_SpriteArray");
    private static readonly int UseTextureArrayID = Shader.PropertyToID("_UseTextureArray");

    // Bounds (frustum culling icin)
    private Bounds _renderBounds = new Bounds(Vector3.zero, Vector3.one * 500f);

    /// <summary>
    /// GPU render verisi struct'i — shader'daki RenderData ile eslesmeli.
    /// Per-frame Texture2DArray: her slice = tek bir sprite frame, UV rect yok.
    /// </summary>
    public struct RenderData
    {
        public Vector3 position;   // 12 bytes
        public float scale;        // 4 bytes
        public uint textureSlice;  // 4 bytes (Texture2DArray slice = frame index)
        public uint flipX;         // 4 bytes (0=normal, 1=yatay cevir)
        public uint _pad1;         // 4 bytes
        public uint _pad2;         // 4 bytes
        public Vector4 color;      // 16 bytes
        // Total: 48 bytes (16-byte aligned)
    }

    public int MaxEnemies => _maxEnemies;
    public int ActiveCount => _activeCount;

    private Material ActiveMaterial => _runtimeMaterial != null ? _runtimeMaterial : _instancedMaterial;

    private void OnEnable()
    {
        EnsureMaterialInstance();
        EnsureDrawProperties();

        if (_quadMesh == null) CreateQuadMesh();

        if (_renderBuffer == null || _argsBuffer == null || _renderDataCPU == null)
        {
            InitializeBuffers();
            BindBuffersToMaterial();
        }
        else
        {
            BindBuffersToMaterial();
        }
    }

    private void OnDisable()
    {
        // Edit modunda component disable olursa buffer'lari temizle (memory leak onleme)
        if (!Application.isPlaying)
        {
            _renderBuffer?.Release();
            _renderBuffer = null;
            _argsBuffer?.Release();
            _argsBuffer = null;
            BindBuffersToMaterial();
            if (_quadMesh != null) DestroyImmediate(_quadMesh);
            _quadMesh = null;
        }

        CleanupMaterialInstance();
    }

    // S5 fix: OnValidate'te ComputeBuffer olusturma — sadece Edit modunda ve guvenli sekilde
#if UNITY_EDITOR
    private void OnValidate()
    {
        // Material null check - edit ve play mode'da calisir
        if (_instancedMaterial == null)
        {
            Debug.LogError("EnemyGPURenderer requires an instanced material!", this);
            return;
        }

        // OnValidate serialization thread'inden cagrilabilir,
        // ComputeBuffer olusturma sadece main thread'de guvenli
        if (!UnityEditor.EditorApplication.isPlaying)
        {
            // Delayedcall ile main thread'e tasima
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                EnsureMaterialInstance();
                EnsureDrawProperties();
                if (_renderBuffer == null || _argsBuffer == null || _renderDataCPU == null)
                {
                    if (_quadMesh == null) CreateQuadMesh();
                    InitializeBuffers();
                    BindBuffersToMaterial();
                }
                else
                {
                    BindBuffersToMaterial();
                }
            };
        }
    }
#endif

    /// <summary>
    /// Unity'nin internal material cloning davranisina karsi runtime material instance'i zorla.
    /// </summary>
    private void EnsureMaterialInstance()
    {
        if (_instancedMaterial == null)
        {
            CleanupMaterialInstance();
            return;
        }

        int sourceId = _instancedMaterial.GetInstanceID();
        if (_runtimeMaterial != null && _runtimeMaterialSourceId == sourceId) return;

        CleanupMaterialInstance();

        _runtimeMaterial = new Material(_instancedMaterial);
        _runtimeMaterial.name = $"{_instancedMaterial.name} (Instance)";
        _runtimeMaterial.hideFlags = HideFlags.HideAndDontSave;
        _runtimeMaterialSourceId = sourceId;

        BindBuffersToMaterial();
    }

    /// <summary>
    /// Draw call property block'unu hazir tut.
    /// </summary>
    private void EnsureDrawProperties()
    {
        if (_drawProperties == null)
        {
            _drawProperties = new MaterialPropertyBlock();
        }
    }

    /// <summary>
    /// Runtime'da olusturulan material instance'ini temizle ve source material'e don.
    /// </summary>
    private void CleanupMaterialInstance()
    {
        if (_runtimeMaterial == null) return;

        if (Application.isPlaying)
            Destroy(_runtimeMaterial);
        else
            DestroyImmediate(_runtimeMaterial);

        _runtimeMaterial = null;
        _runtimeMaterialSourceId = 0;
    }

    /// <summary>
    /// Billboard quad mesh olustur (4 vertex, 2 triangle).
    /// </summary>
    private void CreateQuadMesh()
    {
        _quadMesh = new Mesh();
        _quadMesh.name = "EnemyBillboardQuad";

        _quadMesh.vertices = new Vector3[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f)
        };

        _quadMesh.uv = new Vector2[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f)
        };

        _quadMesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
        _quadMesh.bounds = new Bounds(Vector3.zero, Vector3.one);
    }

    /// <summary>
    /// ComputeBuffer'lari olustur.
    /// </summary>
    private void InitializeBuffers()
    {
        // Prevent double-initialization
        if (_renderBuffer != null && _argsBuffer != null && _renderDataCPU != null)
        {
            return;
        }

        _renderBuffer?.Release();
        _renderBuffer = null;
        _argsBuffer?.Release();
        _argsBuffer = null;

        // RenderData buffer
        int stride = System.Runtime.InteropServices.Marshal.SizeOf(typeof(RenderData));
        _renderBuffer = new ComputeBuffer(_maxEnemies, stride);

        // CPU tarafinda veri dizisi
        _renderDataCPU = new RenderData[_maxEnemies];

        // IndirectArgs buffer: [vertexCount, instanceCount, startVertex, startInstance, 0]
        _argsBuffer = new ComputeBuffer(1, _args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);
        _args[0] = _quadMesh.GetIndexCount(0);
        _args[1] = 0; // Aktif instance sayisi — her frame guncellenir
        _args[2] = _quadMesh.GetIndexStart(0);
        _args[3] = _quadMesh.GetBaseVertex(0);
        _args[4] = 0;
        _argsBuffer.SetData(_args);

        BindBuffersToMaterial();
    }

    /// <summary>
    /// Shader'in SRV'siz kalmamasi icin fallback buffer olustur.
    /// </summary>
    private ComputeBuffer GetBufferForBinding()
    {
        if (_renderBuffer != null)
        {
            return _renderBuffer;
        }

        if (_fallbackRenderBuffer == null)
        {
            int stride = System.Runtime.InteropServices.Marshal.SizeOf(typeof(RenderData));
            _fallbackRenderBuffer = new ComputeBuffer(1, stride);
            _fallbackRenderBuffer.SetData(new RenderData[1]);
        }

        return _fallbackRenderBuffer;
    }

    /// <summary>
    /// Tek bir material instance'ina gerekli texture/buffer baglarini uygula.
    /// </summary>
    private void ApplyMaterialBindings(Material material, ComputeBuffer bufferToBind)
    {
        if (material == null) return;

        if (bufferToBind != null)
        {
            material.SetBuffer(RenderBufferID, bufferToBind);
        }

        if (_spriteArray != null)
        {
            material.SetTexture(SpriteArrayID, _spriteArray);
            material.SetFloat(UseTextureArrayID, 1f);
        }
        else
        {
            material.SetFloat(UseTextureArrayID, 0f);
        }
    }

    /// <summary>
    /// Buffer'lari material'e bagla.
    /// </summary>
    private void BindBuffersToMaterial()
    {
        ComputeBuffer bufferToBind = GetBufferForBinding();
        if (_instancedMaterial == null && _runtimeMaterial == null) return;

        EnsureDrawProperties();
        _drawProperties.Clear();

        ApplyMaterialBindings(_instancedMaterial, bufferToBind);

        if (_runtimeMaterial != null && _runtimeMaterial != _instancedMaterial)
        {
            ApplyMaterialBindings(_runtimeMaterial, bufferToBind);
        }

        if (bufferToBind != null)
        {
            _drawProperties.SetBuffer(RenderBufferID, bufferToBind);
        }

        if (_spriteArray != null)
        {
            _drawProperties.SetTexture(SpriteArrayID, _spriteArray);
            _drawProperties.SetFloat(UseTextureArrayID, 1f);
        }
        else
        {
            _drawProperties.SetFloat(UseTextureArrayID, 0f);
        }
    }

    /// <summary>
    /// Texture2DArray'i set et. EnemyGPUManager baslangicta olusturup buraya verir.
    /// </summary>
    public void SetSpriteArray(Texture2DArray array)
    {
        _spriteArray = array;
        _useTextureArray = array != null;
        BindBuffersToMaterial();
    }

    /// <summary>
    /// CPU'dan render verisini guncelle.
    /// EnemyGPUManager tarafindan her frame cagirilir.
    /// </summary>
    public void UpdateRenderData(RenderData[] data, int count)
    {
        _activeCount = Mathf.Min(count, _maxEnemies);
        if (_activeCount > 0)
        {
            System.Array.Copy(data, _renderDataCPU, _activeCount);
        }
        _bufferDirty = true;
    }

    /// <summary>
    /// Tek bir dusmanin render verisini guncelle (index bazli).
    /// </summary>
    public void SetRenderData(int index, RenderData data)
    {
        if (index >= 0 && index < _maxEnemies)
        {
            _renderDataCPU[index] = data;
            _bufferDirty = true;
        }
    }

    /// <summary>
    /// Aktif dusman sayisini ayarla.
    /// </summary>
    public void SetActiveCount(int count)
    {
        if (count > 0 && _activeCount == 0)
            Debug.Log($"[EnemyGPURenderer] Ilk render: {count} dusman, Material: {(_instancedMaterial != null ? _instancedMaterial.name : "NULL")}, TexArray: {(_spriteArray != null ? "OK" : "NULL")}");
        _activeCount = Mathf.Min(count, _maxEnemies);
        _bufferDirty = true;
    }

    /// <summary>
    /// CPU render data dizisine dogrudan erisim (kopyalama overhead'i yok).
    /// </summary>
    public RenderData[] GetRenderDataArray()
    {
        // Henuz initialize olmamissa hemen olustur
        if (_renderDataCPU == null)
        {
            if (_quadMesh == null) CreateQuadMesh();
            InitializeBuffers();
        }
        return _renderDataCPU;
    }

    private void LateUpdate()
    {
        EnsureMaterialInstance();
        EnsureDrawProperties();

        Material drawMaterial = ActiveMaterial;
        if (drawMaterial == null) return;

        if (_quadMesh == null) CreateQuadMesh();

        if (_renderBuffer == null || _argsBuffer == null || _renderDataCPU == null)
        {
            InitializeBuffers();
            BindBuffersToMaterial();
        }

        if (_renderBuffer == null)
        {
            if (!_loggedMissingRenderBuffer)
            {
                Debug.LogError("RenderBuffer is NULL at draw time!", this);
                _loggedMissingRenderBuffer = true;
            }
        }
        else
        {
            _loggedMissingRenderBuffer = false;
        }

        ComputeBuffer bufferToBind = GetBufferForBinding();

        // ALWAYS bind buffer first
        if (bufferToBind != null)
        {
            ApplyMaterialBindings(_instancedMaterial, bufferToBind);
            if (_runtimeMaterial != null && _runtimeMaterial != _instancedMaterial)
            {
                ApplyMaterialBindings(_runtimeMaterial, bufferToBind);
            }
            _drawProperties.SetBuffer(RenderBufferID, bufferToBind);
        }

        if (_bufferDirty && _argsBuffer != null)
        {
            if (_activeCount > 0 && _renderBuffer != null)
            {
                _renderBuffer.SetData(_renderDataCPU, 0, 0, _activeCount);
            }

            _args[1] = (uint)Mathf.Max(_activeCount, 0);
            _argsBuffer.SetData(_args);
            _bufferDirty = false;
        }

        if (_activeCount <= 0) return;
        if (_renderBuffer == null || _argsBuffer == null) return;

        // Buffer'i GPU'ya yukle
        // Camera vektorlerini shader'a gonder (billboard icin)
        Camera cam = Camera.main;
#if UNITY_EDITOR
        if (cam == null && !Application.isPlaying && UnityEditor.SceneView.lastActiveSceneView != null)
        {
            cam = UnityEditor.SceneView.lastActiveSceneView.camera;
        }
#endif
        if (cam == null)
        {
            cam = Camera.current;
        }

        if (cam != null)
        {
            drawMaterial.SetVector(CameraRightID, cam.transform.right);
            drawMaterial.SetVector(CameraUpID, cam.transform.up);
            _drawProperties.SetVector(CameraRightID, cam.transform.right);
            _drawProperties.SetVector(CameraUpID, cam.transform.up);
        }

        // Bounds'u kameranin etrafinda tut (frustum culling bypass)
        if (cam != null)
        {
            _renderBounds.center = cam.transform.position;
        }

        // TEK DRAW CALL — 5000 dusman = 1 draw call
        Graphics.DrawMeshInstancedIndirect(
            _quadMesh,
            0,
            drawMaterial,
            _renderBounds,
            _argsBuffer,
            0,
            _drawProperties,
            _shadowCasting,
            _receiveShadows
        );
    }

    private void OnDestroy()
    {
        _renderBuffer?.Release();
        _argsBuffer?.Release();
        _fallbackRenderBuffer?.Release();
        CleanupMaterialInstance();

        if (_quadMesh != null)
        {
            if (Application.isPlaying)
                Destroy(_quadMesh);
            else
                DestroyImmediate(_quadMesh);
        }
    }
}
