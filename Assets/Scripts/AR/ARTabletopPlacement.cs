using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.EventSystems;
using TMPro;

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Mengelola deteksi bidang horizontal (meja/lantai) dan penempatan kasur pasien AR.
    /// Bekerja optimal di Android AR Foundation maupun Unity Editor XR Simulation Play Mode.
    /// </summary>
    public class ARTabletopPlacement : MonoBehaviour
    {
        [Header("Referensi AR Foundation")]
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;
        [SerializeField] private Camera arCamera;

        [Header("Visual Indikator / Reticle")]
        [Tooltip("Prefab/Objek penunjuk target penempatan di permukaan meja")]
        [SerializeField] private GameObject placementReticle;

        [Header("Banner Panduan Penempatan")]
        [Tooltip("Banner teks panduan 'Ketuk meja/lantai untuk menempatkan kasur pasien'")]
        [SerializeField] private GameObject placementInstructionBanner;

        [Header("Prefab Fallback Tempat Tidur / Meja Periksa")]
        [Tooltip("Parent/Kasur pasien periksa jika prefab spesifik kasus belum ada")]
        [SerializeField] private GameObject defaultClinicBedPrefab;

        [Header("Daftar Skenario Pasien (Luka Gores, Demam, Keseleo)")]
        [SerializeField] private List<PatientCaseData> availableCases = new List<PatientCaseData>();

        [Header("Referensi Controller Klinis")]
        [SerializeField] private PatientTreatmentController treatmentController;

        private Pose placementPose;
        private bool placementPoseIsValid = false;
        private bool isPlaced = false;
        private GameObject spawnedPatientInstance;
        private TextMeshProUGUI bannerTextMesh;

        private static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

        public bool IsPlaced => isPlaced;
        public GameObject SpawnedPatientInstance => spawnedPatientInstance;
        public GameObject PlacementInstructionBanner { get => placementInstructionBanner; set => placementInstructionBanner = value; }

        private void Awake()
        {
            AutoWireReferences();
        }

        private void OnEnable()
        {
            AutoWireReferences();
            if (planeManager != null && !isPlaced)
            {
                planeManager.enabled = true;
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            }
        }

        private void Start()
        {
            AutoWireReferences();
        }

        public void AutoWireReferences()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (raycastManager == null) raycastManager = FindAnyObjectByType<ARRaycastManager>();
            if (planeManager == null) planeManager = FindAnyObjectByType<ARPlaneManager>();
            if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();

            // Pastikan deteksi bidang horizontal siap memindai meja
            if (planeManager != null)
            {
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
                if (!isPlaced) planeManager.enabled = true;
            }

            // Auto-load Prefab Tempat Tidur Pasien jika kosong
            if (defaultClinicBedPrefab == null)
            {
                defaultClinicBedPrefab = Resources.Load<GameObject>("Prefabs/Prefab_PatientBed");
            }

            // Auto-load & spawn Reticle jika belum ada
            if (placementReticle == null)
            {
                var reticlePrefab = Resources.Load<GameObject>("Prefabs/Prefab_ARReticle");
                if (reticlePrefab != null)
                {
                    placementReticle = Instantiate(reticlePrefab, Vector3.zero, Quaternion.identity);
                    placementReticle.name = "[AR_Placement_Reticle]";
                    placementReticle.SetActive(false);
                }
            }

            // Auto-wire Banner Panduan jika belum terpasang
            if (placementInstructionBanner == null)
            {
                var canvas = GameObject.Find("App_Canvas");
                if (canvas != null)
                {
                    var banner = canvas.transform.Find("Panel_ModePasien/SafeContent/PlacementInstructionBanner") ??
                                 canvas.transform.Find("Panel_ModePasien/PlacementInstructionBanner");
                    if (banner != null) placementInstructionBanner = banner.gameObject;
                }
            }
            if (availableCases == null || availableCases.Count == 0)
            {
                var loadedCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
                if (loadedCases != null && loadedCases.Length > 0)
                {
                    availableCases = new List<PatientCaseData>(loadedCases);
                }
            }
        }

        private void Update()
        {
            if (isPlaced)
            {
                if (placementReticle != null && placementReticle.activeSelf)
                {
                    placementReticle.SetActive(false);
                }
                if (placementInstructionBanner != null && placementInstructionBanner.activeSelf)
                {
                    placementInstructionBanner.SetActive(false);
                }
                return;
            }

            // Pastikan HANYA aktif saat mode klinik (ClinicMode). Di mode lain tidak boleh spawn kasur!
            if (ARKlinikNusantara.Managers.GameFlowManager.Instance != null &&
                ARKlinikNusantara.Managers.GameFlowManager.Instance.CurrentState != ARKlinikNusantara.Managers.GameFlowState.ClinicMode)
            {
                if (placementReticle != null && placementReticle.activeSelf)
                {
                    placementReticle.SetActive(false);
                }
                if (placementInstructionBanner != null && placementInstructionBanner.activeSelf)
                {
                    placementInstructionBanner.SetActive(false);
                }
                return;
            }

            // Tampilkan banner instruksi penempatan saat belum diletakkan
            if (placementInstructionBanner != null && !placementInstructionBanner.activeSelf)
            {
                placementInstructionBanner.SetActive(true);
            }

            UpdatePlacementPose();
            UpdatePlacementReticle();
            HandlePlacementInput();
        }

        private void UpdatePlacementPose()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (arCamera == null) return;

            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // 1. Prioritaskan ARRaycastManager jika ada plane AR yang terdeteksi di perangkat nyata
            if (raycastManager != null && raycastManager.Raycast(screenCenter, s_Hits,
                TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds | TrackableType.PlaneEstimated))
            {
                placementPoseIsValid = true;
                placementPose.position = s_Hits[0].pose.position;

                // Arahkan kasur menghadap pemain, namun tetap sejajar (flat) dengan bidang meja/lantai nyata
                Vector3 planeNormal = s_Hits[0].pose.up;
                Vector3 camFwd = arCamera.transform.forward;
                Vector3 forwardOnPlane = Vector3.ProjectOnPlane(camFwd, planeNormal).normalized;
                if (forwardOnPlane.sqrMagnitude > 0.001f)
                {
                    placementPose.rotation = Quaternion.LookRotation(forwardOnPlane, planeNormal);
                }
                else
                {
                    placementPose.rotation = s_Hits[0].pose.rotation;
                }
                return;
            }

            // 2. Fallback Editor XR Simulation / Mock Plane:
            // Raycast physics terhadap collider 3D (lantai simulasi, meja tiruan, dsb)
            Ray ray = arCamera.ScreenPointToRay(screenCenter);
            if (Physics.Raycast(ray, out RaycastHit hit, 30f))
            {
                placementPoseIsValid = true;
                placementPose.position = hit.point;
                var camFwd = arCamera.transform.forward;
                var camBearing = new Vector3(camFwd.x, 0, camFwd.z).normalized;
                placementPose.rotation = camBearing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(camBearing) : Quaternion.identity;
                return;
            }

            // 3. Fallback jika sedang di Unity Editor dan belum mendeteksi permukaan:
            // Posisikan reticle secara dinamis di depan kamera pada ketinggian meja horizontal (-0.45m)
            if (Application.isEditor)
            {
                placementPoseIsValid = true;
                Vector3 virtualPoint = arCamera.transform.position + arCamera.transform.forward * 1.6f;
                virtualPoint.y = -0.45f; // Ketinggian standar meja periksa
                placementPose.position = virtualPoint;

                var camFwd = arCamera.transform.forward;
                var camBearing = new Vector3(camFwd.x, 0, camFwd.z).normalized;
                placementPose.rotation = camBearing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(camBearing) : Quaternion.identity;
                return;
            }

            placementPoseIsValid = false;
        }

        private void UpdatePlacementReticle()
        {
            if (placementReticle != null)
            {
                if (placementPoseIsValid)
                {
                    if (!placementReticle.activeSelf) placementReticle.SetActive(true);
                    placementReticle.transform.SetPositionAndRotation(placementPose.position, placementPose.rotation);

                    // Animasi berdenyut halus pada reticle
                    float pulse = 1.0f + Mathf.Sin(Time.time * 4f) * 0.06f;
                    placementReticle.transform.localScale = Vector3.one * pulse;
                }
                else
                {
                    if (placementReticle.activeSelf) placementReticle.SetActive(false);
                }
            }

            UpdateBannerFeedback(placementPoseIsValid);
        }

        private void UpdateBannerFeedback(bool surfaceFound)
        {
            if (bannerTextMesh == null && placementInstructionBanner != null)
            {
                bannerTextMesh = placementInstructionBanner.GetComponentInChildren<TextMeshProUGUI>();
            }

            if (bannerTextMesh != null)
            {
                if (surfaceFound)
                {
                    bannerTextMesh.text = "<b><color=#55FF88>MEJA / LANTAI TERDETEKSI!</color></b>\nKetuk layar (atau tekan Space di PC) untuk meletakkan kasur pasien";
                }
                else
                {
                    bannerTextMesh.text = "<b><color=#FFDD66>MEMINDAI PERMUKAAN MEJA / LANTAI...</color></b>\nArahkan kamera ke meja datar yang terang & gerakkan HP perlahan";
                }
            }
        }

        private void HandlePlacementInput()
        {
            // Pintasan keyboard Space untuk pengujian instan di Editor
            if (Application.isEditor && Input.GetKeyDown(KeyCode.Space))
            {
                Vector3 pos = placementPoseIsValid ? placementPose.position : (arCamera != null ? arCamera.transform.position + arCamera.transform.forward * 1.5f + Vector3.down * 0.45f : new Vector3(0, -0.45f, 1.6f));
                Quaternion rot = placementPoseIsValid ? placementPose.rotation : Quaternion.identity;
                PlacePatientTable(pos, rot);
                return;
            }

            // Cek klik mouse atau sentuhan jari melalui ARInputWrapper (mengabaikan klik jika mengenai tombol interaktif)
            if (!ARInputWrapper.TryGetTouchDown(out Vector2 touchPos)) return;

            if (placementPoseIsValid)
            {
                PlacePatientTable(placementPose.position, placementPose.rotation);
                return;
            }

            // Fallback Editor jika pose belum valid
            if (Application.isEditor && arCamera != null)
            {
                if (ARInputWrapper.RaycastWorld(arCamera, touchPos, out RaycastHit hit, 30f))
                {
                    Vector3 spawnPos = hit.point;
                    Quaternion spawnRot = Quaternion.LookRotation(new Vector3(arCamera.transform.forward.x, 0, arCamera.transform.forward.z).normalized);
                    PlacePatientTable(spawnPos, spawnRot);
                    return;
                }

                Vector3 forwardPos = arCamera.transform.position + arCamera.transform.forward * 1.5f;
                forwardPos.y = -0.45f;
                PlacePatientTable(forwardPos, Quaternion.identity);
            }
        }

        public void PlacePatientTable(Vector3 position, Quaternion rotation)
        {
            isPlaced = true;

            // Sembunyikan reticle & banner panduan
            if (placementReticle != null)
            {
                placementReticle.SetActive(false);
            }
            if (placementInstructionBanner != null)
            {
                placementInstructionBanner.SetActive(false);
            }

            // Sembunyikan visual plane AR Foundation lainnya agar tampilan meja bersih
            if (planeManager != null)
            {
                planeManager.enabled = false;
                foreach (var plane in planeManager.trackables)
                {
                    plane.gameObject.SetActive(false);
                }
            }

            // Bersihkan objek kasur placeholder atau kasur lama agar TIDAK PERNAH ADA DUA KASUR!
            var sceneRoots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < sceneRoots.Length; i++)
            {
                var r = sceneRoots[i];
                if (r != null && (r.name.Contains("PatientBed_Placeholder") || r.name.Contains("PatientTable_Placeholder")))
                {
                    Destroy(r);
                }
            }

            if (spawnedPatientInstance != null)
            {
                Destroy(spawnedPatientInstance);
                spawnedPatientInstance = null;
            }

            // Tentukan kasus yang sedang aktif
            PatientCaseData selectedCase = null;
            if (treatmentController != null && treatmentController.CurrentCase != null)
            {
                selectedCase = treatmentController.CurrentCase;
            }
            else if (availableCases != null && availableCases.Count > 0)
            {
                selectedCase = availableCases[Random.Range(0, availableCases.Count)];
            }

            // Tentukan prefab pasien
            GameObject prefabToSpawn = null;
            if (selectedCase != null && selectedCase.PatientPrefab != null)
            {
                prefabToSpawn = selectedCase.PatientPrefab;
            }
            else if (defaultClinicBedPrefab != null)
            {
                prefabToSpawn = defaultClinicBedPrefab;
            }
            else
            {
                prefabToSpawn = Resources.Load<GameObject>("Prefabs/Prefab_PatientBed");
            }

            if (prefabToSpawn != null)
            {
                spawnedPatientInstance = Instantiate(prefabToSpawn, position, rotation);
                spawnedPatientInstance.name = "Instance_PatientBed";
            }
            else
            {
                // Fallback sederhana jika prefab belum siap
                spawnedPatientInstance = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spawnedPatientInstance.name = "PatientTable_Fallback";
                spawnedPatientInstance.transform.position = position;
                spawnedPatientInstance.transform.rotation = rotation;
                spawnedPatientInstance.transform.localScale = new Vector3(0.6f, 0.3f, 1.0f);
            }

            // Pasang otomatis AR Shadow Plane Spawner agar kasur & pasien memiliki bayangan alami di atas meja nyata
            if (spawnedPatientInstance != null && spawnedPatientInstance.GetComponent<ARKlinikNusantara.Visuals.ARShadowPlaneSpawner>() == null)
            {
                spawnedPatientInstance.AddComponent<ARKlinikNusantara.Visuals.ARShadowPlaneSpawner>();
            }

            // Pasang otomatis ARBedManipulator agar kasur dapat digeser & diputar menggunakan mouse/touchpad
            if (spawnedPatientInstance != null && spawnedPatientInstance.GetComponent<ARBedManipulator>() == null)
            {
                spawnedPatientInstance.AddComponent<ARBedManipulator>();
            }

            // Inisialisasi alur penanganan pasien dengan kasur tunggal
            if (treatmentController != null && selectedCase != null)
            {
                treatmentController.StartTreatmentSession(selectedCase, spawnedPatientInstance);
            }

            // Sembunyikan bubble panduan awal maskot agar layar lega saat kasur muncul
            var mascotUI = FindAnyObjectByType<ARKlinikNusantara.Mascot.MascotUIController>();
            if (mascotUI != null)
            {
                mascotUI.HideAll();
            }

            // Mainkan efek audio peletakan jika AudioManager tersedia
            if (ARKlinikNusantara.Managers.AudioManager.Instance != null)
            {
                ARKlinikNusantara.Managers.AudioManager.Instance.PlayButtonClickSFX();
            }

            Debug.Log($"[ARTabletopPlacement] Kasur pasien berhasil ditempatkan di {position}. Kasus: {(selectedCase != null ? selectedCase.CaseTitle : "Umum")}");
        }

        /// <summary>
        /// Reset penempatan jika pemain kembali ke menu atau memilih kasus baru.
        /// </summary>
        public void ResetPlacement()
        {
            isPlaced = false;

            if (spawnedPatientInstance != null)
            {
                Destroy(spawnedPatientInstance);
                spawnedPatientInstance = null;
            }

            if (planeManager != null)
            {
                planeManager.enabled = true;
                planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
                foreach (var plane in planeManager.trackables)
                {
                    plane.gameObject.SetActive(true);
                }
            }

            if (placementInstructionBanner != null)
            {
                placementInstructionBanner.SetActive(true);
                UpdateBannerFeedback(false);
            }

            if (treatmentController != null && treatmentController.UIController != null)
            {
                treatmentController.UIController.SetPlacementMode(true);
            }
        }

        public void SetPatientBedActive(bool active)
        {
            if (spawnedPatientInstance != null)
            {
                spawnedPatientInstance.SetActive(active);
            }
        }
    }
}
