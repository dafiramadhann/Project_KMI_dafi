using System.Collections.Generic;
using UnityEngine;

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Data;

    /// <summary>
    /// Bertanggung jawab men-spawn item virtual secara acak di sekitar posisi pemain di dunia nyata (AR),
    /// tanpa memerlukan deteksi bidang datar (plane detection) kaku.
    /// </summary>
    public class ARWorldItemSpawner : MonoBehaviour
    {
        [Header("Referensi Kamera AR")]
        [Tooltip("Transform kamera AR utama (jika kosong, otomatis menggunakan Camera.main)")]
        [SerializeField] private Transform arCameraTransform;

        [Header("Koleksi Bahan yang Dapat Muncul")]
        [Tooltip("Daftar ItemData yang dapat di-spawn di mode pencarian bahan ini")]
        [SerializeField] private List<ItemData> spawnableItems = new List<ItemData>();

        [Tooltip("Prefab fallback visual jika ItemData tidak memiliki prefabModel")]
        [SerializeField] private GameObject fallbackItemPrefab;

        [Header("Konfigurasi Parameter Spawning")]
        [Tooltip("Jumlah item minimum yang dimunculkan")]
        [SerializeField] private int minSpawnCount = 3;

        [Tooltip("Jumlah item maksimum yang dimunculkan")]
        [SerializeField] private int maxSpawnCount = 5;

        [Tooltip("Jarak spawn minimum dari pemain (meter)")]
        [SerializeField] private float minRadius = 1.5f;

        [Tooltip("Jarak spawn maksimum dari pemain (meter)")]
        [SerializeField] private float maxRadius = 3.0f;

        [Tooltip("Offset ketinggian minimum relatif terhadap kamera (lantai / bawah)")]
        [SerializeField] private float minHeightOffset = -0.8f;

        [Tooltip("Offset ketinggian maksimum relatif terhadap kamera (setinggi dada/mata)")]
        [SerializeField] private float maxHeightOffset = 0.2f;

        [Header("Auto-Spawn saat Mulai")]
        [SerializeField] private bool autoSpawnOnStart = false;

        private readonly List<GameObject> activeSpawnedObjects = new List<GameObject>();

        private void Awake()
        {
            if (spawnableItems == null || spawnableItems.Count == 0)
            {
                var loaded = Resources.LoadAll<ItemData>("GameData/Items");
                if (loaded != null && loaded.Length > 0)
                {
                    spawnableItems = new List<ItemData>(loaded);
                }
            }
        }

        private void Start()
        {
            if (arCameraTransform == null && Camera.main != null)
            {
                arCameraTransform = Camera.main.transform;
            }

            // Muat otomatis dari Resources jika list masih kosong
            if (spawnableItems == null || spawnableItems.Count == 0)
            {
                var loaded = Resources.LoadAll<ItemData>("GameData/Items");
                if (loaded != null && loaded.Length > 0)
                {
                    spawnableItems = new List<ItemData>(loaded);
                }
            }

            if (autoSpawnOnStart)
            {
                // Hanya spawn jika memang sedang berada di ExplorationMode
                if (ARKlinikNusantara.Managers.GameFlowManager.Instance == null || 
                    ARKlinikNusantara.Managers.GameFlowManager.Instance.CurrentState == ARKlinikNusantara.Managers.GameFlowState.ExplorationMode)
                {
                    SpawnItemsInWorld();
                }
            }
        }

        /// <summary>
        /// Men-spawn seluruh bahan unik dari data di sekeliling posisi pemain saat ini,
        /// memprioritaskan bahan yang belum ditemukan di arah pandangan depan kamera.
        /// </summary>
        public void SpawnItemsInWorld()
        {
            if (arCameraTransform == null)
            {
                if (Camera.main != null) arCameraTransform = Camera.main.transform;
                else
                {
                    Debug.LogWarning("[ARWorldItemSpawner] Kamera AR tidak ditemukan!");
                    return;
                }
            }

            if (spawnableItems == null || spawnableItems.Count == 0)
            {
                var loaded = Resources.LoadAll<ItemData>("GameData/Items");
                if (loaded != null && loaded.Length > 0)
                {
                    spawnableItems = new List<ItemData>(loaded);
                }
                else
                {
                    Debug.LogWarning("[ARWorldItemSpawner] Tidak ada ItemData dalam list spawnableItems.");
                    return;
                }
            }

            ClearSpawnedItems();

            // Susun daftar unik: bahan yang belum ditemukan ditaruh di urutan awal (depan kamera)
            List<ItemData> orderedItems = new List<ItemData>();
            List<ItemData> discoveredPool = new List<ItemData>();
            var invManager = ARKlinikNusantara.Managers.InventoryEncyclopediaManager.Instance;

            for (int i = 0; i < spawnableItems.Count; i++)
            {
                var candidate = spawnableItems[i];
                if (candidate == null) continue;
                bool alreadyFound = invManager != null && invManager.IsItemDiscovered(candidate.Id);
                if (!alreadyFound)
                    orderedItems.Add(candidate);
                else
                    discoveredPool.Add(candidate);
            }
            orderedItems.AddRange(discoveredPool);

            int totalToSpawn = orderedItems.Count > 0
                ? orderedItems.Count
                : Mathf.Max(minSpawnCount, Mathf.Min(maxSpawnCount, orderedItems.Count));
            Vector3 centerPos = arCameraTransform.position;
            float baseYaw = arCameraTransform.eulerAngles.y;
            float angleStep = 360f / Mathf.Max(1, totalToSpawn);

            for (int i = 0; i < totalToSpawn; i++)
            {
                ItemData chosenItem = orderedItems[i];
                if (chosenItem == null) continue;

                // Sebar melingkar 360 derajat secara merata; indeks 0 & 1 berada di depan pandangan pemain
                float offsetAngle = (i == 0) ? -18f : (i == 1) ? 18f : (i * angleStep);
                float worldAngleDeg = baseYaw + offsetAngle + Random.Range(-7f, 7f);
                float angleRad = worldAngleDeg * Mathf.Deg2Rad;

                float distance = (i < 2) ? Random.Range(1.45f, 1.85f) : Random.Range(minRadius, maxRadius);
                float height = Random.Range(minHeightOffset, maxHeightOffset);

                Vector3 spawnPos = new Vector3(
                    centerPos.x + Mathf.Sin(angleRad) * distance,
                    centerPos.y + height,
                    centerPos.z + Mathf.Cos(angleRad) * distance
                );

                GameObject prefabToInstantiate = chosenItem.PrefabModel != null ? chosenItem.PrefabModel : fallbackItemPrefab;

                GameObject itemObj;
                if (prefabToInstantiate != null)
                {
                    itemObj = Instantiate(prefabToInstantiate, spawnPos, Quaternion.identity);
                }
                else
                {
                    // Fallback procedural visual (Sphere sederhana jika prefab kosong)
                    itemObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    itemObj.transform.position = spawnPos;
                    itemObj.transform.localScale = Vector3.one * 0.25f;
                }

                itemObj.name = $"ARItem_{chosenItem.ItemName}";

                // Pasang / konfigurasikan komponen ARInteractableItem
                var interactable = itemObj.GetComponent<ARInteractableItem>();
                if (interactable == null)
                {
                    interactable = itemObj.AddComponent<ARInteractableItem>();
                }
                interactable.Initialize(chosenItem);

                activeSpawnedObjects.Add(itemObj);
            }

            Debug.Log($"[ARWorldItemSpawner] Berhasil men-spawn {activeSpawnedObjects.Count} bahan unik di ruang AR.");
        }

        public void ClearSpawnedItems()
        {
            foreach (var obj in activeSpawnedObjects)
            {
                if (obj != null)
                {
                    Destroy(obj);
                }
            }
            activeSpawnedObjects.Clear();

            // Pembersihan menyeluruh untuk semua objek bahan AR di scene
            var allRemaining = FindObjectsByType<ARInteractableItem>(FindObjectsInactive.Include);
            foreach (var itm in allRemaining)
            {
                if (itm != null)
                {
                    Destroy(itm.gameObject);
                }
            }
        }
    }
}
