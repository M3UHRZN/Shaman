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
    
    [Header("Yıldız Kimliği (FUSION_DESIGN §4, §10)")]
    [Tooltip("Yıldız aktifken stack tepesinde kalıcı görünen işaret")]
    public GameObject starCrownPrefab;
    [Tooltip("Kimlik uyanırken pool'dan çıkan kısa particle+text prefabı")]
    public GameObject starAwakeningPrefab;
    [Tooltip("Kimlik uyanışında bir kez çalınan ses")]
    public AudioClip starAwakeningClip;
    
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

    [Header("Bozkurt — Çılgınlık (FUSION_DESIGN §7)")]
    [Tooltip("Her HASAR UYGULAYAN vuruşta eklenen saldırı hızı bonusu (0.08 = +%8). 0 = frenzy yok.")]
    public float frenzyAttackSpeedPerHit = 0f;

    [Tooltip("Frenzy'nin toplam saldırı hızı bonusu tavanı (0.5 = +%50).")]
    public float frenzyMaxBonus = 0.5f;

    [Tooltip("Son vuruştan sonra frenzy'nin tamamen söndüğü süre (saniye).")]
    public float frenzyDuration = 3f;

    [Header("Kam — Ritual Buff (FUSION_DESIGN §8, satır 14)")]
    [Tooltip("Ritual_Wave sırasında hasar bonusu (0.4 = +%40). 0 = ritual buff yok.")]
    public float ritualDamageBonus = 0f;

    [Tooltip("Ritual_Wave sırasında saldırı hızı bonusu (0.3 = +%30).")]
    public float ritualAttackSpeedBonus = 0f;

    [Header("Ak Ana — Güç Duvarı (FUSION_DESIGN §7)")]
    public GameObject akAnaWallPrefab;
    public GameObject akAnaSoloFieldPrefab;
    public float akAnaLinkRange = 0f;
    public float akAnaWallHalfWidth = 0.75f;
    public float akAnaEffectTickInterval = 0.25f;
    public float akAnaWallBurnDps = 0f;
    public float akAnaWallBurnDuration = 0.75f;
    [Range(0f, 0.95f)] public float akAnaWallSlowPercent = 0f;
    public float akAnaWallSlowDuration = 0.75f;
    public int akAnaShieldCapacity = 0;
    public float akAnaShieldRechargeDuration = 4f;
    public float akAnaSoloRadius = 0f;
    public float akAnaSoloBurnDps = 0f;
    [Range(0f, 0.95f)] public float akAnaSoloSlowPercent = 0f;

    [Header("Ötüken Ana — Kubbe (FUSION_DESIGN §8)")]
    [Tooltip("Kubbe görsel + Wall-tag'li TRIGGER SphereCollider child'ı olan prefab. isTrigger ZORUNLU — oyuncu geçer, GPU düşman obstacle buffer'ıyla itilir.")]
    public GameObject otukenDomePrefab;

    [Tooltip("Kubbe canı. 0 = kubbe yok (kimlik gate'i).")]
    public float otukenDomeMaxHP = 0f;

    [Tooltip("Kubbe yarıçapı (dünya birimi). Oyuncunun sığacağı kadar.")]
    public float otukenDomeRadius = 4f;

    [Tooltip("Kubbenin dış yüzeyindeki temas kabuğu kalınlığı — [yarıçap, yarıçap+bant] aralığındaki düşman kubbeye vurur.")]
    public float otukenDomeContactBand = 1f;

    [Tooltip("Yıkımdan sonra kubbenin yeniden doğması için beklenen süre (saniye).")]
    public float otukenDomeRespawnDelay = 8f;

    [Tooltip("Kubbe kuşatma/yanma tick aralığı (saniye).")]
    public float otukenDomeTickInterval = 0.5f;

    [Tooltip("Temas kabuğundaki düşman başına tick'te kubbenin kaybettiği can.")]
    public float otukenDomeSiegeDamagePerEnemy = 2f;

    [Tooltip("Kubbeye yaslanan düşmana uygulanan yanma (saniye başına). 0 = yanma yok.")]
    public float otukenDomeBurnDps = 6f;

    [Tooltip("Yanma süresi (saniye). Yeni temas süreyi yeniler, yığmaz.")]
    public float otukenDomeBurnDuration = 0.75f;

    [Header("Kule Boyutu")]
    public float towerHeight = 2f;
}
