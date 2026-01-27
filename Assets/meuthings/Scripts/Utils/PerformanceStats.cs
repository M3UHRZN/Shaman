using UnityEngine;

namespace Meuthings.Utils
{
    public class PerformanceStats : MonoBehaviour
    {
        [Header("Settings")]
        public bool show = true;
        public Color textColor = Color.green;
        [Range(10, 50)] public int fontSize = 20;

        private float _deltaTime = 0.0f;
        private string _hardwareInfo = "";

        private void Start()
        {
            // Donanım bilgisini bir kere al, sürekli sormaya gerek yok
            _hardwareInfo = $"GPU: {SystemInfo.graphicsDeviceName}\n" +
                            $"CPU: {SystemInfo.processorType}\n" +
                            $"RAM: {SystemInfo.systemMemorySize} MB\n" +
                            $"OS: {SystemInfo.operatingSystem}";
        }

        private void Update()
        {
            if (!show) return;
            _deltaTime += (Time.unscaledDeltaTime - _deltaTime) * 0.1f;
        }

        private void OnGUI()
        {
            if (!show) return;

            int w = Screen.width, h = Screen.height;
            
            GUIStyle style = new GUIStyle();
            Rect rect = new Rect(20, 20, w, h * 2 / 100);
            style.alignment = TextAnchor.UpperLeft;
            style.fontSize = fontSize;
            style.normal.textColor = textColor;
            style.fontStyle = FontStyle.Bold;

            // FPS Hesaplama
            float msec = _deltaTime * 1000.0f;
            float fps = 1.0f / _deltaTime;
            
            // Memory (Managed) - Kabaca oyunun kullandığı RAM (GC Alloc)
            long memory = System.GC.GetTotalMemory(false) / (1024 * 1024); // MB cinsinden

            string text = $"FPS: {fps:0.} ({msec:0.0} ms)\n" +
                          $"Mem: {memory} MB (Managed)\n\n" +
                          $"[Hardware]\n" +
                          $"{_hardwareInfo}";

            // Arkaya hafif siyah bir kutu atalım okunur olsun
            GUI.Box(new Rect(10, 10, 400, 220), "");
            GUI.Label(rect, text, style);
        }
    }
}
