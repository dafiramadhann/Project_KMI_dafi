using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.Mascot
{
    using ARKlinikNusantara.Managers;

    /// <summary>
    /// Controller antarmuka visual maskot edukasi di pojok layar:
    /// - Mengontrol sprite ekspresi maskot (Normal, Senang, Berpikir, Cemas).
    /// - Menampilkan gelembung dialog (Speech Bubble) dengan efek teks mengetik (Typewriter effect).
    /// - Tombol besar "Lanjut" dan tombol "Ulangi Suara" untuk siswa SD yang belum lancar membaca.
    /// </summary>
    public class MascotUIController : MonoBehaviour
    {
        [Header("Root Panel Maskot & Dialog")]
        [SerializeField] private GameObject mascotRoot;
        [SerializeField] private GameObject speechBubbleRoot;

        [Header("Komponen Karakter Maskot")]
        [SerializeField] private Image mascotAvatarImage;
        [SerializeField] private Sprite spriteNormal;
        [SerializeField] private Sprite spriteSenang;
        [SerializeField] private Sprite spriteBerpikir;
        [SerializeField] private Sprite spriteCemas;

        [Header("Komponen Teks Dialog (Typewriter Effect)")]
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private float typingSpeed = 0.035f;

        [Header("Tombol Aksi Ramah Anak")]
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI nextButtonText;
        [SerializeField] private Button replayAudioButton;

        [Header("Komponen Audio Narasi")]
        [SerializeField] private AudioSource narrationAudioSource;

        private Coroutine activeTypingCoroutine;
        private string currentFullMessage = "";
        private AudioClip currentNarrationClip;
        private Action onNextCallback;
        private bool isTyping = false;

        private void Awake()
        {
            if (nextButton != null)
            {
                nextButton.onClick.AddListener(OnNextClicked);
            }

            if (replayAudioButton != null)
            {
                replayAudioButton.onClick.AddListener(ReplayNarration);
            }

            if (narrationAudioSource == null)
            {
                narrationAudioSource = gameObject.AddComponent<AudioSource>();
                narrationAudioSource.playOnAwake = false;
            }
        }

        public void DisplayMessage(
            string message,
            MascotExpression expression = MascotExpression.Normal,
            AudioClip narrationClip = null,
            Action onNext = null,
            string buttonLabel = "Mengerti!")
        {
            currentFullMessage = message;
            currentNarrationClip = narrationClip;
            onNextCallback = onNext;

            if (mascotRoot != null) mascotRoot.SetActive(true);
            if (speechBubbleRoot != null) speechBubbleRoot.SetActive(true);

            // Update ekspresi wajah maskot
            UpdateMascotSprite(expression);

            // Putar audio narasi suara
            PlayNarration(currentNarrationClip);

            // Jalankan animasi typewriter (hanya jika GameObject aktif di hierarki)
            if (activeTypingCoroutine != null)
            {
                StopCoroutine(activeTypingCoroutine);
                activeTypingCoroutine = null;
            }

            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                activeTypingCoroutine = StartCoroutine(TypewriterRoutine(message));
            }
            else if (dialogueText != null)
            {
                dialogueText.text = message;
                dialogueText.maxVisibleCharacters = message != null ? message.Length : 0;
                isTyping = false;
            }

            if (nextButtonText != null)
            {
                nextButtonText.text = buttonLabel;
            }
        }

        private void UpdateMascotSprite(MascotExpression expression)
        {
            if (mascotAvatarImage == null) return;

            Sprite targetSprite = spriteNormal;
            switch (expression)
            {
                case MascotExpression.Senang:
                    targetSprite = spriteSenang != null ? spriteSenang : spriteNormal;
                    break;
                case MascotExpression.Berpikir:
                    targetSprite = spriteBerpikir != null ? spriteBerpikir : spriteNormal;
                    break;
                case MascotExpression.Cemas:
                    targetSprite = spriteCemas != null ? spriteCemas : spriteNormal;
                    break;
                default:
                    targetSprite = spriteNormal;
                    break;
            }

            if (targetSprite != null)
            {
                mascotAvatarImage.sprite = targetSprite;
            }
        }

        private IEnumerator TypewriterRoutine(string fullText)
        {
            isTyping = true;
            dialogueText.text = fullText;
            dialogueText.maxVisibleCharacters = 0;

            // Efek pop-in halus pada speech bubble saat muncul
            if (speechBubbleRoot != null && Application.isPlaying && gameObject.activeInHierarchy)
            {
                speechBubbleRoot.transform.localScale = Vector3.one * 0.94f;
                StartCoroutine(ARKlinikNusantara.Utilities.Ease.Tween(0.18f, t =>
                {
                    if (speechBubbleRoot != null)
                    {
                        speechBubbleRoot.transform.localScale = Vector3.Lerp(Vector3.one * 0.94f, Vector3.one, t);
                    }
                }, ARKlinikNusantara.Utilities.Ease.OutBack, true));
            }

            int totalLength = fullText.Length;
            for (int i = 1; i <= totalLength; i++)
            {
                dialogueText.maxVisibleCharacters = i;
                yield return new WaitForSecondsRealtime(typingSpeed);
            }

            dialogueText.maxVisibleCharacters = totalLength;
            isTyping = false;
        }

        private void OnNextClicked()
        {
            if (isTyping)
            {
                if (activeTypingCoroutine != null)
                {
                    StopCoroutine(activeTypingCoroutine);
                    activeTypingCoroutine = null;
                }
                if (dialogueText != null)
                {
                    dialogueText.maxVisibleCharacters = currentFullMessage.Length;
                }
                isTyping = false;
                return;
            }

            // Langsung tutup dialog dan picu callback (1 tap responsif untuk siswa)
            HideAll();
            onNextCallback?.Invoke();
            onNextCallback = null;
        }

        public void ReplayNarration()
        {
            PlayNarration(currentNarrationClip);
        }

        private void PlayNarration(AudioClip clip)
        {
            if (clip != null && narrationAudioSource != null)
            {
                narrationAudioSource.Stop();
                narrationAudioSource.clip = clip;
                narrationAudioSource.Play();
            }
        }

        public void HideBubble()
        {
            if (speechBubbleRoot != null)
            {
                speechBubbleRoot.SetActive(false);
            }
            if (narrationAudioSource != null && narrationAudioSource.isPlaying)
            {
                narrationAudioSource.Stop();
            }
        }

        public void HideAll()
        {
            HideBubble();
            if (mascotRoot != null)
            {
                mascotRoot.SetActive(false);
            }
        }
    }
}
