// [DITANDAI UNTUK DIHAPUS - TAHAP A1] Digantikan sepenuhnya oleh TeacherDashboardController.cs.
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Storage;

    /// <summary>
    /// Menampilkan metrik pelaporan dampak pembelajaran SDG 3 (Kesehatan yang Baik) 
    /// dan SDG 4 (Pendidikan Berkualitas) untuk siswa.
    /// </summary>
    public class SessionStatsUI : MonoBehaviour
    {
        [Header("Komponen Panel")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button closeButton;

        [Header("Komponen Text Metrik SDG")]
        [Tooltip("Menampilkan jumlah bahan terbuka (SDG 4)")]
        [SerializeField] private TextMeshProUGUI itemsDiscoveredText;

        [Tooltip("Menampilkan kasus yang diselesaikan dengan benar")]
        [SerializeField] private TextMeshProUGUI casesHandledCorrectlyText;

        [Tooltip("Menampilkan akurasi prosedur penanganan (%)")]
        [SerializeField] private TextMeshProUGUI correctProcedureRateText;

        [Tooltip("Menampilkan pemahaman rujukan faskes/dokter (SDG 3)")]
        [SerializeField] private TextMeshProUGUI referralCasesRecognizedText;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }
        }

        public void Show()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshStats();
        }

        public void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void RefreshStats()
        {
            var manager = InventoryEncyclopediaManager.Instance;
            if (manager == null) return;

            SDGMetricsData metrics = manager.Metrics;

            if (itemsDiscoveredText != null)
            {
                int totalItems = manager.AllAvailableItems != null ? manager.AllAvailableItems.Count : 0;
                itemsDiscoveredText.text = $"Bahan Ditemukan: {metrics.itemsDiscovered} / {totalItems}";
            }

            if (casesHandledCorrectlyText != null)
            {
                casesHandledCorrectlyText.text = $"Kasus Ditangani Tepat: {metrics.casesHandledCorrectly}";
            }

            if (correctProcedureRateText != null)
            {
                int totalAttempts = metrics.totalCorrectActions + metrics.totalMistakesMade;
                correctProcedureRateText.text = totalAttempts <= 0
                    ? "Akurasi Prosedur: -"
                    : $"Akurasi Prosedur: {metrics.correctProcedureRate:0.0}%";
            }

            if (referralCasesRecognizedText != null)
            {
                referralCasesRecognizedText.text = $"Rujukan Medis Dipahami: {metrics.referralCasesRecognized}";
            }
        }
    }
}
