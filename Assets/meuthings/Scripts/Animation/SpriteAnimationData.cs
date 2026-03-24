using UnityEngine;

/// <summary>
/// Bir karakter türüne ait tüm sprite animasyon kliplerini tanımlar.
/// Her karakter türü (düşman, oyuncu, NPC vb.) için bir tane oluştur.
/// </summary>
[CreateAssetMenu(fileName = "NewSpriteAnimData", menuName = "Animation/Sprite Animation Data")]
public class SpriteAnimationData : ScriptableObject
{
    [Header("Animasyon Klipleri")]
    [Tooltip("Tüm animasyon klipleri. Clip adları: Idle, Walk, Attack, Death, Hit")]
    public SpriteAnimClip[] clips;

    /// <summary>
    /// İsme göre klip döndür. Bulunamazsa null.
    /// </summary>
    public bool TryGetClip(string clipName, out SpriteAnimClip result)
    {
        if (clips == null) { result = default; return false; }

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].clipName == clipName)
            {
                result = clips[i];
                return true;
            }
        }

        result = default;
        return false;
    }

    /// <summary>
    /// İsme göre klip indeksini döndür. Bulunamazsa -1.
    /// </summary>
    public int GetClipIndex(string clipName)
    {
        if (clips == null) return -1;

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].clipName == clipName)
                return i;
        }

        return -1;
    }

    /// <summary>
    /// Klibin toplam süresini döndür (saniye).
    /// </summary>
    public float GetClipDuration(string clipName)
    {
        if (TryGetClip(clipName, out var clip))
        {
            if (clip.frameRate > 0 && clip.frames != null)
                return clip.frames.Length / clip.frameRate;
        }
        return 0f;
    }
}

/// <summary>
/// Tek bir animasyon klibinin tanımı.
/// </summary>
[System.Serializable]
public struct SpriteAnimClip
{
    [Tooltip("Klip adı: Idle, Walk, Attack, Death, Hit")]
    public string clipName;

    [Tooltip("Sprite sheet'ten kesilmiş frame'ler (sıralı)")]
    public Sprite[] frames;

    [Tooltip("Saniyedeki frame sayısı. Düşman: 8-12, Oyuncu: 16-24")]
    public float frameRate;

    [Tooltip("Klip döngüye girsin mi? Death = false, diğerleri = true")]
    public bool loop;

    [Tooltip("Yön sayısı. 1=yönsüz, 2=ön/arka, 4=4 yön, 8=8 yön.\n" +
             "directionCount > 1 ise frames yön bloklarına bölünür:\n" +
             "[yön0_frame0..N, yön1_frame0..N, ...]")]
    public int directionCount;

    /// <summary>
    /// Bu klipte her yön için kaç frame var.
    /// </summary>
    public int FramesPerDirection => (directionCount > 1 && frames != null && frames.Length > 0)
        ? frames.Length / directionCount
        : (frames != null ? frames.Length : 0);

    /// <summary>
    /// Belirli yön ve frame indexine göre Sprite döndür.
    /// </summary>
    public Sprite GetFrame(int direction, int frameIndex)
    {
        if (frames == null || frames.Length == 0) return null;

        int fpd = FramesPerDirection;
        if (fpd == 0) return null;

        int dir = (directionCount > 1) ? Mathf.Clamp(direction, 0, directionCount - 1) : 0;
        int fi = frameIndex % fpd;
        int idx = dir * fpd + fi;

        if (idx >= 0 && idx < frames.Length)
            return frames[idx];

        return null;
    }
}
