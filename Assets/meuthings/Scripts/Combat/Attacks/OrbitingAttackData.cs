using UnityEngine;

/// <summary>
/// Etrafta dönen saldırı türü verisi.
/// </summary>
[CreateAssetMenu(menuName = "Shaman/Attacks/Orbiting Attack")]
public class OrbitingAttackData : AttackData
{
    [Header("Orbit Specific")]
    public float rotationSpeed = 90f; // Derece / Saniye
    [Tooltip("Kaç tane obje dönecek?")]
    public int orbCount = 1;
    [Tooltip("Merkezden uzaklık")]
    public float orbitRadius = 2.0f;

    [Header("Damage Settings")]
    [Tooltip("Aynı düşmana tekrar vurmadan önce bekleme süresi (saniye)")]
    public float hitCooldown = 0.5f;
}
