using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.Managers
{
    using ARKlinikNusantara.AR;
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Feedback;
    using ARKlinikNusantara.Mascot;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Siklus hidup permainan (Game Lifecycle State) dalam AR Klinik Nusantara.
    /// </summary>
    public enum GameFlowState
    {
        Disclaimer,       // Pop-up persetujuan peringatan medis awal
        MainMenu,         // Menu utama navigasi fitur
        ExplorationMode,  // Mode pencarian bahan obat & P3K via AR
        ClinicMode,       // Mode penanganan pasien & tindakan medis via AR
        CaseCompleted,    // Pop-up perayaan & rujukan resmi pasien sembuh
        SessionSummary    // Dashboard ringkasan pencapaian SDG siswa/guru
    }

    /// <summary>
    /// Mengontrol seluruh siklus hidup alur permainan (State Machine) secara terpusat:
    /// - Mengatur transisi antar state (Disclaimer -> Menu -> Eksplorasi / Klinik -> Selesai -> Ringkasan).
    /// - Mengaktifkan/menonaktifkan panel UI dan elemen dunia AR yang relevan pada setiap state.
    /// - Menyelaraskan pembaruan metrik SDG ke InventoryEncyclopediaManager secara otomatis.
    /// - Melakukan auto-wiring seluruh tombol secara otomatis di Start() agar tombol selalu dapat ditekan.
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        public static GameFlowManager Instance { get; private set; }

        [Header("State Aktif")]
        [SerializeField] private GameFlowState currentState = GameFlowState.Disclaimer;

        [Header("Referensi Panel UI Canvas")]
        [SerializeField] private GameObject disclaimerPanel;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject explorationHUDPanel;
        [SerializeField] private GameObject clinicHUDPanel;
        [SerializeField] private GameObject caseCompletedModal;
        [SerializeField] private GameObject sessionSummaryPanel;
        [SerializeField] private GameObject encyclopediaPanel;

        [Header("Referensi Kontroler & Tracker")]
        [SerializeField] private ARWorldItemSpawner itemSpawner;
        [SerializeField] private ARTabletopPlacement tabletopPlacement;
        [SerializeField] private PatientTreatmentController treatmentController;
        [SerializeField] private TeacherDashboardController teacherDashboard;
        [SerializeField] private SpatialRadarUI spatialRadar;
        [SerializeField] private ARInteractionHandler interactionHandler;
        [SerializeField] private GameObject patientBedPlaceholder;

        [Header("UI Teks Mode Eksplorasi")]
        [SerializeField] private TextMeshProUGUI explorationCounterText;

        public GameFlowState CurrentState => currentState;
        public event Action<GameFlowState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Kunci orientasi layar ke Portrait (Tegak) khusus smartphone
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
        }

        private void Start()
        {
            AutoFindAndWireComponents();

            // Dengarkan event discovery untuk mengupdate counter UI eksplorasi
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.OnItemDiscovered += OnItemDiscoveredCallback;
            }

            // Mulai langsung di Menu Utama agar pemain seketika dapat berinteraksi & memilih mode
            ChangeState(GameFlowState.MainMenu);
        }

        /// <summary>
        /// Secara otomatis mencari referensi panel UI, controller, dan menghubungkan listener tombol di runtime.
        /// Menjamin seluruh tombol berfungsi meskipun scene baru dibuat atau dimuat ulang.
        /// </summary>
        public void AutoFindAndWireComponents()
        {
            // 1. Cari panel UI utama jika belum di-assign
            if (disclaimerPanel == null) disclaimerPanel = GameObject.Find("Modal_DisclaimerMedis");
            if (mainMenuPanel == null) mainMenuPanel = GameObject.Find("Panel_MainMenu");
            if (explorationHUDPanel == null) explorationHUDPanel = GameObject.Find("Panel_ModeCariBahan");
            if (clinicHUDPanel == null) clinicHUDPanel = GameObject.Find("Panel_ModePasien");
            if (caseCompletedModal == null) caseCompletedModal = GameObject.Find("Modal_CaseCompleted");
            if (sessionSummaryPanel == null) sessionSummaryPanel = GameObject.Find("Panel_TeacherDashboard");
            if (encyclopediaPanel == null) encyclopediaPanel = GameObject.Find("Panel_Encyclopedia");

            // 2. Cari controller gameplay
            if (itemSpawner == null) itemSpawner = FindAnyObjectByType<ARWorldItemSpawner>();
            if (tabletopPlacement == null) tabletopPlacement = FindAnyObjectByType<ARTabletopPlacement>();
            if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            if (teacherDashboard == null) teacherDashboard = FindAnyObjectByType<TeacherDashboardController>();
            if (spatialRadar == null) spatialRadar = FindAnyObjectByType<SpatialRadarUI>();
            if (interactionHandler == null) interactionHandler = FindAnyObjectByType<ARInteractionHandler>();
            if (patientBedPlaceholder == null) patientBedPlaceholder = GameObject.Find("PatientBed_Placeholder");

            // 3. Cari teks counter eksplorasi
            if (explorationCounterText == null && explorationHUDPanel != null)
            {
                var txt = explorationHUDPanel.transform.Find("ExploreTopCard/StatusBahanText") ?? 
                          explorationHUDPanel.transform.Find("StatusBahanText");
                if (txt == null)
                {
                    var all = explorationHUDPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var t in all)
                    {
                        if (t.name == "StatusBahanText")
                        {
                            txt = t.transform;
                            break;
                        }
                    }
                }
                if (txt != null) explorationCounterText = txt.GetComponent<TextMeshProUGUI>();
            }

            // 4. Wiring Tombol di Seluruh Panel
            WireButton(disclaimerPanel, "Btn_SayaMengerti", OnDisclaimerAccepted);

            if (mainMenuPanel != null)
            {
                WireButton(mainMenuPanel, "Btn_CariBahan", () => ChangeState(GameFlowState.ExplorationMode));
                WireButton(mainMenuPanel, "Btn_TanganiPasien", () => ChangeState(GameFlowState.ClinicMode));
                WireButton(mainMenuPanel, "Btn_Ensiklopedia", () =>
                {
                    if (encyclopediaPanel != null)
                    {
                        var encyUi = encyclopediaPanel.GetComponent<ARKlinikNusantara.UI.EncyclopediaUI>();
                        if (encyUi != null) encyUi.Show();
                        else encyclopediaPanel.SetActive(true);
                    }
                });
                WireButton(mainMenuPanel, "Btn_LaporanGuru", () => ChangeState(GameFlowState.SessionSummary));
            }

            if (explorationHUDPanel != null)
            {
                WireButton(explorationHUDPanel, "Btn_KembaliMenu", ReturnToMainMenu);
            }

            if (clinicHUDPanel != null)
            {
                WireButton(clinicHUDPanel, "Btn_KembaliMenu", ReturnToMainMenu);
            }

            if (caseCompletedModal != null)
            {
                WireButton(caseCompletedModal, "Btn_NextCase", OnNextCaseClicked);
                WireButton(caseCompletedModal, "Btn_MenuFromCompleted", ReturnToMainMenu);
            }

            if (encyclopediaPanel != null)
            {
                WireButton(encyclopediaPanel, "Btn_CloseEncy", () =>
                {
                    var encyUi = encyclopediaPanel.GetComponent<ARKlinikNusantara.UI.EncyclopediaUI>();
                    if (encyUi != null) encyUi.Hide();
                    else encyclopediaPanel.SetActive(false);
                });
            }

            if (sessionSummaryPanel != null)
            {
                WireButton(sessionSummaryPanel, "Btn_CloseTeacher", ReturnToMainMenu);
            }
        }

        private void WireButton(GameObject root, string buttonName, UnityEngine.Events.UnityAction action)
        {
            if (root == null || action == null) return;

            Transform btnTrans = root.name == buttonName ? root.transform : root.transform.Find(buttonName);
            if (btnTrans == null)
            {
                // Recursive search
                var allButtons = root.GetComponentsInChildren<Button>(true);
                foreach (var b in allButtons)
                {
                    if (b.name == buttonName)
                    {
                        btnTrans = b.transform;
                        break;
                    }
                }
            }

            if (btnTrans != null)
            {
                var btn = btnTrans.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(action);
                }
            }
        }

        #region State Machine Logic

        /// <summary>
        /// Berpindah ke state tertentu dalam siklus hidup game.
        /// </summary>
        public void ChangeState(GameFlowState newState)
        {
            currentState = newState;

            // Sembunyikan semua panel UI terlebih dahulu
            HideAllPanels();

            // Eksekusi konfigurasi berdasarkan state baru
            switch (currentState)
            {
                case GameFlowState.Disclaimer:
                    EnterDisclaimerState();
                    break;

                case GameFlowState.MainMenu:
                    EnterMainMenuState();
                    break;

                case GameFlowState.ExplorationMode:
                    EnterExplorationState();
                    break;

                case GameFlowState.ClinicMode:
                    EnterClinicState();
                    break;

                case GameFlowState.CaseCompleted:
                    EnterCaseCompletedState();
                    break;

                case GameFlowState.SessionSummary:
                    EnterSessionSummaryState();
                    break;
            }

            OnStateChanged?.Invoke(currentState);
            Debug.Log($"[GameFlowManager] State berubah ke: {currentState}");
        }

        private void HideAllPanels()
        {
            if (disclaimerPanel != null) disclaimerPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (explorationHUDPanel != null) explorationHUDPanel.SetActive(false);
            if (clinicHUDPanel != null) clinicHUDPanel.SetActive(false);
            if (caseCompletedModal != null) caseCompletedModal.SetActive(false);
            if (sessionSummaryPanel != null) sessionSummaryPanel.SetActive(false);
            if (encyclopediaPanel != null) encyclopediaPanel.SetActive(false);

            if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
            {
                ARKlinikNusantara.Feedback.FeedbackManager.Instance.HideActiveDialog();
            }

            var itemPopup = FindAnyObjectByType<ItemCollectedPopupUI>(FindObjectsInactive.Include);
            if (itemPopup != null) itemPopup.HidePopup();
        }

        #endregion

        #region State Implementations

        // 1. State: Disclaimer Medis
        private void EnterDisclaimerState()
        {
            ClearAllFloatingItems();

            if (disclaimerPanel != null)
            {
                disclaimerPanel.SetActive(true);
            }

            SetBedVisibility(false);
        }

        /// <summary>
        /// Dipanggil saat tombol 'Saya Mengerti' di pop-up disclaimer diklik.
        /// </summary>
        public void OnDisclaimerAccepted()
        {
            PlayerPrefs.SetInt("MED_DISCLAIMER_ACCEPTED_V1", 1);
            PlayerPrefs.Save();
            ChangeState(GameFlowState.MainMenu);
        }

        // 2. State: Main Menu
        private void EnterMainMenuState()
        {
            ClearAllFloatingItems();

            if (mainMenuPanel != null)
            {
                mainMenuPanel.SetActive(true);
            }

            SetBedVisibility(false);

            if (tabletopPlacement != null)
            {
                tabletopPlacement.ResetPlacement();
                tabletopPlacement.enabled = false;
            }
        }

        // 3. State: Mode Cari Bahan (Eksplorasi AR)
        private void EnterExplorationState()
        {
            if (explorationHUDPanel != null)
            {
                explorationHUDPanel.SetActive(true);
            }

            // Sembunyikan kasur, meja periksa, dan matikan tabletop placement di Mode Cari Bahan
            SetBedVisibility(false);

            if (tabletopPlacement != null)
            {
                tabletopPlacement.ResetPlacement();
                tabletopPlacement.enabled = false;
            }

            // Update counter "Bahan Ditemukan: X/8"
            UpdateExplorationCounterUI();

            // Aktifkan mode raycast di interaction handler
            if (interactionHandler != null)
            {
                interactionHandler.SetExplorationModeActive(true);
            }

            // Spawn 3-5 bahan virtual di sekitar pemain
            if (itemSpawner != null)
            {
                itemSpawner.ClearSpawnedItems();
                itemSpawner.SpawnItemsInWorld();
            }

            // Panduan maskot sapaan awal AR
            if (MascotGuideManager.Instance != null)
            {
                MascotGuideManager.Instance.TriggerARSessionStarted();
            }
        }

        private void OnItemDiscoveredCallback(ItemData item)
        {
            if (currentState == GameFlowState.ExplorationMode)
            {
                UpdateExplorationCounterUI();
            }
        }

        public void UpdateExplorationCounterUI()
        {
            if (explorationCounterText == null) return;

            var manager = InventoryEncyclopediaManager.Instance;
            if (manager != null)
            {
                int discovered = manager.Metrics.itemsDiscovered;
                int total = manager.AllAvailableItems != null && manager.AllAvailableItems.Count > 0 ? manager.AllAvailableItems.Count : 10;
                explorationCounterText.text = $"Bahan Ditemukan: {discovered} / {total}";
            }
        }

        /// <summary>
        /// Tombol "Selesai Mencari" -> kembali ke MainMenu.
        /// </summary>
        public void OnFinishExplorationClicked()
        {
            ChangeState(GameFlowState.MainMenu);
        }

        // 4. State: Mode Klinik (Penanganan Pasien AR)
        private void EnterClinicState()
        {
            // Bersihkan objek virtual dan bahan herbal agar tidak melayang di Mode Pasien
            ClearAllFloatingItems();

            if (clinicHUDPanel != null)
            {
                clinicHUDPanel.SetActive(true);
            }

            // Pastikan tidak ada kasur placeholder lama yang mengambang
            if (patientBedPlaceholder != null)
            {
                patientBedPlaceholder.SetActive(false);
            }

            // Siapkan Tabletop Placement untuk mendeteksi bidang (meja/lantai) dan menunggu tap pemain
            if (tabletopPlacement != null)
            {
                tabletopPlacement.enabled = true;
                tabletopPlacement.ResetPlacement();
            }

            // Pastikan UI klinik berada dalam mode penempatan kasur (drawer tersembunyi hingga kasur terpasang)
            var treatmentUI = FindAnyObjectByType<TreatmentUIController>();
            if (treatmentUI != null)
            {
                treatmentUI.SetPlacementMode(true);
            }

            // Aktifkan drawer interaksi di interaction handler
            if (interactionHandler != null)
            {
                interactionHandler.SetClinicModeActive(true);
            }

            // Pilih kasus pasien aktif secara bergiliran/acak agar siap saat kasur diletakkan
            var loadedCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
            if (loadedCases != null && loadedCases.Length > 0 && treatmentController != null)
            {
                var selectedCase = PickNextPatientCase(loadedCases, treatmentController.CurrentCase);
                treatmentController.SetPreselectedCase(selectedCase);
                if (treatmentUI != null)
                {
                    treatmentUI.ForceResetIntroTracking();
                    treatmentUI.DisplayCaseInfo(selectedCase);
                    treatmentUI.RefreshDrawerItems();
                    treatmentUI.SetPlacementMode(true);
                }
            }

            if (MascotGuideManager.Instance != null)
            {
                MascotGuideManager.Instance.TriggerARSessionStarted();
            }
        }

        private PatientCaseData PickNextPatientCase(PatientCaseData[] loadedCases, PatientCaseData previousCase)
        {
            if (loadedCases == null || loadedCases.Length == 0) return null;
            if (loadedCases.Length == 1 || previousCase == null)
                return loadedCases[UnityEngine.Random.Range(0, loadedCases.Length)];

            List<PatientCaseData> candidates = new List<PatientCaseData>();
            foreach (var c in loadedCases)
            {
                if (c != null && c != previousCase) candidates.Add(c);
            }
            if (candidates.Count > 0)
                return candidates[UnityEngine.Random.Range(0, candidates.Count)];

            return loadedCases[0];
        }

        private void StartRandomPatientCase()
        {
            var loadedCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
            if (loadedCases != null && loadedCases.Length > 0)
            {
                var selectedCase = PickNextPatientCase(loadedCases, treatmentController != null ? treatmentController.CurrentCase : null);
                
                // Pastikan target adalah kasur tunggal yang aktif
                GameObject bedTarget = null;
                if (tabletopPlacement != null && tabletopPlacement.SpawnedPatientInstance != null)
                {
                    bedTarget = tabletopPlacement.SpawnedPatientInstance;
                    if (patientBedPlaceholder != null) patientBedPlaceholder.SetActive(false);
                }
                else if (patientBedPlaceholder != null)
                {
                    bedTarget = patientBedPlaceholder;
                }

                var treatmentUI = FindAnyObjectByType<TreatmentUIController>();
                if (treatmentUI != null)
                {
                    treatmentUI.ForceResetIntroTracking();
                }

                if (treatmentController != null && selectedCase != null && bedTarget != null)
                {
                    treatmentController.StartTreatmentSession(selectedCase, bedTarget);
                    Debug.Log($"[GameFlowManager] Kasus pasien aktif dimulai: {selectedCase.CaseTitle} pada kasur: {bedTarget.name}");
                }
            }
        }

        // 5. State: Kasus Selesai (Pasien Pulih)
        private void EnterCaseCompletedState()
        {
            ClearAllFloatingItems();

            // Pastikan gelembung dialog maskot tidak mengintip di belakang modal penyelesaian
            var mascotUI = FindAnyObjectByType<MascotUIController>(FindObjectsInactive.Include);
            if (mascotUI != null)
            {
                mascotUI.HideAll();
            }

            if (caseCompletedModal != null)
            {
                caseCompletedModal.SetActive(true);
                caseCompletedModal.transform.SetAsLastSibling();
                var card = caseCompletedModal.transform.Find("SafeContent/Card") ??
                           caseCompletedModal.transform.Find("Card") ??
                           caseCompletedModal.transform;
                card.localScale = Vector3.one * 0.90f;
                StartCoroutine(ARKlinikNusantara.Utilities.Ease.Tween(0.24f, t =>
                {
                    if (card != null) card.localScale = Vector3.Lerp(Vector3.one * 0.90f, Vector3.one, t);
                }, ARKlinikNusantara.Utilities.Ease.OutBack, true));

                // Jaga teks badge prestasi tetap utuh dan tidak patah vertikal di layar HP ramping
                var starTmp = card.Find("BadgeRow/StarRatingPill/StarRating")?.GetComponent<TextMeshProUGUI>();
                if (starTmp != null)
                {
                    starTmp.text = "PRESTASI SEMPURNA";
                    starTmp.textWrappingMode = TextWrappingModes.NoWrap;
                    starTmp.enableAutoSizing = true;
                    starTmp.fontSizeMin = 18f;
                    starTmp.fontSizeMax = 26f;
                }
                var doctorTmp = card.Find("BadgeRow/BadgeDoctorPill/BadgeDoctor")?.GetComponent<TextMeshProUGUI>();
                if (doctorTmp != null)
                {
                    doctorTmp.text = "DOKTER CILIK TELADAN";
                    doctorTmp.textWrappingMode = TextWrappingModes.NoWrap;
                    doctorTmp.enableAutoSizing = true;
                    doctorTmp.fontSizeMin = 18f;
                    doctorTmp.fontSizeMax = 26f;
                }

                // Perbarui catatan Di Dunia Nyata dari PatientCaseData (hanya targetkan CompletionNoteText)
                var noteText = (card.Find("CompletionScrollView/Viewport/NoteBox/CompletionNoteText") ??
                                card.Find("CompletionNoteText") ??
                                caseCompletedModal.transform.Find("Card/CompletionScrollView/Viewport/NoteBox/CompletionNoteText") ??
                                caseCompletedModal.transform.Find("Card/CompletionNoteText"))?.GetComponent<TextMeshProUGUI>();
                if (noteText == null)
                {
                    foreach (var tmp in caseCompletedModal.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        if (tmp != null && tmp.name == "CompletionNoteText")
                        {
                            noteText = tmp;
                            break;
                        }
                    }
                }
                if (noteText != null && treatmentController != null && treatmentController.CurrentCase != null)
                {
                    string srcLine = !string.IsNullOrEmpty(treatmentController.CurrentCase.SourceReference)
                        ? $"\n<i>Sumber: {treatmentController.CurrentCase.SourceReference}</i>"
                        : "";
                    noteText.text = $"{treatmentController.CurrentCase.CorrectCompletionNote}{srcLine}";
                }

                // Rebuild layout kartu penyelesaian & reset posisi scroll ke paling atas
                var badgeRowRt = card.Find("BadgeRow") as RectTransform;
                if (badgeRowRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(badgeRowRt);
                var noteBoxRt = card.Find("CompletionScrollView/Viewport/NoteBox") as RectTransform;
                if (noteBoxRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(noteBoxRt);
                var scrollTr = card.Find("CompletionScrollView");
                if (scrollTr is RectTransform scrollRt) LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRt);
                if (card is RectTransform cardRt) LayoutRebuilder.ForceRebuildLayoutImmediate(cardRt);
                var scrollRect = scrollTr != null ? scrollTr.GetComponent<ScrollRect>() : null;
                if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
            }

            // Sinkronisasi data ke InventoryEncyclopediaManager & simpan metrik SDG
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.SaveData();
            }
        }

        /// <summary>
        /// Tombol "Lanjut Kasus Berikutnya" -> mengulang penanganan pasien baru secara acak.
        /// </summary>
        public void OnNextCaseClicked()
        {
            if (caseCompletedModal != null) caseCompletedModal.SetActive(false);

            if (tabletopPlacement != null && tabletopPlacement.IsPlaced && tabletopPlacement.SpawnedPatientInstance != null)
            {
                // Kasur sudah terpasang stabil di meja AR, langsung muat kasus pasien baru secara instan
                if (clinicHUDPanel != null) clinicHUDPanel.SetActive(true);
                StartRandomPatientCase();
                currentState = GameFlowState.ClinicMode;
                OnStateChanged?.Invoke(currentState);
            }
            else
            {
                ChangeState(GameFlowState.ClinicMode);
            }
        }

        // 6. State: Ringkasan Sesi / Laporan Guru (SDG Report)
        private void EnterSessionSummaryState()
        {
            ClearAllFloatingItems();

            if (sessionSummaryPanel != null)
            {
                sessionSummaryPanel.SetActive(true);
            }

            SetBedVisibility(false);

            if (teacherDashboard != null)
            {
                teacherDashboard.RefreshDashboard();
            }
        }

        /// <summary>
        /// Navigasi kembali ke menu utama dari mode manapun.
        /// </summary>
        public void ReturnToMainMenu()
        {
            ChangeState(GameFlowState.MainMenu);
        }

        /// <summary>
        /// Membersihkan seluruh item virtual herbal / P3K agar tidak ada objek melayang di scene.
        /// </summary>
        private void ClearAllFloatingItems()
        {
            if (itemSpawner != null)
            {
                itemSpawner.ClearSpawnedItems();
            }

            var remaining = FindObjectsByType<ARInteractableItem>(FindObjectsInactive.Include);
            foreach (var itm in remaining)
            {
                if (itm != null)
                {
                    Destroy(itm.gameObject);
                }
            }
        }

        private void SetBedVisibility(bool visible)
        {
            if (visible)
            {
                // Prioritas 1: Jika kasur sudah di-spawn oleh tabletop placement, gunakan itu saja
                if (tabletopPlacement != null && tabletopPlacement.SpawnedPatientInstance != null)
                {
                    tabletopPlacement.SetPatientBedActive(true);
                    if (patientBedPlaceholder != null)
                    {
                        patientBedPlaceholder.SetActive(false);
                    }
                }
                // Belum ada penempatan dinamis, kasur akan muncul saat pemain mengetuk meja
                if (patientBedPlaceholder != null)
                {
                    patientBedPlaceholder.SetActive(false);
                }
            }
            else
            {
                if (patientBedPlaceholder != null)
                {
                    patientBedPlaceholder.SetActive(false);
                }
                if (tabletopPlacement != null)
                {
                    if (tabletopPlacement.SpawnedPatientInstance != null)
                    {
                        Destroy(tabletopPlacement.SpawnedPatientInstance);
                    }
                    tabletopPlacement.ResetPlacement();
                }

                // Bersihkan semua kasur instansiasi yang ada di scene jika keluar dari mode klinik
                var allBeds = FindObjectsByType<ARKlinikNusantara.Clinic.PatientBodyHotspot>(FindObjectsInactive.Include);
                foreach (var hs in allBeds)
                {
                    if (hs != null && hs.transform.root != null)
                    {
                        var bedRoot = hs.transform.root.gameObject;
                        if (bedRoot.name.StartsWith("Instance_PatientBed"))
                        {
                            Destroy(bedRoot);
                        }
                        else if (bedRoot.name.Contains("PatientBed") || bedRoot.name.Contains("Prefab_PatientBed"))
                        {
                            bedRoot.SetActive(false);
                        }
                    }
                }
            }

            var mockTable = GameObject.Find("[MOCK_AR_TABLE_SIMULATION]");
            if (mockTable != null)
            {
                mockTable.SetActive(visible);
            }

            var mockPlane = GameObject.Find("[MOCK_AR_PLANE_EDITOR]");
            if (mockPlane != null)
            {
                mockPlane.SetActive(visible);
            }
        }

        #endregion

        private void OnDestroy()
        {
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.OnItemDiscovered -= OnItemDiscoveredCallback;
            }
        }
    }
}
