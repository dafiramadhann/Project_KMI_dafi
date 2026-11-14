using UnityEngine;

namespace ARKlinikNusantara.Managers
{
    /// <summary>
    /// Manager audio terpusat untuk efek suara (SFX) yang ramah anak.
    /// Mendukung pemutaran SFX One-Shot ceria dan edukatif tanpa suara menakutkan.
    /// Bersifat persistent (DontDestroyOnLoad).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Source")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource bgmSource;

        [Header("Koleksi SFX Ramah Anak (Target Siswa SD)")]
        [Tooltip("Suara ceria saat menemukan/mengambil bahan di mode eksplorasi")]
        [SerializeField] private AudioClip sfxCollect;

        [Tooltip("Chime nada sukses saat langkah pengobatan tepat")]
        [SerializeField] private AudioClip sfxCorrectAction;

        [Tooltip("Suara peringatan lembut / 'uh-oh' yang ramah anak saat tindakan salah")]
        [SerializeField] private AudioClip sfxWrongAction;

        [Tooltip("Fanfare gembira ketika pasien sembuh total")]
        [SerializeField] private AudioClip sfxLevelComplete;

        [Header("Background Music")]
        [SerializeField] private AudioClip bgmClip;
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.35f;

        [Header("Volume Settings")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1.0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.playOnAwake = false;
                bgmSource.loop = true;
            }

            if (sfxCollect == null) sfxCollect = Resources.Load<AudioClip>("Audio/sfx_collect");
            if (sfxCorrectAction == null) sfxCorrectAction = Resources.Load<AudioClip>("Audio/sfx_correct_action");
            if (sfxWrongAction == null) sfxWrongAction = Resources.Load<AudioClip>("Audio/sfx_wrong_action");
            if (sfxLevelComplete == null) sfxLevelComplete = Resources.Load<AudioClip>("Audio/sfx_level_complete");
            if (bgmClip == null) bgmClip = Resources.Load<AudioClip>("Audio/bgm_clinic_calm");
        }

        private void Start()
        {
            PlayBGM();
        }

        public void PlayBGM()
        {
            if (bgmSource != null && bgmClip != null)
            {
                bgmSource.clip = bgmClip;
                bgmSource.volume = bgmVolume * masterVolume;
                bgmSource.loop = true;
                if (!bgmSource.isPlaying)
                {
                    bgmSource.Play();
                }
            }
        }

        public void StopBGM()
        {
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Stop();
            }
        }

        public void SetBGMVolume(float volume)
        {
            bgmVolume = Mathf.Clamp01(volume);
            if (bgmSource != null)
            {
                bgmSource.volume = bgmVolume * masterVolume;
            }
        }

        public void PlayCollectSFX()
        {
            if (sfxSource != null && sfxCollect != null)
            {
                sfxSource.pitch = Random.Range(0.97f, 1.04f);
                sfxSource.PlayOneShot(sfxCollect, sfxVolume * masterVolume);
                sfxSource.pitch = 1.0f;
            }
            else
            {
                PlaySFX(sfxCollect, 1.0f);
            }
        }

        public void PlayCorrectActionSFX()
        {
            PlaySFX(sfxCorrectAction, 1.0f);
        }

        public void PlayWrongActionSFX()
        {
            // Suara lembut "uh-oh", pitch sedikit dinaikkan agar terdengar kartun dan tidak menakutkan
            if (sfxSource != null && sfxWrongAction != null)
            {
                sfxSource.pitch = 1.1f;
                sfxSource.PlayOneShot(sfxWrongAction, sfxVolume * masterVolume);
                sfxSource.pitch = 1.0f; // Reset
            }
        }

        public void PlayLevelCompleteSFX()
        {
            PlaySFX(sfxLevelComplete, 1.0f);
        }

        public void PlayButtonClickSFX()
        {
            var btnClick = Resources.Load<AudioClip>("Audio/sfx_button_click");
            AudioClip clip = btnClick != null ? btnClick : sfxCollect;
            if (clip != null && sfxSource != null)
            {
                sfxSource.pitch = Random.Range(0.97f, 1.04f);
                sfxSource.PlayOneShot(clip, sfxVolume * masterVolume * (btnClick != null ? 0.85f : 0.5f));
                sfxSource.pitch = 1.0f;
            }
        }

        public void PlayHeartbeatSFX()
        {
            var hb = Resources.Load<AudioClip>("Audio/sfx_heartbeat");
            if (hb != null)
            {
                PlaySFX(hb, 1.0f);
            }
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1.0f)
        {
            if (clip != null && sfxSource != null)
            {
                sfxSource.pitch = 1.0f;
                sfxSource.PlayOneShot(clip, sfxVolume * masterVolume * volumeScale);
            }
        }
    }
}
