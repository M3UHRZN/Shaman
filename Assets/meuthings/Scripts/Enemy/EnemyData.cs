using UnityEngine;

/// <summary>
/// Düşman davranış tipi.
/// </summary>
public enum EnemyBehaviorType
{
    PlayerOnly,  // Sadece oyuncuya gider, kuleleri umursamaz
    Smart        // Akıllı hedef seçimi: kule varsa kule, yoksa oyuncu (pasif kuleleri görmezden gelir)
}

/// <summary>
/// Düşman saldırı tipi.
/// </summary>
public enum EnemyAttackType
{
    Melee,   // Sadece temas ile saldırır
    Ranged,  // Sadece uzaktan saldırır
    Both     // Hem temas hem uzaktan saldırabilir
}

/// <summary>
/// Düşman verilerini tutan ScriptableObject.
/// Her düşman türü için bir tane oluştur.
/// </summary>
[CreateAssetMenu(fileName = "NewEnemy", menuName = "Enemy/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Temel Bilgiler")]
    public string enemyName = "New Enemy";
    public GameObject prefab;
    public Sprite icon;
    
    [Header("İstatistikler")]
    [Tooltip("Maksimum can")]
    public float maxHP = 50f;
    
    [Tooltip("Hareket hızı")]
    public float moveSpeed = 2f;
    
    [Header("Davranış")]
    [Tooltip("Düşman davranış tipi")]
    public EnemyBehaviorType behaviorType = EnemyBehaviorType.Smart;
    
    [Tooltip("Saldırı tipi")]
    public EnemyAttackType attackType = EnemyAttackType.Melee;
    
    [Header("Ayrılma (Separation)")]
    [Tooltip("Düşmanların birbirini itme yarıçapı")]
    public float separationRadius = 1.2f;
    [Tooltip("İtme kuvveti")]
    public float separationForce = 3f;
    
    [Header("Menzil")]
    [Tooltip("Kule tespit menzili (düşmanın kuleleri görebileceği mesafe)")]
    public float towerDetectionRange = 10f;
    
    [Tooltip("Saldırı menzili (ranged saldırı için)")]
    public float attackRange = 3f;
    
    [Header("Hasar")]
    [Tooltip("Kulelere verilen hasar")]
    public float towerDamage = 5f;
    
    [Tooltip("Oyuncuya verilen hasar (saniyede)")]
    public float playerDamage = 1f;
    
    [Header("Ödüller")]
    [Tooltip("Öldürüldüğünde verilen altın")]
    public int goldReward = 5;
    
    [Tooltip("Öldürüldüğünde verilen soul")]
    public int soulReward = 1;
    
    [Tooltip("Öldürüldüğünde verilen XP")]
    public float xpReward = 10f;
    
    [Header("Saldırı Hızı")]
    [Tooltip("Saniyede saldırı sayısı (ranged için)")]
    public float attackSpeed = 1f;

    [Header("Dual-Mode (attackType==Both için)")]
    [Tooltip("Bu HP oranının altına düşünce ranged'dan melee'ye geçer. 0 = devre dışı.")]
    [Range(0f, 1f)]
    public float dualModeHPThreshold = 0.5f;

    [Header("Melee Profili (attackType==Both veya Melee için)")]
    public float meleeAttackRange = 1.5f;
    public float meleeAttackSpeed = 1f;
    public float meleePlayerDamage = 1f;
    public float meleeTowerDamage = 5f;
    [Tooltip("SpriteAnimationData'daki melee animasyon klip adı")]
    public string meleeAttackClipName = "MeleeAttack";

    [Header("Ranged Profili (attackType==Both veya Ranged için)")]
    public float rangedAttackRange = 8f;
    public float rangedAttackSpeed = 0.5f;
    public float rangedPlayerDamage = 1f;
    public float rangedTowerDamage = 3f;
    [Tooltip("SimpleObjectPool'dan spawn edilecek mermi prefab'ı (ArcProjectileController içermeli)")]
    public GameObject rangedProjectilePrefab;
    public float rangedProjectileSpeed = 12f;
    public float rangedArcHeight = 2f;
    [Tooltip("SpriteAnimationData'daki ranged animasyon klip adı")]
    public string rangedAttackClipName = "RangedAttack";

    [Header("Loot")]
    [Tooltip("Düşman öldüğünde düşürecek item tablosu (null ise drop yok)")]
    public LootTableData lootTable;

    [Header("Görsel")]
    public Color enemyColor = Color.red;

    [Tooltip("Düşman görsel ölçeği (eski prefab child GO scale yerine). 1 = sprite'ın doğal boyutu")]
    public float visualScale = 1f;

    [Tooltip("Hasar algilama yaricapi. Buyuk dusmanlar icin buyuk, kucukler icin kucuk yap. Saldirilarin carpma alani buna gore hesaplanir.")]
    public float hitRadius = 0.5f;

    [Tooltip("Zemin Y ofseti. Büyük düşmanlar yerin içine gömülmesin diye yükselt. 0 = normal")]
    public float groundYOffset = 0f;

    [Header("Animasyon")]
    [Tooltip("Düşman sprite animasyon verisi (null ise statik sprite kullanılır)")]
    public SpriteAnimationData animationData;
}
