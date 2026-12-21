using UnityEngine;

namespace ARKlinikNusantara.Visuals
{
    /// <summary>
    /// Efek kontras glow untuk objek bahan dan tanaman pada Mode Eksplorasi AR.
    /// Otomatis aktif saat kamera mengarah ke objek atau saat pemain mendekati objek (&lt; 2 meter)
    /// dengan menganimasikan skala &amp; menukar sharedMaterial child AuraHalo (tanpa MaterialPropertyBlock
    /// maupun instance material per objek agar SRP Batcher URP tetap aktif 100%).
    /// </summary>
    public class ARItemOutlineHighlight : MonoBehaviour
    {
        [Header("Konfigurasi Jarak & Sudut Pandang")]
        [Tooltip("Jarak deteksi kedekatan (dalam meter)")]
        [SerializeField] private float proximityDistance = 2.0f;

        [Tooltip("Batas sudut pandang kamera (Dot Product) agar dianggap sedang dilihat")]
        [SerializeField] private float lookAtAngleThreshold = 0.85f;

        [Header("Pengaturan Highlight AuraHalo (SRP Batcher Aman)")]
        [Tooltip("Material bersama untuk AuraHalo saat disorot (URP/Lit dengan _EMISSION emas)")]
        [SerializeField] private Material highlightAuraMaterial;

        [SerializeField] private float highlightScaleMin = 1.25f;
        [SerializeField] private float highlightScaleMax = 1.45f;
        [SerializeField] private float pulseSpeed = 4.0f;

        private Camera arCamera;
        private Transform auraTransform;
        private Renderer auraRenderer;
        private Vector3 baseAuraScale = Vector3.one;
        private Material originalAuraMaterial;
        private bool isInitialized = false;
        private bool isHighlighted = false;

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void InitializeIfNeeded()
        {
            if (isInitialized) return;
            isInitialized = true;

            arCamera = Camera.main;
            auraTransform = transform.Find("AuraHalo");
            if (auraTransform != null)
            {
                baseAuraScale = auraTransform.localScale;
                auraRenderer = auraTransform.GetComponent<Renderer>();
                if (auraRenderer != null)
                {
                    originalAuraMaterial = auraRenderer.sharedMaterial;
                }
            }

            if (highlightAuraMaterial == null)
            {
                highlightAuraMaterial = Resources.Load<Material>("Prefabs/Materials/Mat_ItemHaloAuraHighlight");
            }
        }

        private void Update()
        {
            CheckProximityAndOrientation();
        }

        private void OnDisable()
        {
            if (isHighlighted)
            {
                ClearHighlight();
                isHighlighted = false;
            }
        }

        private void CheckProximityAndOrientation()
        {
            InitializeIfNeeded();

            if (arCamera == null)
            {
                arCamera = Camera.main;
                if (arCamera == null) return;
            }

            Vector3 cameraPos = arCamera.transform.position;
            Vector3 itemPos = transform.position;

            float distance = Vector3.Distance(cameraPos, itemPos);
            Vector3 dirToItem = (itemPos - cameraPos).normalized;
            float lookAtDot = Vector3.Dot(arCamera.transform.forward, dirToItem);

            // Aktif jika dalam jarak dekat (< 2 meter) ATAU saat kamera tepat menatap ke arah objek
            bool shouldHighlight = (distance <= proximityDistance) || (distance <= 4.0f && lookAtDot >= lookAtAngleThreshold);

            if (shouldHighlight)
            {
                ApplyHighlightPulse();
                isHighlighted = true;
            }
            else if (isHighlighted)
            {
                ClearHighlight();
                isHighlighted = false;
            }
        }

        private void ApplyHighlightPulse()
        {
            if (auraRenderer != null && highlightAuraMaterial != null && auraRenderer.sharedMaterial != highlightAuraMaterial)
            {
                auraRenderer.sharedMaterial = highlightAuraMaterial;
            }

            if (auraTransform != null)
            {
                float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
                float factor = Mathf.Lerp(highlightScaleMin, highlightScaleMax, pulse);
                auraTransform.localScale = baseAuraScale * factor;
            }
        }

        private void ClearHighlight()
        {
            if (auraTransform != null)
            {
                auraTransform.localScale = baseAuraScale;
            }

            if (auraRenderer != null && originalAuraMaterial != null && auraRenderer.sharedMaterial != originalAuraMaterial)
            {
                auraRenderer.sharedMaterial = originalAuraMaterial;
            }
        }
    }
}
