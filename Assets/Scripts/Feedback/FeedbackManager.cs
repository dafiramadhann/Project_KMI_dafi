using System;
using System.Collections;
using UnityEngine;

namespace ARKlinikNusantara.Feedback
{
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Tipe ekspresi wajah pasien atau feedback emosional visual.
    /// </summary>
    public enum PatientExpressionType
    {
        CheerfulSmile, // Senyum ceria saat tindakan benar
        ShiveringCold, // Menggigil saat dikompres es pada demam
        GrimacingPain  // Meringis kesakitan saat keseleo dipijat paksa
    }

    /// <summary>
    /// FeedbackManager modular terpusat yang dirancang khusus untuk siswa Sekolah Dasar:
    /// 1. Mengkoordinasikan audio feedback (SFX ceria & peringatan lembut).
    /// 2. Men-spawn efek partikel bintang/konfeti dan floating visual expression di ruang 3D AR.
    /// 3. Menampilkan dialog pop-up edukasi dengan font besar dan tombol "Lanjut" ramah sentuhan.
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        public static FeedbackManager Instance { get; private set; }

        [Header("Referensi Partikel & Efek Visual")]
        [Tooltip("Partikel bintang/sparkle saat bahan ditemukan di mode eksplorasi")]
        [SerializeField] private GameObject starSparkleParticlePrefab;

        [Tooltip("Partikel konfeti gembira saat kasus pasien selesai tuntas")]
        [SerializeField] private GameObject confettiCelebrationPrefab;

        [Header("Sprite Ikon Ekspresi Wajah Pasien")]
        [Tooltip("Ikon senyum ceria saat tindakan tepat")]
        [SerializeField] private Sprite happySmileSprite;

        [Tooltip("Ikon menggigil kedinginan saat demam diberi es")]
        [SerializeField] private Sprite shiveringSprite;

        [Tooltip("Ikon meringis kesakitan saat keseleo diurut paksa")]
        [SerializeField] private Sprite grimacingSprite;

        [Header("Prefab Ikon Melayang (Floating Emoji di Ruang 3D Pasien)")]
        [SerializeField] private GameObject floatingEmojiPrefab;

        [Header("Referensi Dialog Pop-up Edukasi")]
        [SerializeField] private EducationalPopupDialog educationalDialog;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (educationalDialog == null)
            {
                educationalDialog = FindAnyObjectByType<EducationalPopupDialog>(FindObjectsInactive.Include);
            }

