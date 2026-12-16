using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Data;

    /// <summary>
    /// Pop-up modal dialog kartu info bahan saat berhasil dikumpulkan di mode pencarian AR.
    /// Menampilkan: Nama, Kategori, Kegunaan Nyata, dan Kapan Bahan Tidak Cukup.
    /// </summary>
    public class ItemCollectedPopupUI : MonoBehaviour
    {
        [Header("Root Panel")]
        [SerializeField] private GameObject popupRoot;

        [Header("Komponen Visual Kartu")]
        [SerializeField] private Image itemIcon;
        [SerializeField] private TextMeshProUGUI itemNameText;
        [SerializeField] private TextMeshProUGUI categoryBadgeText;
        [SerializeField] private TextMeshProUGUI basicUsageText;
        [SerializeField] private TextMeshProUGUI realWorldUsageText;
        [SerializeField] private TextMeshProUGUI limitationWarningText;
        [SerializeField] private ScrollRect contentScrollRect;

        [Header("Tombol Tutup")]
        [SerializeField] private Button closeButton;

        private bool isInitialized = false;
        private Action onClosedCallback;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (popupRoot == null)
            {
                popupRoot = gameObject;
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Hide);
                closeButton.onClick.AddListener(Hide);
            }
        }

        public void ShowPopup(ItemData item, Action onClosed = null) => DisplayItem(item, onClosed);

        public void DisplayItem(ItemData item) => DisplayItem(item, null);

        public void DisplayItem(ItemData item, Action onClosed)
        {
            if (item == null) return;

            EnsureInitialized();
            onClosedCallback = onClosed;

            if (popupRoot != null)
            {
                popupRoot.transform.SetAsLastSibling();
                popupRoot.SetActive(true);
                var card = popupRoot.transform.Find("SafeContent/Card") ??
                           popupRoot.transform.Find("Card") ??
                           popupRoot.transform;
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
            }

            if (itemIcon == null && popupRoot != null)
            {
                itemIcon = (popupRoot.transform.Find("SafeContent/Card/InfoScrollView/Viewport/Content/IconRow/IconPlate/ItemIcon") ??
                            popupRoot.transform.Find("SafeContent/Card/IconPlate/ItemIcon") ??
                            popupRoot.transform.Find("Card/IconPlate/ItemIcon"))?.GetComponent<Image>();
            }

            if (itemIcon != null)
            {
                Sprite sp = item.Icon != null ? item.Icon : Resources.Load<Sprite>($"Icons/icon_{item.Id}");
                itemIcon.sprite = sp;
                itemIcon.preserveAspect = true;
                itemIcon.gameObject.SetActive(sp != null);
            }

            if (itemNameText != null) itemNameText.text = item.ItemName;
            if (categoryBadgeText != null)
            {
                string catLabel = item.Category == Core.ItemCategory.Herbal
                    ? "Tanaman Obat Herbal Nusantara"
                    : "Alat & Bahan P3K Medis";
                categoryBadgeText.text = catLabel;

                var theme = UIThemeData.LoadDefault();
                if (theme != null)
                {
                    var badgeImg = categoryBadgeText.transform.parent != null
                        ? categoryBadgeText.transform.parent.GetComponent<Image>()
                        : null;
                    if (item.Category == Core.ItemCategory.Herbal)
                    {
                        if (badgeImg != null) badgeImg.color = theme.badgeHerbalBg;
                        categoryBadgeText.color = theme.badgeHerbalText;
                    }
                    else
                    {
                        if (badgeImg != null) badgeImg.color = theme.badgeP3KBg;
                        categoryBadgeText.color = theme.badgeP3KText;
                    }
                }
            }
            if (basicUsageText != null)
            {
                basicUsageText.text = $"<b>Kegunaan:</b>\n{item.BasicUsage}";
            }
            if (limitationWarningText != null)
            {
                limitationWarningText.text = $"<b>Kapan Tidak Cukup / Harus ke Dokter:</b>\n{item.LimitationWarning}";
            }
            if (realWorldUsageText != null)
            {
                string srcInfo = !string.IsNullOrEmpty(item.SourceReference) ? $"\n<i>Sumber: {item.SourceReference}</i>" : "";
                realWorldUsageText.text = $"<b>Di Dunia Nyata:</b>\n{item.RealWorldUsage}{srcInfo}";
            }

            RefreshPopupLayout();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy)
            {
                RefreshPopupLayout();
            }
        }

        public void RefreshPopupLayout()
        {
            if (popupRoot == null) return;
            var cardRt = (popupRoot.transform.Find("SafeContent/Card") ??
                          popupRoot.transform.Find("Card")) as RectTransform;

            if (contentScrollRect == null)
            {
                contentScrollRect = GetComponentInChildren<ScrollRect>(true);
            }

            Canvas.ForceUpdateCanvases();
            if (contentScrollRect != null && contentScrollRect.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentScrollRect.content);
                contentScrollRect.verticalNormalizedPosition = 1f;
            }
            if (cardRt != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRt);
            }
        }

        public void HidePopup() => Hide();

        public void Hide()
        {
            EnsureInitialized();
            if (popupRoot != null) popupRoot.SetActive(false);

            var cb = onClosedCallback;
            onClosedCallback = null;
            cb?.Invoke();
        }
    }
}
