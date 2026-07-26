using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

public sealed class AkAnaWallAnchor : MonoBehaviour
{
    private Tower _tower;
    private TowerData _data;
    private float _nextLogicUpdateTime;
    private readonly List<EnemyProxy> _gpuProxyBuffer = new(32);
    private GameObject _soloVisual;
    private GameObject _soloVisualPrefab;

    public Tower Tower => _tower;
    public TowerData Data => _data;
    public bool IsPaired { get; private set; }

    public void Configure(Tower tower, TowerData data)
    {
        if (isActiveAndEnabled && _tower != null && _data != null)
            AkAnaWallRegistry.Unregister(this);

        _tower = tower;
        _data = data;
        EnsureSoloVisual();

        if (isActiveAndEnabled && _tower != null && _data != null)
            AkAnaWallRegistry.Register(this);
    }

    public void SetPaired(bool paired)
    {
        IsPaired = paired;
        _nextLogicUpdateTime = Time.time;
        if (_soloVisual != null)
            _soloVisual.SetActive(!paired && isActiveAndEnabled);
    }

    private void OnEnable()
    {
        Tower.OnTowerDestroyed += HandleTowerDestroyed;
        if (_tower != null && _data != null)
            AkAnaWallRegistry.Register(this);
        if (_soloVisual != null)
            _soloVisual.SetActive(!IsPaired);
    }

    private void OnDisable()
    {
        Tower.OnTowerDestroyed -= HandleTowerDestroyed;
        AkAnaWallRegistry.Unregister(this, false);
        IsPaired = false;
        if (_soloVisual != null)
            _soloVisual.SetActive(false);
    }

    private void Update()
    {
        if (IsPaired || _tower == null || _data == null ||
            !AkAnaActivity.IsOperational(_tower.IsDead, _tower.IsPassive)) return;
        if (Time.time < _nextLogicUpdateTime) return;

        _nextLogicUpdateTime = Time.time + _data.akAnaEffectTickInterval;
        ApplySoloEffects();
    }

    private void EnsureSoloVisual()
    {
        GameObject desiredPrefab = _data != null ? _data.akAnaSoloFieldPrefab : null;
        if (_soloVisual != null && _soloVisualPrefab == desiredPrefab) return;

        if (_soloVisual != null)
        {
            _soloVisual.SetActive(false);
            if (Application.isPlaying)
                Destroy(_soloVisual);
            else
                DestroyImmediate(_soloVisual);
            _soloVisual = null;
        }

        _soloVisualPrefab = desiredPrefab;
        if (desiredPrefab == null) return;

        _soloVisual = Instantiate(desiredPrefab, transform);
        _soloVisual.name = desiredPrefab.name;
        _soloVisual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        _soloVisual.SetActive(!IsPaired && isActiveAndEnabled);
    }

    private void ApplySoloEffects()
    {
        Vector3 center = transform.position;
        float radius = _data.akAnaSoloRadius;
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, radius, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                EnemyProxy proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                EnemyDotSystem.ApplyDot(proxy, DotChannel.Burn,
                    _data.akAnaSoloBurnDps, _data.akAnaWallBurnDuration);
                EnemySlowSystem.ApplySlow(proxy, SlowChannel.AkAnaWall,
                    _data.akAnaSoloSlowPercent, _data.akAnaWallSlowDuration);
            }
        }

        if (SpatialGrid.Instance == null) return;
        List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, radius);
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy == null || enemy.IsDead) continue;
            enemy.TakeDamage(_data.akAnaSoloBurnDps * _data.akAnaEffectTickInterval);
            if (!enemy.IsDead)
                enemy.ApplySlow(_data.akAnaSoloSlowPercent, _data.akAnaWallSlowDuration);
        }
    }

    private void HandleTowerDestroyed(Tower destroyedTower)
    {
        if (destroyedTower != _tower) return;
        AkAnaWallRegistry.Unregister(this);
        IsPaired = false;
        if (_soloVisual != null)
            _soloVisual.SetActive(false);
    }
}
