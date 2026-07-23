using UnityEngine;

/// <summary>
/// Kam'ın Ritual buff'ı (FUSION_DESIGN §8, satır 14): Şaman ayin sırasında güçlenir.
/// Ritual_Wave state'inde hasar ve saldırı hızı bonusu, ayin bitince kalkar.
///
/// Tower'a YAZMAZ — ITowerIdentityModifier olarak katkı sunar.
/// GameStateManager.OnGameStateChanged STATIC event → OnDisable'da unsubscribe ZORUNLU.
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerRitualBuff : MonoBehaviour, ITowerIdentityModifier
{
    private Tower _tower;
    private bool _buffActive;

    /// <summary>Buff şu an etkin mi (doğrulama/UI için).</summary>
    public bool IsBuffActive => _buffActive;

    public float DamageMultiplier
    {
        get
        {
            if (!_buffActive || _tower == null || _tower.EffectiveData == null) return 1f;
            return 1f + _tower.EffectiveData.ritualDamageBonus;
        }
    }

    public float CooldownMultiplier
    {
        get
        {
            if (!_buffActive || _tower == null || _tower.EffectiveData == null) return 1f;
            return 1f / (1f + _tower.EffectiveData.ritualAttackSpeedBonus);
        }
    }

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void OnEnable()
    {
        GameStateManager.OnGameStateChanged += HandleStateChanged;
        if (_tower != null) _tower.RegisterIdentityModifier(this);

        // Kule ayin ORTASINDA insa edilmis/donusmus olabilir — mevcut state'e gore kur
        _buffActive = GameStateManager.Instance != null &&
                      GameStateManager.Instance.CurrentState == GameState.Ritual_Wave;
    }

    private void OnDisable()
    {
        GameStateManager.OnGameStateChanged -= HandleStateChanged;
        if (_tower != null) _tower.UnregisterIdentityModifier(this);
        _buffActive = false;
    }

    private void HandleStateChanged(GameState oldState, GameState newState)
    {
        _buffActive = newState == GameState.Ritual_Wave;
    }
}
