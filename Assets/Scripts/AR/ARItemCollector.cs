// [DITANDAI UNTUK DIHAPUS - TAHAP A1] Sudah dilepas dari scene; fungsi koleksi bahan ditangani tunggal oleh ARInteractionHandler.cs.
using UnityEngine;
using UnityEngine.EventSystems;

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Menangani interaksi sentuhan layar (Touch / Click) menggunakan Physics Raycast untuk mengumpulkan bahan di dunia AR.
    /// Memutar efek partikel, audio feedback, mendaftarkan ke ensiklopedia, dan memunculkan kartu pop-up info.
    /// </summary>
    public class ARItemCollector : MonoBehaviour
    {
        [Header("Referensi Kamera AR")]
        [SerializeField] private Camera arCamera;

        [Header("Layer Mask Interaksi")]
        [Tooltip("Layer khusus objek interaksi AR (opsional, jika Default gunakan semuanya)")]
        [SerializeField] private LayerMask interactableLayer = ~0;

        [Header("Feedback Audio & Visual")]
        [Tooltip("Prefab partikel efek saat bahan berhasil diambil")]
        [SerializeField] private GameObject collectParticlePrefab;

        [Tooltip("AudioClip feedback saat bahan berhasil disentuh")]
        [SerializeField] private AudioClip collectSoundClip;

        [Tooltip("AudioSource untuk memutar suara pengumpulan")]
        [SerializeField] private AudioSource audioSource;

        [Header("Referensi UI Pop-up Info")]
        [SerializeField] private ItemCollectedPopupUI infoPopup;

        private void Start()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }
        }

        private void Update()
        {
            HandleInput();
        }

        private void HandleInput()
        {
            if (ARInputWrapper.TryGetTouchDown(out Vector2 screenPos))
            {
                TryCollectItemAtScreenPos(screenPos);
            }
        }

        private void TryCollectItemAtScreenPos(Vector2 screenPos)
        {
            if (arCamera == null) return;

            if (ARInputWrapper.RaycastWorld(arCamera, screenPos, out RaycastHit hit, 20f, interactableLayer))
            {
                var interactable = hit.collider.GetComponentInParent<ARInteractableItem>();
                if (interactable != null && interactable.ItemData != null)
                {
                    CollectItem(interactable);
                }
            }
        }

        private void CollectItem(ARInteractableItem interactable)
        {
            if (interactable == null || interactable.IsCollected) return;
            ItemData item = interactable.ItemData;
            Vector3 worldPos = interactable.transform.position;

            if (!interactable.TryMarkCollectedAndAnimateDestroy()) return;

            // 1. Putar efek partikel & audio terpusat via FeedbackManager jika ada
            if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
            {
                ARKlinikNusantara.Feedback.FeedbackManager.Instance.TriggerItemCollected(worldPos);
            }
            else
            {
                if (collectParticlePrefab != null)
                {
                    Instantiate(collectParticlePrefab, worldPos, Quaternion.identity);
                }

                if (audioSource != null && collectSoundClip != null)
                {
                    audioSource.PlayOneShot(collectSoundClip);
                }
            }

            // 3. Daftarkan bahan ke EncyclopediaManager
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.DiscoverItem(item);
            }

            // 4. Munculkan pop-up info bahan edukatif
            if (infoPopup != null)
            {
                infoPopup.DisplayItem(item);
            }
        }
    }
}
