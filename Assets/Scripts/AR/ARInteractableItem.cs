using UnityEngine;

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Data;

    /// <summary>
    /// Komponen penanda dan pengendali animasi objek bahan yang ditempatkan di dunia AR.
    /// Memiliki animasi rotasi halus dan efek melayang (floating bobbing).
    /// </summary>
    public class ARInteractableItem : MonoBehaviour
    {
        [Header("Data Referensi")]
        [SerializeField] private ItemData itemData;

        [Header("Animasi Mengambang & Berputar")]
        [Tooltip("Kecepatan rotasi horizontal (derajat per detik)")]
        [SerializeField] private float rotateSpeed = 45f;

        [Tooltip("Amplitudo gerakan naik-turun (dalam meter)")]
        [SerializeField] private float bobbingAmplitude = 0.08f;

        [Tooltip("Kecepatan gerakan naik-turun")]
        [SerializeField] private float bobbingFrequency = 1.5f;

        private Vector3 startPosition;
        private Vector3 baseScale;
        private float randomPhaseOffset;
        private bool isCollected = false;

        public ItemData ItemData => itemData;
        public bool IsCollected => isCollected;

        public void Initialize(ItemData data)
        {
            itemData = data;
        }

        private void Start()
        {
            startPosition = transform.position;
            baseScale = transform.localScale;
            // Variasi fase acak agar beberapa item di sekitar pemain tidak bergerak seragam/kaku
            randomPhaseOffset = Random.Range(0f, Mathf.PI * 2f);

            // Pastikan ada Collider agar bisa dideteksi oleh Physics Raycast
            if (GetComponent<Collider>() == null)
            {
                var col = gameObject.AddComponent<SphereCollider>();
                col.radius = 0.28f;
            }

            // Tambahkan efek outline highlight otomatis agar kontras terhadap berbagai latar ruangan
            if (GetComponent<ARKlinikNusantara.Visuals.ARItemOutlineHighlight>() == null)
            {
                gameObject.AddComponent<ARKlinikNusantara.Visuals.ARItemOutlineHighlight>();
            }
        }

        private void Update()
        {
            if (isCollected) return;

            // Rotasi berputar pada sumbu Y
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            // Gerakan melayang (floating/bobbing) halus
            float newY = startPosition.y + Mathf.Sin((Time.time * bobbingFrequency) + randomPhaseOffset) * bobbingAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        /// <summary>
        /// Menandai item telah diambil dan menjalankan animasi pop skala sebelum dihancurkan.
        /// Mencegah koleksi ganda pada frame yang sama.
        /// </summary>
        public bool TryMarkCollectedAndAnimateDestroy()
        {
            if (isCollected) return false;
            isCollected = true;

            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(CollectPopRoutine());
            }
            else
            {
                Destroy(gameObject);
            }
            return true;
        }

        private System.Collections.IEnumerator CollectPopRoutine()
        {
            Vector3 peakScale = baseScale * 1.28f;
            yield return ARKlinikNusantara.Utilities.Ease.Tween(0.09f, t =>
            {
                if (this != null) transform.localScale = Vector3.LerpUnclamped(baseScale, peakScale, t);
            }, ARKlinikNusantara.Utilities.Ease.OutBack);

            yield return ARKlinikNusantara.Utilities.Ease.Tween(0.11f, t =>
            {
                if (this != null) transform.localScale = Vector3.LerpUnclamped(peakScale, Vector3.zero, t);
            }, ARKlinikNusantara.Utilities.Ease.OutCubic);

            if (this != null && gameObject != null)
            {
                Destroy(gameObject);
            }
        }
    }
}
