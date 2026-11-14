using System.Collections.Generic;
using UnityEngine;

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Data;

    /// <summary>
    /// Melacak objek bahan virtual (ItemData) terdekat di ruang 3D AR di sekitar pemain.
    /// Menghitung jarak dan arah relatif dari kamera AR ke objek bahan terdekat.
    /// </summary>
    public class ARItemTracker : MonoBehaviour
    {
        [Header("Referensi Kamera AR")]
        [SerializeField] private Camera arCamera;

        [Header("Filter Pencarian")]
        [Tooltip("Interval pembaruan pelacakan objek terdekat (dalam detik)")]
        [SerializeField] private float searchInterval = 0.2f;

        private ARInteractableItem nearestItem;
        private float distanceToNearest = float.MaxValue;
        private float searchTimer = 0f;

        public ARInteractableItem NearestItem => nearestItem;
        public float DistanceToNearest => distanceToNearest;
        public bool HasActiveTarget => nearestItem != null && nearestItem.gameObject != null;

        private void Start()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
            }
            FindNearestTarget();
        }

        private void Update()
        {
            searchTimer += Time.deltaTime;
            if (searchTimer >= searchInterval)
            {
                searchTimer = 0f;
                FindNearestTarget();
            }
        }

        /// <summary>
        /// Mencari ARInteractableItem terdekat yang aktif di dunia 3D.
        /// </summary>
        public void FindNearestTarget()
        {
            if (arCamera == null)
            {
                arCamera = Camera.main;
                if (arCamera == null) return;
            }

            Vector3 cameraPos = arCamera.transform.position;
            ARInteractableItem[] allItems = FindObjectsByType<ARInteractableItem>(FindObjectsInactive.Exclude);

            ARInteractableItem closest = null;
            float minDistance = float.MaxValue;

            for (int i = 0; i < allItems.Length; i++)
            {
                var item = allItems[i];
                if (item == null || !item.gameObject.activeInHierarchy) continue;

                float dist = Vector3.Distance(cameraPos, item.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    closest = item;
                }
            }

            nearestItem = closest;
            distanceToNearest = minDistance;
        }

        /// <summary>
        /// Mengambil posisi dunia target terdekat.
        /// </summary>
        public Vector3 GetTargetWorldPosition()
        {
            return nearestItem != null ? nearestItem.transform.position : Vector3.zero;
        }

        /// <summary>
        /// Mengambil nama item terdekat.
        /// </summary>
        public string GetTargetItemName()
        {
            return (nearestItem != null && nearestItem.ItemData != null) ? nearestItem.ItemData.ItemName : "";
        }
    }
}
