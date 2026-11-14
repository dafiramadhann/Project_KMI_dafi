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
        [SerializeField] private TextMeshProUGUI realWorldUsageText;
        [SerializeField] private TextMeshProUGUI limitationWarningText;

        [Header("Tombol Tutup")]
        [SerializeField] private Button closeButton;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }

            Hide();
        }

        public void ShowPopup(ItemData item) => DisplayItem(item);

        public void DisplayItem(ItemData item)
        {
            if (item == null) return;

            if (popupRoot != null)
            {
                popupRoot.SetActive(true);
                var card = popupRoot.transform.Find("Card") ?? popupRoot.transform;
                card.localScale = Vector3.one * 0.90f;
                if (gameObject.activeInHierarchy)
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
                itemIcon = popupRoot.transform.Find("Card/IconPlate/ItemIcon")?.GetComponent<Image>();
            }

            if (itemIcon != null)
            {
                Sprite sp = item.Icon != null ? item.Icon : Resources.Load<Sprite>($"Icons/icon_{item.Id}");
                itemIcon.sprite = sp;
                itemIcon.gameObject.SetActive(sp != null);
            }

            if (itemNameText != null) itemNameText.text = item.ItemName;
            if (categoryBadgeText != null)
            {
                string catLabel = item.Category == Core.ItemCategory.Herbal
                    ? "Kategori: Tanaman Obat Herbal Nusantara"
                    : "Kategori: Alat & Bahan P3K Medis";
                categoryBadgeText.text = catLabel;
            }
            if (realWorldUsageText != null)
            {
                string srcInfo = !string.IsNullOrEmpty(item.SourceReference) ? $"\n<i>Sumber: {item.SourceReference}</i>" : "";
                realWorldUsageText.text = $"<b>Di Dunia Nyata:</b>\n{item.RealWorldUsage}{srcInfo}";
            }

            if (limitationWarningText != null)
            {
                limitationWarningText.text = $"<b>[PENTING] Kapan Harus ke Dokter / Puskesmas:</b>\n{item.LimitationWarning}";
            }
        }

        public void HidePopup() => Hide();

        public void Hide()
        {
            if (popupRoot != null) popupRoot.SetActive(false);
        }
    }
}
