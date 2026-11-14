using UnityEngine;

namespace ARKlinikNusantara.Visuals
{
    /// <summary>
    /// Efek kontras outline / glow untuk objek bahan dan tanaman pada Mode Eksplorasi AR.
    /// Otomatis aktif saat kamera mengarah ke objek atau saat pemain mendekati objek (< 2 meter)
    /// agar bahan terlihat jelas dan kontras terhadap berbagai latar belakang ruang kelas.
    /// </summary>
    public class ARItemOutlineHighlight : MonoBehaviour
    {
        [Header("Konfigurasi Jarak & Sudut Pandang")]
        [Tooltip("Jarak deteksi kedekatan (dalam meter)")]
        [SerializeField] private float proximityDistance = 2.0f;

        [Tooltip("Batas sudut pandang kamera (Dot Product) agar dianggap sedang dilihat")]
        [SerializeField] private float lookAtAngleThreshold = 0.85f;

        [Header("Pengaturan Warna Highlight")]
        [Tooltip("Warna outline emas/kuning cerah yang kontras")]
        [SerializeField] private Color outlineColor = new Color(1.0f, 0.85f, 0.2f, 1.0f);

        [SerializeField] private float pulseSpeed = 4.0f;

        private Camera arCamera;
        private Renderer[] targetRenderers;
        private MaterialPropertyBlock propBlock;
        private bool isHighlighted = false;

        private void Start()
        {
            arCamera = Camera.main;
            targetRenderers = GetComponentsInChildren<Renderer>();
            propBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            CheckProximityAndOrientation();
        }

        private void CheckProximityAndOrientation()
        {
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
            if (targetRenderers == null) return;

            // Efek kedip kontras emas lembut
            float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            Color activeColor = outlineColor * (0.6f + pulse * 0.4f);

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                var r = targetRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(propBlock);

                // Atur properti emisi / outline jika material mendukung
                if (propBlock != null)
                {
                    propBlock.SetColor("_EmissionColor", activeColor);
                    r.SetPropertyBlock(propBlock);
                }
            }
        }

        private void ClearHighlight()
        {
            if (targetRenderers == null) return;

            for (int i = 0; i < targetRenderers.Length; i++)
            {
                var r = targetRenderers[i];
                if (r == null) continue;

                r.GetPropertyBlock(propBlock);
                propBlock.SetColor("_EmissionColor", Color.black);
                r.SetPropertyBlock(propBlock);
            }
        }
    }
}
