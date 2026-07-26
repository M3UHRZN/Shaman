using System.Collections.Generic;
using Shaman.FusionCore;
using UnityEngine;

public sealed class AkAnaWall : MonoBehaviour
{
    [SerializeField] private Transform _visual;

    private AkAnaWallAnchor _first;
    private AkAnaWallAnchor _second;
    private TowerData _data;
    private float _nextLogicUpdateTime;
    private readonly List<EnemyProxy> _gpuProxyBuffer = new(64);
    private AkAnaShieldState _shield;

    public int ShieldRemaining => _shield.Remaining;

    public void Configure(AkAnaWallAnchor first, AkAnaWallAnchor second)
    {
        bool samePair = (_first == first && _second == second) ||
                        (_first == second && _second == first);
        _first = first;
        _second = second;
        _data = first.Data;
        _nextLogicUpdateTime = Time.time;
        if (!samePair)
            _shield.Reset(_data.akAnaShieldCapacity, _data.akAnaShieldRechargeDuration);

        Vector3 start = first.transform.position;
        Vector3 end = second.transform.position;
        Vector3 direction = end - start;
        direction.y = 0f;

        transform.SetPositionAndRotation(
            (start + end) * 0.5f + Vector3.up * 1.5f,
            direction.sqrMagnitude > 0f ? Quaternion.LookRotation(direction) : Quaternion.identity);

        if (_visual != null)
            _visual.localScale = new Vector3(
                _data.akAnaWallHalfWidth * 2f, 3f, direction.magnitude);
    }

    private void Update()
    {
        if (_first == null || _second == null || _data == null)
        {
            Deactivate();
            return;
        }

        if (!AreAnchorsOperational()) return;

        if (Time.time < _nextLogicUpdateTime) return;
        _nextLogicUpdateTime = Time.time + _data.akAnaEffectTickInterval;
        ApplyWallEffects();
    }

    private void LateUpdate()
    {
        if (_first == null || _second == null || _data == null ||
            !AreAnchorsOperational()) return;

        _shield.Refresh(Time.time);
        if (!_shield.IsAvailable) return;

        Vector3 start = _first.transform.position;
        Vector3 end = _second.transform.position;
        float halfWidthSq = _data.akAnaWallHalfWidth * _data.akAnaWallHalfWidth;
        IReadOnlyList<EnemyProjectile> projectiles = EnemyProjectile.ActiveProjectiles;

        for (int i = projectiles.Count - 1; i >= 0 && _shield.IsAvailable; i--)
        {
            EnemyProjectile projectile = projectiles[i];
            if (projectile == null || !projectile.isActiveAndEnabled) continue;

            Vector3 previous = projectile.PreviousPosition;
            Vector3 current = projectile.transform.position;
            float distanceSq = SegmentMath.SegmentToSegmentDistanceSquared(
                previous.x, previous.z, current.x, current.z,
                start.x, start.z, end.x, end.z);
            if (distanceSq > halfWidthSq) continue;

            if (projectile.DestroyByShield())
                _shield.TryAbsorb(Time.time);
        }
    }

    private void ApplyWallEffects()
    {
        Vector3 start = _first.transform.position;
        Vector3 end = _second.transform.position;
        Vector3 center = (start + end) * 0.5f;
        float halfLength = Vector3.Distance(start, end) * 0.5f;
        float halfWidthSq = _data.akAnaWallHalfWidth * _data.akAnaWallHalfWidth;
        float queryRadius = Mathf.Sqrt(
            halfLength * halfLength + halfWidthSq);

        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.GetEnemiesInRadius(center, queryRadius, _gpuProxyBuffer);
            for (int i = 0; i < _gpuProxyBuffer.Count; i++)
            {
                EnemyProxy proxy = _gpuProxyBuffer[i];
                if (proxy == null || proxy.isDead) continue;
                float distanceSq = SegmentMath.PointToSegmentDistanceSquared(
                    proxy.position.x, proxy.position.z,
                    start.x, start.z, end.x, end.z);
                if (distanceSq > halfWidthSq) continue;

                EnemyDotSystem.ApplyDot(proxy, DotChannel.Burn,
                    _data.akAnaWallBurnDps, _data.akAnaWallBurnDuration);
                EnemySlowSystem.ApplySlow(proxy, SlowChannel.AkAnaWall,
                    _data.akAnaWallSlowPercent, _data.akAnaWallSlowDuration);
            }
        }

        if (SpatialGrid.Instance == null) return;
        List<Enemy> enemies = SpatialGrid.Instance.GetEnemiesInRadius(center, queryRadius);
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            if (enemy == null || enemy.IsDead) continue;
            Vector3 position = enemy.transform.position;
            float distanceSq = SegmentMath.PointToSegmentDistanceSquared(
                position.x, position.z, start.x, start.z, end.x, end.z);
            if (distanceSq > halfWidthSq) continue;

            enemy.TakeDamage(_data.akAnaWallBurnDps * _data.akAnaEffectTickInterval);
            if (!enemy.IsDead)
                enemy.ApplySlow(_data.akAnaWallSlowPercent, _data.akAnaWallSlowDuration);
        }
    }

    public void Deactivate()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
        if (Application.isPlaying)
            Destroy(gameObject);
        else
            DestroyImmediate(gameObject);
    }

    private bool AreAnchorsOperational()
    {
        Tower firstTower = _first.Tower;
        Tower secondTower = _second.Tower;
        return firstTower != null && secondTower != null &&
               AkAnaActivity.IsOperational(firstTower.IsDead, firstTower.IsPassive) &&
               AkAnaActivity.IsOperational(secondTower.IsDead, secondTower.IsPassive);
    }
}
