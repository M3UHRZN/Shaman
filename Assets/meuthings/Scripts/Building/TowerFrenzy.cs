using UnityEngine;

/// <summary>
/// Bozkurt çılgınlığı (FUSION_DESIGN §7, satır 5): her vuruş saldırı hızını
/// kısa süre yığar. Yığın son vuruştan frenzyDuration sonra tamamen söner.
///
/// KENDİ tavanı vardır (TowerData.frenzyMaxBonus) — ModifierMath.ATTACK_SPEED_CAP
/// ile PAYLAŞMAZ. Gerekçe: stack cap'i üst küplerin katkısını sınırlar; frenzy
/// kulenin kimlik mekaniğidir ve oyuncunun sürdürdüğü bir kaynaktır.
///
/// Tower'a YAZMAZ — ITowerIdentityModifier olarak katkı sunar (bkz. Task 5 notu).
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerFrenzy : MonoBehaviour, ITowerIdentityModifier
{
    private Tower _tower;
    private float _currentBonus;
    private float _lastHitTime;

    /// <summary>Mevcut saldırı hızı bonusu (doğrulama/UI için).</summary>
    public float CurrentBonus => _currentBonus;

    // ITowerIdentityModifier — frenzy yalniz hizi etkiler
    public float DamageMultiplier => 1f;
    public float CooldownMultiplier => 1f / (1f + _currentBonus);

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        _currentBonus = 0f;
        if (_tower == null) return;
        _tower.OnAttackDamageDealt += HandleDamageDealt;
        _tower.RegisterIdentityModifier(this);
    }

    private void OnDisable()
    {
        if (_tower == null) return;
        _tower.OnAttackDamageDealt -= HandleDamageDealt;
        _tower.UnregisterIdentityModifier(this);
        // Katki listeden ciktigi icin ayrica sifirlamaya gerek yok —
        // baska bir kimligin katkisi EZILMEZ.
        _currentBonus = 0f;
    }

    private void HandleDamageDealt()
    {
        if (_tower == null || _tower.EffectiveData == null) return;

        float perHit = _tower.EffectiveData.frenzyAttackSpeedPerHit;
        if (perHit <= 0f) return;

        _currentBonus = Mathf.Min(_currentBonus + perHit, _tower.EffectiveData.frenzyMaxBonus);
        _lastHitTime = Time.time;
    }

    private void Update()
    {
        if (_currentBonus <= 0f) return;
        if (_tower == null || _tower.EffectiveData == null) return;

        float duration = _tower.EffectiveData.frenzyDuration;
        if (duration <= 0f) return;

        // Son vurustan frenzyDuration sonra yigin tamamen soner (kademeli DEGIL)
        if (Time.time - _lastHitTime < duration) return;

        _currentBonus = 0f;
    }
}
