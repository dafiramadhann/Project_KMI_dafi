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

        private void OnEnable()
        {
            RefreshEncyclopediaView();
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
            bool wasActiveInHierarchy = gameObject.activeInHierarchy;
            if (panelRoot != null && !panelRoot.activeSelf)
            {
                panelRoot.SetActive(true);
            }

            if (wasActiveInHierarchy || !gameObject.activeInHierarchy)
            {
                RefreshEncyclopediaView();
            }
        }

        public void RefreshEncyclopediaView()
        {
            EnsureInitialized();
            CloseDetail();

            var rootRt = (panelRoot != null ? panelRoot.transform : transform) as RectTransform;
            Canvas.ForceUpdateCanvases();
            if (rootRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rootRt);

            UpdateGridCellSize();
            PopulateGrid();

            if (itemGridContainer is RectTransform gridRt)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(gridRt);
            }

            var scroll = GetComponentInChildren<ScrollRect>(true);
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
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
            if (vpW <= 100f)
            {
                var rootRt = (panelRoot != null ? panelRoot.transform : transform) as RectTransform;
                if (rootRt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rootRt);
                Canvas.ForceUpdateCanvases();
                vpW = vpRt.rect.width;
            }
            if (vpW <= 100f) return;

            float usableW = vpW - grid.padding.horizontal - grid.spacing.x;
            float cellW = Mathf.Clamp(Mathf.Floor(usableW * 0.5f), 260f, 540f);
            grid.cellSize = new Vector2(cellW, 176f);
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

            // Bersihkan item lama & lepaskan parent segera agar childCount bersih di frame yang sama
            for (int i = itemGridContainer.childCount - 1; i >= 0; i--)
            {
                var child = itemGridContainer.GetChild(i).gameObject;
                child.SetActive(false);
                child.transform.SetParent(null, false);
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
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
            var theme = UIThemeData.LoadDefault();
            var nameText = cardObj.transform.Find("ItemNameText")?.GetComponent<TextMeshProUGUI>() ?? cardObj.GetComponentInChildren<TextMeshProUGUI>();
            var subText = cardObj.transform.Find("SubInfoText")?.GetComponent<TextMeshProUGUI>();
            var iconImg = (cardObj.transform.Find("IconPlate/ItemIcon") ?? cardObj.transform.Find("ItemIcon"))?.GetComponent<Image>();
            var plateImg = cardObj.transform.Find("IconPlate")?.GetComponent<Image>();
            var cardImg = cardObj.GetComponent<Image>();
            var btn = cardObj.GetComponent<Button>();

            if (cardImg != null && theme != null)
            {
                cardImg.color = isDiscovered ? theme.surfaceCardCream : theme.lockedCardBg;
            }
            if (plateImg != null && theme != null)
            {
                plateImg.color = isDiscovered ? theme.backgroundCream : theme.surfaceCardCream;
            }

            if (nameText != null)
            {
                nameText.text = isDiscovered ? item.ItemName : "Belum Ditemukan";
                if (theme != null) nameText.color = theme.primaryText;
            }

            if (subText != null)
            {
                subText.text = isDiscovered ? "Ketuk untuk info >" : "Cari di Mode AR";
                if (theme != null) subText.color = theme.secondaryText;
            }

            if (iconImg != null)
            {
                Sprite sp = item.Icon != null ? item.Icon : Resources.Load<Sprite>($"Icons/icon_{item.Id}");
                if (sp != null)
                {
                    iconImg.sprite = sp;
                    iconImg.preserveAspect = true;
                }

                Color lockedTint = theme != null ? theme.lockedSilhouetteTint : lockedSilhouetteColor;
                iconImg.color = isDiscovered ? unlockedColor : lockedTint;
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

            var theme = UIThemeData.LoadDefault();
            detailPanelRoot.SetActive(true);
            var card = detailPanelRoot.transform.Find("SafeContent/Card")
                       ?? detailPanelRoot.transform.Find("Card")
                       ?? detailPanelRoot.transform;
            card.localScale = Vector3.one * 0.90f;
            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(ARKlinikNusantara.Utilities.Ease.Tween(0.20f, t =>
                {
                    if (card != null) card.localScale = Vector3.Lerp(Vector3.one * 0.90f, Vector3.one, t);
                }, ARKlinikNusantara.Utilities.Ease.OutBack, true));
            }
            else
            {
                card.localScale = Vector3.one;
            }

            if (detailIcon != null)
            {
                Sprite sp = item.Icon != null ? item.Icon : Resources.Load<Sprite>($"Icons/icon_{item.Id}");
                detailIcon.sprite = sp;
                detailIcon.color = Color.white;
                detailIcon.gameObject.SetActive(sp != null);
            }

            if (detailNameText != null)
            {
                detailNameText.text = item.ItemName;
            }

            if (detailCategoryText != null)
            {
                bool isHerbal = item.Category == ARKlinikNusantara.Core.ItemCategory.Herbal;
                detailCategoryText.text = isHerbal
                    ? "Tanaman Obat Herbal Nusantara"
                    : "Alat & Bahan P3K Medis";

                if (theme != null)
                {
                    var badgeImg = detailCategoryText.transform.parent != null
                        ? detailCategoryText.transform.parent.GetComponent<Image>()
                        : null;
                    if (isHerbal)
                    {
                        if (badgeImg != null) badgeImg.color = theme.badgeHerbalBg;
                        detailCategoryText.color = theme.badgeHerbalText;
                    }
                    else
                    {
                        if (badgeImg != null) badgeImg.color = theme.badgeP3KBg;
                        detailCategoryText.color = theme.badgeP3KText;
                    }
                }
            }

            if (detailBasicUsageText != null)
            {
                detailBasicUsageText.text = $"<b>Kegunaan:</b>\n{item.BasicUsage}";
            }

            if (detailLimitationWarningText != null)
            {
                detailLimitationWarningText.text = $"<b>Kapan Tidak Cukup / Harus ke Dokter:</b>\n{item.LimitationWarning}";
                if (theme != null) detailLimitationWarningText.color = theme.warningTitleRed;
            }

            if (detailRealWorldUsageText != null)
            {
                string srcInfo = !string.IsNullOrEmpty(item.SourceReference) ? $"\n<i>Sumber: {item.SourceReference}</i>" : "";
                detailRealWorldUsageText.text = $"<b>Di Dunia Nyata:</b>\n{item.RealWorldUsage}{srcInfo}";
            }

            var scroll = detailPanelRoot.GetComponentInChildren<ScrollRect>(true);
            if (scroll != null)
            {
                Canvas.ForceUpdateCanvases();
                if (scroll.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                scroll.verticalNormalizedPosition = 1f;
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
            var theme = UIThemeData.LoadDefault();
            GameObject card = new GameObject("EncyclopediaCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            card.transform.SetParent(parent, false);

            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(480f, 176f);

            var img = card.GetComponent<Image>();
            img.color = theme != null ? theme.surfaceCardCream : Color.white;
            Sprite cardSp = (theme != null && theme.buttonTactileSprite != null)
                ? theme.buttonTactileSprite
                : Resources.Load<Sprite>("UI/ui_button_tactile");
            if (cardSp != null)
            {
                img.sprite = cardSp;
                img.type = Image.Type.Sliced;
            }

            var btn = card.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.96f, 0.98f, 1f);
            colors.pressedColor = new Color(0.86f, 0.90f, 0.94f, 1f);
            colors.disabledColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            btn.colors = colors;

            // Icon Plate datar terang di sebelah kiri
            GameObject plateObj = new GameObject("IconPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            plateObj.transform.SetParent(card.transform, false);
            var plateRt = plateObj.GetComponent<RectTransform>();
            plateRt.anchorMin = new Vector2(0f, 0.5f);
            plateRt.anchorMax = new Vector2(0f, 0.5f);
            plateRt.pivot = new Vector2(0f, 0.5f);
            plateRt.anchoredPosition = new Vector2(14f, 0f);
            plateRt.sizeDelta = new Vector2(102f, 102f);
            var plateImg = plateObj.GetComponent<Image>();
            plateImg.color = theme != null ? theme.backgroundCream : new Color(1f, 0.965f, 0.898f, 1f);
            Sprite plateSp = (theme != null && theme.cardCreamSprite != null)
                ? theme.cardCreamSprite
                : Resources.Load<Sprite>("UI/ui_card_cream");
            if (plateSp != null)
            {
                plateImg.sprite = plateSp;
                plateImg.type = Image.Type.Sliced;
            }
            plateImg.raycastTarget = false;

            // Item Icon di dalam plate
            GameObject iconObj = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(plateObj.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(6f, 6f);
            iconRt.offsetMax = new Vector2(-6f, -6f);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Item Name Text (>= 28 px)
            GameObject textObj = new GameObject("ItemNameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(card.transform, false);
            var nameRt = textObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 0.44f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0f, 0.5f);
            nameRt.offsetMin = new Vector2(128f, 0f);
            nameRt.offsetMax = new Vector2(-12f, -10f);

            var text = textObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) text.font = theme.mainFont;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.fontSize = 30f;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = 28f;
            text.fontSizeMax = 30f;
            text.color = theme != null ? theme.primaryText : Color.black;
            text.raycastTarget = false;

            // Sub info text (>= 28 px, navy sekunder #4B5B7D)
            GameObject subObj = new GameObject("SubInfoText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            subObj.transform.SetParent(card.transform, false);
            var subRt = subObj.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 0f);
            subRt.anchorMax = new Vector2(1f, 0.44f);
            subRt.pivot = new Vector2(0f, 0.5f);
            subRt.offsetMin = new Vector2(128f, 10f);
            subRt.offsetMax = new Vector2(-12f, 0f);

            var subText = subObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) subText.font = theme.mainFont;
            subText.alignment = TextAlignmentOptions.MidlineLeft;
            subText.fontSize = 28f;
            subText.textWrappingMode = TextWrappingModes.Normal;
            subText.overflowMode = TextOverflowModes.Overflow;
            subText.color = theme != null ? theme.secondaryText : Color.black;
            subText.text = "Ketuk untuk info >";
            subText.raycastTarget = false;

            return card;
        }
    }
}
