using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Clinic;

    /// <summary>
    /// Mengontrol antarmuka layar penanganan pasien (Mode Klinik AR):
    /// Menampilkan narasi keluhan pasien, drawer inventori alat & bahan,
    /// indikator tahapan perawatan, dan modal verifikasi/peringatan medis.
    /// </summary>
    public class TreatmentUIController : MonoBehaviour
    {
        [Header("Referensi Controller Logika Pasien")]
        [SerializeField] private PatientTreatmentController treatmentController;

        [Header("Panel Utama")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Button backToMainMenuButton;

        [Header("Header Info Kasus Pasien")]
        [SerializeField] private TextMeshProUGUI caseTitleText;
        [SerializeField] private TextMeshProUGUI caseDescriptionText;
        [SerializeField] private TextMeshProUGUI progressStepText;

        [Header("Elemen Visual Profil Pasien & Tanda Vital")]
        [SerializeField] private Image patientAvatarImage;
        [SerializeField] private TextMeshProUGUI vitalSignsText;
        [SerializeField] private GameObject caseBadgePill;
        [SerializeField] private TextMeshProUGUI caseBadgePillText;
        [SerializeField] private Image stepProgressFillBar;

        [Header("Sub-Panel Mode Penanganan & Penempatan")]
        [SerializeField] private GameObject drawerContainer;
        [SerializeField] private GameObject bedRotationControls;
        [SerializeField] private GameObject placementBanner;

        [Header("Modal Pengantar Cerita Kasus")]
        [SerializeField] private GameObject caseIntroModal;
        [SerializeField] private TextMeshProUGUI introTitleText;
        [SerializeField] private TextMeshProUGUI introPatientNameText;
        [SerializeField] private TextMeshProUGUI introStoryText;
        [SerializeField] private TextMeshProUGUI introMissionText;
        [SerializeField] private Image introAvatarImage;
        [SerializeField] private Button introStartButton;

        [Header("Banner Panduan Tarik Alat Medis")]
        [SerializeField] private GameObject interactiveGuideBanner;
        [SerializeField] private TextMeshProUGUI interactiveGuideText;

        [Header("Drawer / Daftar Pilihan Bahan & Alat")]
        [Tooltip("Transform induk kontainer item drawer (GridLayoutGroup)")]
        [SerializeField] private Transform drawerItemContainer;

        [Tooltip("Prefab tombol item pada drawer")]
        [SerializeField] private GameObject drawerItemButtonPrefab;

        [Header("Modal Dialog Umpan Balik Medis")]
        [SerializeField] private GameObject feedbackModalRoot;
        [SerializeField] private TextMeshProUGUI feedbackTitleText;
        [SerializeField] private TextMeshProUGUI feedbackMessageText;
        [SerializeField] private Button feedbackDismissButton;

        private Button tabAllBtn;
        private Button tabHerbalBtn;
        private Button tabP3KBtn;
        private bool isDrawerCollapsed = false;
        private GameObject patientInfoPanel;
        private Button toggleCaseInfoBtn;

        private ItemData activeSelectedItem;
        public ItemData ActiveSelectedItem => activeSelectedItem;
        private PatientCaseData lastIntroShownCase;
        private bool introDismissedForCurrentCase = false;

        private void Awake()
        {
            if (treatmentController == null)
            {
                treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            }

            if (hudRoot == null)
            {
                hudRoot = gameObject;
            }

            // Auto-wiring referensi panel sub-mode
            if (drawerContainer == null)
            {
                var drawer = FindSafeChild("DrawerContainer");
                if (drawer != null) drawerContainer = drawer.gameObject;
            }

            if (bedRotationControls == null)
            {
                var bed = FindSafeChild("BedRotationControls");
                if (bed != null) bedRotationControls = bed.gameObject;
            }

            if (placementBanner == null)
            {
                var pb = FindSafeChild("PlacementInstructionBanner");
                if (pb != null) placementBanner = pb.gameObject;
            }

            if (interactiveGuideBanner == null)
            {
                var banner = FindSafeChild("DrawerGuideBanner") ?? FindSafeChild("TopHeaderCard/DrawerGuideBanner") ?? transform.parent?.Find("DrawerGuideBanner");
                if (banner != null) interactiveGuideBanner = banner.gameObject;
            }

            if (caseIntroModal == null)
            {
                var modal = FindSafeChild("Modal_CaseStoryIntro") ?? transform.parent?.Find("Modal_CaseStoryIntro");
                if (modal != null) caseIntroModal = modal.gameObject;
            }

            if (drawerItemContainer == null && drawerContainer != null)
            {
                var grid = drawerContainer.transform.Find("DrawerScrollView/DrawerGrid") ??
                           drawerContainer.transform.Find("DrawerGrid");
                if (grid != null) drawerItemContainer = grid;
            }

            if (caseTitleText == null)
            {
                caseTitleText = (FindSafeChild("TopHeaderCard/HeaderTopRow/CaseTitleText")
                                 ?? FindSafeChild("TopHeaderCard/CaseTitleText")
                                 ?? transform.Find("CaseTitleText"))?.GetComponent<TextMeshProUGUI>();
            }

            if (patientInfoPanel == null)
            {
                patientInfoPanel = FindSafeChild("TopHeaderCard/PatientInfoPanel")?.gameObject;
            }

            if (caseDescriptionText == null)
            {
                caseDescriptionText = (FindSafeChild("TopHeaderCard/PatientInfoPanel/CaseDescText")
                                       ?? FindSafeChild("TopHeaderCard/CaseDescText")
                                       ?? transform.Find("CaseDescText"))?.GetComponent<TextMeshProUGUI>();
            }

            if (vitalSignsText == null)
            {
                vitalSignsText = (FindSafeChild("TopHeaderCard/PatientInfoPanel/VitalSignsText")
                                  ?? FindSafeChild("TopHeaderCard/VitalRow/VitalSignsText"))?.GetComponent<TextMeshProUGUI>();
            }

            if (progressStepText == null)
            {
                progressStepText = (FindSafeChild("TopHeaderCard/HeaderMetaRow/ProgressStepText")
                                    ?? FindSafeChild("TopHeaderCard/ProgressStepText")
                                    ?? transform.Find("ProgressStepText"))?.GetComponent<TextMeshProUGUI>();
            }

            if (backToMainMenuButton == null)
            {
                backToMainMenuButton = (FindSafeChild("TopHeaderCard/HeaderTopRow/Btn_KembaliMenu")
                                        ?? FindSafeChild("TopHeaderCard/HeaderTopRow/HeaderButtonsRow/Btn_KembaliMenu")
                                        ?? FindSafeChild("TopHeaderCard/Btn_KembaliMenu")
                                        ?? transform.Find("Btn_KembaliMenu"))?.GetComponent<Button>();
            }

            if (toggleCaseInfoBtn == null)
            {
                toggleCaseInfoBtn = FindSafeChild("TopHeaderCard/HeaderMetaRow/Btn_ToggleCaseInfo")?.GetComponent<Button>();
            }
            if (toggleCaseInfoBtn != null)
            {
                toggleCaseInfoBtn.onClick.RemoveAllListeners();
                toggleCaseInfoBtn.onClick.AddListener(TogglePatientInfoPanel);
            }

            if (backToMainMenuButton != null)
            {
                backToMainMenuButton.onClick.RemoveAllListeners();
                backToMainMenuButton.onClick.AddListener(OnBackClicked);
            }

            if (feedbackDismissButton != null)
            {
                feedbackDismissButton.onClick.RemoveAllListeners();
                feedbackDismissButton.onClick.AddListener(HideFeedbackModal);
            }

            var btnToggle = (drawerContainer != null ? drawerContainer.transform.Find("DrawerHeader/Btn_ToggleDrawer") : null)
                            ?? FindSafeChild("DrawerContainer/DrawerHeader/Btn_ToggleDrawer");
            var btnToggleComp = btnToggle != null ? btnToggle.GetComponent<Button>() : null;
            if (btnToggleComp != null)
            {
                btnToggleComp.onClick.RemoveAllListeners();
                btnToggleComp.onClick.AddListener(ToggleDrawerCollapsed);
            }

            SetupBedRotationControls();
            SetupFilterTabs();

            HideFeedbackModal();

            // Default saat awal masuk adalah mode penempatan (laci tertutup sampai kasur diletakkan)
            SetPlacementMode(true);
        }

        private void OnEnable()
        {
            SetupFilterTabs();
            SetupBedRotationControls();
            UpdateClinicResponsiveLayout();
            StartCoroutine(RefreshLayoutNextFrame());
        }

        private void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy)
            {
                UpdateClinicResponsiveLayout();
            }
        }

        private System.Collections.IEnumerator RefreshLayoutNextFrame()
        {
            yield return null;
            RefreshFilterTabsLayout();
            UpdateClinicResponsiveLayout();
        }

        public void RefreshFilterTabsLayout()
        {
            if (drawerContainer == null) return;
            var ft = drawerContainer.transform.Find("FilterTabs");
            if (ft != null && ft.gameObject.activeInHierarchy)
            {
                var rt = ft.GetComponent<RectTransform>();
                if (rt != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                    Canvas.ForceUpdateCanvases();
                    foreach (var tmp in ft.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                        tmp.overflowMode = TextOverflowModes.Overflow;
                        tmp.enableAutoSizing = false;
                        tmp.fontSize = 28f;
                        tmp.fontSizeMin = 28f;
                        tmp.fontSizeMax = 28f;
                        tmp.SetAllDirty();
                        tmp.ForceMeshUpdate();
                    }
                }
            }
        }

        public enum DrawerCategoryFilter { All, Herbal, P3K }
        private DrawerCategoryFilter currentFilter = DrawerCategoryFilter.All;

        /// <summary>
        /// Mengatur visibilitas UI antara fase penempatan kasur AR dan fase tindakan medis.
        /// Saat penempatan: Laci obat dan kontrol rotasi disembunyikan agar layar AR lega.
        /// Saat kasur diletakkan: Laci obat dan kontrol rotasi dimunculkan.
        /// </summary>
        public void SetPlacementMode(bool inPlacementMode)
        {
            if (drawerContainer != null)
            {
                drawerContainer.SetActive(!inPlacementMode);
                if (!inPlacementMode)
                {
                    RefreshFilterTabsLayout();
                    var sc = drawerContainer.transform.Find("DrawerScrollView")?.GetComponent<RectTransform>();
                    if (sc != null) LayoutRebuilder.ForceRebuildLayoutImmediate(sc);
                }
            }
            if (bedRotationControls != null)
            {
                bedRotationControls.SetActive(false); // Sembunyikan panel samping agar tidak menghalangi tampilan AR kasur
            }
            if (placementBanner != null) placementBanner.SetActive(inPlacementMode);
            if (interactiveGuideBanner != null) interactiveGuideBanner.SetActive(!inPlacementMode);
            UpdateClinicResponsiveLayout();
        }

        /// <summary>
        /// Mengecilkan atau membesarkan laci obat agar pemain bisa melihat kasur secara penuh kapan pun.
        /// </summary>
        public void ToggleDrawerCollapsed()
        {
            if (drawerContainer == null) return;
            isDrawerCollapsed = !isDrawerCollapsed;

            var scroll = drawerContainer.transform.Find("DrawerScrollView");
            if (scroll != null) scroll.gameObject.SetActive(!isDrawerCollapsed);
            var tabs = drawerContainer.transform.Find("FilterTabs");
            if (tabs != null)
            {
                tabs.gameObject.SetActive(!isDrawerCollapsed);
                if (!isDrawerCollapsed)
                {
                    RefreshFilterTabsLayout();
                }
            }

            UpdateDrawerToggleButtonLabel();
            UpdateClinicResponsiveLayout();
        }

        private void TogglePatientInfoPanel()
        {
            if (patientInfoPanel == null)
            {
                patientInfoPanel = FindSafeChild("TopHeaderCard/PatientInfoPanel")?.gameObject;
            }
            if (patientInfoPanel == null) return;

            SetPatientInfoPanelOpen(!patientInfoPanel.activeSelf);
        }

        private void SetPatientInfoPanelOpen(bool open)
        {
            if (patientInfoPanel == null)
            {
                patientInfoPanel = FindSafeChild("TopHeaderCard/PatientInfoPanel")?.gameObject;
            }
            if (patientInfoPanel == null) return;

            if (patientInfoPanel.activeSelf != open)
            {
                patientInfoPanel.SetActive(open);
                UpdateClinicResponsiveLayout();
            }
        }

        private void UpdateDrawerToggleButtonLabel()
        {
            if (drawerContainer == null) return;
            var toggleBtn = drawerContainer.transform.Find("DrawerHeader/Btn_ToggleDrawer");
            var toggleText = toggleBtn != null ? toggleBtn.GetComponentInChildren<TextMeshProUGUI>() : null;
            if (toggleText != null)
            {
                toggleText.text = isDrawerCollapsed ? "Buka" : "Tutup";
            }
        }

        /// <summary>
        /// Menyelaraskan tinggi TopHeaderCard, tinggi laci obat (total <= 55% tinggi SafeContent),
        /// posisi DrawerGuideBanner tepat di atas laci, dan lebar 2 kolom kartu agar pas di semua rasio layar.
        /// </summary>
        public void UpdateClinicResponsiveLayout()
        {
            var safeRt = FindSafeChild("TopHeaderCard")?.parent as RectTransform
                         ?? (transform.Find("SafeContent") as RectTransform)
                         ?? (transform as RectTransform);

            if (safeRt == null) return;

            Canvas.ForceUpdateCanvases();

            float safeW = safeRt.rect.width;
            float safeH = safeRt.rect.height;
            if (safeW <= 50f || safeH <= 50f)
            {
                safeW = 1080f;
                safeH = 1920f;
            }

            // 1. Rebuild TopHeaderCard agar tinggi mengikuti wrap keluhan & tanda vital aktual
            var headerRt = FindSafeChild("TopHeaderCard") as RectTransform;
            float headerH = 230f;
            if (headerRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(headerRt);
                headerH = Mathf.Max(140f, headerRt.rect.height);
            }

            // 2. Angkat laci sedikit dari tepi bawah agar aman dari gesture bar & cukup tinggi untuk 2 baris penuh + ruang scroll jari
            float drawerBottomOffset = isDrawerCollapsed ? 18f : 44f;
            float maxCombinedBudget = safeH * 0.56f;
            float targetOpenDrawerH = Mathf.Clamp(safeH * 0.27f, 440f, 540f);
            float budgetRemainingForDrawer = Mathf.Max(320f, maxCombinedBudget - headerH - drawerBottomOffset - 8f);
            float drawerOpenH = Mathf.Min(targetOpenDrawerH, budgetRemainingForDrawer);
            float currentDrawerH = isDrawerCollapsed ? 62f : drawerOpenH;

            if (drawerContainer != null)
            {
                var drawerRt = drawerContainer.GetComponent<RectTransform>();
                if (drawerRt != null)
                {
                    drawerRt.anchoredPosition = new Vector2(drawerRt.anchoredPosition.x, drawerBottomOffset);
                    drawerRt.sizeDelta = new Vector2(drawerRt.sizeDelta.x, currentDrawerH);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(drawerRt);
                }
                UpdateDrawerToggleButtonLabel();
                UpdateDrawerGridCellSize(safeW);
                EnsureCenterScrollIndicator();
            }

            // 3. Posisikan DrawerGuideBanner tepat di atas laci (atau di bawah bila laci tersembunyi)
            if (interactiveGuideBanner != null)
            {
                var bannerRt = interactiveGuideBanner.GetComponent<RectTransform>();
                if (bannerRt != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(bannerRt);
                    float bottomOffset = (drawerContainer != null && drawerContainer.activeSelf)
                        ? (drawerBottomOffset + currentDrawerH + 8f)
                        : 16f;
                    bannerRt.anchoredPosition = new Vector2(bannerRt.anchoredPosition.x, bottomOffset);
                }
            }
        }

        private void EnsureCenterScrollIndicator()
        {
            if (drawerContainer == null) return;
            var scrollTr = drawerContainer.transform.Find("DrawerScrollView");
            var scrollRect = scrollTr != null ? scrollTr.GetComponent<ScrollRect>() : null;
            if (scrollTr == null || scrollRect == null) return;

            var scrollImg = scrollTr.GetComponent<Image>();
            if (scrollImg != null)
            {
                scrollImg.raycastTarget = true;
            }

            var barTr = drawerContainer.transform.Find("CenterScrollBar");
            GameObject barObj;
            if (barTr == null)
            {
                barObj = new GameObject("CenterScrollBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
                barObj.transform.SetParent(drawerContainer.transform, false);

                var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
                slidingArea.transform.SetParent(barObj.transform, false);
                var slideRt = slidingArea.GetComponent<RectTransform>();
                slideRt.anchorMin = Vector2.zero;
                slideRt.anchorMax = Vector2.one;
                slideRt.offsetMin = Vector2.zero;
                slideRt.offsetMax = Vector2.zero;

                var handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                handleObj.transform.SetParent(slidingArea.transform, false);
                var handleRt = handleObj.GetComponent<RectTransform>();
                handleRt.anchorMin = Vector2.zero;
                handleRt.anchorMax = Vector2.one;
                handleRt.offsetMin = Vector2.zero;
                handleRt.offsetMax = Vector2.zero;
            }
            else
            {
                barObj = barTr.gameObject;
            }

            var theme = UIThemeData.LoadDefault();
            Sprite pillSprite = (theme != null && theme.pillFlatSprite != null) ? theme.pillFlatSprite : Resources.Load<Sprite>("UI/ui_pill_flat");

            var barRt = barObj.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.pivot = new Vector2(0.5f, 0.5f);
            barRt.offsetMin = new Vector2(-6f, 8f);
            barRt.offsetMax = new Vector2(6f, -114f);

            var trackImg = barObj.GetComponent<Image>();
            Color trackCol = theme != null ? theme.primaryText : new Color(0.176f, 0.227f, 0.353f, 1f);
            trackCol.a = 0.14f;
            trackImg.color = trackCol;
            if (pillSprite != null)
            {
                trackImg.sprite = pillSprite;
                trackImg.type = Image.Type.Sliced;
            }
            trackImg.raycastTarget = true;

            var handleTr = barObj.transform.Find("Sliding Area/Handle");
            var handleRtRef = handleTr != null ? handleTr.GetComponent<RectTransform>() : null;
            var handleImg = handleTr != null ? handleTr.GetComponent<Image>() : null;
            if (handleImg != null)
            {
                Color handleCol = theme != null ? theme.primaryTeal : new Color(0.169f, 0.722f, 0.647f, 1f);
                handleCol.a = 0.65f;
                handleImg.color = handleCol;
                if (pillSprite != null)
                {
                    handleImg.sprite = pillSprite;
                    handleImg.type = Image.Type.Sliced;
                }
                handleImg.raycastTarget = true;
            }

            var scrollbar = barObj.GetComponent<Scrollbar>();
            if (scrollbar != null && handleRtRef != null)
            {
                scrollbar.targetGraphic = handleImg;
                scrollbar.handleRect = handleRtRef;
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
            }

            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            barObj.transform.SetAsLastSibling();
            barObj.SetActive(!isDrawerCollapsed);
        }

        private float UpdateDrawerGridCellSize(float fallbackSafeWidth = 980f)
        {
            if (drawerItemContainer == null) return 440f;
            var gridLayout = drawerItemContainer.GetComponent<GridLayoutGroup>();
            if (gridLayout == null) return 440f;

            // Beri ruang scroll jari yang lega (60px) tepat di tengah antara dua kolom kartu
            gridLayout.spacing = new Vector2(60f, 14f);
            gridLayout.padding = new RectOffset(10, 10, 8, 28);

            var viewportRt = drawerItemContainer.parent as RectTransform;
            float viewportW = viewportRt != null ? viewportRt.rect.width : 0f;
            if (viewportW <= 100f && drawerContainer != null)
            {
                var drRt = drawerContainer.GetComponent<RectTransform>();
                if (drRt != null && drRt.rect.width > 100f)
                {
                    viewportW = drRt.rect.width - 32f;
                }
            }
            if (viewportW <= 100f)
            {
                viewportW = Mathf.Max(520f, fallbackSafeWidth - 32f);
            }

            float horizontalPadding = gridLayout.padding.left + gridLayout.padding.right;
            float spacingX = gridLayout.spacing.x;
            float usableW = Mathf.Max(400f, viewportW - horizontalPadding - spacingX);
            float cellW = Mathf.Clamp(Mathf.Floor(usableW * 0.5f), 200f, 520f);

            gridLayout.cellSize = new Vector2(cellW, 148f);

            if (drawerItemContainer is RectTransform gridRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridRt);
            }
            return cellW;
        }

        private Transform FindSafeChild(string relativePath)
        {
            return transform.Find(relativePath) ?? transform.Find($"SafeContent/{relativePath}");
        }

        private Transform FindModalCard(GameObject modalObj)
        {
            if (modalObj == null) return null;
            return modalObj.transform.Find("SafeContent/Card") ?? modalObj.transform.Find("Card");
        }

        /// <summary>
        /// Menautkan tombol kontrol rotasi kasur di sisi kanan layar (Pasti Berfungsi).
        /// </summary>
        public void SetupBedRotationControls()
        {
            var btnRotL = (FindSafeChild("BedRotationControls/Btn_PutarKiri") ?? transform.Find("Btn_PutarKiri"))?.GetComponent<Button>();
            var btnRotR = (FindSafeChild("BedRotationControls/Btn_PutarKanan") ?? transform.Find("Btn_PutarKanan"))?.GetComponent<Button>();
            var btnReset = (FindSafeChild("BedRotationControls/Btn_HadapKamera") ?? transform.Find("Btn_HadapKamera"))?.GetComponent<Button>();
            var btnRelocate = (FindSafeChild("BedRotationControls/Btn_PindahKasur") ?? transform.Find("Btn_PindahKasur"))?.GetComponent<Button>();

            if (btnRotL != null)
            {
                btnRotL.onClick.RemoveAllListeners();
                btnRotL.onClick.AddListener(() => RotateBed(-45f));
            }

            if (btnRotR != null)
            {
                btnRotR.onClick.RemoveAllListeners();
                btnRotR.onClick.AddListener(() => RotateBed(45f));
            }

            if (btnReset != null)
            {
                btnReset.onClick.RemoveAllListeners();
                btnReset.onClick.AddListener(ResetBedOrientation);
            }

            if (btnRelocate != null)
            {
                btnRelocate.onClick.RemoveAllListeners();
                btnRelocate.onClick.AddListener(RelocateBed);
            }

            var btnPutar = (FindSafeChild("TopHeaderCard/HeaderMetaRow/Btn_PutarKasur")
                            ?? FindSafeChild("TopHeaderCard/HeaderTopRow/HeaderButtonsRow/Btn_PutarKasur")
                            ?? FindSafeChild("TopHeaderCard/Btn_PutarKasur")
                            ?? transform.Find("Btn_PutarKasur"))?.GetComponent<Button>();
            if (btnPutar != null)
            {
                btnPutar.onClick.RemoveAllListeners();
                btnPutar.onClick.AddListener(() => RotateBed(45f));
            }

            var btnRelocateTop = (FindSafeChild("TopHeaderCard/HeaderMetaRow/Btn_PindahKasur")
                                  ?? FindSafeChild("TopHeaderCard/HeaderTopRow/HeaderButtonsRow/Btn_PindahKasur")
                                  ?? FindSafeChild("TopHeaderCard/Btn_PindahKasur"))?.GetComponent<Button>();
            if (btnRelocateTop != null)
            {
                btnRelocateTop.onClick.RemoveAllListeners();
                btnRelocateTop.onClick.AddListener(RelocateBed);
            }
        }

        public void RelocateBed()
        {
            var placement = FindAnyObjectByType<AR.ARTabletopPlacement>();
            if (placement != null)
            {
                placement.ResetPlacement();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }
        }

        public void RotateBed(float angle)
        {
            var manipulator = FindAnyObjectByType<AR.ARBedManipulator>();
            if (manipulator != null)
            {
                manipulator.RotateBedStep(angle);
            }
            else
            {
                var placement = FindAnyObjectByType<AR.ARTabletopPlacement>();
                GameObject bed = placement != null ? placement.SpawnedPatientInstance : GameObject.Find("Instance_PatientBed");
                if (bed != null)
                {
                    bed.transform.Rotate(Vector3.up, angle, Space.World);
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }
        }

        public void ResetBedOrientation()
        {
            var manipulator = FindAnyObjectByType<AR.ARBedManipulator>();
            if (manipulator != null)
            {
                manipulator.ResetOrientationTowardsCamera();
            }
            else
            {
                var bed = GameObject.Find("Instance_PatientBed");
                if (bed != null && Camera.main != null)
                {
                    Vector3 toCam = Camera.main.transform.position - bed.transform.position;
                    toCam.y = 0;
                    if (toCam.sqrMagnitude > 0.001f) bed.transform.rotation = Quaternion.LookRotation(toCam);
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }
        }

        /// <summary>
        /// Menautkan tab filter kategori pada kotak obat UKS (Semua, Herbal, P3K).
        /// </summary>
        public void SetupFilterTabs()
        {
            Transform tabsRoot = drawerContainer != null
                ? drawerContainer.transform.Find("FilterTabs")
                : FindSafeChild("DrawerContainer/FilterTabs");

            tabAllBtn = tabsRoot != null ? tabsRoot.Find("Tab_All")?.GetComponent<Button>() : null;
            tabHerbalBtn = tabsRoot != null ? tabsRoot.Find("Tab_Herbal")?.GetComponent<Button>() : null;
            tabP3KBtn = tabsRoot != null ? tabsRoot.Find("Tab_P3K")?.GetComponent<Button>() : null;

            var allLoadedItems = Resources.LoadAll<ItemData>("GameData/Items");
            int totalCount = allLoadedItems != null && allLoadedItems.Length > 0 ? allLoadedItems.Length : 10;
            int herbalCount = 0;
            int p3kCount = 0;
            if (allLoadedItems != null)
            {
                foreach (var it in allLoadedItems)
                {
                    if (it == null) continue;
                    if (it.Category == Core.ItemCategory.Herbal) herbalCount++;
                    else p3kCount++;
                }
            }
            if (herbalCount == 0 && p3kCount == 0) { herbalCount = 3; p3kCount = 7; }

            EnsureTabButtonConfig(tabAllBtn, $"Semua ({totalCount})");
            EnsureTabButtonConfig(tabHerbalBtn, $"Herbal ({herbalCount})");
            EnsureTabButtonConfig(tabP3KBtn, $"P3K ({p3kCount})");

            var ftRt = tabsRoot != null ? tabsRoot.GetComponent<RectTransform>() : null;
            if (ftRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(ftRt);
            }

            if (tabAllBtn != null)
            {
                tabAllBtn.onClick.RemoveAllListeners();
                tabAllBtn.onClick.AddListener(() => SetFilter(DrawerCategoryFilter.All));
            }
            if (tabHerbalBtn != null)
            {
                tabHerbalBtn.onClick.RemoveAllListeners();
                tabHerbalBtn.onClick.AddListener(() => SetFilter(DrawerCategoryFilter.Herbal));
            }
            if (tabP3KBtn != null)
            {
                tabP3KBtn.onClick.RemoveAllListeners();
                tabP3KBtn.onClick.AddListener(() => SetFilter(DrawerCategoryFilter.P3K));
            }

            UpdateFilterTabVisuals();
        }

        private void EnsureTabButtonConfig(Button btn, string defaultText)
        {
            if (btn == null) return;

            var rtBtn = btn.GetComponent<RectTransform>();
            if (rtBtn != null)
            {
                if (rtBtn.sizeDelta.x < 100f || rtBtn.sizeDelta.y < 40f)
                {
                    rtBtn.sizeDelta = new Vector2(280f, 48f);
                }
            }

            var le = btn.GetComponent<LayoutElement>();
            if (le == null) le = btn.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 140f;
            le.minHeight = 48f;
            le.preferredWidth = 280f;
            le.preferredHeight = 48f;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                var rt = tmp.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = new Vector2(6f, 2f);
                    rt.offsetMax = new Vector2(-6f, -2f);
                }
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.enableAutoSizing = false;
                tmp.fontSize = 28f;
                tmp.fontSizeMin = 28f;
                tmp.fontSizeMax = 28f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                if (!string.IsNullOrEmpty(defaultText))
                {
                    tmp.text = defaultText;
                }
                tmp.ForceMeshUpdate();
            }
        }

        public void SetFilter(DrawerCategoryFilter filter)
        {
            currentFilter = filter;
            UpdateFilterTabVisuals();
            RefreshDrawerItems();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }
        }

        private void UpdateFilterTabVisuals()
        {
            var theme = UIThemeData.LoadDefault();
            Sprite pillSprite = (theme != null && theme.pillFlatSprite != null) ? theme.pillFlatSprite : Resources.Load<Sprite>("UI/ui_pill_flat");
            Color inactiveBg = theme != null ? theme.surfaceCardCream : new Color(1.000f, 0.992f, 0.969f, 1f);
            Color inactiveTxt = theme != null ? theme.primaryText : new Color(0.176f, 0.227f, 0.353f, 1f);
            Color activeTxt = theme != null ? theme.pureWhite : Color.white;

            if (tabAllBtn != null)
            {
                bool active = currentFilter == DrawerCategoryFilter.All;
                var img = tabAllBtn.GetComponent<Image>();
                if (img != null)
                {
                    if (pillSprite != null) { img.sprite = pillSprite; img.type = Image.Type.Sliced; }
                    img.color = active ? (theme != null ? theme.neutralNavyButtonBg : new Color(0.176f, 0.227f, 0.353f, 1f)) : inactiveBg;
                }
                var tmp = tabAllBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null) tmp.color = active ? activeTxt : inactiveTxt;
            }
            if (tabHerbalBtn != null)
            {
                bool active = currentFilter == DrawerCategoryFilter.Herbal;
                var img = tabHerbalBtn.GetComponent<Image>();
                if (img != null)
                {
                    if (pillSprite != null) { img.sprite = pillSprite; img.type = Image.Type.Sliced; }
                    img.color = active ? (theme != null ? theme.badgeHerbalBg : new Color(0.133f, 0.471f, 0.290f, 1f)) : inactiveBg;
                }
                var tmp = tabHerbalBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null) tmp.color = active ? activeTxt : inactiveTxt;
            }
            if (tabP3KBtn != null)
            {
                bool active = currentFilter == DrawerCategoryFilter.P3K;
                var img = tabP3KBtn.GetComponent<Image>();
                if (img != null)
                {
                    if (pillSprite != null) { img.sprite = pillSprite; img.type = Image.Type.Sliced; }
                    img.color = active ? (theme != null ? theme.badgeP3KBg : new Color(0.102f, 0.498f, 0.447f, 1f)) : inactiveBg;
                }
                var tmp = tabP3KBtn.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null) tmp.color = active ? activeTxt : inactiveTxt;
            }
        }

        /// <summary>
        /// Menampilkan petunjuk pemeriksaan hasil tap hotspot tubuh pasien.
        /// </summary>
        public void ShowExaminationTip(string tip)
        {
            ApplyVitalSignsDisplay(tip);

            if (caseDescriptionText != null)
            {
                StartCoroutine(FlashTextNotice(caseDescriptionText));
            }

            UpdateClinicResponsiveLayout();
        }

        private System.Collections.IEnumerator FlashTextNotice(TextMeshProUGUI tmp)
        {
            var theme = UIThemeData.LoadDefault();
            Color origColor = tmp.color;
            tmp.color = theme != null ? theme.amberTextDark : new Color(0.541f, 0.337f, 0f, 1f);
            yield return new WaitForSeconds(2.0f);
            tmp.color = origColor;
        }

        public void Show()
        {
            if (hudRoot != null) hudRoot.SetActive(true);
        }

        public void Hide()
        {
            if (hudRoot != null) hudRoot.SetActive(false);
        }

        /// <summary>
        /// Menampilkan data kasus pasien yang sedang diperiksa langsung dari PatientCaseData (Single Source of Truth).
        /// </summary>
        public void DisplayCaseInfo(PatientCaseData patientCase)
        {
            if (patientCase == null) return;

            if (caseTitleText != null)
            {
                caseTitleText.text = $"<b>{patientCase.CaseTitle.ToUpper()}</b>";
            }

            if (caseDescriptionText != null)
            {
                caseDescriptionText.text = $"<b>{patientCase.PatientName}:</b> {patientCase.PatientDialogue}";
            }

            if (patientAvatarImage != null && !string.IsNullOrEmpty(patientCase.AvatarResourcePath))
            {
                Sprite avatarSprite = Resources.Load<Sprite>(patientCase.AvatarResourcePath);
                if (avatarSprite != null)
                {
                    patientAvatarImage.sprite = avatarSprite;
                }
            }

            ApplyVitalSignsDisplay(patientCase.InitialVitalSigns);

            int totalSteps = patientCase.RequiredTreatmentSteps != null ? patientCase.RequiredTreatmentSteps.Count : 1;
            SetPatientInfoPanelOpen(false);
            UpdateProgressIndicator(0, totalSteps);
            UpdateClinicResponsiveLayout();

            // Tampilkan kartu cerita pengantar awal kasus
            ShowCaseStoryIntro(patientCase);
        }

        public void ForceResetIntroTracking()
        {
            lastIntroShownCase = null;
            introDismissedForCurrentCase = false;
        }

        public void DismissIntroModal()
        {
            introDismissedForCurrentCase = true;
            if (caseIntroModal != null) caseIntroModal.SetActive(false);
        }

        public void ShowCaseStoryIntro(PatientCaseData patientCase)
        {
            if (patientCase == null) return;
            if (lastIntroShownCase == patientCase && introDismissedForCurrentCase)
            {
                return;
            }
            if (lastIntroShownCase != patientCase)
            {
                lastIntroShownCase = patientCase;
                introDismissedForCurrentCase = false;
            }

            if (caseIntroModal == null)
            {
                caseIntroModal = transform.Find("Modal_CaseStoryIntro")?.gameObject ??
                                 transform.parent?.Find("Modal_CaseStoryIntro")?.gameObject;
            }

            if (caseIntroModal != null)
            {
                caseIntroModal.SetActive(true);

                var introCard = FindModalCard(caseIntroModal);
                var titleTmp = introTitleText ?? introCard?.Find("IntroTitle")?.GetComponent<TextMeshProUGUI>();
                if (titleTmp != null) titleTmp.text = "PASIEN BARU DI RUANG UKS";

                var nameTmp = introPatientNameText ?? introCard?.Find("PatientNameBadge")?.GetComponent<TextMeshProUGUI>();
                if (nameTmp != null) nameTmp.text = $"<b>{patientCase.PatientName.ToUpper()}</b> (Siswa SD)";

                var storyTmp = introStoryText ?? introCard?.Find("IncidentStoryText")?.GetComponent<TextMeshProUGUI>();
                if (storyTmp != null) storyTmp.text = $"<b>Apa yang terjadi?</b>\n{patientCase.IncidentStory}";

                var missionTmp = introMissionText ?? introCard?.Find("MissionChecklistText")?.GetComponent<TextMeshProUGUI>();
                if (missionTmp != null) missionTmp.text = $"<b>Misi Dokter Cilik:</b>\n{patientCase.MissionChecklist}";

                var avImg = introAvatarImage ?? introCard?.Find("AvatarPlate/AvatarIcon")?.GetComponent<Image>();
                if (avImg != null && !string.IsNullOrEmpty(patientCase.AvatarResourcePath))
                {
                    var sp = Resources.Load<Sprite>(patientCase.AvatarResourcePath);
                    if (sp != null) avImg.sprite = sp;
                }

                // Wire tombol pemilih kasus cepat (Doni / Siti / Budi)
                WireCaseSelectorButton("CaseSwitcherRow/Btn_CaseDoni", Core.PatientCondition.LukaGores, patientCase.Condition);
                WireCaseSelectorButton("CaseSwitcherRow/Btn_CaseSiti", Core.PatientCondition.DemamRingan, patientCase.Condition);
                WireCaseSelectorButton("CaseSwitcherRow/Btn_CaseBudi", Core.PatientCondition.KeseleoRingan, patientCase.Condition);

                var startBtn = introStartButton ?? introCard?.Find("Btn_StartTreatment")?.GetComponent<Button>();
                if (startBtn != null)
                {
                    var btnText = startBtn.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = $"Mulai Rawat {patientCase.PatientName} >";

                    startBtn.onClick.RemoveAllListeners();
                    startBtn.onClick.AddListener(() =>
                    {
                        introDismissedForCurrentCase = true;
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSFX();
                        caseIntroModal.SetActive(false);
                        ShowInteractiveGuide(patientCase.Step1GuidePrompt);
                    });
                }
            }
        }

        private void WireCaseSelectorButton(string relativePath, Core.PatientCondition targetCond, Core.PatientCondition activeCond)
        {
            if (caseIntroModal == null) return;
            var card = FindModalCard(caseIntroModal);
            var btn = (card != null ? card.Find(relativePath) : null)?.GetComponent<Button>()
                      ?? caseIntroModal.transform.Find($"Card/{relativePath}")?.GetComponent<Button>();
            if (btn == null) return;

            bool isSelected = targetCond == activeCond;
            var theme = UIThemeData.LoadDefault();
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = isSelected
                    ? (theme != null ? theme.primaryButtonBg : new Color(0.102f, 0.498f, 0.447f, 1f))
                    : (theme != null ? theme.softTealPlate : new Color(0.902f, 0.969f, 0.957f, 1f));
            }
            var btnTxt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (btnTxt != null)
            {
                btnTxt.color = isSelected
                    ? (theme != null ? theme.pureWhite : Color.white)
                    : (theme != null ? theme.primaryText : new Color(0.176f, 0.227f, 0.353f, 1f));
            }

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSFX();
                if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
                if (treatmentController != null)
                {
                    treatmentController.SwitchToCaseCondition(targetCond, true);
                }
            });
        }

        public void ShowInteractiveGuide(string message)
        {
            if (interactiveGuideBanner == null)
            {
                var banner = FindSafeChild("DrawerGuideBanner") ?? FindSafeChild("TopHeaderCard/DrawerGuideBanner");
                if (banner != null) interactiveGuideBanner = banner.gameObject;
            }

            if (interactiveGuideText == null && interactiveGuideBanner != null)
            {
                interactiveGuideText = interactiveGuideBanner.GetComponentInChildren<TextMeshProUGUI>();
            }

            if (interactiveGuideBanner != null && !interactiveGuideBanner.activeSelf)
                interactiveGuideBanner.SetActive(true);

            if (interactiveGuideText != null)
                interactiveGuideText.text = message;

            UpdateClinicResponsiveLayout();
        }

        public void OnItemCardSelected(ItemData item, GameObject clickedBtnObj = null)
        {
            activeSelectedItem = item;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSFX();

            UpdateDrawerSelectedCardHighlight(clickedBtnObj);
            ShowInteractiveGuide($"Tarik <b>{item.ItemName}</b> ke area luka pasien (atau ketuk titik luka yang menyala di tubuh pasien)!");
            HighlightRelevantHotspots();
        }

        private void UpdateDrawerSelectedCardHighlight(GameObject selectedBtnObj)
        {
            if (drawerItemContainer == null) return;
            var theme = UIThemeData.LoadDefault();
            Color selectedBg = theme != null ? theme.softYellowPlate : new Color(1.000f, 0.973f, 0.882f, 1f);
            Color normalBg = theme != null ? theme.surfaceCardCream : new Color(1.000f, 0.992f, 0.969f, 1f);
            for (int i = 0; i < drawerItemContainer.childCount; i++)
            {
                var child = drawerItemContainer.GetChild(i).gameObject;
                var img = child.GetComponent<Image>();
                if (img == null) continue;

                img.color = (child == selectedBtnObj) ? selectedBg : normalBg;
            }
        }

        public void OnItemDragStarted(ItemData item)
        {
            activeSelectedItem = item;
            ShowInteractiveGuide($"Arahkan dan lepaskan <b>{item.ItemName}</b> tepat di atas area keluhan pasien!");
            HighlightRelevantHotspots();
        }

        public void OnItemDragCancelled()
        {
            ShowInteractiveGuide("Tarik alat medis dari kotak obat langsung ke luka di tubuh pasien untuk merawatnya");
        }

        public void OnItemApplied(ItemData item, PatientBodyHotspot hotspot)
        {
            activeSelectedItem = null;
            UpdateDrawerSelectedCardHighlight(null);
        }

        public void OnWrongItemRejected(ItemData wrongItem, string activeStepGuidePrompt = null)
        {
            activeSelectedItem = null;
            UpdateDrawerSelectedCardHighlight(null);

            if (!string.IsNullOrWhiteSpace(activeStepGuidePrompt))
            {
                ShowInteractiveGuide(activeStepGuidePrompt);
            }
        }

        private void HighlightRelevantHotspots()
        {
            var hotspots = FindObjectsByType<PatientBodyHotspot>(FindObjectsInactive.Exclude);
            foreach (var hs in hotspots)
            {
                if (hs != null && hs.gameObject.activeInHierarchy)
                {
                    hs.SetHovered(true);
                }
            }
        }

        private Coroutine progressTweenCoroutine;

        public void UpdateProgressIndicator(int currentStep, int totalSteps)
        {
            if (currentStep > 0)
            {
                SetPatientInfoPanelOpen(false);
            }

            if (progressStepText != null)
            {
                progressStepText.text = $"Langkah <b>{currentStep}/{totalSteps}</b>";
                UpdateClinicResponsiveLayout();
            }

            if (stepProgressFillBar != null && totalSteps > 0)
            {
                float targetT = Mathf.Clamp01((float)currentStep / totalSteps);
                if (progressTweenCoroutine != null) StopCoroutine(progressTweenCoroutine);
                if (gameObject.activeInHierarchy)
                {
                    progressTweenCoroutine = StartCoroutine(AnimateProgressFill(targetT));
                }
                else
                {
                    var rt = stepProgressFillBar.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = new Vector2(targetT, 1f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
            }
        }

        private System.Collections.IEnumerator AnimateProgressFill(float targetT)
        {
            var rt = stepProgressFillBar.rectTransform;
            float startT = rt.anchorMax.x;
            var theme = UIThemeData.LoadDefault();
            Color baseColor = theme != null ? theme.primaryTeal : new Color(0.169f, 0.722f, 0.647f, 1f);
            Color highlightColor = Color.Lerp(baseColor, theme != null ? theme.pureWhite : Color.white, 0.35f);

            yield return ARKlinikNusantara.Utilities.Ease.Tween(0.35f, t =>
            {
                float curr = Mathf.Lerp(startT, targetT, t);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(curr, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                stepProgressFillBar.color = Color.Lerp(highlightColor, baseColor, t);
            }, ARKlinikNusantara.Utilities.Ease.OutCubic, true);

            stepProgressFillBar.color = baseColor;
            progressTweenCoroutine = null;
        }

        /// <summary>
        /// Memperbarui teks tanda vital pasien secara dinamis langsung dari PatientCaseData (Single Source of Truth).
        /// </summary>
        public void UpdateVitalSignsForStep(Core.PatientCondition condition, int stepIndex)
        {
            if (vitalSignsText == null) return;
            if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            if (treatmentController != null && treatmentController.CurrentCase != null)
            {
                ApplyVitalSignsDisplay(treatmentController.CurrentCase.GetVitalSignsForStep(stepIndex));
                UpdateClinicResponsiveLayout();
            }
        }

        private void ApplyVitalSignsDisplay(string rawText)
        {
            string tagText;
            string cleanBody;
            ExtractBracketTag(rawText, out tagText, out cleanBody);

            if (vitalSignsText != null)
            {
                vitalSignsText.text = cleanBody;
            }

            if (caseBadgePill == null)
            {
                var found = FindSafeChild("TopHeaderCard/HeaderMetaRow/CaseCategoryPill")
                            ?? FindSafeChild("TopHeaderCard/VitalRow/CaseCategoryPill");
                if (found != null) caseBadgePill = found.gameObject;
            }

            if (caseBadgePillText == null && caseBadgePill != null)
            {
                caseBadgePillText = caseBadgePill.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (caseBadgePill != null)
            {
                bool hasTag = !string.IsNullOrEmpty(tagText);
                caseBadgePill.SetActive(hasTag);
                if (hasTag && caseBadgePillText != null)
                {
                    caseBadgePillText.text = tagText;
                }
            }
        }

        public static void ExtractBracketTag(string rawText, out string tagText, out string cleanBody)
        {
            tagText = string.Empty;
            cleanBody = rawText ?? string.Empty;
            if (string.IsNullOrWhiteSpace(cleanBody)) return;

            string trimmed = cleanBody.TrimStart();
            bool hadLeadingBold = false;
            if (trimmed.StartsWith("<b>", System.StringComparison.OrdinalIgnoreCase))
            {
                hadLeadingBold = true;
                trimmed = trimmed.Substring(3).TrimStart();
            }

            if (trimmed.StartsWith("["))
            {
                int closeIdx = trimmed.IndexOf(']');
                if (closeIdx > 1)
                {
                    string rawTag = trimmed.Substring(1, closeIdx - 1).Trim();
                    string remainder = trimmed.Substring(closeIdx + 1).TrimStart();
                    if (!string.IsNullOrEmpty(rawTag))
                    {
                        var info = System.Globalization.CultureInfo.InvariantCulture.TextInfo;
                        tagText = info.ToTitleCase(rawTag.ToLowerInvariant());
                        cleanBody = hadLeadingBold ? ("<b>" + remainder) : remainder;
                    }
                }
            }
        }

        /// <summary>
        /// Mengisi drawer item dengan seluruh daftar ItemData yang tersedia di game.
        /// Siswa dapat memilih bahan apa pun untuk menguji pemahaman tindakan medis mereka.
        /// </summary>
        public void RefreshDrawerItems()
        {
            if (drawerItemContainer == null)
            {
                var drawerRoot = drawerContainer != null ? drawerContainer.transform : FindSafeChild("DrawerContainer");
                var grid = drawerRoot != null
                    ? (drawerRoot.Find("DrawerScrollView/DrawerGrid") ?? drawerRoot.Find("DrawerGrid"))
                    : null;
                if (grid != null) drawerItemContainer = grid;
                else if (drawerRoot != null) drawerItemContainer = drawerRoot;
                else return;
            }

            // Bersihkan item tombol lama (nonaktifkan seketika agar GridLayoutGroup langsung bersih)
            for (int i = drawerItemContainer.childCount - 1; i >= 0; i--)
            {
                var child = drawerItemContainer.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            var manager = InventoryEncyclopediaManager.Instance;
            IReadOnlyList<ItemData> items = null;
            if (manager != null && manager.AllAvailableItems != null && manager.AllAvailableItems.Count > 0)
            {
                items = manager.AllAvailableItems;
            }
            else
            {
                // Fallback muat langsung dari Resources
                var loaded = Resources.LoadAll<ItemData>("GameData/Items");
                if (loaded != null && loaded.Length > 0)
                {
                    items = loaded;
                }
            }

            if (items == null || items.Count == 0)
            {
                Debug.LogWarning("[TreatmentUIController] Tidak ada ItemData yang ditemukan untuk drawer!");
                return;
            }

            // Sesuaikan ukuran kolom GridLayoutGroup agar selalu pas 2 kolom pada lebar layar apa pun
            float cellW = UpdateDrawerGridCellSize();

            int createdCount = 0;

            // Tampilkan tombol aksi langsung dari PatientCaseData (contoh: "Istirahatkan", "Beri Minum Air")
            if (currentFilter == DrawerCategoryFilter.All || currentFilter == DrawerCategoryFilter.P3K)
            {
                var allCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
                if (allCases != null)
                {
                    HashSet<string> addedActionIds = new HashSet<string>();
                    foreach (var c in allCases)
                    {
                        if (c == null || c.RequiredTreatmentSteps == null) continue;
                        foreach (var step in c.RequiredTreatmentSteps)
                        {
                            if (step != null && step.IsActionStep && !addedActionIds.Contains(step.requiredActionId))
                            {
                                addedActionIds.Add(step.requiredActionId);
                                CreateStyledActionButton(step, cellW);
                                createdCount++;
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null) continue;

                // Filter kategori tab aktif
                if (currentFilter == DrawerCategoryFilter.Herbal && item.Category != Core.ItemCategory.Herbal) continue;
                if (currentFilter == DrawerCategoryFilter.P3K && item.Category != Core.ItemCategory.P3K) continue;

                GameObject btnObj = CreateStyledDrawerButton(item, cellW);
                SetupDrawerItemButton(btnObj, item);
                createdCount++;
            }

            Debug.Log($"[TreatmentUIController] Berhasil membuat {createdCount} tombol opsi penanganan pasien (Filter: {currentFilter}).");
        }

        private GameObject CreateStyledActionButton(TreatmentStep actionStep, float cellWidth = 450f)
        {
            GameObject btnObj = new GameObject($"Btn_{actionStep.requiredActionId}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UIButtonFeedback));
            btnObj.transform.SetParent(drawerItemContainer, false);

            var rect = btnObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(cellWidth, 148f);

            var theme = UIThemeData.LoadDefault();
            Color cardBg = theme != null ? theme.surfaceCardCream : new Color(1.000f, 0.992f, 0.969f, 1f);
            Color textDark = theme != null ? theme.primaryText : new Color(0.176f, 0.227f, 0.353f, 1f);

            var img = btnObj.GetComponent<Image>();
            img.color = cardBg;
            Sprite btnSprite = (theme != null && theme.cardCreamSprite != null) ? theme.cardCreamSprite : Resources.Load<Sprite>("UI/ui_card_cream");
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
            }

            var btn = btnObj.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, textDark, 0.06f);
            colors.pressedColor = Color.Lerp(Color.white, textDark, 0.14f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;

            GameObject iconPlate = new GameObject("IconPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconPlate.transform.SetParent(btnObj.transform, false);
            var plateRect = iconPlate.GetComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(0f, 0.5f);
            plateRect.anchorMax = new Vector2(0f, 0.5f);
            plateRect.pivot = new Vector2(0f, 0.5f);
            plateRect.anchoredPosition = new Vector2(10f, 0f);
            plateRect.sizeDelta = new Vector2(72f, 72f);

            var plateImg = iconPlate.GetComponent<Image>();
            plateImg.color = theme != null ? theme.softYellowPlate : new Color(1.000f, 0.973f, 0.882f, 1f);
            Sprite pillSprite = (theme != null && theme.pillFlatSprite != null) ? theme.pillFlatSprite : Resources.Load<Sprite>("UI/ui_pill_flat");
            if (pillSprite != null)
            {
                plateImg.sprite = pillSprite;
                plateImg.type = Image.Type.Sliced;
            }
            plateImg.raycastTarget = false;

            GameObject iconObj = new GameObject("ActionIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(iconPlate.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(6f, 6f);
            iconRect.offsetMax = new Vector2(-6f, -6f);

            var iconImg = iconObj.GetComponent<Image>();
            iconImg.raycastTarget = false;
            Sprite spr = Resources.Load<Sprite>(actionStep.requiredActionId.Contains("minum") ? "Icons/icon_air_mengalir" : "Icons/icon_badge_redcross");
            if (spr != null)
            {
                iconImg.sprite = spr;
                iconImg.preserveAspect = true;
            }

            GameObject badgePlate = new GameObject("CategoryBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgePlate.transform.SetParent(btnObj.transform, false);
            var badgeRect = badgePlate.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.78f);
            badgeRect.anchorMax = new Vector2(0f, 0.78f);
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(92f, 0f);
            badgeRect.sizeDelta = new Vector2(180f, 44f);

            var badgeImg = badgePlate.GetComponent<Image>();
            badgeImg.color = theme != null ? theme.badgeAksiBg : new Color(1.000f, 0.788f, 0.235f, 1f);
            if (pillSprite != null)
            {
                badgeImg.sprite = pillSprite;
                badgeImg.type = Image.Type.Sliced;
            }
            badgeImg.raycastTarget = false;

            GameObject badgeTxtObj = new GameObject("BadgeText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            badgeTxtObj.transform.SetParent(badgePlate.transform, false);
            var bTxtRt = badgeTxtObj.GetComponent<RectTransform>();
            bTxtRt.anchorMin = Vector2.zero;
            bTxtRt.anchorMax = Vector2.one;
            bTxtRt.offsetMin = new Vector2(6f, 0f);
            bTxtRt.offsetMax = new Vector2(-6f, 0f);

            var badgeTmp = badgeTxtObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) badgeTmp.font = theme.mainFont;
            badgeTmp.text = "AKSI P3K";
            badgeTmp.fontSize = 28f;
            badgeTmp.fontSizeMin = 28f;
            badgeTmp.fontSizeMax = 28f;
            badgeTmp.enableAutoSizing = false;
            badgeTmp.textWrappingMode = TextWrappingModes.NoWrap;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = theme != null ? theme.badgeAksiText : textDark;
            badgeTmp.raycastTarget = false;

            GameObject titleObj = new GameObject("ItemNameText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(btnObj.transform, false);
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.04f);
            titleRect.anchorMax = new Vector2(1f, 0.62f);
            titleRect.offsetMin = new Vector2(92f, 0f);
            titleRect.offsetMax = new Vector2(-10f, 0f);

            var titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) titleTmp.font = theme.mainFont;
            titleTmp.text = actionStep.requiredActionLabel;
            titleTmp.fontSize = 28f;
            titleTmp.fontSizeMin = 28f;
            titleTmp.fontSizeMax = 28f;
            titleTmp.enableAutoSizing = false;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = textDark;
            titleTmp.textWrappingMode = TextWrappingModes.Normal;
            titleTmp.overflowMode = TextOverflowModes.Overflow;
            titleTmp.raycastTarget = false;

            string actId = actionStep.requiredActionId;
            string actLabel = actionStep.requiredActionLabel;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSFX();
                if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
                if (treatmentController != null)
                {
                    treatmentController.ApplyActionTreatment(actId, actLabel);
                }
            });

            return btnObj;
        }

        /// <summary>
        /// Membuat tombol bahan dengan styling menarik, label jelas, warna kategori, dan efek interaktif.
        /// Menggunakan format 2 kolom proporsional yang lebar, nyaman disentuh anak, dan tidak berhimpitan.
        /// </summary>
        private GameObject CreateStyledDrawerButton(ItemData item, float cellWidth = 450f)
        {
            // 1. Root Button dengan 9-Sliced Rounded Corner
            GameObject btnObj = new GameObject($"Btn_{item.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UIButtonFeedback));
            btnObj.transform.SetParent(drawerItemContainer, false);

            var rect = btnObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(cellWidth, 148f);

            bool isHerbal = item.Category == Core.ItemCategory.Herbal;
            var theme = UIThemeData.LoadDefault();
            Color cardBg = theme != null ? theme.surfaceCardCream : new Color(1.000f, 0.992f, 0.969f, 1f);
            Color textDark = theme != null ? theme.primaryText : new Color(0.176f, 0.227f, 0.353f, 1f);

            var img = btnObj.GetComponent<Image>();
            img.color = cardBg;
            Sprite btnSprite = (theme != null && theme.cardCreamSprite != null) ? theme.cardCreamSprite : Resources.Load<Sprite>("UI/ui_card_cream");
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
            }

            var btn = btnObj.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, textDark, 0.06f);
            colors.pressedColor = Color.Lerp(Color.white, textDark, 0.14f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;

            // 2. Icon Plate di sisi kiri tombol (Pill lembut datar C-1)
            GameObject iconPlate = new GameObject("IconPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconPlate.transform.SetParent(btnObj.transform, false);
            var plateRect = iconPlate.GetComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(0f, 0.5f);
            plateRect.anchorMax = new Vector2(0f, 0.5f);
            plateRect.pivot = new Vector2(0f, 0.5f);
            plateRect.anchoredPosition = new Vector2(10f, 0f);
            plateRect.sizeDelta = new Vector2(72f, 72f);

            var plateImg = iconPlate.GetComponent<Image>();
            plateImg.color = isHerbal
                ? (theme != null ? theme.softGreenPlate : new Color(0.929f, 0.973f, 0.945f, 1f))
                : (theme != null ? theme.softTealPlate : new Color(0.902f, 0.969f, 0.957f, 1f));
            Sprite pillSprite = (theme != null && theme.pillFlatSprite != null) ? theme.pillFlatSprite : Resources.Load<Sprite>("UI/ui_pill_flat");
            if (pillSprite != null)
            {
                plateImg.sprite = pillSprite;
                plateImg.type = Image.Type.Sliced;
            }
            plateImg.raycastTarget = false;

            // Sprite Icon Aset Medis 2D
            GameObject iconObj = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(iconPlate.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(6f, 6f);
            iconRect.offsetMax = new Vector2(-6f, -6f);

            var iconImg = iconObj.GetComponent<Image>();
            iconImg.raycastTarget = false;
            Sprite spr = item.Icon != null ? item.Icon : Resources.Load<Sprite>($"Icons/icon_{item.Id}");
            if (spr != null)
            {
                iconImg.sprite = spr;
                iconImg.preserveAspect = true;
            }
            else
            {
                iconImg.color = isHerbal
                    ? (theme != null ? theme.badgeHerbalBg : new Color(0.133f, 0.471f, 0.290f, 1f))
                    : (theme != null ? theme.badgeP3KBg : new Color(0.102f, 0.498f, 0.447f, 1f));
            }

            // 3. Pill Badge Kategori di kanan atas (HERBAL / P3K MEDIS >= 28px)
            GameObject badgePlate = new GameObject("CategoryBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgePlate.transform.SetParent(btnObj.transform, false);
            var badgeRect = badgePlate.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.78f);
            badgeRect.anchorMax = new Vector2(0f, 0.78f);
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(92f, 0f);
            badgeRect.sizeDelta = new Vector2(isHerbal ? 156f : 196f, 44f);

            var badgeImg = badgePlate.GetComponent<Image>();
            badgeImg.color = isHerbal
                ? (theme != null ? theme.badgeHerbalBg : new Color(0.133f, 0.471f, 0.290f, 1f))
                : (theme != null ? theme.badgeP3KBg : new Color(0.102f, 0.498f, 0.447f, 1f));
            if (pillSprite != null)
            {
                badgeImg.sprite = pillSprite;
                badgeImg.type = Image.Type.Sliced;
            }
            badgeImg.raycastTarget = false;

            GameObject badgeTxtObj = new GameObject("BadgeText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            badgeTxtObj.transform.SetParent(badgePlate.transform, false);
            var bTxtRt = badgeTxtObj.GetComponent<RectTransform>();
            bTxtRt.anchorMin = Vector2.zero;
            bTxtRt.anchorMax = Vector2.one;
            bTxtRt.offsetMin = new Vector2(6f, 0f);
            bTxtRt.offsetMax = new Vector2(-6f, 0f);

            var badgeTmp = badgeTxtObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) badgeTmp.font = theme.mainFont;
            badgeTmp.text = isHerbal ? "HERBAL" : "P3K MEDIS";
            badgeTmp.fontSize = 28f;
            badgeTmp.fontSizeMin = 28f;
            badgeTmp.fontSizeMax = 28f;
            badgeTmp.enableAutoSizing = false;
            badgeTmp.textWrappingMode = TextWrappingModes.NoWrap;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = isHerbal
                ? (theme != null ? theme.badgeHerbalText : Color.white)
                : (theme != null ? theme.badgeP3KText : Color.white);
            badgeTmp.raycastTarget = false;

            // 4. Nama Utama Bahan / Alat (28px, maksimal 2 baris tanpa terpotong)
            GameObject titleObj = new GameObject("ItemNameText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(btnObj.transform, false);
            var titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.04f);
            titleRect.anchorMax = new Vector2(1f, 0.62f);
            titleRect.offsetMin = new Vector2(92f, 0f);
            titleRect.offsetMax = new Vector2(-10f, 0f);

            var titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) titleTmp.font = theme.mainFont;
            titleTmp.text = item.ItemName;
            titleTmp.fontSize = 28f;
            titleTmp.fontSizeMin = 28f;
            titleTmp.fontSizeMax = 28f;
            titleTmp.enableAutoSizing = false;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = textDark;
            titleTmp.textWrappingMode = TextWrappingModes.Normal;
            titleTmp.overflowMode = TextOverflowModes.Overflow;
            titleTmp.raycastTarget = false;

            return btnObj;
        }

        private void SetupDrawerItemButton(GameObject btnObj, ItemData item)
        {
            var btn = btnObj.GetComponent<Button>();

            // Pasang UIDragToWorldHandler opsional
            var dragHandler = btnObj.GetComponent<UIDragToWorldHandler>();
            if (dragHandler == null)
            {
                dragHandler = btnObj.AddComponent<UIDragToWorldHandler>();
            }

            var parentCanvas = GetComponentInParent<Canvas>();
            dragHandler.Initialize(item, parentCanvas, treatmentController);

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    Debug.Log($"[TreatmentUIController] Pemain memilih alat: {item.ItemName} ({item.Id}) — siap ditarik/diterapkan ke hotspot luka pasien");
                    OnItemCardSelected(item, btnObj);
                });
            }
        }

        /// <summary>
        /// Memunculkan modal dialog umpan balik medis.
        /// </summary>
        public void ShowFeedbackModal(bool isSuccess, string title, string message, bool isFinalStep)
        {
            if (feedbackModalRoot != null)
            {
                feedbackModalRoot.SetActive(true);
            }

            if (feedbackTitleText != null)
            {
                var theme = UIThemeData.LoadDefault();
                Color titleCol = isSuccess
                    ? (theme != null ? theme.successTextGreen : new Color(0.118f, 0.420f, 0.263f, 1f))
                    : (theme != null ? theme.warningTitleRed : new Color(0.600f, 0.106f, 0.106f, 1f));
                feedbackTitleText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(titleCol)}>{title}</color>";
            }

            if (feedbackMessageText != null)
            {
                feedbackMessageText.text = message;
            }
        }

        public void HideFeedbackModal()
        {
            if (feedbackModalRoot != null)
            {
                feedbackModalRoot.SetActive(false);
            }
        }

        private void OnBackClicked()
        {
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
