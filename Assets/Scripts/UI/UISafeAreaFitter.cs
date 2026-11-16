using UnityEngine;
using UnityEngine.UI;

namespace ARKlinikNusantara.UI
{
    /// <summary>
    /// Menyesuaikan RectTransform kontainer UI terhadap Screen.safeArea agar konten dan tombol
    /// tidak tertutup notch, lubang kamera, atau gesture bar di bagian atas/bawah layar.
    /// Dipasang pada SafeContent anak panel penuh layar sehingga latar gelap tetap mengisi layar 100%.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UISafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool applyLeft = true;
        [SerializeField] private bool applyRight = true;
        [SerializeField] private bool applyTop = true;
        [SerializeField] private bool applyBottom = true;

        private RectTransform rectTransform;
        private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private Vector2Int lastScreenSize = new Vector2Int(-1, -1);
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(true);
        }

        private void OnEnable()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(true);
        }

        private void Update()
        {
            ApplySafeArea(false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!gameObject.activeInHierarchy) return;
            ApplySafeArea(true);
        }

        public void ApplySafeArea(bool force = false)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null) return;

            int screenW = Screen.width;
            int screenH = Screen.height;
            if (screenW <= 0 || screenH <= 0) return;

            Rect safeArea = Screen.safeArea;
            ScreenOrientation orientation = Screen.orientation;

            // Clamp ke batas layar agar Device Simulator / transisi orientasi tidak menghasilkan anchor invalid
            float minX = Mathf.Clamp(safeArea.x, 0f, screenW);
            float minY = Mathf.Clamp(safeArea.y, 0f, screenH);
            float maxX = Mathf.Clamp(safeArea.x + safeArea.width, minX, screenW);
            float maxY = Mathf.Clamp(safeArea.y + safeArea.height, minY, screenH);
            Rect clamped = new Rect(minX, minY, maxX - minX, maxY - minY);

            var currentSize = new Vector2Int(screenW, screenH);
            if (!force && clamped == lastSafeArea && currentSize == lastScreenSize && orientation == lastOrientation)
            {
                return;
            }

            lastSafeArea = clamped;
            lastScreenSize = currentSize;
            lastOrientation = orientation;

            Vector2 anchorMin = new Vector2(
                applyLeft ? clamped.xMin / screenW : 0f,
                applyBottom ? clamped.yMin / screenH : 0f
            );
            Vector2 anchorMax = new Vector2(
                applyRight ? clamped.xMax / screenW : 1f,
                applyTop ? clamped.yMax / screenH : 1f
            );

            // Hindari anchor terbalik saat viewport editor sangat kecil
            if (anchorMax.x <= anchorMin.x || anchorMax.y <= anchorMin.y)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
            }

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            if (Application.isPlaying)
            {
                LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            }
        }
    }
}
