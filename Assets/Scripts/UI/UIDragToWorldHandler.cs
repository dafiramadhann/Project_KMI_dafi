using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Clinic;

    /// <summary>
    /// Menangani interaksi Drag-and-Drop alami item medis dari kotak alat UI
    /// langsung ke tubuh pasien 3D di dunia AR.
    /// Dilengkapi:
    /// 1. Ghost preview yang melayang mengikuti jari dengan rotasi dinamis & bayangan.
    /// 2. Deteksi hotspot luka cerdas berbasis toleransi screen-space & 3D raycast.
    /// 3. Efek magnetik hover saat jari mendekati luka pasien.
    /// 4. Dukungan ganda: Drag & Drop langsung, atau Ketuk-Lalu-Sentuh-Luka untuk kemudahan aksesibilitas anak.
    /// </summary>
    public class UIDragToWorldHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Header("Referensi Data")]
        [SerializeField] private ItemData itemData;

        [Header("Komponen Visual Lokal")]
        [SerializeField] private Image itemIconImage;

        private Canvas rootCanvas;
        private RectTransform localRectTransform;
        private GameObject ghostDragObject;
        private RectTransform ghostRectTransform;
        private Vector3 originalLocalScale;
        private bool isDragging = false;
        private ScrollRect parentScrollRect;
        private bool isForwardingScroll = false;

        private PatientTreatmentController treatmentController;
        private TreatmentUIController uiController;
        private Camera arCamera;

        public ItemData ItemData => itemData;

        public void Initialize(ItemData data, Canvas canvas, PatientTreatmentController controller)
        {
            itemData = data;
            rootCanvas = canvas;
            treatmentController = controller;

            if (itemIconImage != null && itemData != null && itemData.Icon != null)
            {
                itemIconImage.sprite = itemData.Icon;
            }
        }

        private void Awake()
        {
            localRectTransform = GetComponent<RectTransform>();
            originalLocalScale = localRectTransform.localScale;
            if (rootCanvas == null)
            {
                rootCanvas = GetComponentInParent<Canvas>();
            }
            parentScrollRect = GetComponentInParent<ScrollRect>();
        }

        private void Start()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            if (uiController == null) uiController = FindAnyObjectByType<TreatmentUIController>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            localRectTransform.localScale = originalLocalScale * 0.96f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isDragging)
            {
                localRectTransform.localScale = originalLocalScale;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (isDragging) return;

            // Mode Klik: Pilih bahan & beri instruksi ramah ke anak untuk menempelkan ke luka
            if (uiController != null && itemData != null)
            {
                uiController.OnItemCardSelected(itemData);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (itemData == null || rootCanvas == null) return;

            if (parentScrollRect == null) parentScrollRect = GetComponentInParent<ScrollRect>();
            // Geser ke bawah pada kartu diteruskan ke ScrollRect agar anak mudah scroll daftar obat ke atas
            if (parentScrollRect != null && eventData.delta.y < -1.5f && Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x))
            {
                isForwardingScroll = true;
                isDragging = false;
                localRectTransform.localScale = originalLocalScale;
                parentScrollRect.OnBeginDrag(eventData);
                return;
            }

            isForwardingScroll = false;
            isDragging = true;
            localRectTransform.localScale = originalLocalScale * 1.05f;

            // Beri tahu UI Controller bahwa pemain sedang menyeret bahan ini
            if (uiController != null)
            {
                uiController.OnItemDragStarted(itemData);
            }

            CreateGhostDragVisual(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isForwardingScroll)
            {
                parentScrollRect?.OnDrag(eventData);
                return;
            }
            if (ghostRectTransform == null || rootCanvas == null) return;

            // Posisikan ghost icon mengikuti ujung jari / kursor mouse
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.transform as RectTransform,
                eventData.position,
                rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : arCamera,
                out Vector2 localPoint))
            {
                ghostRectTransform.localPosition = localPoint;
            }

            // Periksa apakah jari sedang mendekati luka di tubuh pasien (Hover Aura)
            CheckHotspotHover(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (isForwardingScroll)
            {
                parentScrollRect?.OnEndDrag(eventData);
                isForwardingScroll = false;
                localRectTransform.localScale = originalLocalScale;
                return;
            }
            isDragging = false;
            localRectTransform.localScale = originalLocalScale;

            if (ghostDragObject != null)
            {
                Destroy(ghostDragObject);
            }

            ClearAllHotspotHovers();

            if (itemData == null) return;

            // Cari hotspot target terdekat di tubuh pasien
            PatientBodyHotspot targetHotspot = FindNearestHotspot(eventData.position);
            if (targetHotspot != null)
            {
                HandleItemDroppedOnHotspot(targetHotspot);
            }
            else
            {
                if (uiController != null)
                {
                    uiController.OnItemDragCancelled();
                }
            }
        }

        private void CreateGhostDragVisual(Vector2 screenPos)
        {
            ghostDragObject = new GameObject("GhostDragItem", typeof(RectTransform), typeof(CanvasRenderer));
            ghostDragObject.transform.SetParent(rootCanvas.transform, false);

            ghostRectTransform = ghostDragObject.GetComponent<RectTransform>();
            ghostRectTransform.sizeDelta = new Vector2(115f, 115f);
            ghostRectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f); // Kemiringan pegangan tangan alami

            var theme = UIThemeData.LoadDefault();

            // 1. Bayangan lembut di bawah ikon
            GameObject shadowObj = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            shadowObj.transform.SetParent(ghostDragObject.transform, false);
            var shadowRt = shadowObj.GetComponent<RectTransform>();
            shadowRt.anchoredPosition = new Vector2(4f, -8f);
            shadowRt.sizeDelta = new Vector2(105f, 105f);
            var shadowImg = shadowObj.GetComponent<Image>();
            Color shadowCol = theme != null ? theme.primaryText : new Color(0.176f, 0.227f, 0.353f, 1f);
            shadowCol.a = 0.22f;
            shadowImg.color = shadowCol;
            shadowImg.raycastTarget = false;
            Sprite shadowSp = (theme != null && theme.pillFlatSprite != null) ? theme.pillFlatSprite : Resources.Load<Sprite>("UI/ui_pill_flat");
            if (shadowSp != null) { shadowImg.sprite = shadowSp; shadowImg.type = Image.Type.Sliced; }

            // 2. Ikon bahan yang sedang dipegang
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(ghostDragObject.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.raycastTarget = false;

            Sprite spr = itemData.Icon != null ? itemData.Icon : Resources.Load<Sprite>($"Icons/icon_{itemData.Id}");
            if (spr != null)
            {
                iconImg.sprite = spr;
                iconImg.preserveAspect = true;
            }
            else
            {
                iconImg.color = theme != null ? theme.primaryTeal : new Color(0.169f, 0.722f, 0.647f, 1f);
            }

            // Posisikan tepat di layar
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.transform as RectTransform,
                screenPos,
                rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : arCamera,
                out Vector2 localPoint))
            {
                ghostRectTransform.localPosition = localPoint;
            }
        }

        private void CheckHotspotHover(Vector2 screenPos)
        {
            var target = FindNearestHotspot(screenPos);
            var allHotspots = Object.FindObjectsByType<PatientBodyHotspot>(FindObjectsInactive.Exclude);
            foreach (var hs in allHotspots)
            {
                if (hs != null)
                {
                    hs.SetHovered(hs == target);
                }
            }
        }

        private void ClearAllHotspotHovers()
        {
            var allHotspots = Object.FindObjectsByType<PatientBodyHotspot>(FindObjectsInactive.Exclude);
            foreach (var hs in allHotspots)
            {
                if (hs != null) hs.SetHovered(false);
            }
        }

        public PatientBodyHotspot FindNearestHotspot(Vector2 screenPos)
        {
            Camera cam = arCamera != null ? arCamera : Camera.main;
            if (cam == null) return null;

            var activeHotspots = Object.FindObjectsByType<PatientBodyHotspot>(FindObjectsInactive.Exclude);
            if (activeHotspots == null || activeHotspots.Length == 0) return null;

            // 1. Raycast direct ke 3D
            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit[] hits = Physics.RaycastAll(ray, 40f);

            for (int i = 0; i < hits.Length; i++)
            {
                var hs = hits[i].collider.GetComponentInParent<PatientBodyHotspot>();
                if (hs != null && hs.gameObject.activeInHierarchy) return hs;
            }

            // 2. Toleransi Jarak Screen-Space (Sangat nyaman untuk jari siswa pada layar sentuh HP)
            PatientBodyHotspot bestCandidate = null;
            float minScreenDistance = 180f; // Radius sentuhan jari 180px di layar ponsel

            foreach (var hs in activeHotspots)
            {
                if (!hs.gameObject.activeInHierarchy) continue;

                Vector3 screenPoint = cam.WorldToScreenPoint(hs.transform.position);
                if (screenPoint.z > 0f) // Hanya di depan pandangan kamera
                {
                    float dist = Vector2.Distance(screenPos, new Vector2(screenPoint.x, screenPoint.y));
                    if (dist < minScreenDistance)
                    {
                        minScreenDistance = dist;
                        bestCandidate = hs;
                    }
                }
            }

            // 3. Fallback Proksimitas Dunia 3D jika raycast mengenai tubuh pasien
            if (bestCandidate == null)
            {
                for (int i = 0; i < hits.Length; i++)
                {
                    var hitT = hits[i].transform;
                    if (hitT.name.Contains("Patient") || hitT.name.Contains("Arm") || hitT.name.Contains("Torso") || hitT.name.Contains("Head") || hitT.name.Contains("Foot"))
                    {
                        float minWorldDist = 0.55f;
                        foreach (var hs in activeHotspots)
                        {
                            if (!hs.gameObject.activeInHierarchy) continue;
                            float wDist = Vector3.Distance(hits[i].point, hs.transform.position);
                            if (wDist < minWorldDist)
                            {
                                minWorldDist = wDist;
                                bestCandidate = hs;
                            }
                        }
                        if (bestCandidate != null) break;
                    }
                }
            }

            return bestCandidate;
        }

        private void HandleItemDroppedOnHotspot(PatientBodyHotspot hotspot)
        {
            if (treatmentController == null)
            {
                treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            }

            bool appliedSuccess = treatmentController != null && treatmentController.ApplyItemTreatment(itemData);

            if (uiController != null && appliedSuccess)
            {
                uiController.OnItemApplied(itemData, hotspot);
            }
        }
    }
}
