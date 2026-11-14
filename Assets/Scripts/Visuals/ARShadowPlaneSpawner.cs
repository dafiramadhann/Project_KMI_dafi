using UnityEngine;

namespace ARKlinikNusantara.Visuals
{
    /// <summary>
    /// Men-spawn bidang transparan penangkap bayangan (AR Shadow Receiver Plane)
    /// tepat di bawah kasur periksa pasien atau AR Plane.
    /// Memungkinkan model kasur dan pasien memiliki bayangan alami yang jatuh ke meja nyata.
    /// </summary>
    public class ARShadowPlaneSpawner : MonoBehaviour
    {
        [Header("Konfigurasi Shadow Plane")]
        [Tooltip("Shader bayangan transparan (URP Shadow Receiver)")]
        [SerializeField] private Shader shadowShader;

        [Tooltip("Warna dan kepekatan bayangan yang jatuh ke meja")]
        [SerializeField] private Color shadowColor = new Color(0.15f, 0.18f, 0.22f, 1.0f);

        [Tooltip("Ukuran bidang bayangan")]
        [SerializeField] private Vector2 planeSize = new Vector2(2.0f, 2.0f);

        [Tooltip("Offset ketinggian agar tepat berada di atas permukaan meja tanpa z-fighting")]
        [SerializeField] private float heightOffset = 0.002f;

        private GameObject spawnedShadowPlane;

        private void Start()
        {
            CreateShadowPlane();
        }

        public void CreateShadowPlane()
        {
            if (spawnedShadowPlane != null) return;

            // Bersihkan quad lama jika ada yang tersisa tanpa shader valid
            var existingQuad = transform.Find("[AR_Shadow_Receiver_Plane]");
            if (existingQuad != null)
            {
                Destroy(existingQuad.gameObject);
            }

            if (shadowShader == null)
            {
                shadowShader = Shader.Find("URP Shadow Receiver") ?? Shader.Find("AR/ShadowReceiver");
            }

            // Lewati pembuatan Quad 2x2m jika shader shadow receiver khusus AR tidak tersedia,
            // agar tidak memunculkan kotak putih/abu-abu solid di bawah kasur pasien.
            if (shadowShader == null)
            {
                return;
            }

            spawnedShadowPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            spawnedShadowPlane.name = "[AR_Shadow_Receiver_Plane]";
            spawnedShadowPlane.transform.SetParent(transform, false);

            // Posisikan quad mendatar di bawah objek
            spawnedShadowPlane.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            spawnedShadowPlane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spawnedShadowPlane.transform.localScale = new Vector3(planeSize.x, planeSize.y, 1f);

            // Hapus collider agar tidak mengganggu raycast
            var col = spawnedShadowPlane.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            var renderer = spawnedShadowPlane.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material shadowMat = new Material(shadowShader);
                if (shadowMat.HasProperty("_ShadowColor"))
                {
                    shadowMat.SetColor("_ShadowColor", shadowColor);
                }
                renderer.material = shadowMat;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
        }
    }
}
