using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ARKlinikNusantara.AR
{
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Managers;

    /// <summary>
    /// Helper simulasi lengkap untuk pengujian alur AR langsung di dalam Unity Editor Play Mode tanpa physical device:
    /// 1. Mock Environment: Men-spawn meja virtual (Mock Table) berkolider di posisi meja periksa.
    /// 2. Virtual Camera Walk & Orbit Controller:
    ///    - Mouse / Touchpad Drag (Klik Kiri di ruang kosong atau Klik Kanan) untuk memutar sudut pandang kamera (Look Around).
    ///    - WASD / Tombol Panah untuk bergerak maju/mundur/ke samping.
    ///    - Touchpad 2-finger scroll / Mouse Wheel untuk Zoom in & out.
    ///    - Q / E untuk mengatur elevasi kamera naik / turun.
    /// 3. Debug Overlay (opsional, default nonaktif, tekan F1 untuk toggle).
    /// Otomatis dinonaktifkan saat dibuild ke Android.
    /// </summary>
    public class ARSimulationHelper : MonoBehaviour
    {
#if !UNITY_EDITOR
        private void Awake()
        {
            Destroy(this);
        }
#else
        [Header("Konfigurasi Mock Table")]
        [SerializeField] private Vector3 tablePosition = new Vector3(0f, -0.45f, 1.8f);
        [SerializeField] private Vector3 tableScale = new Vector3(2.2f, 0.08f, 1.4f);
        [SerializeField] private Color tableColor = new Color(0.18f, 0.28f, 0.42f, 0.6f);

        [Header("Kontrol Gerak Kamera Virtual (Mouse / Touchpad & Keyboard)")]
        [SerializeField] private float moveSpeed = 2.5f;
        [SerializeField] private float lookSensitivity = 2.5f;
        [SerializeField] private float keyboardRotateSpeed = 75f;
        [SerializeField] private float zoomSpeed = 4.0f;

        [Header("Debug Overlay")]
        [Tooltip("Tampilkan jendela bantuan editor. Tekan F1 untuk toggle.")]
        [SerializeField] private bool showDebugOverlay = false;

        [Header("Referensi Scene Controllers")]
        [SerializeField] private ARWorldItemSpawner itemSpawner;
        [SerializeField] private ARTabletopPlacement tabletopPlacement;
        [SerializeField] private PatientTreatmentController treatmentController;

        public static ARSimulationHelper Instance { get; private set; }

        private GameObject mockTableObject;
        private GameObject mockClinicRoom;
        private GameObject mockGardenGround;
        private Camera targetCamera;
        private float targetYaw = 0f;
        private float targetPitch = 12f;
        private float currentYaw = 0f;
        private float currentPitch = 12f;
        private Vector2 lastMousePos;
        private bool isMouseLooking = false;

        private void Awake()
        {
            if (!Application.isEditor)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            targetCamera = Camera.main;
            if (targetCamera != null)
            {
                Vector3 euler = targetCamera.transform.eulerAngles;
                targetYaw = currentYaw = euler.y;
                float p = euler.x > 180f ? euler.x - 360f : euler.x;
                targetPitch = currentPitch = Mathf.Clamp(p, -85f, 85f);
            }
        }

        private void Start()
        {
            if (!Application.isEditor) return;

            FindControllers();
            CreateMockEnvironment();

            // Nonaktifkan TrackedPoseDriver di Editor agar tidak menimpa gerak mouse/touchpad
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                var tpd = targetCamera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
                if (tpd != null)
                {
                    tpd.enabled = false;
                }

                // Berikan posisi pandang awal yang nyaman menghadap ke arah meja
                targetCamera.transform.position = new Vector3(0f, 0.25f, 0.35f);
                targetCamera.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
                targetYaw = currentYaw = 0f;
                targetPitch = currentPitch = 14f;
            }
        }

        private void Update()
        {
            if (!Application.isEditor) return;

            // Tekan F1 untuk toggle jendela debug editor jika dibutuhkan
            if (Input.GetKeyDown(KeyCode.F1))
            {
                showDebugOverlay = !showDebugOverlay;
            }

            // Tombol H untuk reset posisi kamera ke depan meja
            if (Input.GetKeyDown(KeyCode.H))
            {
                ResetCameraView();
            }

            // Atur visibilitas Mock Environment berdasarkan state alur game aktif
            bool isInClinic = GameFlowManager.Instance != null &&
                              GameFlowManager.Instance.CurrentState == GameFlowState.ClinicMode;
            bool isInExplore = GameFlowManager.Instance != null &&
                               GameFlowManager.Instance.CurrentState == GameFlowState.ExplorationMode;

            if (mockClinicRoom != null && mockClinicRoom.activeSelf != isInClinic)
            {
                mockClinicRoom.SetActive(isInClinic);
            }

            if (mockGardenGround != null && mockGardenGround.activeSelf != isInExplore)
            {
                mockGardenGround.SetActive(isInExplore);
            }

            // Berikan warna latar belakang kamera yang bersih dan menyenangkan di mode simulasi
            if (targetCamera != null)
            {
                if (isInClinic)
                {
                    targetCamera.clearFlags = CameraClearFlags.SolidColor;
                    targetCamera.backgroundColor = new Color(0.86f, 0.91f, 0.95f, 1f); // Soft clinic pastel blue
                }
                else if (isInExplore)
                {
                    targetCamera.clearFlags = CameraClearFlags.SolidColor;
                    targetCamera.backgroundColor = new Color(0.60f, 0.82f, 0.98f, 1f); // Sunny outdoor sky
                }
            }

            HandleVirtualCameraMovement();
        }

        private void FindControllers()
        {
            if (itemSpawner == null) itemSpawner = FindAnyObjectByType<ARWorldItemSpawner>();
            if (tabletopPlacement == null) tabletopPlacement = FindAnyObjectByType<ARTabletopPlacement>();
            if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
            if (targetCamera == null) targetCamera = Camera.main;
        }

        #region 1. Mock Environment (Stylized 3D Clinic & Garden Simulation)
        private void CreateMockEnvironment()
        {
            // 1. Lingkungan Ruang Klinik Simulasi Editor
            if (mockClinicRoom == null)
            {
                mockClinicRoom = new GameObject("[MOCK_CLINIC_ROOM]");
                mockClinicRoom.transform.SetParent(transform, false);

                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

                // Lantai Teras / Ubin Klinik Medis
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "ClinicFloor";
                floor.transform.SetParent(mockClinicRoom.transform, false);
                floor.transform.position = new Vector3(0f, -0.49f, 2.0f);
                floor.transform.localScale = new Vector3(6.5f, 0.02f, 6.0f);
                var floorMat = new Material(litShader) { color = new Color(0.88f, 0.92f, 0.96f) };
                floor.GetComponent<Renderer>().material = floorMat;

                // Dinding Belakang Klinik
                GameObject backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                backWall.name = "BackWall";
                backWall.transform.SetParent(mockClinicRoom.transform, false);
                backWall.transform.position = new Vector3(0f, 1.25f, 4.5f);
                backWall.transform.localScale = new Vector3(6.5f, 3.5f, 0.08f);
                var wallMat = new Material(litShader) { color = new Color(0.93f, 0.96f, 0.98f) };
                backWall.GetComponent<Renderer>().material = wallMat;

                // Garis Aksen Medis / List Bawah Dinding (Teal Hospital Trim)
                GameObject wallTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wallTrim.name = "WallTrim";
                wallTrim.transform.SetParent(mockClinicRoom.transform, false);
                wallTrim.transform.position = new Vector3(0f, 0.55f, 4.45f);
                wallTrim.transform.localScale = new Vector3(6.5f, 0.18f, 0.04f);
                var trimMat = new Material(litShader) { color = new Color(0.18f, 0.55f, 0.45f) };
                wallTrim.GetComponent<Renderer>().material = trimMat;

                // Jendela Klinik Cerah
                GameObject window = GameObject.CreatePrimitive(PrimitiveType.Cube);
                window.name = "ClinicWindow";
                window.transform.SetParent(mockClinicRoom.transform, false);
                window.transform.position = new Vector3(0f, 1.85f, 4.45f);
                window.transform.localScale = new Vector3(2.4f, 1.3f, 0.04f);
                var winMat = new Material(litShader) { color = new Color(0.65f, 0.88f, 1.0f) };
                window.GetComponent<Renderer>().material = winMat;

                // Meja Periksa Klinik (Mock Examination Table dengan Collider untuk tap AR)
                mockTableObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mockTableObject.name = "[MOCK_AR_TABLE_SIMULATION]";
                mockTableObject.transform.SetParent(mockClinicRoom.transform, false);
                mockTableObject.transform.position = tablePosition;
                mockTableObject.transform.localScale = tableScale;

                var col = mockTableObject.GetComponent<BoxCollider>();
                if (col == null) col = mockTableObject.AddComponent<BoxCollider>();

                var tableMat = new Material(litShader) { color = tableColor };
                mockTableObject.GetComponent<Renderer>().material = tableMat;

                // Kaki Meja Chrome Medis
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        leg.name = $"TableLeg_{x}_{z}";
                        leg.transform.SetParent(mockTableObject.transform, false);
                        leg.transform.localPosition = new Vector3(x * 0.44f, -3.2f, z * 0.42f);
                        leg.transform.localScale = new Vector3(0.04f, 3.2f, 0.04f);
                        leg.GetComponent<Renderer>().material = new Material(litShader) { color = new Color(0.72f, 0.76f, 0.80f) };
                    }
                }

                mockClinicRoom.SetActive(false);
            }

            // 2. Lingkungan Kebun Herbal Terbuka (Mode Cari Bahan Simulasi)
            if (mockGardenGround == null)
            {
                mockGardenGround = new GameObject("[MOCK_EXPLORATION_GROUND]");
                mockGardenGround.transform.SetParent(transform, false);

                Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

                GameObject grass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                grass.name = "GardenLawn";
                grass.transform.SetParent(mockGardenGround.transform, false);
                grass.transform.position = new Vector3(0f, -0.95f, 0f);
                grass.transform.localScale = new Vector3(16f, 0.05f, 16f);
                var grassMat = new Material(litShader) { color = new Color(0.28f, 0.65f, 0.32f) };
                grass.GetComponent<Renderer>().material = grassMat;

                mockGardenGround.SetActive(false);
            }

            Debug.Log("[ARSimulationHelper] Lingkungan simulasi Editor (Klinik & Kebun Herbal) siap digunakan.");
        }

        public void SetMockTableVisible(bool visible)
        {
            if (mockClinicRoom != null)
            {
                mockClinicRoom.SetActive(visible);
            }
            else if (mockTableObject != null)
            {
                mockTableObject.SetActive(visible);
            }
        }
        #endregion

        #region 2. Virtual Camera Controller (Mouse / Touchpad & Keyboard)
        private void HandleVirtualCameraMovement()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            // Cek apakah pemain sedang menggeser kasur (ARBedManipulator)
            bool isManipulatingBed = false;
            if (tabletopPlacement != null && tabletopPlacement.SpawnedPatientInstance != null)
            {
                var bedManipulator = tabletopPlacement.SpawnedPatientInstance.GetComponent<ARBedManipulator>();
                if (bedManipulator != null && bedManipulator.IsDragging)
                {
                    isManipulatingBed = true;
                }
            }

            // ==============================================================
            // 1. ROTASI SUDUT PANDANG VIA KEYBOARD (Q/E & Panah Kiri/Kanan):
            // Sempurna untuk pengujian di laptop / simulator tanpa repot mouse
            // ==============================================================
            float keyboardYawInput = 0f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow))
            {
                keyboardYawInput -= 1f;
            }
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.RightArrow))
            {
                keyboardYawInput += 1f;
            }

            if (Mathf.Abs(keyboardYawInput) > 0.01f)
            {
                targetYaw += keyboardYawInput * (keyboardRotateSpeed * Time.deltaTime);
            }

            // Step Rotate 45 derajat cepat via keyboard (Z untuk Kiri, X untuk Kanan)
            if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.LeftBracket))
            {
                RotateView(-45f);
            }
            else if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.RightBracket))
            {
                RotateView(45f);
            }

            // Pitch kamera via PageUp / PageDown
            if (Input.GetKey(KeyCode.PageUp))
            {
                targetPitch = Mathf.Clamp(targetPitch - 45f * Time.deltaTime, -85f, 85f);
            }
            else if (Input.GetKey(KeyCode.PageDown))
            {
                targetPitch = Mathf.Clamp(targetPitch + 45f * Time.deltaTime, -85f, 85f);
            }

            // ==============================================================
            // 2. ROTASI SUDUT PANDANG VIA MOUSE / TOUCHPAD DRAG:
            // Menggunakan delta posisi kursor nyata yang 100% responsif di touchpad laptop
            // ==============================================================
            Vector2 mousePos = Input.mousePosition;

            if (Input.GetMouseButtonDown(1))
            {
                isMouseLooking = true;
                lastMousePos = mousePos;
            }
            else if (Input.GetMouseButtonDown(0) && !isManipulatingBed)
            {
                if (!ARInputWrapper.IsPointerOverInteractiveUI(mousePos))
                {
                    isMouseLooking = true;
                    lastMousePos = mousePos;
                }
            }

            if (Input.GetMouseButtonUp(0) && !Input.GetMouseButton(1))
            {
                isMouseLooking = false;
            }
            if (Input.GetMouseButtonUp(1) && !Input.GetMouseButton(0))
            {
                isMouseLooking = false;
            }

            if (isMouseLooking)
            {
                Vector2 mouseDelta = mousePos - lastMousePos;
                lastMousePos = mousePos;

                if (mouseDelta.sqrMagnitude > 0.001f)
                {
                    targetYaw += mouseDelta.x * (lookSensitivity * 0.12f);
                    targetPitch -= mouseDelta.y * (lookSensitivity * 0.12f);
                    targetPitch = Mathf.Clamp(targetPitch, -85f, 85f);
                }
            }

            // Terapkan rotasi halus dengan interpolasi Lerp (60fps silky smooth)
            currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, Time.deltaTime * 15f);
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * 15f);
            targetCamera.transform.rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

            // ==============================================================
            // 3. GERAKAN POSISI KAMERA (WASD):
            // W/S: Maju/Mundur | A/D: Geser Kiri/Kanan
            // ==============================================================
            float moveX = 0f;
            float moveZ = 0f;

            if (Input.GetKey(KeyCode.D)) moveX += 1f;
            if (Input.GetKey(KeyCode.A)) moveX -= 1f;
            if (Input.GetKey(KeyCode.W)) moveZ += 1f;
            if (Input.GetKey(KeyCode.S)) moveZ -= 1f;

            if (Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveZ) > 0.01f)
            {
                Vector3 fwd = targetCamera.transform.forward;
                fwd.y = 0f;
                fwd.Normalize();

                Vector3 rgt = targetCamera.transform.right;
                rgt.y = 0f;
                rgt.Normalize();

                Vector3 moveDir = rgt * moveX + fwd * moveZ;
                if (moveDir.sqrMagnitude > 0.001f)
                {
                    targetCamera.transform.position += moveDir.normalized * (moveSpeed * Time.deltaTime);
                }
            }

            // ==============================================================
            // 4. ELEVASI NAIK - TURUN (Space / R untuk Naik, C / F untuk Turun):
            // ==============================================================
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.R))
            {
                targetCamera.transform.position += Vector3.up * (moveSpeed * 0.8f * Time.deltaTime);
            }
            else if (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.F))
            {
                targetCamera.transform.position += Vector3.down * (moveSpeed * 0.8f * Time.deltaTime);
            }

            // ==============================================================
            // 5. ZOOM / DOLLY KAMERA (Touchpad 2-Finger Scroll / Mouse Wheel):
            // ==============================================================
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                Vector3 newPos = targetCamera.transform.position + targetCamera.transform.forward * (scroll * zoomSpeed);
                if (newPos.z > -2.5f && newPos.z < 2.5f && newPos.y > -0.35f && newPos.y < 3.0f)
                {
                    targetCamera.transform.position = newPos;
                }
            }
        }

        /// <summary>
        /// Memutar pandangan kamera sejumlah derajat tertentu secara halus (misal: -45f atau +45f).
        /// </summary>
        public void RotateView(float deltaYawDegrees)
        {
            targetYaw += deltaYawDegrees;
        }

        /// <summary>
        /// Mengarahkan sudut pandang kamera langsung menghadap ke posisi target dunia 3D.
        /// </summary>
        public void LookAtPosition(Vector3 worldPos)
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            Vector3 dir = worldPos - targetCamera.transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                Vector3 euler = targetRot.eulerAngles;
                targetYaw = euler.y;
                float p = euler.x > 180f ? euler.x - 360f : euler.x;
                targetPitch = Mathf.Clamp(p, -60f, 60f);
            }
        }

        public void ResetCameraView()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                targetCamera.transform.position = new Vector3(0f, 0.25f, 0.35f);
                targetYaw = currentYaw = 0f;
                targetPitch = currentPitch = 14f;
                targetCamera.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
            }
        }
        #endregion

        #region 3. OnGUI Overlay Shortcut Buttons
        private void OnGUI()
        {
            if (!Application.isEditor) return;

            // Sembunyikan window debug secara default kecuali diaktifkan via F1
            if (!showDebugOverlay) return;

            if (GameFlowManager.Instance != null && 
                GameFlowManager.Instance.CurrentState == GameFlowState.ExplorationMode)
            {
                return;
            }

            // Panel overlay kecil di pojok kiri atas (toggle via F1)
            GUILayout.BeginArea(new Rect(15, 15, 250, 260), "AR Editor Simulator (F1)", GUI.skin.window);

            GUILayout.Label("Kamera: Touchpad/Mouse Drag", GUILayout.Height(18));
            GUILayout.Label("Gerak: WASD | Zoom: Scroll", GUILayout.Height(18));

            if (GUILayout.Button("Reset Posisi Kamera (H)", GUILayout.Height(26)))
            {
                ResetCameraView();
            }

            if (GUILayout.Button("Spawn Bahan Acak (S)", GUILayout.Height(28)))
            {
                TriggerSpawnItems();
            }

            GUILayout.Space(4);
            var boldLabelStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            GUILayout.Label("Picu Skenario Pasien:", boldLabelStyle);

            if (GUILayout.Button("Kasus: Luka Gores", GUILayout.Height(24)))
            {
                TriggerCase("kasus_luka_gores");
            }

            if (GUILayout.Button("Kasus: Demam Ringan", GUILayout.Height(24)))
            {
                TriggerCase("kasus_demam_ringan");
            }

            if (GUILayout.Button("Kasus: Keseleo Ringan", GUILayout.Height(24)))
            {
                TriggerCase("kasus_keseleo_ringan");
            }

            GUILayout.EndArea();
        }

        private void TriggerSpawnItems()
        {
            if (itemSpawner == null) itemSpawner = FindAnyObjectByType<ARWorldItemSpawner>();
            if (itemSpawner != null)
            {
                itemSpawner.SpawnItemsInWorld();
                Debug.Log("[ARSimulationHelper] 3-5 Bahan virtual di-spawn di sekeliling kamera.");
            }
        }

        private void TriggerCase(string caseId)
        {
            PatientCaseData targetCase = Resources.Load<PatientCaseData>($"GameData/Cases/Case_{GetCaseSuffix(caseId)}");
            if (targetCase == null)
            {
                var allCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
                foreach (var c in allCases)
                {
                    if (c.CaseId == caseId)
                    {
                        targetCase = c;
                        break;
                    }
                }
            }

            if (targetCase != null)
            {
                if (treatmentController == null) treatmentController = FindAnyObjectByType<PatientTreatmentController>();
                if (treatmentController != null)
                {
                    if (tabletopPlacement != null && !tabletopPlacement.IsPlaced)
                    {
                        tabletopPlacement.PlacePatientTable(tablePosition, Quaternion.identity);
                    }
                    else
                    {
                        GameObject bedInstance = tabletopPlacement != null ? tabletopPlacement.SpawnedPatientInstance : null;
                        treatmentController.StartTreatmentSession(targetCase, bedInstance);
                    }
                    Debug.Log($"[ARSimulationHelper] Skenario aktif dialihkan ke: {targetCase.CaseTitle}");
                }
            }
            else
            {
                Debug.LogWarning($"[ARSimulationHelper] Kasus dengan ID '{caseId}' tidak ditemukan di Resources/GameData/Cases!");
            }
        }

        private string GetCaseSuffix(string caseId)
        {
            switch (caseId)
            {
                case "kasus_luka_gores": return "LukaGores";
                case "kasus_demam_ringan": return "DemamRingan";
                case "kasus_keseleo_ringan": return "KeseleoRingan";
                default: return "LukaGores";
            }
        }
        #endregion
#endif
    }
}
