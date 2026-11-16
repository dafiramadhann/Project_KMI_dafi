using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Feedback;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Mascot;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Manager terpusat untuk seluruh interaksi input pemain di ruang AR:
    /// 1. Mode Cari Bahan (Tap to Collect):
    ///    - Raycast ke layer "InteractableItem" dari sentuhan layar mobile / klik mouse editor.
    ///    - Memutar efek partikel bintang & SFX collect ceria.
    ///    - Mendaftarkan bahan ke InventoryEncyclopediaManager.DiscoverItem.
    ///    - Menampilkan kartu pop-up info detail bahan edukatif.
    ///    - Menghancurkan (Destroy) objek 3D dari dunia AR.
    /// 2. Mode Pasien (Treatment Execution):
    ///    - Mengelola panel Drawer UI di bagian bawah layar berisi seluruh bahan/alat yang tersedia.
    ///    - Memeriksa kesesuaian tindakan dengan urutan penanganan kasus pasien aktif.
    ///    - Jika Benar: Menjalankan animasi sembuh/reaksi pulih, chime sukses, dan perbarui progres.
    ///    - Jika Salah: Memunculkan pop-up peringatan medis (misal: "Es batu menyebabkan menggigil!"), 
    ///      mengurangi akurasi prosedur (SDG 3), memutar peringatan lembut, dan memberi opsi coba lagi.
    /// </summary>
    public class ARInteractionHandler : MonoBehaviour
    {
        public static ARInteractionHandler Instance { get; private set; }

        [Header("Mode Input Aktif")]
        [SerializeField] private bool isExplorationActive = false;
        [SerializeField] private bool isClinicActive = false;

        [Header("Referensi Kamera AR")]
        [SerializeField] private Camera arCamera;

        [Header("1. Konfigurasi Mode Cari Bahan")]
        [Tooltip("Layer mask untuk mendeteksi objek bahan virtual")]
        [SerializeField] private LayerMask interactableItemLayer = ~0;

        [Tooltip("Jarak maksimal jangkauan raycast")]
        [SerializeField] private float maxRaycastDistance = 25f;

        [Tooltip("Pop-up modal kartu detail saat bahan dikoleksi")]
        [SerializeField] private ItemCollectedPopupUI itemInfoPopup;

        [Header("2. Konfigurasi Drawer Mode Pasien")]
        [Tooltip("Panel drawer penampung tombol bahan di bagian bawah layar")]
        [SerializeField] private GameObject treatmentDrawerPanel;

        [Tooltip("Transform induk kontainer tombol bahan (Content GridLayoutGroup)")]
        [SerializeField] private Transform drawerButtonsContainer;

        [Tooltip("Prefab tombol bahan untuk drawer")]
        [SerializeField] private GameObject drawerItemButtonPrefab;

        [Header("Referensi Controller Kasus Pasien")]
        [SerializeField] private PatientTreatmentController treatmentController;

        [Header("Referensi Dialog Pop-up Peringatan & Sukses")]
        [SerializeField] private EducationalPopupDialog warningPopupDialog;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
            }

            if (treatmentController == null)
            {
                treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            }

            if (warningPopupDialog == null)
            {
                warningPopupDialog = FindAnyObjectByType<EducationalPopupDialog>();
            }
        }

        private void Update()
        {
            if (isExplorationActive)
            {
                HandleExplorationInput();
            }
        }

        #region Mode Kontrol Switcher
        public void SetExplorationModeActive(bool active)
        {
            isExplorationActive = active;
            if (active)
            {
                isClinicActive = false;
                if (treatmentDrawerPanel != null) treatmentDrawerPanel.SetActive(false);
            }
        }

        public void SetClinicModeActive(bool active)
        {
            isClinicActive = active;
            if (active)
            {
                isExplorationActive = false;
                // Hanya aktifkan drawer jika kasur sudah ditempatkan di atas meja nyata
                var tabletop = FindAnyObjectByType<ARTabletopPlacement>();
                bool bedIsPlaced = tabletop != null && tabletop.IsPlaced;
                if (treatmentDrawerPanel != null)
                {
                    treatmentDrawerPanel.SetActive(bedIsPlaced);
                }
            }
            else
            {
                if (treatmentDrawerPanel != null) treatmentDrawerPanel.SetActive(false);
            }
        }
        #endregion

        #region 1. Mode Cari Bahan (Tap to Collect)
        private void HandleExplorationInput()
        {
            if (!ARInputWrapper.TryGetTouchDown(out Vector2 screenPos)) return;

            // Abaikan klik/tap jika mengenai tombol atau panel UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            if (Input.touchCount > 0 && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)) return;
#endif

            Camera cam = arCamera != null ? arCamera : Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, maxRaycastDistance, interactableItemLayer))
            {
                var interactable = hit.collider.GetComponentInParent<ARInteractableItem>();
                if (interactable != null && interactable.ItemData != null)
                {
                    CollectItemFromWorld(interactable);
                }
            }
        }

        /// <summary>
        /// Mengeksekusi pengumpulan bahan saat di-tap: partikel bintang, SFX ceria, discover di ensiklopedia,
        /// memunculkan pop-up info detail, dan menghancurkan objek 3D dari dunia AR.
        /// </summary>
        public void CollectItemFromWorld(ARInteractableItem interactable)
        {
            if (interactable == null || interactable.ItemData == null || interactable.IsCollected) return;

            ItemData item = interactable.ItemData;
            Vector3 worldPos = interactable.transform.position;

            if (!interactable.TryMarkCollectedAndAnimateDestroy()) return;

            // 1. Partikel Bintang & SFX Collect Ceria via FeedbackManager
            if (FeedbackManager.Instance != null)
            {
                FeedbackManager.Instance.TriggerItemCollected(worldPos);
            }
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCollectSFX();
            }

            // 2. Daftarkan bahan ke Encyclopedia & sinkronisasi metrik SDG
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.DiscoverItem(item);
            }

            // 3. Tampilkan modal pop-up info detail bahan edukasi; maskot menunggu sampai kartu ditutup
            if (itemInfoPopup != null)
            {
                itemInfoPopup.DisplayItem(item, () =>
                {
                    if (MascotGuideManager.Instance != null)
                    {
                        MascotGuideManager.Instance.TriggerItemDiscoveredGuidance(item);
                    }
                });
            }
            else if (MascotGuideManager.Instance != null)
            {
                MascotGuideManager.Instance.TriggerItemDiscoveredGuidance(item);
            }
        }
        #endregion

        #region 2. Mode Pasien (Treatment Execution)
        /// <summary>
        /// Mengisi panel Drawer UI dengan seluruh daftar alat dan bahan yang tersedia.
        /// </summary>
        public void PopulateTreatmentDrawer()
        {
            if (drawerButtonsContainer == null) return;

            // Bersihkan tombol lama
            foreach (Transform child in drawerButtonsContainer)
            {
                Destroy(child.gameObject);
            }

            var manager = InventoryEncyclopediaManager.Instance;
            if (manager == null || manager.AllAvailableItems == null) return;

            IReadOnlyList<ItemData> allItems = manager.AllAvailableItems;

            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item == null) continue;

                GameObject btnObj;
                if (drawerItemButtonPrefab != null)
                {
                    btnObj = Instantiate(drawerItemButtonPrefab, drawerButtonsContainer);
                }
                else
                {
                    btnObj = CreateProceduralDrawerButton(item);
                }

                SetupDrawerButtonEvents(btnObj, item);
            }
        }

        private void SetupDrawerButtonEvents(GameObject btnObj, ItemData item)
        {
            var btn = btnObj.GetComponent<Button>();
            var text = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            var img = btnObj.transform.Find("ItemIcon")?.GetComponent<Image>() ?? btnObj.GetComponent<Image>();

            if (text != null)
            {
                text.text = item.ItemName;
            }

            if (img != null && item.Icon != null)
            {
                img.sprite = item.Icon;
            }

            // Pasangkan UIDragToWorldHandler untuk mendukung drag-and-drop opsional
            var dragHandler = btnObj.GetComponent<UIDragToWorldHandler>();
            if (dragHandler == null)
            {
                dragHandler = btnObj.AddComponent<UIDragToWorldHandler>();
            }
            dragHandler.Initialize(item, GetComponentInParent<Canvas>(), treatmentController);

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                // Saat tombol bahan ditekan -> jalankan verifikasi medis
                btn.onClick.AddListener(() => OnDrawerItemClicked(item));
            }
        }

        /// <summary>
        /// Verifikasi medis saat siswa menekan salah satu ikon bahan dari drawer.
        /// </summary>
        public void OnDrawerItemClicked(ItemData selectedItem)
        {
            if (selectedItem == null) return;

            if (treatmentController == null)
            {
                treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            }

            if (treatmentController == null || treatmentController.CurrentCase == null)
            {
                Debug.LogWarning("[ARInteractionHandler] Tidak ada kasus pasien yang aktif!");
                return;
            }

            // Eksekusi verifikasi medis terpusat via PatientTreatmentController
            treatmentController.ApplyItemTreatment(selectedItem);
        }

        private GameObject CreateProceduralDrawerButton(ItemData item)
        {
            GameObject btnObj = new GameObject($"Btn_{item.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(drawerButtonsContainer, false);

            var rect = btnObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160, 100);

            var img = btnObj.GetComponent<Image>();
            img.color = item.Category == Core.ItemCategory.Herbal 
                ? new Color(0.2f, 0.6f, 0.3f, 0.9f) 
                : new Color(0.2f, 0.45f, 0.75f, 0.9f);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(btnObj.transform, false);
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(5, 5);
            textRect.offsetMax = new Vector2(-5, -5);

            var tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.text = item.ItemName;
            tmp.fontSize = 14;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return btnObj;
        }

        #endregion
    }
}
