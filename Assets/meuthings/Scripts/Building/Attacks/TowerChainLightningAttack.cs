using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tengri zincir yıldırımı davranışı.
///
/// Kendi periyoduyla çalışır; periyot chainPeriod'dan gelir (baseCooldown DEĞİL).
/// Zincir yalnız GPU düşmanlarda yürür — sahnede CPU Enemy üretilmiyor (bkz. Task 4 notu).
/// Ziyaret edilen hedefler tekrar vurulmaz.
///
/// UPGRADE BİLEŞİMİ (bkz. Task 7 notu): splash/pierce/multi-target upgrade'leri
/// zincir yıldırıma UYGULANMAZ — zincir zaten çok hedeflidir ve üst üste binerse
/// hasar katlanır. Mana siphon ve tüm çarpan tabanlı upgrade'ler (hasar, menzil,
/// cooldown, mana, kritik) UYGULANIR.
/// </summary>
public class TowerChainLightningAttack : TowerAttackBehaviour
{
    private TowerChainLightningData _data;

    /// <summary>Menzilde hedef yokken bir sonraki taramanın zamanı (throttle).</summary>
    private float _nextScanTime;

    public override TowerAttackData BaseData => _data;

    // GC-friendly paylasilan tamponlar
    private static readonly List<EnemyProxy> _candidateBuffer = new List<EnemyProxy>(64);
    private readonly HashSet<int> _visited = new HashSet<int>();

    public void Initialize(TowerChainLightningData data)
    {
        _data = data;
    }

    protected override void TryAttack()
    {
        if (_data == null) return;

        // Throttle: hedef YOKKEN her frame O(aktif dusman) tarama yapma (CLAUDE.md).
        // Cooldown sifira dustugunde base Tick her frame TryAttack cagirir; menzilde
        // dusman yoksa cooldown sifirda kalir ve tarama sonsuz tekrarlanir.
        if (Time.time < _nextScanTime) return;
        _nextScanTime = Time.time + _data.targetScanInterval;

        if (EnemyGPUManager.Instance == null || EnemyGPUManager.Instance.ActiveCount == 0) return;

        float range = GetEffectiveRange();
        EnemyProxy first = EnemyGPUManager.Instance.GetNearestEnemy(transform.position, range);
        if (first == null) return;

        // Mana: periyot basina TEK sefer harcanir, sicrama sayisindan bagimsiz.
        // (Sicrama basina mana Tengri'yi kullanilamaz kilardi — bilincli karar.)
        ConsumeResource();

        if (RunChain(first))
            ownerTower.NotifyAttackDamageDealt();

        // Periyot: baseCooldown DEGIL, chainPeriod. Upgrade/stack/kimlik hiz carpanlari uygulanir.
        currentCooldown = _data.chainPeriod * ownerTower.CooldownMultiplier
                          * ownerTower.StackCooldownMultiplier
                          * ownerTower.IdentityCooldownMultiplier;
    }

    private bool RunChain(EnemyProxy first)
    {
        _visited.Clear();
        bool dealtDamage = false;

        float damage = GetEffectiveDamage();
        EnemyProxy current = first;
        Vector3 previousPoint = transform.position + Vector3.up * 1.5f;

        // Kuleyi ilk hedefe dondur
        Vector3 faceDir = first.position - transform.position;
        faceDir.y = 0f;
        if (faceDir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(faceDir);

        int totalHits = 1 + _data.chainJumps;
        for (int hit = 0; hit < totalHits; hit++)
        {
            if (current == null || current.isDead) break;

            _visited.Add(current.gpuIndex);
            Vector3 point = current.position;
            SpawnJumpVFX(previousPoint, point);
            previousPoint = point;

            current.TakeDamage(damage);
            dealtDamage = true;

            // Mana siphon upgrade'i zincirde de gecerli — her oldurulen dusman icin
            if (ownerTower.HasManaSiphon && current.isDead)
                ownerTower.AddMana(ownerTower.ManaPerKill);

            damage *= _data.damageFalloffPerJump;

            current = FindNextLink(point);
        }

        return dealtDamage;
    }

    /// <summary>Ziyaret edilmemiş, jumpRange içindeki EN YAKIN GPU düşmanı bul.</summary>
    private EnemyProxy FindNextLink(Vector3 from)
    {
        _candidateBuffer.Clear();
        EnemyGPUManager.Instance.GetEnemiesInRadius(from, _data.jumpRange, _candidateBuffer);

        EnemyProxy best = null;
        float bestDistSqr = float.MaxValue;

        for (int i = 0; i < _candidateBuffer.Count; i++)
        {
            EnemyProxy candidate = _candidateBuffer[i];
            if (candidate == null || candidate.isDead) continue;
            if (_visited.Contains(candidate.gpuIndex)) continue;

            float distSqr = (candidate.position - from).sqrMagnitude;
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                best = candidate;
            }
        }

        return best;
    }

    private void SpawnJumpVFX(Vector3 from, Vector3 to)
    {
        if (_data.jumpVFXPrefab == null || SimpleObjectPool.Instance == null) return;

        Vector3 delta = to - from;
        Vector3 mid = (from + to) * 0.5f;
        Quaternion rot = delta.sqrMagnitude > 1e-6f
            ? Quaternion.LookRotation(delta)
            : Quaternion.identity;

        // Havuzdan al — Instantiate YASAK (CLAUDE.md).
        // IADE SORUMLULUGU PREFAB'DADIR: SimpleObjectPool.SpawnFromPool yalnizca
        // SetActive(true) yapar, sureli iade PLANLAMAZ. Prefab uzerinde
        // PooledVFXAutoReturn olmazsa her sicrama havuzdan bir obje alir ve
        // hicbir zaman geri vermez (sizinti). Task 8 Step 1 bunu kurar.
        SimpleObjectPool.Instance.SpawnFromPool(_data.jumpVFXPrefab, mid, rot);
    }

    /// <summary>
    /// Upgrade bileşimi. Splash/pierce/multi-target zincire uygulanmaz (yukarıdaki nota bakın);
    /// çarpan tabanlı upgrade'ler taban sınıfın GetEffective* yardımcılarından zaten gelir.
    /// </summary>
    public override void OnTowerUpgraded(TowerUpgradeData upgrade)
    {
        base.OnTowerUpgraded(upgrade);
    }
}
