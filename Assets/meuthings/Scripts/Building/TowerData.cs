using UnityEngine;

/// <summary>
/// Kule verilerini tutan ScriptableObject.
/// Her kule türü için bir tane oluştur.
/// </summary>
[CreateAssetMenu(fileName = "NewTower", menuName = "Building/Tower Data")]
public class TowerData : ScriptableObject
{
    [Header("Temel Bilgiler")]
    public string towerName = "New Tower";
    public GameObject prefab;
    public Sprite icon;
    
    [Header("İstatistikler")]
    [Tooltip("Başlangıç canı")]
    public float baseHP = 100f;
    
    [Tooltip("Maksimum mana")]
    public float maxMana = 100f;
    
    [Tooltip("Atış başına harcanan mana")]
    public float manaCostPerShot = 5f;
    
    [Tooltip("Kule yerleştirme maliyeti (mana)")]
    public float placementManaCost = 20f;
    
    [Tooltip("Düşmanlara verilen hasar")]
    public float damage = 10f;
    
    [Tooltip("Saldırı menzili")]
    public float range = 5f;
    
    [Tooltip("Saniyede atış sayısı")]
    public float attackSpeed = 1f;
    
    [Header("Projectile Ayarları")]
    [Tooltip("Büyü/mermi hızı (birim/saniye). 0 = anında hasar")]
    public float projectileSpeed = 10f;
    
    [Tooltip("Büyü/mermi görsel prefab (opsiyonel - yoksa görsel olmaz)")]
    public GameObject projectileVisualPrefab;
    
    [Header("Fusion Ayarları")]
    [Tooltip("Bu kule bir fusion sonucu mu?")]
    public bool isFusionResult = false;
    
    [Tooltip("Stack seviyesi (1=temel, 2=2li fusion, 3=3lü fusion)")]
    [Range(1, 3)]
    public int stackLevel = 1;
    
    [Header("Görsel Ayarlar")]
    public Color validPlacementColor = new Color(0f, 1f, 0f, 0.5f);
    public Color invalidPlacementColor = new Color(1f, 0f, 0f, 0.5f);
    
    [Header("Kule Boyutu")]
    public float towerHeight = 2f;
}
