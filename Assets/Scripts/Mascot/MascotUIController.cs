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

        private readonly Vector3[] tempCorners = new Vector3[4];
        private GameObject[] cachedBottomObstacles;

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

        private void OnEnable()
        {
            UpdateBubblePositionAboveBottomHud(true);
        }

        private void LateUpdate()
        {
            if (speechBubbleRoot != null && speechBubbleRoot.activeInHierarchy)
            {
                UpdateBubblePositionAboveBottomHud(false);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy)
            {
                UpdateBubblePositionAboveBottomHud(true);
            }
        }

        /// <summary>
        /// Menempatkan kartu maskot tepat di atas banner panduan / laci obat yang sedang aktif
        /// agar kartu maskot tidak pernah menutupi banner panduan atau kotak obat di rasio layar mana pun.
        /// </summary>
        public void UpdateBubblePositionAboveBottomHud(bool rebuildBubbleLayout = true)
        {
            if (speechBubbleRoot == null) return;
            var bubbleRt = speechBubbleRoot.GetComponent<RectTransform>();
            var parentRt = bubbleRt != null ? bubbleRt.parent as RectTransform : null;
            if (bubbleRt == null || parentRt == null) return;

            if (rebuildBubbleLayout)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(bubbleRt);
            }

            EnsureBottomObstacleCache();

            float highestTopLocalY = parentRt.rect.yMin + 14f;
            if (cachedBottomObstacles != null)
            {
                for (int i = 0; i < cachedBottomObstacles.Length; i++)
                {
                    var obs = cachedBottomObstacles[i];
                    if (obs == null || !obs.activeInHierarchy) continue;

                    var obsRt = obs.GetComponent<RectTransform>();
                    if (obsRt == null) continue;

                    obsRt.GetWorldCorners(tempCorners);
                    // corners[1] = top-left, corners[2] = top-right
                    Vector3 localTop = parentRt.InverseTransformPoint(tempCorners[1]);
                    if (localTop.y > highestTopLocalY)
                    {
                        highestTopLocalY = localTop.y;
                    }
                }
            }

            // Konversi batas bawah bubble relatif terhadap anchoredPosition (pivot y = 0, anchor y = 0)
            float desiredAnchoredY = (highestTopLocalY - parentRt.rect.yMin) + 12f;
            float maxY = Mathf.Max(14f, parentRt.rect.height - bubbleRt.rect.height - 16f);
            desiredAnchoredY = Mathf.Clamp(desiredAnchoredY, 14f, maxY);

            var pos = bubbleRt.anchoredPosition;
            if (!Mathf.Approximately(pos.y, desiredAnchoredY))
            {
                bubbleRt.anchoredPosition = new Vector2(pos.x, desiredAnchoredY);
            }
        }

        private void EnsureBottomObstacleCache()
        {
            if (cachedBottomObstacles != null) return;

            var list = new System.Collections.Generic.List<GameObject>(4);
            string[] obstacleNames =
            {
                "DrawerGuideBanner",
                "DrawerContainer",
                "ExploreRotationControls",
                "ExploreHintCard"
            };

            var rootSearch = transform.root;
            if (rootSearch != null)
            {
                var allTransforms = rootSearch.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < allTransforms.Length; i++)
                {
                    var tr = allTransforms[i];
                    for (int n = 0; n < obstacleNames.Length; n++)
                    {
                        if (tr.name == obstacleNames[n])
                        {
                            list.Add(tr.gameObject);
                            break;
                        }
                    }
                }
            }
            cachedBottomObstacles = list.ToArray();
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

            UpdateBubblePositionAboveBottomHud(true);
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
