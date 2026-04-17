using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// SpriteAnimationDataConfig için custom editor.
/// Her yöne sprite sheet sürükleyip "Doldur" butonu ile Sprite[] diziyi otomatik doldurur.
/// "SO Oluştur" butonu ile SpriteAnimationData asset'i üretir.
/// </summary>
[CustomEditor(typeof(SpriteAnimationDataConfig))]
public class SpriteAnimationDataConfigEditor : Editor
{
    // Geçici sheet referansları: key = "clipIndex_dirName"
    private readonly Dictionary<string, Texture2D> _sheetSources = new Dictionary<string, Texture2D>();

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SpriteAnimationDataConfig config = (SpriteAnimationDataConfig)target;

        // ── Üst alanlar ──
        EditorGUILayout.PropertyField(serializedObject.FindProperty("outputAssetName"));
        EditorGUILayout.Space(6);

        // ── Klipler ──
        SerializedProperty clipsArr = serializedObject.FindProperty("clips");
        EditorGUILayout.LabelField("Klipler", EditorStyles.boldLabel);

        if (clipsArr != null)
        {
            for (int i = 0; i < clipsArr.arraySize; i++)
            {
                SerializedProperty clipProp = clipsArr.GetArrayElementAtIndex(i);
                string clipName = clipProp.FindPropertyRelative("clipName").stringValue;

                EditorGUILayout.BeginVertical(GUI.skin.box);

                // Klip header
                EditorGUILayout.BeginHorizontal();
                clipProp.isExpanded = EditorGUILayout.Foldout(clipProp.isExpanded,
                    $"[{i}]  {(string.IsNullOrEmpty(clipName) ? "isimsiz" : clipName)}", true, EditorStyles.foldoutHeader);
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("✕", GUILayout.Width(24)))
                {
                    clipsArr.DeleteArrayElementAtIndex(i);
                    serializedObject.ApplyModifiedProperties();
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();

                if (clipProp.isExpanded)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(clipProp.FindPropertyRelative("clipName"));
                    EditorGUILayout.PropertyField(clipProp.FindPropertyRelative("frameRate"));
                    EditorGUILayout.PropertyField(clipProp.FindPropertyRelative("loop"));
                    EditorGUILayout.Space(4);

                    // Her yön için sheet helper + sprite array
                    DrawDirectionField(clipProp, i, "front", "Ön (Front)");
                    DrawDirectionField(clipProp, i, "back",  "Arka (Back)");
                    DrawDirectionField(clipProp, i, "side",  "Yan Sol (Side)");
                    DrawDirectionField(clipProp, i, "right", "Yan Sağ (Right) — doldurursan 4 yön");

                    // Özet
                    if (config.clips != null && i < config.clips.Length)
                    {
                        var cc = config.clips[i];
                        int dir = cc.ResolvedDirectionCount();
                        int fpd = FPD(cc);
                        string label = dir switch {
                            0 => "⚠ Frame yok",
                            1 => $"Yönsüz — {fpd} frame",
                            2 => $"2 yön — {fpd} kare/yön",
                            3 => $"3 yön (flipX) — {fpd} kare/yön",
                            4 => $"4 yön — {fpd} kare/yön",
                            _ => ""
                        };
                        EditorGUILayout.HelpBox(label, dir == 0 ? MessageType.Warning : MessageType.Info);
                    }

                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(2);
            }
        }

        // Klip ekle butonu
        EditorGUILayout.Space(4);
        if (GUILayout.Button("+ Klip Ekle"))
        {
            clipsArr.arraySize++;
            var newClip = clipsArr.GetArrayElementAtIndex(clipsArr.arraySize - 1);
            newClip.FindPropertyRelative("clipName").stringValue = "Idle";
            newClip.FindPropertyRelative("frameRate").floatValue = 12f;
            newClip.FindPropertyRelative("loop").boolValue = true;
        }

        serializedObject.ApplyModifiedProperties();

