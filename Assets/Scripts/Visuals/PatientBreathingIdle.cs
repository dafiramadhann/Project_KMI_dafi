using UnityEngine;

namespace ARKlinikNusantara.Visuals
{
    /// <summary>
    /// Memberikan animasi pernapasan halus (idle breathing) pada dada karakter pasien anak.
    /// Memberikan kesan hidup, tenang, dan nyaman pada pasien yang sedang berbaring di kasur periksa.
    /// </summary>
    public class PatientBreathingIdle : MonoBehaviour
    {
        [Header("Konfigurasi Napas Pasien")]
        [SerializeField] private float breatheSpeed = 1.35f; // ~16 napas per menit (irama napas anak normal yang tenang)
        [SerializeField] private float chestExpansion = 0.045f;
        [SerializeField] private float verticalLift = 0.008f;

        private Vector3 initialScale;
        private Vector3 initialLocalPos;

        private void Start()
        {
            initialScale = transform.localScale;
            initialLocalPos = transform.localPosition;
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * breatheSpeed);
            float normWave = (wave + 1f) * 0.5f; // Rentang 0.0 sampai 1.0

            // 1. Pengembangan rongga dada saat menarik napas
            transform.localScale = new Vector3(
                initialScale.x * (1f + normWave * chestExpansion * 0.4f),
                initialScale.y * (1f + normWave * chestExpansion),
                initialScale.z * (1f + normWave * chestExpansion * 0.8f)
            );

            // 2. Kenaikan posisi dada vertikal halus
            transform.localPosition = new Vector3(
                initialLocalPos.x,
                initialLocalPos.y + normWave * verticalLift,
                initialLocalPos.z
            );
        }
    }
}
