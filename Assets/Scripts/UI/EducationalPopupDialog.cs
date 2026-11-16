using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.UI
{
    /// <summary>
    /// Modal dialog pop-up edukasi yang ramah anak sekolah dasar (SD):
    /// - Teks penjelasan singkat dan padat dengan ukuran font besar.
    /// - Ikon ekspresi visual (Senyum, Bingung/Menggigil, Meringis).
    /// - Tombol konfirmasi "Lanjut" berukuran besar dan mudah ditekan di layar sentuh.
    /// </summary>
    public class EducationalPopupDialog : MonoBehaviour
    {
        [Header("Root Panel")]
        [SerializeField] private GameObject dialogRoot;

        [Header("Komponen Visual & Teks")]
        [Tooltip("Header judul pesan (misal: 'Hebat!', 'Perhatian Medis')")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Tooltip("Isi penjelasan edukasi dengan font besar dan jelas")]
        [SerializeField] private TextMeshProUGUI messageText;

        [Tooltip("Ikon visual ekspresi atau ilustrasi konteks")]
        [SerializeField] private Image expressionIcon;

        [Header("Tombol Aksi Ramah Anak")]
        [Tooltip("Tombol 'Lanjut' berukuran besar")]
        [SerializeField] private Button continueButton;

        [Tooltip("Teks pada tombol aksi")]
        [SerializeField] private TextMeshProUGUI continueButtonText;

        private Action onContinueCallback;
        private bool isInitialized = false;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (dialogRoot == null)
            {
                dialogRoot = gameObject;
            }

            if (continueButton == null)
            {
                continueButton = GetComponentInChildren<Button>(true);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(OnContinueClicked);
                continueButton.onClick.AddListener(OnContinueClicked);
            }
        }

        public void Show(string title, string message, Sprite iconSprite = null, string buttonLabel = "Lanjut!", Action onContinue = null)
        {
            EnsureInitialized();
            onContinueCallback = onContinue;

            var rootObj = dialogRoot != null ? dialogRoot : gameObject;
            rootObj.transform.SetAsLastSibling();
            rootObj.SetActive(true);
            var card = rootObj.transform.Find("SafeContent/Card") ??
                       rootObj.transform.Find("Card") ??
                       rootObj.transform;
            card.localScale = Vector3.one * 0.90f;
            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartCoroutine(ARKlinikNusantara.Utilities.Ease.Tween(0.20f, t =>
                {
                    if (card != null) card.localScale = Vector3.Lerp(Vector3.one * 0.90f, Vector3.one, t);
                }, ARKlinikNusantara.Utilities.Ease.OutBack, true));
            }
            else if (card != null)
            {
                card.localScale = Vector3.one;
            }

            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;

            if (expressionIcon != null)
            {
                if (iconSprite != null)
                {
                    expressionIcon.sprite = iconSprite;
                    expressionIcon.gameObject.SetActive(true);
                }
                else
                {
                    expressionIcon.gameObject.SetActive(false);
                }
            }

            if (continueButtonText != null)
            {
                continueButtonText.text = buttonLabel;
            }
        }

        public void Hide()
        {
            if (dialogRoot != null) dialogRoot.SetActive(false);
        }

        private void OnContinueClicked()
        {
            Hide();
            onContinueCallback?.Invoke();
            onContinueCallback = null;
        }
    }
}
