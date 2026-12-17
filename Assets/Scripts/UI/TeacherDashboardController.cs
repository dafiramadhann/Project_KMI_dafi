using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Core;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Storage;

    /// <summary>
    /// Controller dashboard ringkasan evaluasi hasil belajar khusus Guru / Evaluator:
    /// - Menampilkan Total Waktu Bermain, Rasio Bahan SDG 4, Akurasi Prosedur SDG 3.
    /// - Menampilkan daftar riwayat kesalahan tindakan medis yang sempat dipilih siswa.
    /// - Fitur ekspor laporan sesi ke file JSON di Application.persistentDataPath ("Session_Report_[Timestamp].json").
    /// - Tombol reset riwayat kelas untuk pergantian sesi siswa berikutnya.
    /// </summary>
    public class TeacherDashboardController : MonoBehaviour
    {
        [Header("Root Panel Dashboard")]
        [SerializeField] private GameObject dashboardPanelRoot;
        [SerializeField] private Button closeButton;

        [Header("Input Identitas Siswa/Kelas")]
        [SerializeField] private TMP_InputField studentOrClassInputField;

        [Header("Teks Ringkasan Metrik")]
        [SerializeField] private TextMeshProUGUI totalPlayTimeText;
        [SerializeField] private TextMeshProUGUI sdg4MaterialRatioText;
        [SerializeField] private TextMeshProUGUI sdg4PercentageText;
        [SerializeField] private TextMeshProUGUI sdg3ProcedureAccuracyText;
        [SerializeField] private TextMeshProUGUI sdg3CasesCompletedText;

        [Header("Daftar Kesalahan Tindakan Siswa")]
        [Tooltip("Container ScrollView untuk menampilkan item kesalahan")]
        [SerializeField] private Transform mistakesListContainer;
        [SerializeField] private GameObject mistakeItemPrefab;
        [SerializeField] private TextMeshProUGUI emptyMistakesText;

        [Header("Ekspor & Notifikasi")]
        [SerializeField] private Button exportReportButton;
        [SerializeField] private TextMeshProUGUI exportStatusNotificationText;

        [Header("Reset Riwayat Kelas")]
        [SerializeField] private Button resetClassHistoryButton;
        [SerializeField] private GameObject resetConfirmModal;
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

            if (dashboardPanelRoot == null) dashboardPanelRoot = gameObject;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Hide);
                closeButton.onClick.AddListener(Hide);
            }
            if (exportReportButton != null)
            {
                exportReportButton.onClick.RemoveListener(ExportSessionReport);
                exportReportButton.onClick.AddListener(ExportSessionReport);
            }
            if (resetClassHistoryButton != null)
            {
                resetClassHistoryButton.onClick.RemoveListener(OpenResetConfirmModal);
                resetClassHistoryButton.onClick.AddListener(OpenResetConfirmModal);
            }
            if (confirmResetButton != null)
            {
                confirmResetButton.onClick.RemoveListener(ExecuteResetClassHistory);
                confirmResetButton.onClick.AddListener(ExecuteResetClassHistory);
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
            if (dashboardPanelRoot != null) dashboardPanelRoot.SetActive(true);
            ClearNotification();
            CloseResetConfirmModal();
            RefreshDashboard();
        }

        public void Hide()
        {
            EnsureInitialized();
            if (dashboardPanelRoot != null) dashboardPanelRoot.SetActive(false);
            CloseResetConfirmModal();
        }

        /// <summary>
        /// Mengambil seluruh data performa dari InventoryEncyclopediaManager dan menampilkannya ke dashboard.
        /// </summary>
        public void RefreshDashboard()
        {
            var manager = InventoryEncyclopediaManager.Instance;
            if (manager == null) return;

            // 1. Waktu Bermain Aktif Sesi Ini (tidak menghitung idle menu atau akumulasi sesi lama)
            float totalSec = manager.CurrentSessionPlayTimeSeconds;
            int minutes = Mathf.FloorToInt(totalSec / 60f);
            int seconds = Mathf.FloorToInt(totalSec % 60f);
            if (totalPlayTimeText != null)
            {
                totalPlayTimeText.text = $"Total Waktu Bermain (Sesi Ini): {minutes:D2} menit {seconds:D2} detik";
            }

            // 2. Metrik SDG 4 (Pendidikan Berkualitas)
            int totalItems = manager.AllAvailableItems != null ? manager.AllAvailableItems.Count : 0;
            int discovered = manager.Metrics.itemsDiscovered;
            float compPercentage = totalItems > 0 ? ((float)discovered / totalItems) * 100f : 0f;

            if (sdg4MaterialRatioText != null)
            {
                sdg4MaterialRatioText.text = $"Bahan Dipelajari: {discovered} / {totalItems} Bahan";
            }

            if (sdg4PercentageText != null)
            {
                sdg4PercentageText.text = $"Kelengkapan Ensiklopedia: {compPercentage:0.0}%";
            }

            // 3. Metrik SDG 3 (Kesehatan yang Baik)
            if (sdg3ProcedureAccuracyText != null)
            {
                int totalAttempts = manager.Metrics.totalCorrectActions + manager.Metrics.totalMistakesMade;
                if (totalAttempts <= 0)
                {
                    sdg3ProcedureAccuracyText.text = "Akurasi Prosedur P3K: -";
                }
                else
                {
                    float rate = manager.Metrics.correctProcedureRate;
                    string colorCode = rate >= 75f ? "#1E6B43" : (rate >= 50f ? "#8A5600" : "#991B1B");
                    sdg3ProcedureAccuracyText.text = $"Akurasi Prosedur P3K: <color={colorCode}>{rate:0.0}%</color>";
                }
            }

            if (sdg3CasesCompletedText != null)
            {
                sdg3CasesCompletedText.text = $"Kasus Ditangani Tepat: {manager.Metrics.casesHandledCorrectly}";
            }

            // 4. Daftar Kesalahan Penanganan Medis yang Sempat Dipilih
            PopulateMistakesList(manager.LoggedMistakes);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy && mistakesListContainer is RectTransform listRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
            }
        }

        private void PopulateMistakesList(IReadOnlyList<ActionMistakeEntry> mistakes)
        {
            if (mistakesListContainer == null) return;

            foreach (Transform child in mistakesListContainer)
            {
                if (child != null)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            bool hasMistakes = mistakes != null && mistakes.Count > 0;

            if (emptyMistakesText != null)
            {
                emptyMistakesText.gameObject.SetActive(!hasMistakes);
                if (!hasMistakes)
                {
                    emptyMistakesText.text = "Hebat! Tidak ada kesalahan prosedur medis yang tercatat pada sesi ini.";
                }
            }

            if (mistakesListContainer != null && mistakesListContainer.parent != null && mistakesListContainer.parent.parent != null)
            {
                var scrollObj = mistakesListContainer.parent.parent.gameObject;
                if (scrollObj.GetComponent<ScrollRect>() != null)
                {
                    scrollObj.SetActive(hasMistakes);
                }
            }

            if (!hasMistakes) return;

            if (mistakeItemPrefab != null)
            {
                for (int i = 0; i < mistakes.Count; i++)
                {
                    var entry = mistakes[i];
                    if (entry == null) continue;
                    string readableCond = PatientConditionExtensions.ToReadableConditionName(entry.conditionName);
                    string readableItem = ResolveReadableItemName(entry.itemName);
                    GameObject itemObj = Instantiate(mistakeItemPrefab, mistakesListContainer);
                    var textComp = itemObj.GetComponentInChildren<TextMeshProUGUI>();
                    if (textComp != null)
                    {
                        textComp.fontSize = 22f;
                        textComp.textWrappingMode = TextWrappingModes.Normal;
                        textComp.overflowMode = TextOverflowModes.Overflow;
                        textComp.text = $"• <b>{readableItem}</b> pada kasus <i>{readableCond}</i> ({entry.count}x)\n" +
                                        $"  <color=#ff8888>Risiko:</color> {entry.riskExplanation}";
                    }
                }
            }
            else
            {
                // Kelompokkan catatan kesalahan per kasus agar ringkas, mudah dibaca guru, dan tidak berulang
                var grouped = new Dictionary<string, List<ActionMistakeEntry>>(StringComparer.OrdinalIgnoreCase);
                var groupOrder = new List<string>();
                for (int i = 0; i < mistakes.Count; i++)
                {
                    var entry = mistakes[i];
                    if (entry == null) continue;

                    string readableCond = PatientConditionExtensions.ToReadableConditionName(entry.conditionName);
                    if (!grouped.TryGetValue(readableCond, out var list))
                    {
                        list = new List<ActionMistakeEntry>();
                        grouped[readableCond] = list;
                        groupOrder.Add(readableCond);
                    }
                    list.Add(entry);
                }

                var theme = UIThemeData.LoadDefault();
                Sprite cardSprite = (theme != null && theme.cardCreamSprite != null)
                    ? theme.cardCreamSprite
                    : Resources.Load<Sprite>("UI/ui_card_cream");

                for (int g = 0; g < groupOrder.Count; g++)
                {
                    string caseLabel = groupOrder[g];
                    var entries = grouped[caseLabel];
                    int totalAttemptCount = 0;
                    for (int k = 0; k < entries.Count; k++)
                    {
                        totalAttemptCount += Mathf.Max(1, entries[k].count);
                    }

                    GameObject groupCard = new GameObject($"MistakeCaseGroup_{g}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                    groupCard.transform.SetParent(mistakesListContainer, false);

                    var bg = groupCard.GetComponent<Image>();
                    bg.color = theme != null ? theme.surfaceCardCream : Color.white;
                    bg.raycastTarget = false;
                    if (cardSprite != null)
                    {
                        bg.sprite = cardSprite;
                        bg.type = Image.Type.Sliced;
                    }

                    var cardVlg = groupCard.GetComponent<VerticalLayoutGroup>();
                    cardVlg.padding = new RectOffset(20, 20, 16, 16);
                    cardVlg.spacing = 10f;
                    cardVlg.childControlWidth = true;
                    cardVlg.childControlHeight = true;
                    cardVlg.childForceExpandWidth = true;
                    cardVlg.childForceExpandHeight = false;

                    var cardCsf = groupCard.GetComponent<ContentSizeFitter>();
                    cardCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                    cardCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    // Header kasus (30 px kontras tinggi)
                    GameObject hdrObj = new GameObject("CaseGroupHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
                    hdrObj.transform.SetParent(groupCard.transform, false);
                    var hdrTmp = hdrObj.GetComponent<TextMeshProUGUI>();
                    if (theme != null && theme.mainFont != null) hdrTmp.font = theme.mainFont;
                    hdrTmp.fontSize = 30f;
                    hdrTmp.fontStyle = FontStyles.Bold;
                    hdrTmp.color = theme != null ? theme.primaryText : Color.black;
                    hdrTmp.textWrappingMode = TextWrappingModes.Normal;
                    hdrTmp.overflowMode = TextOverflowModes.Overflow;
                    hdrTmp.raycastTarget = false;
                    hdrTmp.text = $"Kasus {caseLabel}  •  {totalAttemptCount}x kesalahan ({entries.Count} jenis tindakan)";

                    for (int k = 0; k < entries.Count; k++)
                    {
                        var entry = entries[k];
                        string readableItem = ResolveReadableItemName(entry.itemName);

                        GameObject rowObj = new GameObject($"MistakeRow_{k}", typeof(RectTransform), typeof(TextMeshProUGUI));
                        rowObj.transform.SetParent(groupCard.transform, false);
                        var rowTmp = rowObj.GetComponent<TextMeshProUGUI>();
                        if (theme != null && theme.mainFont != null) rowTmp.font = theme.mainFont;
                        rowTmp.fontSize = 32f;
                        rowTmp.lineSpacing = 6f;
                        rowTmp.color = theme != null ? theme.primaryText : Color.black;
                        rowTmp.textWrappingMode = TextWrappingModes.Normal;
                        rowTmp.overflowMode = TextOverflowModes.Overflow;
                        rowTmp.raycastTarget = false;
                        rowTmp.text = $"• <b>{readableItem}</b> ({entry.count}x)\n" +
                                      $"   <color=#991B1B><b>Alasan:</b></color> {entry.riskExplanation}";
                    }
                }
            }

            if (mistakesListContainer is RectTransform listRt)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
                var scroll = listRt.GetComponentInParent<ScrollRect>();
                if (scroll != null)
                {
                    scroll.verticalNormalizedPosition = 1f;
                }
            }
        }

        private string ResolveReadableItemName(string rawItemName)
        {
            if (string.IsNullOrWhiteSpace(rawItemName)) return "Tindakan Tidak Dikenal";

            string trimmed = rawItemName.Trim();
            if (trimmed == "aksi_istirahatkan") return "Aksi: Istirahatkan";
            if (trimmed == "aksi_beri_minum_air") return "Aksi: Beri Minum Air";

            var manager = InventoryEncyclopediaManager.Instance;
            if (manager != null && manager.AllAvailableItems != null)
            {
                for (int i = 0; i < manager.AllAvailableItems.Count; i++)
                {
                    var item = manager.AllAvailableItems[i];
                    if (item == null) continue;
                    if (string.Equals(item.Id, trimmed, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(item.ItemName, trimmed, StringComparison.OrdinalIgnoreCase))
                    {
                        return item.ItemName;
                    }
                }
            }

            return trimmed;
        }

        /// <summary>
        /// Mengekspor hasil laporan sesi ke file JSON di Application.persistentDataPath ("Session_Report_[Timestamp].json").
        /// </summary>
        public void ExportSessionReport()
        {
            var manager = InventoryEncyclopediaManager.Instance;
            if (manager == null) return;

            manager.SaveData();

            string studentLabel = studentOrClassInputField != null && !string.IsNullOrWhiteSpace(studentOrClassInputField.text)
                ? studentOrClassInputField.text.Trim()
                : "Siswa_Umum";

            float totalSec = manager.CurrentSessionPlayTimeSeconds;
            int minutes = Mathf.FloorToInt(totalSec / 60f);
            int seconds = Mathf.FloorToInt(totalSec % 60f);
            string formattedTime = $"{minutes:D2}m {seconds:D2}s";

            int totalItems = manager.AllAvailableItems != null ? manager.AllAvailableItems.Count : 0;
            int discovered = manager.Metrics.itemsDiscovered;
            float compPercentage = totalItems > 0 ? ((float)discovered / totalItems) * 100f : 0f;

            var report = new TeacherSessionReport
            {
                reportId = Guid.NewGuid().ToString("N").Substring(0, 8),
                studentOrClassLabel = studentLabel,
                sessionTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                totalPlayTimeFormatted = formattedTime,
                totalPlayTimeSeconds = totalSec,

                itemsDiscovered = discovered,
                totalItemsInGame = totalItems,
                encyclopediaCompletionPercentage = compPercentage,

                casesHandledCorrectly = manager.Metrics.casesHandledCorrectly,
                totalCorrectActions = manager.Metrics.totalCorrectActions,
                totalMistakesMade = manager.Metrics.totalMistakesMade,
                correctProcedureRate = manager.Metrics.correctProcedureRate,
                referralCasesRecognized = manager.Metrics.referralCasesRecognized,

                loggedMistakes = new List<ActionMistakeEntry>(manager.LoggedMistakes)
            };

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"Session_Report_{timestamp}.json";
            string filePath = Path.Combine(Application.persistentDataPath, fileName);

            try
            {
                string json = JsonUtility.ToJson(report, true);
                File.WriteAllText(filePath, json, Encoding.UTF8);

                ShowNotification($"Laporan sesi berhasil diekspor!\nFile: {fileName}\nPath: {Application.persistentDataPath}", false);
                Debug.Log($"[TeacherDashboard] Laporan sesi diekspor ke: {filePath}");
            }
            catch (Exception ex)
            {
                ShowNotification($"Gagal mengekspor file laporan: {ex.Message}", true);
                Debug.LogError($"[TeacherDashboard] Gagal mengekspor laporan: {ex.Message}");
            }
        }

        private void OpenResetConfirmModal()
        {
            if (resetConfirmModal != null) resetConfirmModal.SetActive(true);
        }

        private void CloseResetConfirmModal()
        {
            if (resetConfirmModal != null) resetConfirmModal.SetActive(false);
        }

        /// <summary>
        /// Membersihkan riwayat permainan seluruh kelas sebelum dipakai siswa/kelompok berikutnya.
        /// </summary>
        private void ExecuteResetClassHistory()
        {
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.ResetAllProgress();
            }

            CloseResetConfirmModal();
            RefreshDashboard();
            ShowNotification("Riwayat kelas berhasil dibersihkan untuk siswa berikutnya.", false);
        }

        private void ShowNotification(string message, bool isError)
        {
            if (exportStatusNotificationText != null)
            {
                var theme = UIThemeData.LoadDefault();
                exportStatusNotificationText.gameObject.SetActive(true);
                exportStatusNotificationText.color = theme != null
                    ? (isError ? theme.warningTitleRed : theme.successTextGreen)
                    : (isError ? Color.red : Color.green);
                exportStatusNotificationText.text = message;
            }
        }

        private void ClearNotification()
        {
            if (exportStatusNotificationText != null)
            {
                exportStatusNotificationText.gameObject.SetActive(false);
                exportStatusNotificationText.text = "";
            }
        }
    }
}
