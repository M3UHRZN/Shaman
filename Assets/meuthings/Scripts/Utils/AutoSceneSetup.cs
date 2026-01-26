#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sahne yüklendiğinde veya editör açıldığında gerekli objeleri otomatik kurar.
/// </summary>
[InitializeOnLoad]
public class AutoSceneSetup
{
    static AutoSceneSetup()
    {
        EditorApplication.delayCall += SetupScene;
    }

    private static void SetupScene()
    {
        if (Application.isPlaying) return;

        // ObjectPool kontrolü
        var existing = GameObject.Find("ObjectPool");
        if (existing == null)
        {
            GameObject go = new GameObject("ObjectPool");
            go.AddComponent<SimpleObjectPool>();
            // Undo sistemine kaydet ki ctrl+z yapılabilsin
            Undo.RegisterCreatedObjectUndo(go, "Create ObjectPool");
            Debug.Log("[AutoSetup] 'ObjectPool' objesi otomatik oluşturuldu.");
        }
        else
        {
            if (existing.GetComponent<SimpleObjectPool>() == null)
            {
                Undo.AddComponent<SimpleObjectPool>(existing);
                Debug.Log("[AutoSetup] 'SimpleObjectPool' bileşeni eklendi.");
            }
        }
    }
}
#endif
