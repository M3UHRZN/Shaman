using UnityEngine;
using System;

/// <summary>
/// GPU dusmaninin CPU tarafindaki hafif proxy'si.
/// MonoBehaviour DEGIL — sade C# class (GC-friendly, overhead yok).
/// Tower/player saldirilari bu proxy uzerinden hasar uygular.
/// Animasyon state'i de burada tutulur (SpriteAnimationEntity yerine).
/// </summary>
public class EnemyProxy
{
    public int gpuIndex;            // GPU buffer'daki index
    public EnemyData data;          // ScriptableObject referansi
    public bool isDead;
    public float currentHP;
    public Vector3 position;        // GPU readback'ten guncellenir
    public uint state;              // 0=dead, 1=moving, 2=attacking, 3=stunned
    public int spawnFrame;           // Time.frameCount at spawn (readback race fix)
    public float hitRadius;          // Hasar algilama yaricapi (EnemyData'dan kopyalanir)

    // Odul bilgisi (olum sirasinda kullanilir)
    public int goldReward;
    public int soulReward;
    public float xpReward;

    // CPU tarafinda event referansi
    public Action<EnemyProxy> onDeath;

    // Animasyon state (SpriteAnimationEntity yerine — MonoBehaviour overhead yok)
    public SpriteAnimationData animData;
    public int currentClipIndex = -1;
    public int currentFrameIndex;
    public int currentDirection;
    public float frameTimer;
    public bool isPlaying;
    public uint baseSlice;           // Texture2DArray'deki ilk frame'in slice index'i

    /// <summary>
    /// Yatay flip — directionCount==1 sprite'larda hareket yonune gore shader'a gecilir.
    /// directionCount > 1 durumunda kullanilmaz (ayri yon frame'leri var).
    /// </summary>
    public bool flipX;

    // ===================================================================
    // Ranged / Melee geçiş sistemi
    // ===================================================================

    /// <summary>
    /// true → melee moda geçildi (HP eşiği aşıldı).
    /// false → ranged mod (veya tek modlu düşman).
    /// </summary>
    public bool isMeleeMode;

    /// <summary>Son ranged saldırı zamanı — CPU tarafı cooldown için.</summary>
    public float lastRangedAttackTime;

    /// <summary>Son melee saldırı zamanı — CPU tarafı cooldown için.</summary>
    public float lastMeleeAttackTime;

    // GPU'dan readback'te güncellenir — contagion tespiti için önceki değerle karşılaştırılır
    public bool isAggroed;

    public EnemyProxy(int index, EnemyData enemyData)
    {
        gpuIndex = index;
        data = enemyData;
        isDead = false;
        currentHP = enemyData.maxHP;
        state = 1; // Moving
        spawnFrame = Time.frameCount;
        hitRadius = enemyData.hitRadius;
        goldReward = enemyData.goldReward;
        soulReward = enemyData.soulReward;
        xpReward = enemyData.xpReward;

        // Animasyon verisi
        animData = enemyData.animationData;
    }

    /// <summary>
    /// Animasyon klibini baslat (PlayAnimation karsiligi).
    /// </summary>
    public void PlayAnimation(string clipName)
    {
        if (animData == null) return;
        int idx = animData.GetClipIndex(clipName);
        if (idx < 0) return;
        if (idx == currentClipIndex && isPlaying) return;

        currentClipIndex = idx;
        currentFrameIndex = 0;
        frameTimer = 0f;
        isPlaying = true;
    }

    /// <summary>
    /// Mevcut frame'in Sprite'ini dondur (scale hesaplamak icin).
    /// </summary>
    public Sprite GetCurrentSprite()
    {
        if (animData == null || currentClipIndex < 0) return null;
        if (currentClipIndex >= animData.clips.Length) return null;
        return animData.clips[currentClipIndex].GetFrame(currentDirection, currentFrameIndex);
    }

    /// <summary>
    /// Per-frame Texture2DArray icin: mevcut animasyon frame'inin slice index'ini hesapla.
    /// baseSlice + clip offset + direction * fpd + frameIndex
    /// </summary>
    public uint GetCurrentFrameSlice()
    {
        if (animData == null || currentClipIndex < 0 || currentClipIndex >= animData.clips.Length)
            return baseSlice;

        // Onceki kliplerin toplam frame sayisi (clip offset)
        int clipFrameOffset = 0;
        for (int c = 0; c < currentClipIndex; c++)
        {
            if (animData.clips[c].frames != null)
                clipFrameOffset += animData.clips[c].frames.Length;
        }

        // Mevcut klip icindeki frame offset (direction * fpd + frameIndex)
        ref SpriteAnimClip clip = ref animData.clips[currentClipIndex];
        int fpd = clip.FramesPerDirection;
        int dir = (clip.directionCount > 1) ? Mathf.Clamp(currentDirection, 0, clip.directionCount - 1) : 0;
        int frameInClip = dir * fpd + (currentFrameIndex % fpd);

        return baseSlice + (uint)(clipFrameOffset + frameInClip);
    }

    /// <summary>
    /// CPU tarafindan hasar uygula -> GPU buffer'a yaz.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHP -= damage;

        // Hasar yazisi
        DamageNumberManager.Spawn(damage, position);

        if (currentHP <= 0f)
        {
            currentHP = 0f;
            isDead = true;
            state = 0;
            onDeath?.Invoke(this);
        }

        // GPU buffer'i guncelle
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.ApplyDamage(gpuIndex, damage);
        }
    }

    /// <summary>
    /// Knockback uygula.
    /// </summary>
    public void ApplyKnockback(Vector3 direction, float force)
    {
        if (isDead) return;
        // NaN/zero guard — GPU command buffer'a NaN yazilirsa pozisyon kalici bozulur.
        if (direction.sqrMagnitude < 1e-6f ||
            float.IsNaN(direction.x) || float.IsNaN(direction.y) || float.IsNaN(direction.z) ||
            float.IsInfinity(direction.x) || float.IsInfinity(direction.y) || float.IsInfinity(direction.z)) return;
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.ApplyKnockback(gpuIndex, direction * force);
        }
    }

    /// <summary>
    /// Hiz modifier'i uygula (slow/haste).
    /// </summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.SetSpeedMultiplier(gpuIndex, multiplier);
        }
    }

    /// <summary>
    /// Stun uygula.
    /// </summary>
    public void Stun()
    {
        state = 3;
        if (EnemyGPUManager.Instance != null)
        {
            EnemyGPUManager.Instance.SetState(gpuIndex, 3);
        }
    }

    /// <summary>
    /// Melee moda geç. Tek SO kullanıldığından animData/baseSlice değişmez;
    /// SyncProxyAnimation "MeleeWalk"/"MeleeAttack" kliplerini oynatır.
    /// GPU tarafındaki attackRange güncellenmesi EnemyGPUManager.ProcessEnemyCombat'ta yapılır.
    /// </summary>
    public void SwitchToMeleeMode()
    {
        if (isMeleeMode) return;
        isMeleeMode = true;
        // MeleeWalk varsa onu, yoksa normal Walk
        if (animData != null && animData.GetClipIndex("MeleeWalk") >= 0)
            PlayAnimation("MeleeWalk");
        else
            PlayAnimation("Walk");
    }
}