            if (starSparkleParticlePrefab == null)
            {
                starSparkleParticlePrefab = Resources.Load<GameObject>("Prefabs/Prefab_StarSparkle");
            }
            if (confettiCelebrationPrefab == null)
            {
                confettiCelebrationPrefab = Resources.Load<GameObject>("Prefabs/Prefab_ConfettiCelebration");
            }
            if (happySmileSprite == null)
            {
                happySmileSprite = Resources.Load<Sprite>("Icons/icon_emoji_smile");
            }
            if (shiveringSprite == null)
            {
                shiveringSprite = Resources.Load<Sprite>("Icons/icon_emoji_shiver");
            }
            if (grimacingSprite == null)
            {
                grimacingSprite = Resources.Load<Sprite>("Icons/icon_emoji_pain");
            }
        }

        #region Public Feedback API

        /// <summary>
        /// Umpan balik ceria saat pemain menemukan bahan di mode eksplorasi.
        /// </summary>
        public void TriggerItemCollected(Vector3 worldPosition)
        {
            // 1. Audio ceria
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCollectSFX();
            }
            ARKlinikNusantara.Utilities.MobileHapticFeedback.TriggerSuccess();

            // 2. Partikel bintang berhamburan
            SpawnParticle(starSparkleParticlePrefab, worldPosition);
        }

        /// <summary>
        /// Umpan balik ketika tindakan pengobatan yang dipilih sudah benar.
        /// Secara default tidak memunculkan modal penghalang agar alur drag-and-drop tetap mengalir lancar.
        /// </summary>
        public void TriggerCorrectAction(Vector3 patientHeadPosition, string message, Action onContinue = null, bool showModal = false)
        {
            // 1. Chime sukses
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCorrectActionSFX();
            }
            ARKlinikNusantara.Utilities.MobileHapticFeedback.TriggerSuccess();

            // 2. Partikel bintang kecil di atas pasien
            SpawnParticle(starSparkleParticlePrefab, patientHeadPosition + Vector3.up * 0.2f);

            // 3. Floating emoji senyum di atas kepala pasien
            SpawnFloatingEmoji(happySmileSprite, patientHeadPosition + Vector3.up * 0.35f);

            // 4. Pop-up dialog edukasi (hanya jika diminta eksplisit)
            if (showModal && educationalDialog != null)
            {
                educationalDialog.Show("Langkah Tepat!", message, happySmileSprite, "Lanjut!", onContinue);
            }
            else
            {
                onContinue?.Invoke();
            }
        }

        /// <summary>
        /// Umpan balik peringatan lembut ("uh-oh") ketika tindakan pengobatan salah.
        /// </summary>
        public void TriggerWrongAction(Vector3 patientHeadPosition, PatientExpressionType expression, string riskWarning, Action onContinue = null, bool showModal = true)
        {
            // 1. Suara peringatan lembut / kartun (tidak menakutkan bagi anak SD)
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayWrongActionSFX();
            }
            ARKlinikNusantara.Utilities.MobileHapticFeedback.TriggerWarning();

            // 2. Tentukan sprite ekspresi
            Sprite expressionSprite = GetExpressionSprite(expression);

            // 3. Floating emoji respon pasien di atas kepala
            SpawnFloatingEmoji(expressionSprite, patientHeadPosition + Vector3.up * 0.35f);

            // 4. Pop-up dialog penjelasan risiko medis (hanya jika tidak ditangani oleh kartu maskot)
            if (showModal && educationalDialog != null)
            {
                educationalDialog.Show("Perhatian Medis!", riskWarning, expressionSprite, "Coba Lagi!", onContinue);
            }
            else
            {
                onContinue?.Invoke();
            }
        }

        /// <summary>
        /// Umpan balik fanfare perayaan saat seluruh prosedur selesai dan pasien sembuh.
        /// Modal penyelesaian ditangani oleh Modal_CaseCompleted agar tidak terjadi tumpang tindih dialog.
        /// </summary>
        public void TriggerPatientHealed(Vector3 patientPosition, string completionNote, Action onContinue = null, bool showModal = false)
        {
            // 1. Fanfare ceria
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLevelCompleteSFX();
            }
            ARKlinikNusantara.Utilities.MobileHapticFeedback.TriggerSuccess();

            // 2. Ledakan konfeti perayaan & senyum bahagia
            SpawnParticle(confettiCelebrationPrefab, patientPosition + Vector3.up * 0.5f);
            SpawnFloatingEmoji(happySmileSprite, patientPosition + Vector3.up * 0.38f);

            // Sembunyikan dialog peringatan jika sebelumnya terbuka
            if (!showModal && educationalDialog != null)
            {
                educationalDialog.Hide();
            }

            // 3. Dialog kesimpulan dengan rujukan resmi PMI/Kemenkes (opsional)
            if (showModal && educationalDialog != null)
            {
                educationalDialog.Show(
                    "Hebat! Pasien Sembuh!",
                    completionNote,
                    happySmileSprite,
                    "Selesai!",
                    onContinue
                );
            }
            else
            {
                onContinue?.Invoke();
            }
        }

        public void HideActiveDialog()
        {
            if (educationalDialog != null)
            {
                educationalDialog.Hide();
            }
        }

        #endregion

        #region Helpers

        private Sprite GetExpressionSprite(PatientExpressionType expression)
        {
            switch (expression)
            {
                case PatientExpressionType.ShiveringCold:
                    return shiveringSprite;
                case PatientExpressionType.GrimacingPain:
                    return grimacingSprite;
                default:
                    return happySmileSprite;
            }
        }

        private void SpawnParticle(GameObject prefab, Vector3 position)
        {
            if (!Application.isPlaying) return;

            if (prefab != null)
            {
                GameObject obj = Instantiate(prefab, position, Quaternion.identity);
                Destroy(obj, 3.5f);
            }
            else
            {
                SpawnProceduralSparkle(position);
            }
        }

        private void SpawnProceduralSparkle(Vector3 position)
        {
            GameObject go = new GameObject("ProceduralSparkle");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startSpeed = 1.5f;
            main.startSize = 0.1f;
            main.startColor = new Color(1f, 0.85f, 0.2f);
            main.playOnAwake = true;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 20) });
            ps.Play();
            Destroy(go, 2.5f);
        }

        private void SpawnFloatingEmoji(Sprite sprite, Vector3 position)
        {
            if (!Application.isPlaying || sprite == null) return;

            GameObject emojiObj = floatingEmojiPrefab != null 
                ? Instantiate(floatingEmojiPrefab, position, Quaternion.identity)
                : CreateDefaultFloatingEmoji(sprite, position);

            StartCoroutine(AnimateFloatingEmoji(emojiObj));
        }

        private GameObject CreateDefaultFloatingEmoji(Sprite sprite, Vector3 position)
        {
            GameObject obj = new GameObject("FloatingEmoji_Instance");
            obj.transform.position = position;

            var spriteRenderer = obj.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            obj.transform.localScale = Vector3.one * 0.4f;

            return obj;
        }

        private IEnumerator AnimateFloatingEmoji(GameObject emojiObj)
        {
            if (emojiObj == null) yield break;

            Vector3 startPos = emojiObj.transform.position;
            float duration = 1.8f;
            float elapsed = 0f;

            var renderer = emojiObj.GetComponentInChildren<SpriteRenderer>();
            Color initialColor = renderer != null ? renderer.color : Color.white;

            while (elapsed < duration)
            {
                if (emojiObj == null) yield break;

                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                // Mengambang perlahan ke atas
                emojiObj.transform.position = startPos + Vector3.up * (progress * 0.45f);

                // Selalu menghadap ke kamera
                if (Camera.main != null)
                {
                    emojiObj.transform.rotation = Quaternion.LookRotation(emojiObj.transform.position - Camera.main.transform.position);
                }

                // Efek memudar di akhir animasi
                if (renderer != null && progress > 0.6f)
                {
                    float alpha = Mathf.Lerp(initialColor.a, 0f, (progress - 0.6f) / 0.4f);
                    renderer.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
                }

                yield return null;
            }

            if (emojiObj != null)
            {
                Destroy(emojiObj);
            }
        }

        #endregion
    }
}
