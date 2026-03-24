using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Oyuncu (Shaman) sprite klasörlerini tarayarak SpriteAnimationData SO'sunu
/// otomatik oluşturur / günceller.
/// Menü: Tools > Shaman > Build Player Animation Data
/// </summary>
public static class ShamanAnimationDataBuilder
{
    // Slice edilmiş sprite sheet'lerin asset yolları
    private const string FRONT_SHEET = "Assets/meuthings/Animations/shamanchar/shamanFrontSprite/ShamanFront.png";
    private const string BACK_SHEET  = "Assets/meuthings/Animations/shamanchar/ShamanBackSprite/ShamanBack.png";
    private const string IDLE_SPRITE = "Assets/meuthings/Animations/shamanchar/shamanFrontSprite/ShamanFront.png";
    private const string LEFT_SPRITE = "Assets/meuthings/Animations/shamanchar/ShamanSideMoveSprite/ShamanLeft.png";
    private const string RIGHT_SPRITE= "Assets/meuthings/Animations/shamanchar/ShamanSideMoveSprite/ShamanRight.png";
    private const string OUTPUT_PATH = "Assets/meuthings/Animations/shamanchar/Player_AnimData.asset";

    [MenuItem("Tools/Shaman/Build Player Animation Data")]
    public static void Build()
    {
        // ── Slice edilmiş sheet'lerden sub-sprite'ları yükle ──
        Sprite[] frontFrames = LoadSubSprites(FRONT_SHEET);
        Sprite[] sideFrames  = LoadSubSprites(LEFT_SPRITE);
        Sprite[] backFrames  = LoadSubSprites(BACK_SHEET);
        Sprite   idleSprite  = LoadSingleSprite(IDLE_SPRITE);

        if (frontFrames.Length == 0)
        {
            Debug.LogError($"[ShamanAnimationDataBuilder] Ön sheet'te sprite bulunamadı: {FRONT_SHEET}\n" +
                           "Sprite Editor'da 'Multiple' moduna alıp slice ettiğinden emin ol.");
            return;
        }

        // 3 yön için eşit kare sayısı — en kısa olanına trim
        int fpd = frontFrames.Length;
        if (sideFrames.Length > 0)  fpd = Mathf.Min(fpd, sideFrames.Length);
        if (backFrames.Length  > 0) fpd = Mathf.Min(fpd, backFrames.Length);

        frontFrames = Trim(frontFrames, fpd);
        sideFrames  = sideFrames.Length  > 0 ? Trim(sideFrames,  fpd) : frontFrames; // fallback
        backFrames  = backFrames.Length  > 0 ? Trim(backFrames,   fpd) : frontFrames;

        // ── SO'yu oluştur ya da mevcut olanı aç ──
        SpriteAnimationData data = AssetDatabase.LoadAssetAtPath<SpriteAnimationData>(OUTPUT_PATH);
        bool isNew = (data == null);
        if (isNew) data = ScriptableObject.CreateInstance<SpriteAnimationData>();

        // ── Klipler ──
        var clips = new List<SpriteAnimClip>();

        // 1. Idle (yönsüz, tek veya çok frame)
        clips.Add(new SpriteAnimClip
        {
            clipName       = "Idle",
            frames         = idleSprite != null ? new Sprite[] { idleSprite } : new Sprite[] { frontFrames[0] },
            frameRate      = 1f,
            loop           = true,
            directionCount = 1
        });

        // 2. Walk — directionCount=3: [ön × fpd, yan × fpd, arka × fpd]
        // Yan (dir 1): ShamanLeft frames, sağa giderken flipX=true (SetMovementDirection halleder)
        Sprite[] walkFrames = new Sprite[fpd * 3];
        System.Array.Copy(frontFrames, 0, walkFrames, 0,       fpd);
        System.Array.Copy(sideFrames,  0, walkFrames, fpd,     fpd);
        System.Array.Copy(backFrames,  0, walkFrames, fpd * 2, fpd);

        clips.Add(new SpriteAnimClip
        {
            clipName       = "Walk",
            frames         = walkFrames,
            frameRate      = 16f,
            loop           = true,
            directionCount = 3
        });

        data.clips = clips.ToArray();

        if (isNew)
            AssetDatabase.CreateAsset(data, OUTPUT_PATH);
        else
            EditorUtility.SetDirty(data);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[ShamanAnimationDataBuilder] Tamamlandı → {OUTPUT_PATH}\n" +
                  $"  Idle  : {data.clips[0].frames.Length} frame\n" +
                  $"  Walk  : {data.clips[1].frames.Length} frame, {data.clips[1].directionCount} yön " +
                  $"({fpd} kare/yön) [Ön|Yan|Arka]");

