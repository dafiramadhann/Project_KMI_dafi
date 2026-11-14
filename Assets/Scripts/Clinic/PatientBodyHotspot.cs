using UnityEngine;

namespace ARKlinikNusantara.Clinic
{
    using ARKlinikNusantara.Core;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Kategori area tubuh pasien tempat tindakan medis diaplikasikan.
    /// </summary>
    public enum BodyPartArea
    {
        WoundArea, // Area luka pada lengan / lutut
        HeadArea,  // Area dahi/kepala untuk kompres demam
        AnkleArea  // Area pergelangan kaki / persendian untuk keseleo
    }

    /// <summary>
    /// Komponen penanda area keluhan pada model 3D pasien di AR.
    /// Memiliki Collider untuk mendeteksi drop item dari UI,
    /// serta efek visual pulsa cahaya lembut (pulsing glow) untuk memandu siswa SD.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PatientBodyHotspot : MonoBehaviour
    {
        [Header("Konfigurasi Area")]
        [Tooltip("Bagian tubuh yang diwakili oleh hotspot ini")]
        [SerializeField] private BodyPartArea targetArea = BodyPartArea.WoundArea;

        [Tooltip("Kondisi pasien yang relevan dengan hotspot ini")]
        [SerializeField] private PatientCondition relevantCondition = PatientCondition.LukaGores;

        [Header("Efek Visual Pulsa / Lingkaran Bercahaya")]
        [SerializeField] private Renderer glowRenderer;
        [SerializeField] private Color glowColor = new Color(0.2f, 0.8f, 1.0f, 0.6f);
        [SerializeField] private float pulseFrequency = 2.5f;
        [SerializeField] private float minAlpha = 0.25f;
        [SerializeField] private float maxAlpha = 0.85f;

        private Material glowMaterial;
        private Collider triggerCollider;

        public BodyPartArea TargetArea => targetArea;
        public PatientCondition RelevantCondition => relevantCondition;

        private Vector3 baseScale;
        private bool isHovered = false;

        private void Awake()
        {
            baseScale = transform.localScale;
            triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }

            if (glowRenderer == null)
            {
                glowRenderer = GetComponentInChildren<Renderer>();
            }

            if (glowRenderer != null)
            {
                glowMaterial = glowRenderer.material;
            }
        }

        public void SetHovered(bool hovered)
        {
            if (isHovered == hovered) return;
            isHovered = hovered;
            transform.localScale = hovered ? baseScale * 1.45f : baseScale;
            if (glowMaterial != null)
            {
                if (hovered)
                {
                    Color highlightColor = new Color(1.0f, 0.90f, 0.25f, 1f);
                    glowMaterial.color = highlightColor;
                    if (glowMaterial.HasProperty("_EmissionColor"))
                    {
                        glowMaterial.SetColor("_EmissionColor", highlightColor * 2.5f);
                    }
                }
            }
        }

        private void Update()
        {
            AnimateGlowPulse();
        }

        private void AnimateGlowPulse()
        {
            if (glowMaterial == null) return;

            // Efek berkedip lembut (sinusoidal pulse)
            float t = (Mathf.Sin(Time.time * pulseFrequency) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);

            Color currentColor = glowColor;
            currentColor.a = alpha;

            glowMaterial.color = currentColor;

            // Jika shader mendukung Emission
            if (glowMaterial.HasProperty("_EmissionColor"))
            {
                glowMaterial.SetColor("_EmissionColor", glowColor * alpha);
            }
        }

        public void SetHotspotActive(bool isActive)
        {
            gameObject.SetActive(isActive);
        }

        /// <summary>
        /// Dipanggil saat siswa mengetuk bagian tubuh pasien yang sakit (Pemeriksaan Stetoskop / Diagnosis).
        /// </summary>
        public void OnHotspotTapped()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHeartbeatSFX();
            }

            StartCoroutine(FlashPulseHighlight());

            var treatmentCtrl = FindAnyObjectByType<PatientTreatmentController>();
            var treatmentUI = FindAnyObjectByType<ARKlinikNusantara.UI.TreatmentUIController>();
            if (treatmentUI != null && treatmentCtrl != null && treatmentCtrl.CurrentCase != null)
            {
                treatmentUI.ShowExaminationTip(treatmentCtrl.CurrentCase.ExaminationTip);
            }
        }

        private System.Collections.IEnumerator FlashPulseHighlight()
        {
            Vector3 originalScale = transform.localScale;
            Vector3 popScale = originalScale * 1.35f;

            Color origColor = glowColor;
            Color flashColor = new Color(1f, 0.95f, 0.35f, 1f); // Kilau kuning hangat saat diperiksa

            yield return ARKlinikNusantara.Utilities.Ease.Tween(0.16f, t =>
            {
                transform.localScale = Vector3.Lerp(originalScale, popScale, t);
                if (glowMaterial != null) glowMaterial.color = Color.Lerp(origColor, flashColor, t);
            }, ARKlinikNusantara.Utilities.Ease.OutBack);

            yield return ARKlinikNusantara.Utilities.Ease.Tween(0.20f, t =>
            {
                transform.localScale = Vector3.Lerp(popScale, originalScale, t);
                if (glowMaterial != null) glowMaterial.color = Color.Lerp(flashColor, origColor, t);
            }, ARKlinikNusantara.Utilities.Ease.OutCubic);

            transform.localScale = originalScale;
            if (glowMaterial != null) glowMaterial.color = origColor;
        }
    }
}
