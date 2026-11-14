using System;
using UnityEngine;

namespace ARKlinikNusantara.Mascot
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Core;

    /// <summary>
    /// Context-Aware Guidance Manager yang mengatur dialog dan narasi instruksi maskot
    /// sesuai konteks permainan siswa secara otomatis (SDG 3 & SDG 4).
    /// </summary>
    public class MascotGuideManager : MonoBehaviour
    {
        public static MascotGuideManager Instance { get; private set; }

        [Header("Referensi UI Maskot")]
        [SerializeField] private MascotUIController mascotUI;

        [Header("Audio Narasi Placeholder (Suara Maskot Ramah Anak)")]
        [Tooltip("Narasi saat membuka kamera AR")]
        [SerializeField] private AudioClip voiceOpenARPrompt;

        [Tooltip("Narasi saat salah menggunakan air es untuk demam")]
        [SerializeField] private AudioClip voiceWrongFeverIce;

        [Tooltip("Narasi saat salah memijat keseleo")]
        [SerializeField] private AudioClip voiceWrongSprainMassage;

        [Tooltip("Narasi saat salah langsung membalut luka kotor")]
        [SerializeField] private AudioClip voiceWrongWoundUnclean;

        [Tooltip("Narasi saat siswa berhasil menyembuhkan pasien")]
        [SerializeField] private AudioClip voiceSuccessHealed;

        [Tooltip("Narasi sapaan saat menemukan bahan di eksplorasi")]
        [SerializeField] private AudioClip voiceItemDiscovered;

        #region Event Hook untuk Voice Narration
        public event Action<string, AudioClip> onMascotSpeak;
        #endregion

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (mascotUI == null)
            {
                mascotUI = FindAnyObjectByType<MascotUIController>(FindObjectsInactive.Include);
            }
        }

        #region Context-Aware Guidance Triggers

        /// <summary>
        /// Pemicu saat siswa baru saja membuka mode AR.
        /// </summary>
        public void TriggerARSessionStarted()
        {
            string msg = "Arahkan kameramu ke meja yang terang ya! Nanti kasur pasien atau bahan obat akan muncul di sana.";
            Speak(msg, MascotExpression.Normal, voiceOpenARPrompt, "Siap!");
        }

        /// <summary>
        /// Pemicu saat siswa melakukan kesalahan penanganan pada kasus pasien.
        /// Memprioritaskan umpan balik spesifik (bahan/aksi x kasus) dari data;
        /// panduan generik hanya dipakai sebagai cadangan terakhir jika penjelasan spesifik kosong.
        /// </summary>
        public void TriggerMedicalMistakeGuidance(ItemData wrongItem, PatientCondition condition, string specificExplanation = null)
        {
            AudioClip voice = null;
            switch (condition)
            {
                case PatientCondition.DemamRingan:
                    voice = voiceWrongFeverIce;
                    break;
                case PatientCondition.KeseleoRingan:
                    voice = voiceWrongSprainMassage;
                    break;
                case PatientCondition.LukaGores:
                    voice = voiceWrongWoundUnclean;
                    break;
            }

            string message = !string.IsNullOrWhiteSpace(specificExplanation)
                ? specificExplanation
                : GetLastResortFallbackMessage(wrongItem, condition);

            Speak(message, MascotExpression.Cemas, voice, "Coba Lagi!");
        }

        private string GetLastResortFallbackMessage(ItemData wrongItem, PatientCondition condition)
        {
            switch (condition)
            {
                case PatientCondition.DemamRingan:
                    return "Ingat urutan merawat demam ya: Langkah 1 kompres hangat di dahi, lalu Langkah 2 beri minum air putih!";

                case PatientCondition.KeseleoRingan:
                    return "Ingat urutan merawat keseleo ya: Langkah 1 tekan aksi 'Istirahatkan', lalu Langkah 2 beri kompres dingin berbalut kain!";

                case PatientCondition.LukaGores:
                    return "Ingat urutan merawat luka gores ya: Langkah 1 bilas dulu dengan air mengalir, lalu Langkah 2 tutup dengan kasa steril atau plester!";

                default:
                    string itemLabel = wrongItem != null ? wrongItem.ItemName : "pilihan itu";
                    return $"Hmm, {itemLabel} belum tepat untuk kondisi ini. Yuk cek petunjuk langkahnya!";
            }
        }

        /// <summary>
        /// Pemicu saat siswa berhasil menuntaskan pertolongan pertama pada pasien.
        /// </summary>
        public void TriggerTreatmentSuccessGuidance()
        {
            string msg = "Hebat! Kamu berhasil melakukan pertolongan pertama yang benar! Pasien sudah tersenyum dan merasa jauh lebih baik.";
            Speak(msg, MascotExpression.Senang, voiceSuccessHealed, "Hore!");
        }

        /// <summary>
        /// Pemicu saat siswa menemukan bahan baru di mode eksplorasi.
        /// </summary>
        public void TriggerItemDiscoveredGuidance(ItemData item)
        {
            string msg = $"Wah pintar! Kamu menemukan {item.ItemName}. Sekarang info bahan ini sudah terbuka di ensiklopediamu!";
            Speak(msg, MascotExpression.Senang, voiceItemDiscovered, "Keren!");
        }

        #endregion

        private void Speak(string text, MascotExpression expression, AudioClip voiceClip, string buttonLabel = "Mengerti!")
        {
            onMascotSpeak?.Invoke(text, voiceClip);

            if (mascotUI == null)
            {
                mascotUI = FindAnyObjectByType<MascotUIController>(FindObjectsInactive.Include);
            }

            if (mascotUI != null)
            {
                mascotUI.DisplayMessage(text, expression, voiceClip, null, buttonLabel);
            }
        }
    }
}
