using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.Capture
{
    /// <summary>
    /// Mengelola fitur dokumentasi tangkapan layar (Screen Capture) AR:
    /// - Menyembunyikan seluruh UI gameplay saat memotret.
    /// - Menampilkan overlay watermark resmi (Logo AR Klinik Nusantara, badge SDG 3 & SDG 4).
    /// - Menampilkan pop-up preview foto dengan pesan perayaan "Aku Paham P3K Dasar".
    /// - Menyimpan foto ke galeri/penyimpanan lokal.
    /// </summary>
    public class ARScreenCaptureManager : MonoBehaviour
    {
        public static ARScreenCaptureManager Instance { get; private set; }

        [Header("Tombol Pemicu Kamera")]
        [SerializeField] private Button capturePhotoButton;

        [Header("Grup UI yang Disembunyikan Saat Foto")]
        [Tooltip("Daftar elemen UI yang harus disembunyikan sementara saat foto diambil")]
        [SerializeField] private List<GameObject> gameplayUIElementsToHide = new List<GameObject>();

        [Header("Overlay Watermark Edukasi (Hanya Muncul Saat Foto)")]
        [Tooltip("Panel watermark resmi dengan Logo, badge SDG 3 & SDG 4")]
        [SerializeField] private GameObject watermarkOverlayRoot;

        [Header("Modal Preview & Simpan")]
        [SerializeField] private GameObject previewModalRoot;
        [SerializeField] private RawImage previewRawImage;
        [SerializeField] private TextMeshProUGUI celebrationText;
        [SerializeField] private Button saveToGalleryButton;
        [SerializeField] private Button closePreviewButton;
        [SerializeField] private TextMeshProUGUI saveStatusNotificationText;

        [Header("Suara Shutter Kamera")]
        [SerializeField] private AudioClip cameraShutterClip;
        [SerializeField] private AudioSource audioSource;

        private Texture2D capturedPhotoTexture;
        private byte[] capturedPngBytes;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (capturePhotoButton != null)
            {
                capturePhotoButton.onClick.AddListener(TriggerCapture);
            }

            if (saveToGalleryButton != null)
            {
                saveToGalleryButton.onClick.AddListener(SavePhotoToDevice);
            }

            if (closePreviewButton != null)
            {
                closePreviewButton.onClick.AddListener(ClosePreview);
            }

            if (watermarkOverlayRoot != null)
            {
                watermarkOverlayRoot.SetActive(false);
            }

            ClosePreview();
        }

        public void TriggerCapture()
        {
            StartCoroutine(CaptureRoutine());
        }

        private IEnumerator CaptureRoutine()
        {
            // 1. Putar suara shutter kamera
            if (cameraShutterClip != null)
            {
                if (audioSource != null)
                {
                    audioSource.PlayOneShot(cameraShutterClip);
                }
                else if (ARKlinikNusantara.Managers.AudioManager.Instance != null)
                {
                    ARKlinikNusantara.Managers.AudioManager.Instance.PlaySFX(cameraShutterClip);
                }
            }

            // 2. Sembunyikan semua UI gameplay
            SetGameplayUIVisible(false);

            // 3. Tampilkan frame watermark resmi
            if (watermarkOverlayRoot != null)
            {
                watermarkOverlayRoot.SetActive(true);
            }

            // Tunggu hingga akhir frame agar semua perubahan render digambar
            yield return new WaitForEndOfFrame();

            // 4. Ambil tangkapan layar ke Texture2D
            if (capturedPhotoTexture != null)
            {
                Destroy(capturedPhotoTexture);
            }

            capturedPhotoTexture = ScreenCapture.CaptureScreenshotAsTexture();
            capturedPngBytes = capturedPhotoTexture.EncodeToPNG();

            // 5. Matikan watermark overlay
            if (watermarkOverlayRoot != null)
            {
                watermarkOverlayRoot.SetActive(false);
            }

            // 6. Munculkan kembali UI gameplay
            SetGameplayUIVisible(true);

            // 7. Buka modal preview hasil jepretan
            OpenPreviewModal();
        }

        private void SetGameplayUIVisible(bool isVisible)
        {
            for (int i = 0; i < gameplayUIElementsToHide.Count; i++)
            {
                if (gameplayUIElementsToHide[i] != null)
                {
                    gameplayUIElementsToHide[i].SetActive(isVisible);
                }
            }
        }

        private void OpenPreviewModal()
        {
            if (previewModalRoot != null)
            {
                previewModalRoot.SetActive(true);
            }

            if (previewRawImage != null && capturedPhotoTexture != null)
            {
                previewRawImage.texture = capturedPhotoTexture;
            }

            if (celebrationText != null)
            {
                celebrationText.text = "<b>Pertolongan Pertama Selesai!</b>\nAku Paham P3K Dasar & Obat Alami Nusantara.";
            }

            ClearStatusNotification();
        }

        public void ClosePreview()
        {
            if (previewModalRoot != null)
            {
                previewModalRoot.SetActive(false);
            }
            ClearStatusNotification();
        }

        /// <summary>
        /// Menyimpan foto ke penyimpanan lokal atau galeri perangkat Android.
        /// </summary>
        public void SavePhotoToDevice()
        {
            if (capturedPngBytes == null || capturedPngBytes.Length == 0)
            {
                ShowStatusNotification("Gagal: Foto tidak valid.", true);
                return;
            }

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"ARKlinik_{timestamp}.png";

            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                // Coba simpan ke folder Pictures umum Android jika didukung atau persistentDataPath
                string picturesDir = "/storage/emulated/0/Pictures/ARKlinikNusantara";
                if (!Directory.Exists(picturesDir))
                {
                    Directory.CreateDirectory(picturesDir);
                }
                string savePath = Path.Combine(picturesDir, fileName);
                File.WriteAllBytes(savePath, capturedPngBytes);

                // Memicu Android Media Scanner agar foto langsung muncul di aplikasi Galeri HP
                TriggerAndroidMediaScan(savePath);

                ShowStatusNotification($"Foto berhasil disimpan ke Galeri HP!\n(Pictures/ARKlinikNusantara)", false);
                Debug.Log($"[ARCapture] Foto disimpan ke Galeri Android: {savePath}");
                return;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ARCapture] Fallback ke persistentDataPath karena: {ex.Message}");
            }
            #endif

            // Fallback penyimpanan standar aman di persistentDataPath
            try
            {
                string fallbackPath = Path.Combine(Application.persistentDataPath, fileName);
                File.WriteAllBytes(fallbackPath, capturedPngBytes);
                ShowStatusNotification($"Foto berhasil disimpan!\nFile: {fileName}", false);
                Debug.Log($"[ARCapture] Foto disimpan ke: {fallbackPath}");
            }
            catch (Exception ex)
            {
                ShowStatusNotification($"Gagal menyimpan foto: {ex.Message}", true);
                Debug.LogError($"[ARCapture] Gagal simpan foto: {ex.Message}");
            }
        }

        #if UNITY_ANDROID && !UNITY_EDITOR
        private void TriggerAndroidMediaScan(string filePath)
        {
            try
            {
                using (var unityClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityClass.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var mediaScannerConnection = new AndroidJavaClass("android.media.MediaScannerConnection"))
                {
                    mediaScannerConnection.CallStatic("scanFile", currentActivity, new string[] { filePath }, new string[] { "image/png" }, null);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ARCapture] Gagal memindai media scanner: {ex.Message}");
            }
        }
        #endif

        private void ShowStatusNotification(string msg, bool isError)
        {
            if (saveStatusNotificationText != null)
            {
                var theme = ARKlinikNusantara.Data.UIThemeData.LoadDefault();
                saveStatusNotificationText.gameObject.SetActive(true);
                saveStatusNotificationText.color = theme != null
                    ? (isError ? theme.warningTitleRed : theme.successTextGreen)
                    : (isError ? Color.red : Color.green);
                saveStatusNotificationText.text = msg;
            }
        }

        private void ClearStatusNotification()
        {
            if (saveStatusNotificationText != null)
            {
                saveStatusNotificationText.gameObject.SetActive(false);
                saveStatusNotificationText.text = "";
            }
        }

        private void OnDestroy()
        {
            if (capturedPhotoTexture != null)
            {
                Destroy(capturedPhotoTexture);
            }
        }
    }
}
