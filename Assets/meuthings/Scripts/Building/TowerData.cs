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
    
    [Header("Combat Settings")]
    public System.Collections.Generic.List<TowerAttackData> attacks;
    
    [Header("Economy & Stats")]
    [Tooltip("Başlangıç canı")]
    public float baseHP = 100f;
    
    [Tooltip("Maksimum mana")]
    public float maxMana = 100f;
    
    [Tooltip("Kule yerleştirme maliyeti (mana)")]
    public float placementManaCost = 20f;
    
    [Header("Fusion Ayarları")]
    [Tooltip("Bu kule bir fusion sonucu mu?")]
    public bool isFusionResult = false;
    
    [Tooltip("Stack seviyesi (1=temel, 2=2li fusion, 3=3lü fusion)")]
    [Range(1, 3)]
    public int stackLevel = 1;
    
    [Header("Görsel Ayarlar")]
    public Color validPlacementColor = new Color(0f, 1f, 0f, 0.5f);
    public Color invalidPlacementColor = new Color(1f, 0f, 0f, 0.5f);
    
    [Header("Totem Stack — Üst Küp Modifier'ı (FUSION_DESIGN §6)")]
    [Tooltip("Bu küp 2./3. kat olarak eklendiğinde stack'e kattığı modifier")]
    public Shaman.FusionCore.ModifierContribution upperModifier;

    [Tooltip("Kat görseli — collider'sız küp prefabı; stack'te üst katlar bununla çizilir")]
    public GameObject stackSegmentPrefab;

    [Header("Mana Aurası (FUSION_DESIGN §6 — Umay)")]
    [Tooltip("Menzildeki DİĞER kulelere saniyede verilen mana. 0 = aura yok.")]
    public float manaAuraRegenPerSecond = 0f;

    [Tooltip("Aura yarıçapı (dünya birimi). 0 = aura yok.")]
    public float manaAuraRadius = 0f;

    [Header("Kule Boyutu")]
    public float towerHeight = 2f;
}
