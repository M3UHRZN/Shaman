using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Basit test script'i - kule yerleştirme sistemini test etmek için.
/// Sayı tuşlarıyla kule seç, B ile build mode aç/kapa.
/// </summary>
public class BuildingTestInput : MonoBehaviour
{
    [Header("Test Ayarları")]
    [SerializeField] private TowerData[] testTowers;
    
    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        
        // B ile build mode aç/kapa
        if (keyboard.bKey.wasPressedThisFrame)
        {
            if (BuildingManager.Instance.IsBuilding)
            {
                BuildingManager.Instance.CancelBuilding();

                #if UNITY_EDITOR
                Debug.Log("Build mode kapatıldı");
                #endif
            }
            else if (testTowers.Length > 0)
            {
                BuildingManager.Instance.StartBuilding(testTowers[0]);

                #if UNITY_EDITOR
                Debug.Log("Build mode açıldı");
                #endif
            }
        }

        // 1-9 tuşlarıyla kule seç
        for (int i = 0; i < 9 && i < testTowers.Length; i++)
        {
            if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
            {
                BuildingManager.Instance.StartBuilding(testTowers[i]);

                #if UNITY_EDITOR
                Debug.Log($"Kule seçildi: {testTowers[i].towerName}");
                #endif
            }
        }
    }
}
