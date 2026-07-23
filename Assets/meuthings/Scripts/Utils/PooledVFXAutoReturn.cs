using UnityEngine;

/// <summary>
/// Havuzdan çıkan kısa ömürlü VFX'i süresi dolunca havuza geri verir.
///
/// Neden objenin ÜZERİNDE: SimpleObjectPool.SpawnFromPool iade planlamaz ve
/// spawn eden component (ör. TowerChainLightningAttack) kimlik dönüşümünde
/// Destroy edilebilir — onun coroutine'ine bağlanan iade kaybolurdu.
///
/// Havuz anahtarı prefab.name olduğu için obje adı DEĞİŞTİRİLMEMELİ.
/// </summary>
[DisallowMultipleComponent]
public class PooledVFXAutoReturn : MonoBehaviour
{
    [Tooltip("Spawn'dan kaç saniye sonra havuza dönsün.")]
    [SerializeField] private float _lifetime = 0.35f;

    private float _returnAt;

    private void OnEnable()
    {
        // Havuzdan her cikista sifirlanir
        _returnAt = Time.time + _lifetime;
    }

    private void Update()
    {
        if (Time.time < _returnAt) return;

        if (SimpleObjectPool.Instance != null)
            SimpleObjectPool.Instance.ReturnToPool(gameObject);
        else
            gameObject.SetActive(false);   // havuz yoksa en azindan gizle
    }
}
