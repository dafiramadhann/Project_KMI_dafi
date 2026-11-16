using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Managers;

    /// <summary>
    /// Controller antarmuka Menu Utama (Main Menu) AR Klinik Nusantara.
    /// Mengelola pop-up disclaimer medis awal dan tombol navigasi utama.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Disclaimer Medis Pop-Up")]
        [Tooltip("Modal dialog peringatan medis awal")]
        [SerializeField] private GameObject medicalDisclaimerModal;

        [Tooltip("Tombol konfirmasi 'Saya Mengerti'")]
        [SerializeField] private Button confirmDisclaimerButton;

        [Tooltip("Teks isi disclaimer medis edukatif")]
        [SerializeField] private TextMeshProUGUI disclaimerContentText;

        [Tooltip("Centang jika ingin selalu menampilkan disclaimer setiap kali membuka aplikasi")]
        [SerializeField] private bool forceShowDisclaimerOnEveryLaunch = false;

        private const string DISCLAIMER_SHOWN_KEY = "MED_DISCLAIMER_ACCEPTED_V1";

        [Tooltip("Tombol pembuka disclaimer medis")]
        [SerializeField] private Button infoDisclaimerButton;

        [Header("Tombol Navigasi Mode Utama (Independen)")]
        [Tooltip("Tombol masuk ke Mode Pencarian Bahan Herbal/P3K via AR")]
        [SerializeField] private Button exploreButton;

        [Tooltip("Tombol masuk ke Mode Klinik Penanganan Pasien via AR")]
        [SerializeField] private Button clinicButton;

        [Header("Tombol Fitur Pendukung")]
        [SerializeField] private Button encyclopediaButton;
        [SerializeField] private Button statsButton;

        [Header("Referensi Sub-Panel UI")]
        [SerializeField] private EncyclopediaUI encyclopediaPanel;
        [SerializeField] private SDGReportUI statsPanel;

        private void Start()
        {
            SetupDisclaimer();
            SetupNavigationButtons();
            UpdateExploreItemCountLabel();
        }

        private void UpdateExploreItemCountLabel()
        {
            if (exploreButton == null) return;
            var subtitleTransform = exploreButton.transform.Find("TextColumn/SubtitleText") ??
                                    exploreButton.transform.Find("SubtitleText");
            if (subtitleTransform == null) return;

            var subtitleTmp = subtitleTransform.GetComponent<TextMeshProUGUI>();
            if (subtitleTmp == null) return;

            int count = 0;
            if (InventoryEncyclopediaManager.Instance != null &&
                InventoryEncyclopediaManager.Instance.AllAvailableItems != null)
            {
                count = InventoryEncyclopediaManager.Instance.AllAvailableItems.Count;
            }
            if (count <= 0)
            {
                var loaded = Resources.LoadAll<Data.ItemData>("GameData/Items");
                count = loaded != null ? loaded.Length : 0;
            }

            if (count > 0)
            {
                subtitleTmp.text = $"Kumpulkan {count} tanaman obat & alat P3K di sekelilingmu";
            }
        }

        private void SetupDisclaimer()
        {
            // Default pop-up tertutup kecuali jika dipaksa muncul di setiap peluncuran
            if (medicalDisclaimerModal != null)
            {
                bool shouldShow = forceShowDisclaimerOnEveryLaunch && !PlayerPrefs.HasKey(DISCLAIMER_SHOWN_KEY);
                medicalDisclaimerModal.SetActive(shouldShow);
            }

            if (disclaimerContentText != null && string.IsNullOrEmpty(disclaimerContentText.text))
            {
                disclaimerContentText.text =
                    "<b>PEMBERITAHUAN PENTING & DISCLAIMER MEDIS</b>\n\n" +
                    "Aplikasi <i>AR Klinik Nusantara</i> dirancang khusus sebagai <b>media edukasi dasar pertolongan pertama (P3K) dan pengenalan obat herbal nusantara</b> untuk siswa sekolah dasar (SDG 3 & SDG 4).\n\n" +
                    "1. Konten dalam aplikasi ini <b>BUKAN</b> pengganti pelatihan resmi P3K, diagnosis tenaga medis berwenang, atau tindakan pertolongan darurat klinis di rumah sakit/Puskesmas.\n" +
                    "2. Jika menghadapi kondisi darurat medis nyata, selalu hubungi orang dewasa, guru, atau tenaga kesehatan profesional segera.";
            }

            if (confirmDisclaimerButton != null)
            {
                confirmDisclaimerButton.onClick.RemoveAllListeners();
                confirmDisclaimerButton.onClick.AddListener(OnConfirmDisclaimerClicked);
            }

            if (infoDisclaimerButton != null)
            {
                infoDisclaimerButton.onClick.RemoveAllListeners();
                infoDisclaimerButton.onClick.AddListener(() =>
                {
                    if (medicalDisclaimerModal != null)
                    {
                        medicalDisclaimerModal.SetActive(true);
                        var card = medicalDisclaimerModal.transform.Find("Card") ?? medicalDisclaimerModal.transform;
                        card.localScale = Vector3.one * 0.90f;
                        StartCoroutine(ARKlinikNusantara.Utilities.Ease.Tween(0.20f, t =>
                        {
                            if (card != null) card.localScale = Vector3.Lerp(Vector3.one * 0.90f, Vector3.one, t);
                        }, ARKlinikNusantara.Utilities.Ease.OutBack, true));
                    }
                });
            }
        }

        private void OnConfirmDisclaimerClicked()
        {
            PlayerPrefs.SetInt(DISCLAIMER_SHOWN_KEY, 1);
            PlayerPrefs.Save();

            if (medicalDisclaimerModal != null)
            {
                medicalDisclaimerModal.SetActive(false);
            }

            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnDisclaimerAccepted();
            }
        }

        private void SetupNavigationButtons()
        {
            // Tombol "Cari Bahan" -> Masuk ke Mode Eksplorasi (Independen)
            if (exploreButton != null)
            {
                exploreButton.onClick.RemoveAllListeners();
                exploreButton.onClick.AddListener(() =>
                {
                    if (GameFlowManager.Instance != null)
                    {
                        GameFlowManager.Instance.ChangeState(GameFlowState.ExplorationMode);
                    }
                    else if (GameModeManager.Instance != null)
                    {
                        GameModeManager.Instance.LoadExplorationMode();
                    }
                });
            }

            // Tombol "Tangani Pasien" -> Masuk ke Mode Klinik (Independen)
            if (clinicButton != null)
            {
                clinicButton.onClick.RemoveAllListeners();
                clinicButton.onClick.AddListener(() =>
                {
                    if (GameFlowManager.Instance != null)
                    {
                        GameFlowManager.Instance.ChangeState(GameFlowState.ClinicMode);
                    }
                    else if (GameModeManager.Instance != null)
                    {
                        GameModeManager.Instance.LoadClinicMode();
                    }
                });
            }

            // Tombol Ensiklopedia
            if (encyclopediaButton != null)
            {
                encyclopediaButton.onClick.RemoveAllListeners();
                encyclopediaButton.onClick.AddListener(() =>
                {
                    if (encyclopediaPanel != null)
                    {
                        encyclopediaPanel.Show();
                    }
                    else
                    {
                        var ep = FindAnyObjectByType<EncyclopediaUI>(FindObjectsInactive.Include);
                        if (ep != null) ep.Show();
                    }
                });
            }

            // Tombol Statistik Sesi / Laporan Guru
            if (statsButton != null)
            {
                statsButton.onClick.RemoveAllListeners();
                statsButton.onClick.AddListener(() =>
                {
                    if (GameFlowManager.Instance != null)
                    {
                        GameFlowManager.Instance.ChangeState(GameFlowState.SessionSummary);
                    }
                    else if (statsPanel != null)
                    {
                        statsPanel.Show();
                    }
                    else
                    {
                        var td = FindAnyObjectByType<TeacherDashboardController>(FindObjectsInactive.Include);
                        if (td != null) td.Show();
                    }
                });
            }
        }
    }
}
