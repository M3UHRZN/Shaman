using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

/// <summary>
/// Ötüken Ana kubbesi (FUSION_DESIGN §8): kulenin etrafında yıkılabilir enerji kubbesi.
/// GPU düşmanı mevcut obstacle sistemiyle dışarıda tutar (collider TRIGGER — oyuncu içeri
/// girer, GPU düşman fizik collider kullanmaz). Dış temas kabuğundaki düşmanlar kubbenin
/// canını götürür ve hafif yanma alır; can bitince kubbe yıkılır (collider child inactive
/// → obstacle düşer), respawnDelay sonra tam HP ile geri gelir.
///
/// Tower'a YAZMAZ — kendi durumunu taşır. Registry YOK (Ak Ana'dan farklı: eşleşme yok).
/// Kule pasif/ölü iken kubbe görünmez ve etkisiz; HP durumu korunur (bedava reset yok).
/// </summary>
[RequireComponent(typeof(Tower))]
public sealed class OtukenDome : MonoBehaviour
{
    private Tower _tower;
    private TowerData _data;
    private OtukenDomeState _state;
    private float _nextTickTime;

    private GameObject _domeInstance;   // instantiate edilen prefab (görsel + collider child)
    private GameObject _prefabRef;      // hangi prefabtan kuruldu (data değişince yenile)

    private readonly List<EnemyProxy> _gpuProxyBuffer = new(64);

    public bool IsDomeUp => _state.IsUp;
    public float DomeHP => _state.CurrentHP;

    public void Configure(Tower tower, TowerData data)
    {
        _tower = tower;
        _data = data;
        EnsureDomeInstance();
        _state.Reset(_data != null ? _data.otukenDomeMaxHP : 0f);
        _nextTickTime = Time.time;
        ApplyDomeVisibility(_state.IsUp && IsTowerOperational());
    }

    private void OnDisable()
    {
        // Kimlik kaybı / pasiflik / destroy: kubbeyi kapat (collider child da düşer → obstacle kalkar)
        ApplyDomeVisibility(false);
    }

    private bool IsTowerOperational()
        => _tower != null && !_tower.IsDead && !_tower.IsPassive;

    private void Update()
    {
        if (_data == null || _data.otukenDomeMaxHP <= 0f) return;

        // Kule pasif/ölü → kubbe görünmez ve etkisiz. HP durumu KORUNUR.
        if (!IsTowerOperational())
        {
            ApplyDomeVisibility(false);
            return;
        }

        if (Time.time < _nextTickTime) return;
        _nextTickTime = Time.time + Mathf.Max(0.05f, _data.otukenDomeTickInterval);

        if (!_state.IsUp)
        {
            // Yıkık: respawn zamanı geldiyse kalk, yoksa gizli kal (kuşatma yok)
            if (!_state.Tick(Time.time))
            {
                ApplyDomeVisibility(false);
                return;
            }
            ApplyDomeVisibility(true);
        }
        else
        {
            ApplyDomeVisibility(true);
        }

        ApplySiege();
    }

    /// <summary>Dış temas kabuğundaki düşmanları say: kubbeye kuşatma hasarı + düşmana yanma.</summary>
    private void ApplySiege()
    {
        Vector3 center = transform.position;
        float inner = _data.otukenDomeRadius;
        float outer = _data.otukenDomeRadius + Mathf.Max(0f, _data.otukenDomeContactBand);

        int siegeCount = 0;

        // GPU düşmanlar
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, outer, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                EnemyProxy proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                float deltaX = proxy.position.x - center.x;
                float deltaZ = proxy.position.z - center.z;
                if (!OtukenDomeGeometry.IsInContactShellXZ(deltaX, deltaZ, inner, outer))
                    continue;
                siegeCount++;
                if (_data.otukenDomeBurnDps > 0f && _data.otukenDomeBurnDuration > 0f)
                    EnemyDotSystem.ApplyDot(proxy, DotChannel.Burn,
                        _data.otukenDomeBurnDps, _data.otukenDomeBurnDuration);
            }
        }

        // CPU düşmanlar (pratikte spawner GPU-only — Faz 6 sınırı; tamlık için)
        if (SpatialGrid.Instance != null)
        {
            List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, outer);
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead) continue;
                Vector3 position = enemy.transform.position;
                float deltaX = position.x - center.x;
                float deltaZ = position.z - center.z;
                if (!OtukenDomeGeometry.IsInContactShellXZ(deltaX, deltaZ, inner, outer))
                    continue;
                siegeCount++;
                enemy.TakeDamage(_data.otukenDomeBurnDps * _data.otukenDomeTickInterval);
            }
        }

        if (siegeCount <= 0) return;

        float siege = siegeCount * _data.otukenDomeSiegeDamagePerEnemy;
        if (_state.TakeDamage(siege, Time.time, _data.otukenDomeRespawnDelay))
            ApplyDomeVisibility(false); // bu tick'te yıkıldı → collider düşer
    }

    private void EnsureDomeInstance()
    {
        GameObject desired = _data != null ? _data.otukenDomePrefab : null;
        if (_domeInstance != null && _prefabRef == desired) return;

        if (_domeInstance != null)
        {
            if (Application.isPlaying) Destroy(_domeInstance);
            else DestroyImmediate(_domeInstance);
            _domeInstance = null;
        }

        _prefabRef = desired;
        if (desired == null) return;

        _domeInstance = Instantiate(desired, transform);
        _domeInstance.name = desired.name;
        _domeInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        // Prefab UNIT ölçekli (collider radius=1). Kökü yarıçapla ölçekle → obstacle yarıçapı =
        // 1 * localScale = otukenDomeRadius. Collider radius'una DOKUNMA (çift ölçekleme olmasın).
        _domeInstance.transform.localScale = Vector3.one * _data.otukenDomeRadius;
    }

    private void ApplyDomeVisibility(bool up)
    {
        if (_domeInstance == null) return;
        if (_domeInstance.activeSelf != up)
            _domeInstance.SetActive(up);
    }
}
