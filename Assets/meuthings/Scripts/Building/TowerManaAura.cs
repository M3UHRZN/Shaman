using UnityEngine;

/// <summary>
/// Umay aurası (FUSION_DESIGN §5, §6): menzildeki DİĞER kulelere periyodik mana rejeni.
/// Kendine uygulanmaz — kendi kendini besleme döngüsü kapalı (§5).
/// Aura vermek Umay'ın kendi manasından harcamaz (v1 kararı).
/// Kule mana ekonomisi tam sayı olduğu için (AddMana → Mathf.Floor) accumulator kullanır.
/// </summary>
[RequireComponent(typeof(Tower))]
public class TowerManaAura : MonoBehaviour
{
    private const float TICK_INTERVAL = 1f;

    private Tower _tower;
    private float _nextTickTime;
    private float _accumulator;

    private void Awake()
    {
        _tower = GetComponent<Tower>();
    }

    private void Update()
    {
        if (Time.time < _nextTickTime) return;
        _nextTickTime = Time.time + TICK_INTERVAL;

        if (_tower == null || _tower.EffectiveData == null) return;
        if (_tower.IsDead || _tower.IsPassive) return;   // pasif kule aura vermez

        float rate = _tower.EffectiveData.manaAuraRegenPerSecond;
        float radius = _tower.EffectiveData.manaAuraRadius;
        if (rate <= 0f || radius <= 0f) return;

        // Kesirli rejen kaybolmasin — birikince tam sayi olarak dagit
        _accumulator += rate * TICK_INTERVAL;
        int give = Mathf.FloorToInt(_accumulator);
        if (give <= 0) return;
        _accumulator -= give;

        if (GridSystem.Instance == null) return;

        var towers = GridSystem.Instance.GetAllTowers();
        float radiusSqr = radius * radius;
        Vector3 origin = transform.position;

        for (int i = 0; i < towers.Count; i++)
        {
            Tower other = towers[i];
            if (other == null || other == _tower) continue;   // §5: kendine YOK
            if (other.IsDead) continue;
            if ((other.transform.position - origin).sqrMagnitude > radiusSqr) continue;

            other.AddMana(give);   // pasif kuleyi uyandirabilir (AddMana mevcut davranisi)
        }
    }
}
