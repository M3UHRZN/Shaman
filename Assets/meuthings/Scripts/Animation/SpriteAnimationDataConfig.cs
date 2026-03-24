using UnityEngine;

/// <summary>
/// SpriteAnimationData oluşturmak için kullanıcı dostu ara yüz.
/// Her klip için ön/arka/yan frame'leri ayrı alanlara sürükle-bırak yap,
/// sonra Inspector'daki "SO Oluştur" butonu ile SpriteAnimationData üret.
///
/// Assets > Create > Animation > Sprite Anim Config
/// </summary>
[CreateAssetMenu(fileName = "NewAnimConfig", menuName = "Animation/Sprite Anim Config")]
public class SpriteAnimationDataConfig : ScriptableObject
{
    [Tooltip("Oluşturulacak SpriteAnimationData asset'inin adı (uzantısız)")]
    public string outputAssetName = "Enemy_AnimData";

    [Space]
    public ClipConfig[] clips;

    // ── İç Veri ──

    [System.Serializable]
    public class ClipConfig
    {
        [Tooltip("Animasyon adı: Idle, Walk, Attack, Death, Hit...")]
        public string clipName = "Idle";

        [Tooltip("Saniyedeki kare sayısı")]
        public float frameRate = 12f;

        [Tooltip("Döngüye girsin mi? Death = false")]
        public bool loop = true;

        [Header("Yönler — boş bırakılanlar sayılmaz")]

        [Tooltip("Kameraya bakan yön (veya tek yönlü animasyon için yeterli)")]
        public Sprite[] front;

        [Tooltip("Kameradan uzaklaşan yön")]
        public Sprite[] back;

        [Tooltip("Yan hareket — SOL yöne bakan sprite (sağ flipX ile yapılır).\n3 yön: front+side+back.")]
        public Sprite[] side;

        [Tooltip("Sağ yöne bakan sprite (doldurursan 4 yön modu: ön/sağ/arka/sol, flipX YOK).\nBoş bırakırsan side+flipX kullanılır.")]
        public Sprite[] right;

        /// <summary>
        /// Dolu olan yön sayısını döndür (directionCount hesaplamak için).
        /// right dolu → 4 yön; side dolu → 3 yön; back dolu → 2 yön; sadece front → 1 yön.
        /// </summary>
        public int ResolvedDirectionCount()
        {
            bool hasFront = front != null && front.Length > 0;
            bool hasBack  = back  != null && back.Length  > 0;
            bool hasSide  = side  != null && side.Length  > 0;
            bool hasRight = right != null && right.Length > 0;

            if (!hasFront) return 0;
            if (!hasBack && !hasSide && !hasRight) return 1;
            if (hasSide && hasRight) return 4;   // Ön + Sağ + Arka + Sol
            if (hasFront && hasBack && !hasSide) return 2;
            if (hasFront && hasSide && !hasBack) return 2;
            return 3;                             // Ön + Yan + Arka
        }

        /// <summary>
        /// Yönleri birleştirip tek frames dizisi döndür.
        /// Eşit kare sayısı için minimum'a trim edilir.
        /// 4 yön sırası: [ön, sağ, arka, sol]  (SetMovementDirection case 4 ile uyumlu)
        /// 3 yön sırası: [ön, yan, arka]
        /// </summary>
        public Sprite[] BuildFrames()
        {
            int dirCount = ResolvedDirectionCount();
            if (dirCount == 0) return new Sprite[0];
            if (dirCount == 1) return TrimArray(front, front.Length);

            int fpd = front.Length;

            if (dirCount == 2)
            {
                Sprite[] second = (back != null && back.Length > 0) ? back : side;
                fpd = Mathf.Min(fpd, second.Length);
                var r2 = new Sprite[fpd * 2];
                CopyTrimmed(front,  r2, 0,   fpd);
                CopyTrimmed(second, r2, fpd, fpd);
                return r2;
            }

            if (dirCount == 3)
            {
                fpd = Mathf.Min(fpd, side.Length);
                if (back != null && back.Length > 0) fpd = Mathf.Min(fpd, back.Length);
                Sprite[] backArr = (back != null && back.Length > 0) ? back : side;
                var r3 = new Sprite[fpd * 3];
                CopyTrimmed(front,   r3, 0,       fpd);
                CopyTrimmed(side,    r3, fpd,     fpd);
                CopyTrimmed(backArr, r3, fpd * 2, fpd);
                return r3;
            }

            // dirCount == 4: [ön, sağ, arka, sol]
            fpd = Mathf.Min(fpd, right.Length);
            fpd = Mathf.Min(fpd, side.Length);  // sol
            if (back != null && back.Length > 0) fpd = Mathf.Min(fpd, back.Length);
            Sprite[] backArr4 = (back != null && back.Length > 0) ? back : front;
            var r4 = new Sprite[fpd * 4];
            CopyTrimmed(front,    r4, 0,       fpd); // yön 0 = ön
            CopyTrimmed(right,    r4, fpd,     fpd); // yön 1 = sağ
            CopyTrimmed(backArr4, r4, fpd * 2, fpd); // yön 2 = arka
            CopyTrimmed(side,     r4, fpd * 3, fpd); // yön 3 = sol
            return r4;
        }

        private static Sprite[] TrimArray(Sprite[] src, int count)
        {
            if (src.Length <= count) return src;
            var r = new Sprite[count];
            System.Array.Copy(src, r, count);
            return r;
        }

        private static void CopyTrimmed(Sprite[] src, Sprite[] dst, int dstOffset, int count)
        {
            int copy = Mathf.Min(src.Length, count);
            System.Array.Copy(src, 0, dst, dstOffset, copy);
        }
    }
}