        // ── SO Oluştur ──
        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("─────────────────────────────", EditorStyles.centeredGreyMiniLabel);
        GUI.backgroundColor = new Color(0.4f, 0.85f, 0.4f);
        if (GUILayout.Button("▶  SpriteAnimationData SO Oluştur", GUILayout.Height(36)))
            BuildSO(config);
        GUI.backgroundColor = Color.white;
    }

    // ── Yön alanı: sprite array + sheet helper ──
    private void DrawDirectionField(SerializedProperty clipProp, int clipIndex, string fieldName, string label)
    {
        SerializedProperty arrProp = clipProp.FindPropertyRelative(fieldName);
        string key = $"{clipIndex}_{fieldName}";

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        // Array alanı
        EditorGUILayout.PropertyField(arrProp, new GUIContent(label), true);

        // Sheet helper satırı
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("  Sheet'ten doldur:", GUILayout.Width(120));

        if (!_sheetSources.ContainsKey(key)) _sheetSources[key] = null;
        _sheetSources[key] = (Texture2D)EditorGUILayout.ObjectField(
            _sheetSources[key], typeof(Texture2D), false, GUILayout.ExpandWidth(true));

        GUI.enabled = _sheetSources[key] != null;
        GUI.backgroundColor = new Color(0.5f, 0.75f, 1f);
        if (GUILayout.Button("↓ Doldur", GUILayout.Width(70)))
        {
            FillFromSheet(arrProp, _sheetSources[key]);
            serializedObject.ApplyModifiedProperties();
        }
        GUI.backgroundColor = Color.white;
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space(2);
    }

    // ── Sheet'teki tüm sub-sprite'ları array'e doldur ──
    private static void FillFromSheet(SerializedProperty arrProp, Texture2D sheet)
    {
        if (sheet == null) return;

        string path = AssetDatabase.GetAssetPath(sheet);
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);

        var sprites = new List<Sprite>();
        foreach (Object obj in all)
            if (obj is Sprite sp) sprites.Add(sp);

        if (sprites.Count == 0)
        {
            EditorUtility.DisplayDialog("Hata",
                "Bu texture'da sub-sprite bulunamadı.\n" +
                "Sprite Editor'da 'Multiple' moduna alıp slice ettiğinden emin ol.",
                "Tamam");
            return;
        }

        // İsme göre numerik sırala
        sprites.Sort((a, b) =>
        {
            int na = TrailingNum(a.name), nb = TrailingNum(b.name);
            return (na >= 0 && nb >= 0) ? na.CompareTo(nb)
                : string.Compare(a.name, b.name, System.StringComparison.Ordinal);
        });

        arrProp.arraySize = sprites.Count;
        for (int i = 0; i < sprites.Count; i++)
            arrProp.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    private static int TrailingNum(string name)
    {
        int i = name.Length - 1;
        while (i >= 0 && char.IsDigit(name[i])) i--;
        string n = name.Substring(i + 1);
        return (n.Length > 0 && int.TryParse(n, out int v)) ? v : -1;
    }

    private static int FPD(SpriteAnimationDataConfig.ClipConfig clip)
    {
        int dirCount = clip.ResolvedDirectionCount();
        if (dirCount <= 1) return clip.front != null ? clip.front.Length : 0;
        int fpd = clip.front != null ? clip.front.Length : 0;
        if (clip.back  != null && clip.back.Length  > 0) fpd = Mathf.Min(fpd, clip.back.Length);
        if (clip.side  != null && clip.side.Length  > 0) fpd = Mathf.Min(fpd, clip.side.Length);
        if (clip.right != null && clip.right.Length > 0) fpd = Mathf.Min(fpd, clip.right.Length);
        return fpd;
    }

    private static void BuildSO(SpriteAnimationDataConfig config)
    {
        if (config.clips == null || config.clips.Length == 0)
        {
            EditorUtility.DisplayDialog("Hata", "Hiç klip tanımlanmamış!", "Tamam");
            return;
        }

        string configPath = AssetDatabase.GetAssetPath(config);
        string folder     = Path.GetDirectoryName(configPath);
        string outputName = string.IsNullOrEmpty(config.outputAssetName) ? "AnimData" : config.outputAssetName;
        string outputPath = $"{folder}/{outputName}.asset";

        SpriteAnimationData data = AssetDatabase.LoadAssetAtPath<SpriteAnimationData>(outputPath);
        bool isNew = (data == null);
        if (isNew) data = ScriptableObject.CreateInstance<SpriteAnimationData>();

        var builtClips = new SpriteAnimClip[config.clips.Length];
        bool hasWarning = false;

        for (int i = 0; i < config.clips.Length; i++)
        {
            var cc  = config.clips[i];
            int dir = cc.ResolvedDirectionCount();
            if (dir == 0) { hasWarning = true; Debug.LogWarning($"[AnimConfig] '{cc.clipName}' frame yok."); }

            builtClips[i] = new SpriteAnimClip
            {
                clipName       = cc.clipName,
                frames         = cc.BuildFrames(),
                frameRate      = cc.frameRate,
                loop           = cc.loop,
                directionCount = Mathf.Max(1, dir)
            };
        }

        data.clips = builtClips;
        if (isNew) AssetDatabase.CreateAsset(data, outputPath);
        else       EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string summary = $"Oluşturuldu:\n{outputPath}\n\n";
        foreach (var c in data.clips)
            summary += $"• {c.clipName}: {c.frames.Length} frame, {c.directionCount} yön\n";
        if (hasWarning) summary += "\n⚠ Bazı klipler frame içermiyordu.";

        Debug.Log($"[AnimConfig] {summary}");
        EditorUtility.DisplayDialog("Tamamlandı", summary, "Tamam");
        Selection.activeObject = data;
        EditorGUIUtility.PingObject(data);
    }
}
