using UnityEngine;

namespace ARKlinikNusantara.AR
{
    /// <summary>
    /// Menyediakan lingkungan AR virtual mock saat dijalankan di Unity Editor Play Mode:
    /// - Men-spawn bidang meja/lantai tiruan (Mock Plane) di posisi (0, -0.5, 2) untuk menggantikan ARPlaneManager.
    /// - Mengaktifkan tombol pintasan keyboard (Shortcut 'S') untuk men-spawn ulang bahan eksplorasi.
    /// - Otomatis nonaktif saat dibuild ke perangkat fisik Android.
    /// </summary>
    public class AREditorMockEnvironment : MonoBehaviour
    {
        [Header("Konfigurasi Mock Plane Editor")]
        [Tooltip("Posisi bidang datar virtual mock")]
        [SerializeField] private Vector3 mockPlanePosition = new Vector3(0f, -0.5f, 2f);

        [Tooltip("Ukuran bidang datar virtual (meja periksa virtual)")]
        [SerializeField] private Vector3 mockPlaneScale = new Vector3(2.5f, 0.05f, 2.0f);

        [Tooltip("Warna visual bidang datar tiruan")]
        [SerializeField] private Color planeColor = new Color(0.2f, 0.7f, 0.9f, 0.35f);

        [Header("Shortcut Kontrol Testing Editor")]
        [Tooltip("Tombol keyboard untuk memicu spawn ulang bahan di ruang eksplorasi")]
        [SerializeField] private KeyCode respawnItemsKey = KeyCode.S;

        [Header("Layer Bidang Datar")]
        [SerializeField] private string planeLayerName = "Default";

        private GameObject mockPlaneObject;
        private ARWorldItemSpawner itemSpawner;

        public GameObject MockPlaneObject => mockPlaneObject;

        private void Awake()
        {
            // Hanya aktif di Unity Editor Play Mode
            if (!Application.isEditor)
            {
                Destroy(gameObject);
                return;
            }

            // Jika ARSimulationHelper sudah ada, serahkan simulasi kepadanya agar tidak terjadi duplikasi objek meja
            if (FindAnyObjectByType<ARSimulationHelper>() != null)
            {
                Destroy(this);
                return;
            }

            itemSpawner = FindAnyObjectByType<ARWorldItemSpawner>();
            CreateMockTabletopPlane();
        }

        private void Update()
        {
            if (!Application.isEditor) return;

            // Shortcut keyboard 'S' untuk men-spawn ulang bahan eksplorasi di sekitar kamera
            if (Input.GetKeyDown(respawnItemsKey))
            {
                if (itemSpawner == null)
                {
                    itemSpawner = FindAnyObjectByType<ARWorldItemSpawner>();
                }

                if (itemSpawner != null)
                {
                    itemSpawner.SpawnItemsInWorld();
                    Debug.Log($"[AREditorMock] Shortcut '{respawnItemsKey}' ditekan: Bahan eksplorasi berhasil di-spawn ulang.");
                }
            }
        }

        /// <summary>
        /// Membuat objek bidang datar tiruan (meja/lantai) di dunia 3D.
        /// Dilengkapi BoxCollider agar dapat dideteksi langsung oleh Physics.Raycast / ARInputWrapper.
        /// </summary>
        private void CreateMockTabletopPlane()
        {
            mockPlaneObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mockPlaneObject.name = "[MOCK_AR_PLANE_EDITOR]";
            mockPlaneObject.transform.position = mockPlanePosition;
            mockPlaneObject.transform.localScale = mockPlaneScale;

            int layer = LayerMask.NameToLayer(planeLayerName);
            if (layer >= 0)
            {
                mockPlaneObject.layer = layer;
            }

            // Atur material semi-transparan
            var renderer = mockPlaneObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader unlitOrUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material mat = new Material(unlitOrUrp);
                mat.color = planeColor;
                renderer.material = mat;
            }

            mockPlaneObject.SetActive(false);
            Debug.Log($"[AREditorMock] Mock AR Plane dibuat di: {mockPlanePosition} (nonaktif hingga Mode Pasien).");
        }
    }
}
