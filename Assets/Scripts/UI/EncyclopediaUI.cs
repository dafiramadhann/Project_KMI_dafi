using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Managers;

    /// <summary>
    /// Mengelola antarmuka Ensiklopedia Bahan Obat Tradisional Nusantara & Peralatan P3K.
    /// Menampilkan grid view bahan dengan visual siluet untuk bahan yang belum ditemukan,
    /// serta kartu detail komprehensif (nama, tipe, kegunaan dasar, batas kewenangan/kapan tidak cukup, rujukan dunia nyata).
    /// </summary>
    public class EncyclopediaUI : MonoBehaviour
    {
        [Header("Komponen Panel Utama")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button closeButton;

        [Header("Grid View Kontainer")]
        [Tooltip("Transform induk penampung kartu item (GridLayoutGroup di dalam ScrollView Content)")]
        [SerializeField] private Transform itemGridContainer;

        [Tooltip("Prefab kartu item pada grid ensiklopedia")]
        [SerializeField] private GameObject itemCardPrefab;

        [Header("Konfigurasi Warna Visual Item")]
        [SerializeField] private Color lockedSilhouetteColor = new Color(0.2f, 0.2f, 0.2f, 0.65f);
        [SerializeField] private Color unlockedColor = Color.white;

        [Header("Panel Detail Bahan (Pop-up Detail)")]
        [SerializeField] private GameObject detailPanelRoot;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TextMeshProUGUI detailNameText;
        [SerializeField] private TextMeshProUGUI detailCategoryText;
        [SerializeField] private TextMeshProUGUI detailBasicUsageText;
        [SerializeField] private TextMeshProUGUI detailLimitationWarningText;
        [SerializeField] private TextMeshProUGUI detailRealWorldUsageText;
        [SerializeField] private Button closeDetailButton;

        private bool isInitialized = false;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Hide);
                closeButton.onClick.AddListener(Hide);
            }

            if (closeDetailButton != null)
            {
                closeDetailButton.onClick.RemoveListener(CloseDetail);
                closeDetailButton.onClick.AddListener(CloseDetail);
            }
        }

        public void Show()
        {
            EnsureInitialized();
            if (panelRoot != null) panelRoot.SetActive(true);
            CloseDetail();
            UpdateGridCellSize();
            PopulateGrid();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy)
            {
                UpdateGridCellSize();
            }
        }

        public void UpdateGridCellSize()
        {
            if (itemGridContainer == null) return;
            var grid = itemGridContainer.GetComponent<GridLayoutGroup>();
            var vpRt = itemGridContainer.parent as RectTransform;
            if (grid == null || vpRt == null) return;

            Canvas.ForceUpdateCanvases();
            float vpW = vpRt.rect.width;
            if (vpW <= 100f) return;

            float usableW = vpW - grid.padding.horizontal - grid.spacing.x;
            float cellW = Mathf.Clamp(Mathf.Floor(usableW * 0.5f), 260f, 540f);
            grid.cellSize = new Vector2(cellW, 135f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(itemGridContainer as RectTransform);
        }

        public void Hide()
        {
            EnsureInitialized();
            if (panelRoot != null) panelRoot.SetActive(false);
            CloseDetail();
        }

        /// <summary>
        /// Mengisi grid view dengan seluruh koleksi bahan yang terdaftar di game.
        /// </summary>
        public void PopulateGrid()
        {
            var manager = InventoryEncyclopediaManager.Instance ?? FindAnyObjectByType<InventoryEncyclopediaManager>();
            if (itemGridContainer == null) return;

            // Bersihkan item lama
            foreach (Transform child in itemGridContainer)
            {
                if (child != null) DestroyImmediate(child.gameObject);
            }

            IReadOnlyList<ItemData> allItems = manager != null ? manager.AllAvailableItems : null;
            if (allItems == null || allItems.Count == 0)
            {
                var loaded = Resources.LoadAll<ItemData>("GameData/Items");
                if (loaded != null && loaded.Length > 0)
                {
                    allItems = new List<ItemData>(loaded);
                }
            }
            if (allItems == null || allItems.Count == 0) return;

            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item == null) continue;

                bool isDiscovered = manager != null ? manager.IsItemDiscovered(item) : true;

                GameObject cardObj;
                if (itemCardPrefab != null)
                {
                    cardObj = Instantiate(itemCardPrefab, itemGridContainer);
                }
                else
                {
                    // Fallback pembuatan kartu UI prosedural jika prefab belum ditautkan
                    cardObj = CreateProceduralCardObject(itemGridContainer);
                }

                ConfigureCardView(cardObj, item, isDiscovered);
            }
        }

        private void ConfigureCardView(GameObject cardObj, ItemData item, bool isDiscovered)
        {
            var nameText = cardObj.transform.Find("ItemNameText")?.GetComponent<TextMeshProUGUI>() ?? cardObj.GetComponentInChildren<TextMeshProUGUI>();
            var iconImg = cardObj.transform.Find("ItemIcon")?.GetComponent<Image>() ?? cardObj.GetComponentInChildren<Image>();
            var btn = cardObj.GetComponent<Button>();

            if (nameText != null)
            {
                nameText.text = isDiscovered ? item.ItemName : "Belum Ditemukan";
            }

            if (iconImg != null)
            {
                if (item.Icon != null)
                {
                    iconImg.sprite = item.Icon;
                }

                // Siluet abu-abu jika belum ditemukan, warna penuh jika sudah ditemukan
                iconImg.color = isDiscovered ? unlockedColor : lockedSilhouetteColor;
            }

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();

                if (isDiscovered)
                {
                    btn.interactable = true;
                    btn.onClick.AddListener(() => OpenDetail(item));
                }
                else
                {
                    // Bahan belum terbuka: tidak membuka detail ensiklopedia (tetap bisa diuji di Mode Klinik)
                    btn.interactable = false;
                }
            }
        }

        /// <summary>
        /// Membuka panel detail informasi bahan rujukan medis dan batasan wewenang.
        /// </summary>
        public void OpenDetail(ItemData item)
        {
            if (item == null || detailPanelRoot == null) return;

            detailPanelRoot.SetActive(true);
            var card = detailPanelRoot.transform.Find("Card") ?? detailPanelRoot.transform;
            card.localScale = Vector3.one * 0.90f;
            StartCoroutine(ARKlinikNusantara.Utilities.Ease.Tween(0.20f, t =>
            {
                if (card != null) card.localScale = Vector3.Lerp(Vector3.one * 0.90f, Vector3.one, t);
            }, ARKlinikNusantara.Utilities.Ease.OutBack, true));

            if (detailIcon != null)
            {
                detailIcon.sprite = item.Icon;
                detailIcon.color = Color.white;
                detailIcon.gameObject.SetActive(item.Icon != null);
            }

            if (detailNameText != null)
            {
                detailNameText.text = item.ItemName;
            }

            if (detailCategoryText != null)
            {
                string typeLabel = item.Category == ARKlinikNusantara.Core.ItemCategory.Herbal 
                    ? "[Herbal Tradisional Nusantara]" 
                    : "[Peralatan Medis P3K Standar]";
                detailCategoryText.text = $"<b>Tipe:</b> {typeLabel}";
            }

            if (detailBasicUsageText != null)
            {
                detailBasicUsageText.text = $"<b>Kegunaan Dasar:</b>\n{item.BasicUsage}";
            }

            if (detailLimitationWarningText != null)
            {
                detailLimitationWarningText.text = $"<b>[PERINGATAN] Kapan Harus ke Dokter / Puskesmas:</b>\n<color=#ff4444>{item.LimitationWarning}</color>";
            }

            if (detailRealWorldUsageText != null)
            {
                string srcInfo = !string.IsNullOrEmpty(item.SourceReference) ? $"\n<i>Sumber: {item.SourceReference}</i>" : "";
                detailRealWorldUsageText.text = $"<b>Di Dunia Nyata:</b>\n{item.RealWorldUsage}{srcInfo}";
            }
        }

        public void CloseDetail()
        {
            if (detailPanelRoot != null)
            {
                detailPanelRoot.SetActive(false);
            }
        }

        private GameObject CreateProceduralCardObject(Transform parent)
        {
            GameObject card = new GameObject("EncyclopediaCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            card.transform.SetParent(parent, false);

            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(480f, 135f);

            var img = card.GetComponent<Image>();
            img.color = new Color(0.12f, 0.18f, 0.28f, 0.95f);

            var btn = card.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.12f, 0.18f, 0.28f, 0.95f);
            colors.highlightedColor = new Color(0.18f, 0.26f, 0.40f, 1f);
            colors.pressedColor = new Color(0.08f, 0.12f, 0.20f, 1f);
            colors.disabledColor = new Color(0.08f, 0.10f, 0.15f, 0.6f);
            btn.colors = colors;

            // Icon Plate di sebelah kiri
            GameObject plateObj = new GameObject("IconPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            plateObj.transform.SetParent(card.transform, false);
            var plateRt = plateObj.GetComponent<RectTransform>();
            plateRt.anchorMin = new Vector2(0f, 0.5f);
            plateRt.anchorMax = new Vector2(0f, 0.5f);
            plateRt.pivot = new Vector2(0f, 0.5f);
            plateRt.anchoredPosition = new Vector2(12f, 0f);
            plateRt.sizeDelta = new Vector2(96f, 96f);
            var plateImg = plateObj.GetComponent<Image>();
            plateImg.color = new Color(0.06f, 0.09f, 0.15f, 0.8f);
            plateImg.raycastTarget = false;

            // Item Icon di dalam plate
            GameObject iconObj = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(plateObj.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(6, 6);
            iconRt.offsetMax = new Vector2(-6, -6);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Item Name Text
            GameObject textObj = new GameObject("ItemNameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(card.transform, false);
            var nameRt = textObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0.5f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0f, 0.5f);
            nameRt.offsetMin = new Vector2(118f, 0f);
            nameRt.offsetMax = new Vector2(-12f, -8f);

            var text = textObj.GetComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.fontSize = 20f;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = 15f;
            text.fontSizeMax = 20f;
            text.color = Color.white;
            text.raycastTarget = false;

            // Sub info / hint text di bawah nama
            GameObject subObj = new GameObject("SubInfoText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            subObj.transform.SetParent(card.transform, false);
            var subRt = subObj.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 0f);
            subRt.anchorMax = new Vector2(1f, 0.5f);
            subRt.pivot = new Vector2(0f, 0.5f);
            subRt.offsetMin = new Vector2(118f, 8f);
            subRt.offsetMax = new Vector2(-12f, 0f);

            var subText = subObj.GetComponent<TextMeshProUGUI>();
            subText.alignment = TextAlignmentOptions.MidlineLeft;
            subText.fontSize = 16f;
            subText.textWrappingMode = TextWrappingModes.Normal;
            subText.overflowMode = TextOverflowModes.Overflow;
            subText.enableAutoSizing = true;
            subText.fontSizeMin = 12f;
            subText.fontSizeMax = 16f;
            subText.color = new Color(0.65f, 0.88f, 1.0f, 0.9f);
            subText.text = "Ketuk untuk membaca khasiat & batasan medis >";
            subText.raycastTarget = false;

            return card;
        }
    }
}
