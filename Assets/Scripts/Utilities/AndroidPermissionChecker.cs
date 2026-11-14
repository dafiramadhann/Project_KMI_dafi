using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace ARKlinikNusantara.Utilities
{
    /// <summary>
    /// Mengelola verifikasi dan permintaan izin (runtime permissions) Kamera Android untuk ARCore.
    /// Dilengkapi dialog ramah anak sebelum meminta izin sistem, serta penanganan jika izin ditolak.
    /// </summary>
    public class AndroidPermissionChecker : MonoBehaviour
    {
        [Header("Dialog Permintaan Izin Awal (Pre-Permission Modal)")]
        [SerializeField] private GameObject permissionDialogRoot;
        [SerializeField] private TextMeshProUGUI dialogTitleText;
        [SerializeField] private TextMeshProUGUI dialogMessageText;
        [SerializeField] private Button grantPermissionButton;
        [SerializeField] private TextMeshProUGUI grantButtonText;

        [Header("Dialog Jika Izin Ditolak (Permission Denied Modal)")]
        [SerializeField] private GameObject deniedDialogRoot;
        [SerializeField] private TextMeshProUGUI deniedMessageText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button openSettingsButton;

        [Header("Aksi Lanjutan")]
        [Tooltip("Event / callback saat izin kamera berhasil diperoleh")]
        public UnityEngine.Events.UnityEvent onPermissionGranted;

        private void Start()
        {
            CheckCameraPermission();
        }

        public void CheckCameraPermission()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                OnPermissionSuccess();
            }
            else
            {
                ShowPrePermissionDialog();
            }
            #else
            // Di Unity Editor atau non-Android platform, langsung loloskan
            OnPermissionSuccess();
            #endif
        }

        private void ShowPrePermissionDialog()
        {
            if (permissionDialogRoot != null) permissionDialogRoot.SetActive(true);
            if (deniedDialogRoot != null) deniedDialogRoot.SetActive(false);

            if (dialogTitleText != null) dialogTitleText.text = "Izin Kamera Diperlukan";
            if (dialogMessageText != null)
            {
                dialogMessageText.text = "Aplikasi membutuhkan kamera untuk menampilkan klinik dan bahan obat di mejamu secara langsung!";
            }

            if (grantPermissionButton != null)
            {
                grantPermissionButton.onClick.RemoveAllListeners();
                grantPermissionButton.onClick.AddListener(RequestCameraPermission);
            }
        }

        private void RequestCameraPermission()
        {
            if (permissionDialogRoot != null) permissionDialogRoot.SetActive(false);

            #if UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(RequestPermissionCoroutine());
            #else
            OnPermissionSuccess();
            #endif
        }

        #if UNITY_ANDROID && !UNITY_EDITOR
        private IEnumerator RequestPermissionCoroutine()
        {
            var callbacks = new PermissionCallbacks();
            bool isGranted = false;
            bool isDenied = false;

            callbacks.PermissionGranted += (permName) =>
            {
                isGranted = true;
            };

            callbacks.PermissionDenied += (permName) =>
            {
                isDenied = true;
            };

            callbacks.PermissionDeniedAndDontAskAgain += (permName) =>
            {
                isDenied = true;
            };

            Permission.RequestUserPermission(Permission.Camera, callbacks);

            // Tunggu respon user
            float waitTimer = 0f;
            while (!isGranted && !isDenied && waitTimer < 5.0f)
            {
                waitTimer += Time.deltaTime;
                yield return null;
            }

            if (isGranted || Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                OnPermissionSuccess();
            }
            else
            {
                ShowDeniedDialog();
            }
        }
        #endif

        private void ShowDeniedDialog()
        {
            if (deniedDialogRoot != null) deniedDialogRoot.SetActive(true);

            if (deniedMessageText != null)
            {
                deniedMessageText.text = "Kamera tidak diizinkan. Mode Augmented Reality (AR) tidak dapat menampilkan meja periksa tanpa kamera.\n\nSilakan izinkan kamera untuk melanjutkan.";
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() =>
                {
                    deniedDialogRoot.SetActive(false);
                    ShowPrePermissionDialog();
                });
            }

            if (openSettingsButton != null)
            {
                openSettingsButton.onClick.RemoveAllListeners();
                openSettingsButton.onClick.AddListener(OpenAndroidAppSettings);
            }
        }

        private void OnPermissionSuccess()
        {
            if (permissionDialogRoot != null) permissionDialogRoot.SetActive(false);
            if (deniedDialogRoot != null) deniedDialogRoot.SetActive(false);

            Debug.Log("[AndroidPermissionChecker] Izin kamera aktif. Siap menjalankan ARCore.");
            onPermissionGranted?.Invoke();
        }

        /// <summary>
        /// Membuka halaman pengaturan aplikasi di OS Android jika izin kamera ditolak permanen ("Don't ask again").
        /// </summary>
        public void OpenAndroidAppSettings()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityClass.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = new AndroidJavaObject("android.content.Intent"))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                {
                    string packageName = currentActivity.Call<string>("getPackageName");
                    var uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", packageName, null);

                    intent.Call<AndroidJavaObject>("setAction", "android.settings.APPLICATION_DETAILS_SETTINGS");
                    intent.Call<AndroidJavaObject>("setData", uri);

                    currentActivity.Call("startActivity", intent);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AndroidPermissionChecker] Gagal membuka App Settings Android: {ex.Message}");
            }
            #else
            Debug.Log("[AndroidPermissionChecker] OpenAndroidAppSettings hanya berlaku di perangkat Android fisik.");
            #endif
        }
    }
}
