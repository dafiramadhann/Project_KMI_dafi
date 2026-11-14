using UnityEngine;
using UnityEngine.EventSystems;

namespace ARKlinikNusantara.AR
{
    /// <summary>
    /// Memungkinkan pemain memindahkan (drag/geser) dan memutar (rotate) kasur pasien
    /// di atas meja/lantai AR menggunakan mouse, touchpad laptop, atau sentuhan jari ponsel.
    /// Dilengkapi proteksi agar tidak bertabrakan dengan klik hotspot medis.
    /// </summary>
    public class ARBedManipulator : MonoBehaviour
    {
        [Header("Pengaturan Gerak & Rotasi")]
        [SerializeField] private float moveSmoothSpeed = 15f;
        [SerializeField] private float rotateSensitivity = 120f;
        [Tooltip("Terkunci secara default agar kasur TIDAK bergeser saat pemain merawat luka/pasien")]
        [SerializeField] private bool allowDragging = false;
        [SerializeField] private bool allowRotation = true;

        private Camera arCamera;
        private bool isDragging = false;
        private Vector3 dragOffset;
        private float planeY;
        private Vector3 targetPosition;
        private Vector2 previousMousePos;

        public bool IsDragging => isDragging;

        private void Awake()
        {
            // Pastikan kasur terkunci kokoh di tempatnya agar klik/sentuhan pemain untuk merawat luka TIDAK PERNAH menggeser kasur!
            // Pemindahan kasur hanya dilakukan melalui tombol resmi "Pindah Kasur".
            allowDragging = false;
        }

        private void Start()
        {
            arCamera = Camera.main;
            planeY = transform.position.y;
            targetPosition = transform.position;
        }

        private void Update()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (arCamera == null) return;

            HandleInput();

            // Smooth interpolation posisi saat digeser
            if (isDragging)
            {
                transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSmoothSpeed);
            }
        }

        private void HandleInput()
        {
            // 1. Klik Mouse Kiri / Sentuhan Jari pada Area Pasien / Hotspot Luka
            if (ARInputWrapper.TryGetTouchDown(out Vector2 touchPos))
            {
                // Abaikan jika kursor berada di atas tombol UI interaktif
                if (ARInputWrapper.IsPointerOverInteractiveUI(touchPos)) return;

                Ray ray = arCamera.ScreenPointToRay(touchPos);
                ARKlinikNusantara.Clinic.PatientBodyHotspot tappedHotspot = null;
                RaycastHit hitInfo = default;
                bool hitSomething = Physics.Raycast(ray, out hitInfo, 50f);

                if (hitSomething)
                {
                    tappedHotspot = hitInfo.collider.GetComponentInParent<ARKlinikNusantara.Clinic.PatientBodyHotspot>();
                }

                // Fallback jarak layar ramah jari anak (150px) ke hotspot aktif pada kasur ini
                if (tappedHotspot == null)
                {
                    var hotspots = GetComponentsInChildren<ARKlinikNusantara.Clinic.PatientBodyHotspot>(false);
                    float bestDist = 150f;
                    foreach (var hs in hotspots)
                    {
                        if (hs == null || !hs.gameObject.activeInHierarchy) continue;
                        Vector3 sp = arCamera.WorldToScreenPoint(hs.transform.position);
                        if (sp.z > 0f)
                        {
                            float d = Vector2.Distance(touchPos, new Vector2(sp.x, sp.y));
                            if (d < bestDist)
                            {
                                bestDist = d;
                                tappedHotspot = hs;
                            }
                        }
                    }
                }

                if (tappedHotspot != null)
                {
                    var ui = FindAnyObjectByType<ARKlinikNusantara.UI.TreatmentUIController>();
                    var tc = FindAnyObjectByType<ARKlinikNusantara.Clinic.PatientTreatmentController>();
                    if (ui != null && ui.ActiveSelectedItem != null && tc != null)
                    {
                        var selected = ui.ActiveSelectedItem;
                        tappedHotspot.SetHovered(false);
                        bool appliedSuccess = tc.ApplyItemTreatment(selected);
                        if (appliedSuccess)
                        {
                            ui.OnItemApplied(selected, tappedHotspot);
                        }
                    }
                    else
                    {
                        tappedHotspot.OnHotspotTapped();
                    }
                    return;
                }

                if (allowDragging && hitSomething && (hitInfo.transform.IsChildOf(transform) || hitInfo.transform == transform))
                {
                    isDragging = true;
                    planeY = transform.position.y;
                    dragOffset = transform.position - hitInfo.point;
                    dragOffset.y = 0f; // Ketinggian tetap terkunci di atas permukaan meja/lantai
                    previousMousePos = touchPos;
                }
            }

            // 2. Dragging Kasur Mengikuti Kursor Mouse / Touchpad
            if (Input.GetMouseButton(0) && isDragging)
            {
                // Jika menahan Shift sambil drag kasur -> lakukan rotasi kasur halus horizontal
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                {
                    float deltaX = Input.mousePosition.x - previousMousePos.x;
                    RotateBed(deltaX * 0.5f);
                    previousMousePos = Input.mousePosition;
                }
                else
                {
                    Ray ray = arCamera.ScreenPointToRay(Input.mousePosition);
                    Plane horizontalPlane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
                    if (horizontalPlane.Raycast(ray, out float enter))
                    {
                        Vector3 worldPoint = ray.GetPoint(enter);
                        targetPosition = worldPoint + dragOffset;
                        targetPosition.y = planeY;
                    }
                    previousMousePos = Input.mousePosition;
                }
            }

            // 3. Lepas Drag
            if (Input.GetMouseButtonUp(0) && isDragging)
            {
                isDragging = false;
            }

            // 4. Rotasi Kasur (Tombol UI, Tombol Keyboard Q / E / R, Panah Kiri/Kanan)
            // Catatan: Mouse ScrollWheel HANYA untuk Zoom Kamera, tidak lagi memutar kasur!
            if (allowRotation)
            {
                // Pintasan keyboard PC yang intuitif (Q/E dan Tombol Panah)
                if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow))
                {
                    RotateBed(-rotateSensitivity * Time.deltaTime);
                }
                if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.R))
                {
                    RotateBed(rotateSensitivity * Time.deltaTime);
                }
            }
        }

        /// <summary>
        /// Memutar kasur pasien pada sumbu Y (Yaw) secara halus.
        /// </summary>
        public void RotateBed(float angleDegrees)
        {
            transform.Rotate(Vector3.up, angleDegrees, Space.World);
        }

        /// <summary>
        /// Memutar kasur sebesar sudut bertahap (misal 45 derajat) melalui tombol UI.
        /// </summary>
        public void RotateBedStep(float angleStep = 45f)
        {
            transform.Rotate(Vector3.up, angleStep, Space.World);
        }

        /// <summary>
        /// Mereset orientasi kasur agar menghadap tepat ke arah kamera.
        /// </summary>
        public void ResetOrientationTowardsCamera()
        {
            if (arCamera != null)
            {
                Vector3 toCam = arCamera.transform.position - transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(toCam);
                }
            }
        }
    }
}
