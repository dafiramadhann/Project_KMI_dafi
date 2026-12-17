// [DITANDAI UNTUK DIHAPUS - TAHAP A1] Digantikan sepenuhnya oleh TeacherDashboardController.cs.
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Storage;

    /// <summary>
    /// Panel evaluasi metrik pencapaian SDG untuk guru, penguji, atau evaluasi mandiri siswa:
    /// - SDG 4 (Pendidikan Berkualitas): Jumlah bahan dipelajari dan persentase kelengkapan ensiklopedia.
    /// - SDG 3 (Kesehatan yang Baik & Kesejahteraan): Akurasi prosedur penanganan tepat dan pemahaman rujukan medis faskes.
    /// Dilengkapi tombol reset sesi dengan konfirmasi dialog.
    /// </summary>
    public class SDGReportUI : MonoBehaviour
    {
        [Header("Komponen Panel Utama")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button closeButton;

        [Header("Evaluasi SDG 4 (Pendidikan Berkualitas)")]
        [Tooltip("Menampilkan: Bahan Dipelajari (X / Total)")]
        [SerializeField] private TextMeshProUGUI sdg4ItemsDiscoveredText;

        [Tooltip("Menampilkan persentase kelengkapan ensiklopedia")]
        [SerializeField] private TextMeshProUGUI sdg4CompletionRateText;

        [Tooltip("Slider visual kelengkapan ensiklopedia")]
        [SerializeField] private Slider sdg4ProgressBar;

        [Header("Evaluasi SDG 3 (Kesehatan yang Baik)")]
        [Tooltip("Menampilkan tingkat akurasi kepatuhan prosedur medis (%)")]
        [SerializeField] private TextMeshProUGUI sdg3CorrectProcedureRateText;

        [Tooltip("Menampilkan jumlah kasus yang berhasil ditangani sesuai standar")]
        [SerializeField] private TextMeshProUGUI sdg3CasesHandledText;

        [Tooltip("Menampilkan kasus rujukan medis yang berhasil dipahami/dikenali")]
        [SerializeField] private TextMeshProUGUI sdg3ReferralCasesText;

        [Header("Reset Sesi Pembelajaran")]
        [SerializeField] private Button resetSessionButton;
        [SerializeField] private GameObject resetConfirmationModal;
        [SerializeField] private Button confirmResetButton;
        [SerializeField] private Button cancelResetButton;

        private bool isInitialized = false;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (panelRoot == null) panelRoot = gameObject;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Hide);
                closeButton.onClick.AddListener(Hide);
            }

            if (resetSessionButton != null)
            {
                resetSessionButton.onClick.RemoveListener(OpenResetConfirmModal);
                resetSessionButton.onClick.AddListener(OpenResetConfirmModal);
            }

            if (confirmResetButton != null)
            {
                confirmResetButton.onClick.RemoveListener(ExecuteResetProgress);
                confirmResetButton.onClick.AddListener(ExecuteResetProgress);
            }

            if (cancelResetButton != null)
            {
                cancelResetButton.onClick.RemoveListener(CloseResetConfirmModal);
                cancelResetButton.onClick.AddListener(CloseResetConfirmModal);
            }
        }

        public void Show()
        {
            EnsureInitialized();
            if (panelRoot != null) panelRoot.SetActive(true);
            CloseResetConfirmModal();
            RefreshReport();
        }

        public void Hide()
        {
            EnsureInitialized();
            if (panelRoot != null) panelRoot.SetActive(false);
            CloseResetConfirmModal();
        }

        /// <summary>
        /// Mengambil metrik aktual dari InventoryEncyclopediaManager dan menampilkannya secara terstruktur.
        /// </summary>
        public void RefreshReport()
        {
            var manager = InventoryEncyclopediaManager.Instance;
            if (manager == null) return;

            SDGMetricsData metrics = manager.Metrics;
            int totalItemsInGame = manager.AllAvailableItems != null ? manager.AllAvailableItems.Count : 0;
            int discoveredCount = metrics.itemsDiscovered;

            // 1. Perhitungan SDG 4 (Pendidikan Berkualitas)
            float encyclopediaPercentage = totalItemsInGame > 0 
                ? ((float)discoveredCount / totalItemsInGame) * 100f 
                : 0f;

            if (sdg4ItemsDiscoveredText != null)
            {
                sdg4ItemsDiscoveredText.text = $"<b>Bahan Dipelajari:</b> {discoveredCount} / {totalItemsInGame}";
            }

            if (sdg4CompletionRateText != null)
            {
                sdg4CompletionRateText.text = $"<b>Kelengkapan Ensiklopedia:</b> {encyclopediaPercentage:0.0}%";
            }

            if (sdg4ProgressBar != null)
            {
                sdg4ProgressBar.value = encyclopediaPercentage / 100f;
            }

            // 2. Perhitungan SDG 3 (Kesehatan yang Baik)
            if (sdg3CorrectProcedureRateText != null)
            {
                int totalAttempts = metrics.totalCorrectActions + metrics.totalMistakesMade;
                if (totalAttempts <= 0)
                {
                    sdg3CorrectProcedureRateText.text = "<b>Akurasi Prosedur P3K:</b> -";
                }
                else
                {
                    string rateColor = metrics.correctProcedureRate >= 75f ? "#1E6B43" : (metrics.correctProcedureRate >= 50f ? "#8A5600" : "#991B1B");
                    sdg3CorrectProcedureRateText.text = $"<b>Akurasi Prosedur P3K:</b> <color={rateColor}>{metrics.correctProcedureRate:0.0}%</color>";
                }
            }

            if (sdg3CasesHandledText != null)
            {
                sdg3CasesHandledText.text = $"<b>Kasus Ditangani Tepat:</b> {metrics.casesHandledCorrectly}";
            }

            if (sdg3ReferralCasesText != null)
            {
                sdg3ReferralCasesText.text = $"<b>Pemahaman Rujukan Medis:</b> {metrics.referralCasesRecognized}";
            }
        }

        private void OpenResetConfirmModal()
        {
            if (resetConfirmationModal != null)
            {
                resetConfirmationModal.SetActive(true);
            }
        }

        private void CloseResetConfirmModal()
        {
            if (resetConfirmationModal != null)
            {
                resetConfirmationModal.SetActive(false);
            }
        }

        private void ExecuteResetProgress()
        {
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.ResetAllProgress();
            }

            CloseResetConfirmModal();
            RefreshReport();
        }
    }
}
