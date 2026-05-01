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
    [Tooltip("Tek SO'da tüm klipler: Walk, Attack, MeleeWalk (opsiyonel), MeleeAttack (opsiyonel)")]
    public SpriteAnimationData animationData;

    [Tooltip("Sprite varsayılan olarak SOLA bakıyorsa işaretle — flipX mantığını tersine çevirir.\n" +
             "İşaretsiz (default): sprite sağa bakıyor, sola gidince flip.\n" +
             "İşaretli: sprite sola bakıyor, sağa gidince flip.")]
    public bool flipXInvert = false;

    [Header("Ranged → Melee Geçiş")]
    [Tooltip("Can bu yüzdenin altına düşünce melee moda geçer. 0 = geçiş yok, 0.5 = %50 can.")]
    [Range(0f, 1f)]
    public float meleeSwitchHPPercent = 0f;

    [Tooltip("Melee modunda kullanılacak saldırı menzili. GPU attackRange bu değere güncellenir.")]
    public float meleeAttackRange = 1.5f;

    [Header("Ranged Saldırı")]
    [Tooltip("Uzak saldırı için mermi prefab. SimpleObjectPool'da kayıtlı olmalı. Null ise ranged saldırı yok.")]
    public GameObject rangedProjectilePrefab;

    [Tooltip("Mermi uçuş hızı (birim/saniye)")]
    public float rangedProjectileSpeed = 8f;

    [Header("Aggro")]
    [Tooltip("Oyuncuyu bu mesafede görünce saldırıya geçer. 0 = her zaman aggrolu (aggro range yok)")]
    public float aggroRange = 8f;

    [Tooltip("Aggro bulaşma yarıçapı — bir düşman aggroya girince bu menzildeki komşular da uyarılır (2 dalga)")]
    public float aggroContagionRadius = 5f;

    [Header("Boş Gezinme")]
    [Tooltip("Hedefsizken (aggro yok) her adımda seçilen rastgele hedefin maksimum mesafesi")]
    public float wanderRadius = 4f;

    [Tooltip("Yeni wander hedefi seçme aralığı (saniye)")]
    public float wanderInterval = 3f;

    [Tooltip("Wander sırasındaki hız çarpanı")]
    [Range(0f, 1f)]
    public float wanderSpeedMultiplier = 0.4f;
}