        // Inspector'da seç
        Selection.activeObject = data;
        EditorGUIUtility.PingObject(data);
    }

    /// <summary>
    /// Slice edilmiş sprite sheet'ten tüm sub-sprite'ları isme göre sıralı döndürür.
    /// TextureImporter "Multiple" moduna otomatik çevrilir.
    /// </summary>
    private static Sprite[] LoadSubSprites(string sheetAssetPath)
    {
        // TextureImporter'ı kontrol et, gerekirse Multiple'a çevir
        TextureImporter importer = AssetImporter.GetAtPath(sheetAssetPath) as TextureImporter;
        if (importer != null)
        {
            bool needsReimport = importer.textureType != TextureImporterType.Sprite
                              || importer.spriteImportMode != SpriteImportMode.Multiple;
            if (needsReimport)
            {
                Debug.Log($"[ShamanAnimationDataBuilder] Sprite import ayarları düzeltiliyor: {sheetAssetPath}");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.SaveAndReimport();
            }
        }

        // LoadAllAssetsAtPath: hem Texture2D hem de tüm sub-Sprite'ları döndürür
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(sheetAssetPath);
        var sprites = new List<Sprite>();
        foreach (Object obj in all)
        {
            if (obj is Sprite sp)
                sprites.Add(sp);
        }

        if (sprites.Count == 0)
        {
            Debug.LogWarning($"[ShamanAnimationDataBuilder] Sub-sprite bulunamadı: {sheetAssetPath}\n" +
                             "Sheet'i Sprite Editor'da slice ettiğinden emin ol (Apply butonuna bas).");
            return new Sprite[0];
        }

        // İsme göre sıralı — Unity sub-sprite adları genelde "SheetAdı_0", "_1" şeklinde
        sprites.Sort((a, b) =>
        {
            // Sondaki sayıyı ayıklayarak numerik sırala
            int numA = ExtractTrailingNumber(a.name);
            int numB = ExtractTrailingNumber(b.name);
            if (numA >= 0 && numB >= 0) return numA.CompareTo(numB);
            return System.String.Compare(a.name, b.name, System.StringComparison.Ordinal);
        });

        Debug.Log($"[ShamanAnimationDataBuilder] {sheetAssetPath} → {sprites.Count} sub-sprite yüklendi");
        return sprites.ToArray();
    }

    private static Sprite LoadSingleSprite(string assetPath)
    {
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (Object obj in all)
        {
            if (obj is Sprite sp) return sp;
        }
        Debug.LogWarning($"[ShamanAnimationDataBuilder] Sprite yüklenemedi: {assetPath}");
        return null;
    }

    /// <summary>
    /// "SpriteSheet_12" → 12. Sayı yoksa -1.
    /// </summary>
    private static int ExtractTrailingNumber(string name)
    {
        int i = name.Length - 1;
        while (i >= 0 && char.IsDigit(name[i])) i--;
        string numPart = name.Substring(i + 1);
        return (numPart.Length > 0 && int.TryParse(numPart, out int n)) ? n : -1;
    }

    private static Sprite[] Trim(Sprite[] arr, int count)
    {
        if (arr.Length <= count) return arr;
        var result = new Sprite[count];
        System.Array.Copy(arr, result, count);
        return result;
    }
}
