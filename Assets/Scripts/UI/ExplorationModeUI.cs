using UnityEngine;
using UnityEngine.UI;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.AR;
    using ARKlinikNusantara.Managers;

    /// <summary>
    /// Mengontrol navigasi, kontrol rotasi sudut pandang kamera, dan UI HUD pada Mode Pencarian Bahan (Exploration Mode).
    /// Bekerja optimal di Android Mobile (Touch / Swipe / XR Origin) maupun Unity Editor Simulator (Keyboard Q/E/Panah & Tombol UI).
    /// </summary>
    public class ExplorationModeUI : MonoBehaviour
    {
        [Header("Tombol Navigasi")]
        [Tooltip("Tombol untuk kembali ke menu utama")]
        [SerializeField] private Button backToMainMenuButton;

        [Header("Kontrol Rotasi Sudut Pandang (Aksesibilitas Siswa)")]
        [Tooltip("Tombol putar sudut pandang ke kiri (-45 derajat)")]
        [SerializeField] private Button rotateLeftButton;

        [Tooltip("Tombol putar sudut pandang ke kanan (+45 derajat)")]
        [SerializeField] private Button rotateRightButton;

        [Tooltip("Tombol pintar mengarahkan kamera langsung menghadap ke bahan terdekat")]
        [SerializeField] private Button faceTargetButton;

        [Tooltip("Tombol menyebar ulang posisi bahan di sekitar pemain")]
        [SerializeField] private Button respawnItemsButton;

        [Header("Referensi Pelacak Bahan")]
        [SerializeField] private ARItemTracker itemTracker;

        private Vector2 touchSwipeStartPos;
        private bool isSwiping = false;

        private void Awake()
        {
            WireButtons();
        }

        private void OnEnable()
        {
            WireButtons();
        }

        private void Start()
        {
            WireButtons();
            if (itemTracker == null)
            {
                itemTracker = FindAnyObjectByType<ARItemTracker>();
            }
        }

        private Transform FindSafeChild(string relativePath)
        {
            return transform.Find(relativePath) ?? transform.Find($"SafeContent/{relativePath}");
        }

        private void WireButtons()
        {
            if (backToMainMenuButton == null)
            {
                var btn = FindSafeChild("ExploreTopCard/Btn_KembaliMenu")?.GetComponent<Button>();
                if (btn != null) backToMainMenuButton = btn;
            }

            if (rotateLeftButton == null)
            {
                var btn = FindSafeChild("ExploreRotationControls/Btn_RotateLeft")?.GetComponent<Button>();
                if (btn != null) rotateLeftButton = btn;
            }

            if (rotateRightButton == null)
            {
                var btn = FindSafeChild("ExploreRotationControls/Btn_RotateRight")?.GetComponent<Button>();
                if (btn != null) rotateRightButton = btn;
            }

            if (faceTargetButton == null)
            {
                var btn = FindSafeChild("ExploreRotationControls/Btn_FaceTarget")?.GetComponent<Button>();
                if (btn != null) faceTargetButton = btn;
            }

            if (respawnItemsButton == null)
            {
                var btn = FindSafeChild("ExploreTopCard/Btn_RespawnItems")?.GetComponent<Button>() ??
                          FindSafeChild("ExploreRotationControls/Btn_RespawnItems")?.GetComponent<Button>();
                if (btn != null) respawnItemsButton = btn;
            }

            if (backToMainMenuButton != null)
            {
                backToMainMenuButton.onClick.RemoveListener(OnBackClicked);
                backToMainMenuButton.onClick.AddListener(OnBackClicked);
            }

            if (rotateLeftButton != null)
            {
                rotateLeftButton.onClick.RemoveAllListeners();
                rotateLeftButton.onClick.AddListener(() => RotateCamera(-45f));
            }

            if (rotateRightButton != null)
            {
                rotateRightButton.onClick.RemoveAllListeners();
                rotateRightButton.onClick.AddListener(() => RotateCamera(45f));
            }

            if (faceTargetButton != null)
            {
                faceTargetButton.onClick.RemoveAllListeners();
                faceTargetButton.onClick.AddListener(FaceNearestPlant);
            }

            if (respawnItemsButton != null)
            {
                respawnItemsButton.onClick.RemoveAllListeners();
                respawnItemsButton.onClick.AddListener(RespawnItemsAroundPlayer);
            }
        }

        private void RespawnItemsAroundPlayer()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSFX();
            var spawner = FindAnyObjectByType<ARWorldItemSpawner>();
            if (spawner != null)
            {
                spawner.SpawnItemsInWorld();
            }
            FaceNearestPlant();
        }

        private void Update()
        {
            HandleSwipeToRotate();
        }

        /// <summary>
        /// Mendukung geser layar (Touch Swipe) dengan satu jari untuk memutar sudut pandang AR di Android & Editor.
        /// Mengabaikan sentuhan jika berada di atas tombol atau modal UI.
        /// </summary>
        private void HandleSwipeToRotate()
        {
            // 1. Sentuhan Layar Mobile (Android)
            if (Input.touchSupported && Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);

                if (t.phase == TouchPhase.Began)
                {
                    if (!ARInputWrapper.IsPointerOverInteractiveUI(t.position))
                    {
                        isSwiping = true;
                        touchSwipeStartPos = t.position;
                    }
                    else
                    {
                        isSwiping = false;
                    }
                }
                else if (t.phase == TouchPhase.Moved && isSwiping)
                {
                    float deltaX = t.deltaPosition.x;
                    if (Mathf.Abs(deltaX) > 0.5f)
                    {
                        RotateCamera(deltaX * 0.25f, false);
                    }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    isSwiping = false;
                }
            }
        }

        /// <summary>
        /// Memutar pandangan kamera sebesar deltaDegrees.
        /// Bekerja optimal di Unity Editor Simulator maupun perangkat mobile Android.
        /// </summary>
        public void RotateCamera(float deltaDegrees, bool playSfx = true)
        {
#if UNITY_EDITOR
            if (ARSimulationHelper.Instance != null)
            {
                ARSimulationHelper.Instance.RotateView(deltaDegrees);
            }
            else
            {
                RotateCameraDirectly(deltaDegrees);
            }
#else
            RotateCameraDirectly(deltaDegrees);
#endif
            if (playSfx && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }
        }

        private void RotateCameraDirectly(float deltaDegrees)
        {
            // Pada perangkat mobile Android dengan XR Origin (AR Foundation)
            var xrOrigin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null)
            {
                xrOrigin.transform.Rotate(0f, deltaDegrees, 0f, Space.World);
            }
            else
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    cam.transform.Rotate(0f, deltaDegrees, 0f, Space.World);
                }
            }
        }

        /// <summary>
        /// Fitur Aksesibilitas Pintar: Mengarahkan sudut pandang kamera langsung ke posisi bahan herbal terdekat.
        /// Sangat membantu siswa SD agar tidak kebingungan mencari bahan di ruang AR.
        /// </summary>
        public void FaceNearestPlant()
        {
            if (itemTracker == null)
            {
                itemTracker = FindAnyObjectByType<ARItemTracker>();
            }

            if (itemTracker != null && itemTracker.HasActiveTarget)
            {
                Vector3 targetPos = itemTracker.GetTargetWorldPosition();
#if UNITY_EDITOR
                if (ARSimulationHelper.Instance != null)
                {
                    ARSimulationHelper.Instance.LookAtPosition(targetPos);
                }
                else
                {
                    FaceTargetDirectly(targetPos);
                }
#else
                FaceTargetDirectly(targetPos);
#endif
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayButtonClickSFX();
                }

                Debug.Log($"[ExplorationModeUI] Menghadap langsung ke bahan: {itemTracker.GetTargetItemName()}");
            }
            else
            {
                Debug.Log("[ExplorationModeUI] Tidak ada target bahan aktif di sekitar.");
            }
        }

        private void FaceTargetDirectly(Vector3 targetPos)
        {
            var cam = Camera.main;
            if (cam == null) return;

            Vector3 toTarget = targetPos - cam.transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
            {
                float angle = Vector3.SignedAngle(cam.transform.forward, toTarget, Vector3.up);
                RotateCameraDirectly(angle);
            }
        }

        private void OnBackClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }

            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.ReturnToMainMenu();
            }
            else if (GameModeManager.Instance != null)
            {
                GameModeManager.Instance.LoadMainMenu();
            }
        }
    }
}
