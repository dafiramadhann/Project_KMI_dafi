using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.AR;

    /// <summary>
    /// Mengontrol indikator visual panah penunjuk di tepi layar (Off-Screen Indicator / Spatial Radar).
    /// Menunjukkan arah dan jarak bahan terdekat jika berada di luar sudut pandang kamera pemain.
    /// Dilengkapi fitur aksesibilitas bantuan otomatis (Idle Hints) jika siswa kesulitan mencari bahan.
    /// </summary>
    public class SpatialRadarUI : MonoBehaviour
    {
        [Header("Referensi Tracker & Kamera")]
        [SerializeField] private ARItemTracker itemTracker;
        [SerializeField] private Camera arCamera;
        [SerializeField] private RectTransform canvasRect;

        [Header("Elemen UI Penunjuk (Pointer)")]
        [SerializeField] private RectTransform pointerRoot;
        [SerializeField] private Image arrowIcon;
        [SerializeField] private TextMeshProUGUI distanceHintText;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Batas Margin Layar")]
        [Tooltip("Jarak aman pointer dari tepi layar (dalam pixel)")]
        [SerializeField] private float screenEdgePadding = 65f;

        [Header("Pengaturan Aksesibilitas (Kemudahan Siswa SD)")]
        [Tooltip("Apakah petunjuk radar selalu aktif")]
        [SerializeField] private bool enableHints = true;

        [Tooltip("Waktu diam (dalam detik) sebelum bantuan radar otomatis menyala")]
        [SerializeField] private float autoHintIdleThreshold = 15f;

        [SerializeField] private float fadeSpeed = 5.0f;

        private float idleTimer = 0f;
        private Vector3 lastCameraRotation;
        private bool isAutoHintActive = false;

        public bool EnableHints
        {
            get => enableHints;
            set => enableHints = value;
        }

        private void Start()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (itemTracker == null) itemTracker = FindAnyObjectByType<ARItemTracker>();

            if (canvasRect == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas != null) canvasRect = canvas.GetComponent<RectTransform>();
            }

            if (canvasGroup == null && pointerRoot != null)
            {
                canvasGroup = pointerRoot.GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = pointerRoot.gameObject.AddComponent<CanvasGroup>();
            }

            if (arrowIcon != null)
            {
                if (arrowIcon.sprite == null)
                {
                    arrowIcon.sprite = Resources.Load<Sprite>("UI/ui_radar_arrow");
                }
                arrowIcon.preserveAspect = true;
            }

            if (arCamera != null)
            {
                lastCameraRotation = arCamera.transform.eulerAngles;
            }
        }

        private void Update()
        {
            UpdateIdleTimer();
            UpdateRadarPointer();
        }

        private void UpdateIdleTimer()
        {
            if (arCamera == null) return;

            // Deteksi apakah kamera bergerak/berputar
            float rotationDelta = Vector3.Distance(arCamera.transform.eulerAngles, lastCameraRotation);
            lastCameraRotation = arCamera.transform.eulerAngles;

            if (rotationDelta < 0.5f)
            {
                idleTimer += Time.deltaTime;
                if (idleTimer >= autoHintIdleThreshold)
                {
                    isAutoHintActive = true;
                }
            }
            else
            {
                idleTimer = 0f;
                // Jika user mulai aktif bergerak, reset flag auto hint jika opsi manual dimatikan
                if (!enableHints)
                {
                    isAutoHintActive = false;
                }
            }
        }

        private void UpdateRadarPointer()
        {
            if (pointerRoot == null || itemTracker == null || arCamera == null) return;

            bool shouldShowHints = enableHints || isAutoHintActive;

            if (!shouldShowHints || !itemTracker.HasActiveTarget)
            {
                FadeOut();
                return;
            }

            Vector3 targetWorldPos = itemTracker.GetTargetWorldPosition();
            Vector3 viewportPos = arCamera.WorldToViewportPoint(targetWorldPos);

            // Cek apakah objek berada di depan kamera dan di dalam viewport layar [0, 1]
            bool isBehindCamera = viewportPos.z < 0;
            bool isOnScreen = !isBehindCamera &&
                              viewportPos.x >= 0.1f && viewportPos.x <= 0.9f &&
                              viewportPos.y >= 0.1f && viewportPos.y <= 0.9f;

            if (isOnScreen)
            {
                // Siswa sudah menghadap langsung ke arah bahan -> sembunyikan panah penunjuk secara halus
                FadeOut();
            }
            else
            {
                // Bahan berada di luar jangkauan pandang kamera -> tampilkan panah di tepi layar
                FadeIn();
                PositionPointerOnScreenEdge(viewportPos, targetWorldPos, isBehindCamera);
            }
        }

        private void PositionPointerOnScreenEdge(Vector3 viewportPos, Vector3 targetWorldPos, bool isBehind)
        {
            // Jika objek berada di belakang kamera, balikkan koordinat proyeksi
            Vector2 screenPoint;
            if (isBehind)
            {
                viewportPos.x = 1f - viewportPos.x;
                viewportPos.y = 1f - viewportPos.y;
            }

            screenPoint = new Vector2(viewportPos.x * Screen.width, viewportPos.y * Screen.height);

            // Hitung posisi relatif terhadap pusat layar
            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dirFromCenter = (screenPoint - screenCenter).normalized;

            // Clamp posisi pointer di pinggir layar dengan padding
            float clampedX = Mathf.Clamp(screenPoint.x, screenEdgePadding, Screen.width - screenEdgePadding);
            float clampedY = Mathf.Clamp(screenPoint.y, screenEdgePadding, Screen.height - screenEdgePadding);

            pointerRoot.position = new Vector3(clampedX, clampedY, 0f);

            // Rotasikan panah mengikuti sudut relatif
            float angle = Mathf.Atan2(dirFromCenter.y, dirFromCenter.x) * Mathf.Rad2Deg;
            if (arrowIcon != null)
            {
                arrowIcon.rectTransform.rotation = Quaternion.Euler(0, 0, angle - 90f);
            }

            // Hitung teks panduan jarak & arah sederhana untuk anak SD
            UpdateDistanceHintText(targetWorldPos);
        }

        private void UpdateDistanceHintText(Vector3 targetWorldPos)
        {
            if (distanceHintText == null) return;

            float distance = itemTracker.DistanceToNearest;

            // Hitung arah relatif horizontal: Kanan, Kiri, atau Belakang
            Vector3 toTarget = (targetWorldPos - arCamera.transform.position).normalized;
            Vector3 cameraForward = arCamera.transform.forward;
            Vector3 cameraRight = arCamera.transform.right;

            float dotForward = Vector3.Dot(cameraForward, toTarget);
            float dotRight = Vector3.Dot(cameraRight, toTarget);

            string relativeDirection;
            if (dotForward < -0.3f)
            {
                relativeDirection = "di belakangmu";
            }
            else if (dotRight > 0.2f)
            {
                relativeDirection = "di kananmu";
            }
            else if (dotRight < -0.2f)
            {
                relativeDirection = "di kirimu";
            }
            else
            {
                relativeDirection = "di depanmu";
            }

            string itemName = itemTracker.GetTargetItemName();
            if (!string.IsNullOrEmpty(itemName))
            {
                distanceHintText.text = $"{itemName}\n{distance:0.1} m {relativeDirection}";
            }
            else
            {
                distanceHintText.text = $"{distance:0.1} m {relativeDirection}";
            }
        }

        private void FadeIn()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, Time.deltaTime * fadeSpeed);
            }
        }

        private void FadeOut()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, Time.deltaTime * fadeSpeed);
            }
        }
    }
}
