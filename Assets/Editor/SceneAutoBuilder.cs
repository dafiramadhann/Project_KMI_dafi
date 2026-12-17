using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;

namespace ARKlinikNusantara.EditorScripts
{
    using ARKlinikNusantara.AR;
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Feedback;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Mascot;
    using ARKlinikNusantara.UI;
    using ARKlinikNusantara.Visuals;
    using ARKlinikNusantara.Capture;

    /// <summary>
    /// Editor Script untuk membangun hierarki GameObject lengkap secara otomatis di scene yang sedang aktif:
    /// 1. UI Canvas khusus smartphone orientasi Portrait (Tegak):
    ///    - Main Menu, Disclaimer, Gameplay Cari Bahan, Gameplay Mode Pasien, Case Completed, Popups.
    /// 2. AR Foundation & XR Origin setup dengan placeholder Kasur Pasien 3D + Hotspot (tersembunyi di awal).
    /// 3. Managers (GameFlowManager, Inventory, GameMode, Audio, Mascot, Feedback, ARInteractionHandler).
    /// 4. Auto-wiring tombol ke controller masing-masing secara persisten dan runtime.
    /// 5. Pembersihan otomatis bidang tiruan mock table/plane dan kasur agar tidak muncul di Mode Mencari Bahan.
    /// </summary>
    public static class SceneAutoBuilder
    {
        private static UIThemeData cachedTheme;

        private static UIThemeData GetActiveTheme()
        {
            if (cachedTheme != null) return cachedTheme;
            cachedTheme = UIThemeData.LoadDefault()
                ?? AssetDatabase.LoadAssetAtPath<UIThemeData>("Assets/Resources/GameData/Theme/KlinikNusantaraTheme.asset")
                ?? ScriptableObject.CreateInstance<UIThemeData>();
            return cachedTheme;
        }

        [MenuItem("Klinik Nusantara/Setup Scene Lengkap")]
        public static void BuildCompleteSceneMenu()
        {
            BuildCompleteScene(true);
        }

        public static void BuildCompleteScene(bool showDialog = false)
        {
            Debug.Log("[SceneAutoBuilder] Memulai auto-setup scene AR Klinik Nusantara (Portrait Layout)...");
            UIThemeData.ClearCache();
            cachedTheme = null;
            GetActiveTheme();

            // 0. Bersihkan objek Canvas, kasur lama, dan plane mock tiruan
            CleanPreviousHierarchy();

            // 1. Setup Camera & EventSystem dengan InputSystemUIInputModule
            Camera mainCam = SetupMainCameraAndEventSystem();

            // 1b. Setup Post-Processing URP & Pencahayaan Realistis
            SetupPostProcessingAndLighting(mainCam);

            // 2. Setup Managers (GameFlow, Inventory, GameMode, Audio, Mascot, Feedback)
            GameObject managersObj = SetupManagers();

            // 3. Setup AR Components & Kasur Pasien 3D
            GameObject patientBedObj = SetupARAndPatientBed();

            // 4. Setup UI Canvas Hierarchy Portrait & Auto-wiring tombol
            SetupUICanvas(managersObj, patientBedObj);

            // Kunci PlayerSettings ke Portrait (Tegak)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Tandai scene telah dimodifikasi agar perubahan tersimpan
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("[SceneAutoBuilder] Auto-setup scene selesai dengan sukses untuk mode Portrait!");
            if (showDialog && !Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "AR Klinik Nusantara - Scene Builder",
                    "Scene berhasil disusun otomatis untuk Orientasi Portrait (Tegak)!\n\n" +
                    "- Orientasi Layar diset ke Portrait (Tegak) khusus smartphone SD\n" +
                    "- Kasur & Meja disembunyikan saat Mode Cari Bahan\n" +
                    "- EventSystem menggunakan InputSystemUIInputModule (tombol responsif)\n" +
                    "- Panel UI Canvas bersih tanpa penumpukan modal\n" +
                    "- GameFlowManager siap mengatur alur transisi.",
                    "OK"
                );
            }
        }

        private static void CleanPreviousHierarchy()
        {
            // Bersihkan Canvas lama jika ada agar tidak terjadi penumpukan modal raycast blocker
            GameObject oldCanvas = GameObject.Find("App_Canvas");
            if (oldCanvas != null)
            {
                Undo.DestroyObjectImmediate(oldCanvas);
            }

            // Bersihkan seluruh kasur lama di scene
            var allBeds = Object.FindObjectsByType<PatientBodyHotspot>(FindObjectsInactive.Include);
            foreach (var hs in allBeds)
            {
                if (hs != null && hs.transform.root != null)
                {
                    Undo.DestroyObjectImmediate(hs.transform.root.gameObject);
                }
            }

            GameObject oldBed = GameObject.Find("PatientBed_Placeholder");
            if (oldBed != null)
            {
                Undo.DestroyObjectImmediate(oldBed);
            }

            // Bersihkan mock table & plane simulator editor
            GameObject oldMock = GameObject.Find("[MOCK_AR_TABLE_SIMULATION]");
            if (oldMock != null)
            {
                Undo.DestroyObjectImmediate(oldMock);
            }

            GameObject oldPlane = GameObject.Find("[MOCK_AR_PLANE_EDITOR]");
            if (oldPlane != null)
            {
                Undo.DestroyObjectImmediate(oldPlane);
            }

            GameObject oldVol = GameObject.Find("Global_PostProcessVolume");
            if (oldVol != null)
            {
                Undo.DestroyObjectImmediate(oldVol);
            }

            // Bersihkan seluruh GameObject dan komponen sisa bawaan Unity Mobile AR Template
            string[] templateObjects = new string[]
            {
                "Object Spawner",
                "UI",
                "Coaching UI",
                "Object Menu",
                "Object Menu Animator",
                "SelectionBox",
                "Options Modal"
            };

            var allSceneObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            foreach (var go in allSceneObjects)
            {
                if (go == null) continue;
                if (go.name == "[AR_Placement_Reticle]" || go.name.StartsWith("Instance_PatientBed") || go.name == "[MOCK_AR_TABLE_SIMULATION]" || go.name == "[MOCK_CLINIC_ROOM]" || go.name == "[MOCK_EXPLORATION_GROUND]")
                {
                    Undo.DestroyObjectImmediate(go);
                    continue;
                }
                foreach (var name in templateObjects)
                {
                    if (go.name == name || (go.name == "UI" && go.GetComponent<Canvas>() != null && go.name != "App_Canvas"))
                    {
                        Debug.Log($"[SceneAutoBuilder] Menghapus sisa template GameObject: {go.name}");
                        Undo.DestroyObjectImmediate(go);
                        break;
                    }
                }
            }

            // Bersihkan juga jika ada komponen template yang tersisa di objek lain
            var allComponents = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
            foreach (var comp in allComponents)
            {
                if (comp == null) continue;
                string typeName = comp.GetType().Name;
                if (typeName == "ObjectSpawner" || typeName == "ARTemplateMenuManager" || typeName == "GoalManager" || typeName == "ObjectSpawnTrigger")
                {
                    if (comp.gameObject != null && (comp.gameObject.name == "Object Spawner" || comp.gameObject.name == "UI"))
                    {
                        Undo.DestroyObjectImmediate(comp.gameObject);
                    }
                    else
                    {
                        Undo.DestroyObjectImmediate(comp);
                    }
                }
            }
        }

        private static Camera SetupMainCameraAndEventSystem()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                cam = camObj.GetComponent<Camera>();
                camObj.tag = "MainCamera";
                camObj.transform.position = new Vector3(0, 1.2f, -1.5f);
                camObj.transform.LookAt(Vector3.zero);
                Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
            }

            // Setup EventSystem
            var eventSystem = Object.FindAnyObjectByType<EventSystem>();
            GameObject esObj = eventSystem != null ? eventSystem.gameObject : GameObject.Find("EventSystem");
            if (esObj == null)
            {
                esObj = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
            }

            if (eventSystem == null)
            {
                eventSystem = esObj.AddComponent<EventSystem>();
            }

            // Hapus module lama atau yang memiliki broken references
            var standalone = esObj.GetComponent<StandaloneInputModule>();
            if (standalone != null)
            {
                Object.DestroyImmediate(standalone);
            }

            var xrui = esObj.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule>();
            if (xrui != null)
            {
                Object.DestroyImmediate(xrui);
            }

            // Pasang InputSystemUIInputModule resmi untuk Unity New Input System
            var inputModule = esObj.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            inputModule.AssignDefaultActions();

            // Pasang UIInputClickFixer untuk memastikan klik & touch selalu responsif
            GetOrAddComponent<ARKlinikNusantara.UI.UIInputClickFixer>(esObj);

            return cam;
        }

        private static void SetupPostProcessingAndLighting(Camera cam)
        {
            // 1. Setup Camera URP Post-Processing & Anti-Aliasing (SMAA High Quality)
            if (cam != null)
            {
                var camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null)
                {
                    camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                }
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                camData.antialiasingQuality = AntialiasingQuality.High;
                EditorUtility.SetDirty(camData);
            }

            // 2. Anti-Aliasing MSAA 4x pada QualitySettings untuk poligon 3D bebas gerigi / burik
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High;
            QualitySettings.shadowDistance = 50f;

            // 3. Pencahayaan Hangat Realistis (Warm Hospital / Clinic Sunlight)
            Light dirLight = Object.FindAnyObjectByType<Light>();
            if (dirLight == null || dirLight.type != LightType.Directional)
            {
                var lightObj = GameObject.Find("Directional Light") ?? new GameObject("Directional Light");
                dirLight = lightObj.GetComponent<Light>() ?? lightObj.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }
            dirLight.color = GetActiveTheme().sceneSunLightColor;
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.65f;
            dirLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            EditorUtility.SetDirty(dirLight);

            // Ambient Lighting (Trilight Gradient — Warm Morning Sun / Mint Sky / Rose-Wood Ground Bounce)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Edukes.Visuals.Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Edukes.Visuals.Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Edukes.Visuals.Palette.AmbientGround;

            // 4. Global Volume Profile untuk URP
            EnsurePostProcessingFolder();
            string profilePath = "Assets/Resources/PostProcessing/GlobalVolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            // Tonemapping Neutral
            Tonemapping tone;
            if (!profile.TryGet<Tonemapping>(out tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.Neutral;
            tone.mode.overrideState = true;

            // Color Adjustments: Kontras & Saturasi Hidup (+14 contrast, +18 saturation, +0.15 exposure)
            ColorAdjustments colorAdj;
            if (!profile.TryGet<ColorAdjustments>(out colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0.15f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.contrast.value = 14f;
            colorAdj.contrast.overrideState = true;
            colorAdj.saturation.value = 18f;
            colorAdj.saturation.overrideState = true;

            // Bloom Halus: Glow pada reticle, hotspot, & kilau mata
            Bloom bloom;
            if (!profile.TryGet<Bloom>(out bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.9f;
            bloom.threshold.overrideState = true;
            bloom.intensity.value = 0.75f;
            bloom.intensity.overrideState = true;
            bloom.scatter.value = 0.65f;
            bloom.scatter.overrideState = true;

            // Vignette Lembut Cinema
            Vignette vignette;
            if (!profile.TryGet<Vignette>(out vignette)) vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.22f;
            vignette.intensity.overrideState = true;
            vignette.smoothness.value = 0.4f;
            vignette.smoothness.overrideState = true;
            vignette.color.value = GetActiveTheme().sceneVignetteColor;
            vignette.color.overrideState = true;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            // Pastikan GameObject Volume ada di scene
            GameObject volObj = GameObject.Find("Global_PostProcessVolume");
            if (volObj == null)
            {
                volObj = new GameObject("Global_PostProcessVolume");
                Undo.RegisterCreatedObjectUndo(volObj, "Create Post Process Volume");
            }
            var vol = volObj.GetComponent<Volume>() ?? volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);
        }

        private static void EnsurePostProcessingFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/PostProcessing"))
                AssetDatabase.CreateFolder("Assets/Resources", "PostProcessing");
        }

        private static GameObject SetupManagers()
        {
            GameObject managers = GameObject.Find("--- MANAGERS ---");
            if (managers == null)
            {
                managers = new GameObject("--- MANAGERS ---");
                Undo.RegisterCreatedObjectUndo(managers, "Create Managers");
            }

            var flowMgr = GetOrAddComponent<GameFlowManager>(managers);
            var invMgr = GetOrAddComponent<InventoryEncyclopediaManager>(managers);
            var modeMgr = GetOrAddComponent<GameModeManager>(managers);
            var audioMgr = GetOrAddComponent<AudioManager>(managers);
            var mascotMgr = GetOrAddComponent<MascotGuideManager>(managers);
            var feedbackMgr = GetOrAddComponent<FeedbackManager>(managers);

            // Muat data ScriptableObject item ke InventoryEncyclopediaManager
            var loadedItems = Resources.LoadAll<ItemData>("GameData/Items");
            if (loadedItems != null && loadedItems.Length > 0)
            {
                var field = typeof(InventoryEncyclopediaManager).GetField("allAvailableItems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(invMgr, new List<ItemData>(loadedItems));
                    EditorUtility.SetDirty(invMgr);
                }
            }

            return managers;
        }

        private static GameObject SetupARAndPatientBed()
        {
            GameObject arRoot = GameObject.Find("--- AR & WORLD ---");
            if (arRoot == null)
            {
                arRoot = new GameObject("--- AR & WORLD ---");
                Undo.RegisterCreatedObjectUndo(arRoot, "Create AR Root");
            }

            // Hapus AREditorMockEnvironment lama jika ada agar tidak membuat mock plane ganda
            var oldMockEnv = arRoot.GetComponent<AREditorMockEnvironment>();
            if (oldMockEnv != null)
            {
                Object.DestroyImmediate(oldMockEnv);
            }

            // Hapus ARItemCollector lama jika ada agar tidak terjadi double-collect dengan ARInteractionHandler
            var oldCollector = arRoot.GetComponent<ARItemCollector>();
            if (oldCollector != null)
            {
                Object.DestroyImmediate(oldCollector);
            }

            // AR Controllers & Interactions (Tunggal: ARInteractionHandler untuk koleksi bahan)
            var arCtrl = GetOrAddComponent<ARWorldItemSpawner>(arRoot);
            var arPlacement = GetOrAddComponent<ARTabletopPlacement>(arRoot);
            var treatmentCtrl = GetOrAddComponent<PatientTreatmentController>(arRoot);
            var interactionHandler = GetOrAddComponent<ARInteractionHandler>(arRoot);
            var arTracker = GetOrAddComponent<ARItemTracker>(arRoot);
            var simHelper = GetOrAddComponent<ARSimulationHelper>(arRoot);

            // Hubungkan daftar item ke ARWorldItemSpawner
            var loadedItems = Resources.LoadAll<ItemData>("GameData/Items");
            if (loadedItems != null && loadedItems.Length > 0)
            {
                var spawnerItemsField = typeof(ARWorldItemSpawner).GetField("spawnableItems", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (spawnerItemsField != null)
                {
                    spawnerItemsField.SetValue(arCtrl, new List<ItemData>(loadedItems));
                    EditorUtility.SetDirty(arCtrl);
                }
            }

            var autoSpawnField = typeof(ARWorldItemSpawner).GetField("autoSpawnOnStart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (autoSpawnField != null)
            {
                autoSpawnField.SetValue(arCtrl, false);
                EditorUtility.SetDirty(arCtrl);
            }

            // Hubungkan cases ke Tabletop Placement
            var loadedCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
            if (loadedCases != null && loadedCases.Length > 0)
            {
                var casesField = typeof(ARTabletopPlacement).GetField("availableCases", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (casesField != null)
                {
                    casesField.SetValue(arPlacement, new List<PatientCaseData>(loadedCases));
                    EditorUtility.SetDirty(arPlacement);
                }
            }

            // 3. Pastikan Prefab Kasur 3D Pasien & Reticle terhubung ke ARTabletopPlacement
            GameObject oldBed = GameObject.Find("PatientBed_Placeholder");
            if (oldBed != null)
            {
                Object.DestroyImmediate(oldBed);
            }

            GameObject bedPrefab = Resources.Load<GameObject>("Prefabs/Prefab_PatientBed");
            if (bedPrefab == null)
            {
                Debug.Log("[SceneAutoBuilder] Menghasilkan 3D Prefabs terlebih dahulu...");
                PrefabGenerator.GenerateAllPrefabs();
                bedPrefab = Resources.Load<GameObject>("Prefabs/Prefab_PatientBed");
            }
            SetPrivateField(arPlacement, "defaultClinicBedPrefab", bedPrefab);

            // Auto-wire Reticle ke arPlacement (Cari instance yang sudah ada termasuk yang inactive)
            GameObject reticlePrefab = Resources.Load<GameObject>("Prefabs/Prefab_ARReticle");
            if (reticlePrefab != null)
            {
                GameObject reticleInstance = null;
                var allReticles = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
                foreach (var t in allReticles)
                {
                    if (t != null && t.name == "[AR_Placement_Reticle]")
                    {
                        if (reticleInstance == null)
                        {
                            reticleInstance = t.gameObject;
                        }
                        else
                        {
                            Object.DestroyImmediate(t.gameObject);
                        }
                    }
                }

                if (reticleInstance == null)
                {
                    reticleInstance = (GameObject)PrefabUtility.InstantiatePrefab(reticlePrefab);
                    reticleInstance.name = "[AR_Placement_Reticle]";
                }
                reticleInstance.transform.SetParent(arRoot.transform, false);
                reticleInstance.SetActive(false);
                SetPrivateField(arPlacement, "placementReticle", reticleInstance);
            }

            // Auto-wire arPlacement references
            var mainCam = Camera.main;
            if (mainCam != null) SetPrivateField(arPlacement, "arCamera", mainCam);
            var rayMgr = arRoot.GetComponent<UnityEngine.XR.ARFoundation.ARRaycastManager>() ?? Object.FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARRaycastManager>();
            if (rayMgr != null) SetPrivateField(arPlacement, "raycastManager", rayMgr);
            var plMgr = arRoot.GetComponent<UnityEngine.XR.ARFoundation.ARPlaneManager>() ?? Object.FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARPlaneManager>();
            if (plMgr != null)
            {
                plMgr.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;
                plMgr.enabled = true;
                SetPrivateField(arPlacement, "planeManager", plMgr);
                EditorUtility.SetDirty(plMgr);
            }
            SetPrivateField(arPlacement, "treatmentController", treatmentCtrl);

            // Pastikan ARSession berada di level root (bukan anak dari Directional Light)
            var arSessionObj = Object.FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARSession>();
            if (arSessionObj != null && arSessionObj.transform.parent != null)
            {
                arSessionObj.transform.SetParent(null);
            }

            // Wire simulation helper
            SetPrivateField(simHelper, "itemSpawner", arCtrl);
            SetPrivateField(simHelper, "tabletopPlacement", arPlacement);
            SetPrivateField(simHelper, "treatmentController", treatmentCtrl);

            return null;
        }

        private static void SetupUICanvas(GameObject managersObj, GameObject bedObj)
        {
            var flowMgr = managersObj.GetComponent<GameFlowManager>();
            var theme = GetActiveTheme();

            GameObject canvasObj = new GameObject("App_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");

            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); // Portrait Reference Resolution
            scaler.matchWidthOrHeight = 0.5f; // Seimbang antara Width dan Height agar layout konsisten di segala rasio layar

            // ==========================================
            // 1. Panel MainMenu (Design System C-1 Hangat & Ramah SD, Layout Tahap B Dipertahankan)
            // ==========================================
            GameObject menuPanel = CreateUIPanel(canvasObj.transform, "Panel_MainMenu", theme.backgroundCream);
            GameObject menuSafe = CreateSafeAreaContainer(menuPanel.transform);
            var menuVlg = menuSafe.AddComponent<VerticalLayoutGroup>();
            menuVlg.padding = new RectOffset(36, 36, 22, 22);
            menuVlg.spacing = 18f;
            menuVlg.childAlignment = TextAnchor.UpperCenter;
            menuVlg.childControlWidth = true;
            menuVlg.childControlHeight = true;
            menuVlg.childForceExpandWidth = true;
            menuVlg.childForceExpandHeight = false;

            // Banner Judul Utama di Atas (Kartu Putih Krem Hangat)
            GameObject headerBanner = CreateUIPanel(menuSafe.transform, "HeaderBannerCard", theme.surfaceCardCream, "ui_card_cream");
            var headerLe = headerBanner.AddComponent<LayoutElement>();
            headerLe.minHeight = 185f;
            headerLe.preferredHeight = 225f;
            headerLe.flexibleHeight = 0.12f;

            var hdrVlg = headerBanner.AddComponent<VerticalLayoutGroup>();
            hdrVlg.padding = new RectOffset(24, 24, 16, 16);
            hdrVlg.spacing = 6f;
            hdrVlg.childAlignment = TextAnchor.MiddleCenter;
            hdrVlg.childControlWidth = true;
            hdrVlg.childControlHeight = true;
            hdrVlg.childForceExpandWidth = true;
            hdrVlg.childForceExpandHeight = false;

            var mainTitleObj = CreateText(headerBanner.transform, "TitleText", "AR KLINIK NUSANTARA", 44, Vector2.zero, Vector2.zero, theme.primaryText);
            var mainTitleTmp = mainTitleObj.GetComponent<TextMeshProUGUI>();
            mainTitleTmp.fontStyle = FontStyles.Bold;
            mainTitleTmp.enableAutoSizing = true;
            mainTitleTmp.fontSizeMin = 34f;
            mainTitleTmp.fontSizeMax = 44f;
            mainTitleTmp.textWrappingMode = TextWrappingModes.Normal;

            var mainSubObj = CreateText(headerBanner.transform, "SubtitleText", "Simulasi Edukasi P3K & Obat Alami Indonesia", 30, Vector2.zero, Vector2.zero, theme.deepTealLabel);
            var mainSubTmp = mainSubObj.GetComponent<TextMeshProUGUI>();
            mainSubTmp.fontStyle = FontStyles.Bold;
            mainSubTmp.textWrappingMode = TextWrappingModes.Normal;
            mainSubTmp.enableAutoSizing = true;
            mainSubTmp.fontSizeMin = 28f;
            mainSubTmp.fontSizeMax = 30f;

            var mainBadgeObj = CreateText(headerBanner.transform, "BadgeText", "Media Belajar Interaktif Siswa SD (SDG 3 & 4)", 28, Vector2.zero, Vector2.zero, theme.secondaryText);
            var mainBadgeTmp = mainBadgeObj.GetComponent<TextMeshProUGUI>();
            mainBadgeTmp.textWrappingMode = TextWrappingModes.Normal;
            mainBadgeTmp.enableAutoSizing = true;
            mainBadgeTmp.fontSizeMin = 28f;
            mainBadgeTmp.fontSizeMax = 28f;

            // Kartu Maskot Dokter Cilik (Panel Dialog Teal Lembut C-1)
            GameObject mascotCard = CreateUIPanel(menuSafe.transform, "MascotCard", theme.softTealPlate, "ui_dialog_panel");
            var mascotCardLe = mascotCard.AddComponent<LayoutElement>();
            mascotCardLe.minHeight = 156f;
            mascotCardLe.preferredHeight = 176f;
            mascotCardLe.flexibleHeight = 0.08f;

            var mcHlg = mascotCard.AddComponent<HorizontalLayoutGroup>();
            mcHlg.padding = new RectOffset(20, 20, 14, 14);
            mcHlg.spacing = 18f;
            mcHlg.childAlignment = TextAnchor.MiddleLeft;
            mcHlg.childControlWidth = true;
            mcHlg.childControlHeight = true;
            mcHlg.childForceExpandWidth = false;
            mcHlg.childForceExpandHeight = false;

            // Avatar Maskot Dokter Cilik di Sisi Kiri Kartu
            GameObject mascotIconPlate = new GameObject("MascotIconPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            mascotIconPlate.transform.SetParent(mascotCard.transform, false);
            var plateLe = mascotIconPlate.GetComponent<LayoutElement>();
            plateLe.minWidth = 96f;
            plateLe.minHeight = 96f;
            plateLe.preferredWidth = 105f;
            plateLe.preferredHeight = 105f;
            var plateImg = mascotIconPlate.GetComponent<Image>();
            plateImg.color = theme.surfaceCardCream;
            Sprite plateSp = Resources.Load<Sprite>("UI/ui_card_cream");
            if (plateSp != null) { plateImg.sprite = plateSp; plateImg.type = Image.Type.Sliced; }

            GameObject mascotIcon = new GameObject("MascotIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            mascotIcon.transform.SetParent(mascotIconPlate.transform, false);
            var iconRect = mascotIcon.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(6, 6);
            iconRect.offsetMax = new Vector2(-6, -6);
            var iconImg = mascotIcon.GetComponent<Image>();
            iconImg.preserveAspect = true;
            Sprite doctorSprite = Resources.Load<Sprite>("Icons/icon_avatar_siti");
            if (doctorSprite != null) iconImg.sprite = doctorSprite;
            else iconImg.color = theme.primaryTeal;

            // Teks Sapaan Maskot (>= 30-32 px)
            var mascotMsg = CreateText(mascotCard.transform, "MascotMessage",
                "<b>Halo Dokter Cilik!</b> Siap menolong pasien dan belajar obat alami hari ini?",
                32, Vector2.zero, Vector2.zero, theme.primaryText);
            var mascotMsgLe = mascotMsg.AddComponent<LayoutElement>();
            mascotMsgLe.flexibleWidth = 1f;
            var mascotMsgTmp = mascotMsg.GetComponent<TextMeshProUGUI>();
            mascotMsgTmp.alignment = TextAlignmentOptions.MidlineLeft;
            mascotMsgTmp.textWrappingMode = TextWrappingModes.Normal;
            mascotMsgTmp.overflowMode = TextOverflowModes.Overflow;
            mascotMsgTmp.enableAutoSizing = true;
            mascotMsgTmp.fontSizeMin = 30f;
            mascotMsgTmp.fontSizeMax = 32f;

            var loadedItems = Resources.LoadAll<ItemData>("GameData/Items");
            int itemCount = (loadedItems != null && loadedItems.Length > 0) ? loadedItems.Length : 10;

            // Kontainer Vertikal 4 Tombol Menu Utama (Aturan 3 Tingkat: 2 Mode Utama Besar Teal/Coral + 2 Pendukung Krem)
            GameObject menuBtnContainer = new GameObject("MenuButtonsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            menuBtnContainer.transform.SetParent(menuSafe.transform, false);
            var mbcVlg = menuBtnContainer.GetComponent<VerticalLayoutGroup>();
            mbcVlg.spacing = 14f;
            mbcVlg.childAlignment = TextAnchor.MiddleCenter;
            mbcVlg.childControlWidth = true;
            mbcVlg.childControlHeight = true;
            mbcVlg.childForceExpandWidth = true;
            mbcVlg.childForceExpandHeight = true;
            var mbcLe = menuBtnContainer.GetComponent<LayoutElement>();
            mbcLe.flexibleHeight = 1f;
            mbcLe.minHeight = 520f;

            // Tier 1a: Mode Bermain Utama - Jelajahi & Cari Bahan (Aksen Teal)
            GameObject btnExplore = CreateMenuCardButton(
                menuBtnContainer.transform,
                "Btn_CariBahan",
                "JELAJAHI & CARI BAHAN",
                "MODE UTAMA • AR DUNIA NYATA",
                $"Kumpulkan {itemCount} tanaman obat & P3K",
                "icon_menu_cari_bahan",
                "MAIN >",
                Vector2.zero,
                new Vector2(920, 165),
                theme.softTealPlate,
                theme.deepTealLabel,
                "ui_button_tactile",
                "ui_card_cream",
                theme.surfaceCardCream,
                theme.primaryText,
                theme.secondaryText,
                theme.primaryButtonBg,
                theme.pureWhite,
                "ui_pill_flat"
            );
            var beLe = btnExplore.AddComponent<LayoutElement>();
            beLe.minHeight = 148f;
            beLe.flexibleHeight = 1.25f;

            // Tier 1b: Mode Bermain Utama - Tangani Pasien Klinis (Aksen Coral)
            GameObject btnClinic = CreateMenuCardButton(
                menuBtnContainer.transform,
                "Btn_TanganiPasien",
                "TANGANI PASIEN KLINIS",
                "MODE UTAMA • RAWAT PASIEN",
                "Periksa pasien & beri pertolongan pertama",
                "icon_menu_tangani_pasien",
                "RAWAT >",
                Vector2.zero,
                new Vector2(920, 165),
                theme.softCoralPlate,
                theme.secondaryCoralButtonBg,
                "ui_button_tactile",
                "ui_card_cream",
                theme.surfaceCardCream,
                theme.primaryText,
                theme.secondaryText,
                theme.secondaryCoralButtonBg,
                theme.pureWhite,
                "ui_pill_flat"
            );
            var bcLe = btnClinic.AddComponent<LayoutElement>();
            bcLe.minHeight = 148f;
            bcLe.flexibleHeight = 1.25f;

            // Tier 2a: Menu Pendukung - Ensiklopedia Obat & P3K (Krem Seragam)
            GameObject btnEncy = CreateMenuCardButton(
                menuBtnContainer.transform,
                "Btn_Ensiklopedia",
                "ENSIKLOPEDIA OBAT & P3K",
                "REFERENSI SISWA",
                "Khasiat daun sirih, lidah buaya & batas medis",
                "icon_menu_ensiklopedia",
                "BUKA >",
                Vector2.zero,
                new Vector2(920, 130),
                theme.surfaceCardCream,
                theme.deepTealLabel,
                "ui_button_tactile",
                "ui_card_cream",
                theme.backgroundCream,
                theme.primaryText,
                theme.secondaryText,
                theme.highlightYellow,
                theme.primaryText,
                "ui_pill_flat"
            );
            var bEncLe = btnEncy.AddComponent<LayoutElement>();
            bEncLe.minHeight = 114f;
            bEncLe.flexibleHeight = 0.85f;

            // Tier 2b: Menu Pendukung - Laporan Capaian Belajar (Krem Seragam)
            GameObject btnTeacher = CreateMenuCardButton(
                menuBtnContainer.transform,
                "Btn_LaporanGuru",
                "LAPORAN CAPAIAN BELAJAR",
                "EVALUASI SDG 3 & 4",
                "Pantau ketepatan tindakan & hasil belajar",
                "icon_menu_laporan_guru",
                "LIHAT >",
                Vector2.zero,
                new Vector2(920, 130),
                theme.surfaceCardCream,
                theme.deepTealLabel,
                "ui_button_tactile",
                "ui_card_cream",
                theme.backgroundCream,
                theme.primaryText,
                theme.secondaryText,
                theme.highlightYellow,
                theme.primaryText,
                "ui_pill_flat"
            );
            var btLe = btnTeacher.AddComponent<LayoutElement>();
            btLe.minHeight = 114f;
            btLe.flexibleHeight = 0.85f;

            // Tier 3: Tombol Informasi Medis & Disclaimer di Bagian Bawah
            GameObject btnDisclaimerInfo = CreateButton(
                menuSafe.transform,
                "Btn_InfoDisclaimer",
                "Informasi Edukasi P3K & Peringatan Medis",
                Vector2.zero,
                new Vector2(860, 76),
                theme.surfaceCardCream,
                28,
                "ui_button_tactile",
                theme.primaryText
            );
            var discBtnLe = btnDisclaimerInfo.AddComponent<LayoutElement>();
            discBtnLe.minHeight = 68f;
            discBtnLe.preferredHeight = 76f;
            discBtnLe.flexibleHeight = 0f;

            var mainMenuCtrl = GetOrAddComponent<MainMenuController>(menuPanel);

            // ==========================================
            // 2. Panel Disclaimer Medis (Modal C-1 Terang, Scrollable, Font >= 32 px)
            // ==========================================
            GameObject disclaimerModal = CreateUIPanel(canvasObj.transform, "Modal_DisclaimerMedis", theme.modalOverlayScrim);
            disclaimerModal.SetActive(false); // Inactive secara default agar pemain langsung ke menu
            GameObject disclaimerSafe = CreateSafeAreaContainer(disclaimerModal.transform);

            GameObject disclaimerCard = CreateUIPanel(disclaimerSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var dcRt = disclaimerCard.GetComponent<RectTransform>();
            dcRt.anchorMin = Vector2.zero;
            dcRt.anchorMax = Vector2.one;
            dcRt.offsetMin = new Vector2(36f, 60f);
            dcRt.offsetMax = new Vector2(-36f, -60f);

            var discCardVlg = disclaimerCard.AddComponent<VerticalLayoutGroup>();
            discCardVlg.padding = new RectOffset(28, 28, 28, 28);
            discCardVlg.spacing = 18f;
            discCardVlg.childAlignment = TextAnchor.UpperCenter;
            discCardVlg.childControlWidth = true;
            discCardVlg.childControlHeight = true;
            discCardVlg.childForceExpandWidth = true;
            discCardVlg.childForceExpandHeight = false;

            var discTitle = CreateText(disclaimerCard.transform, "DiscTitle", "PEMBERITAHUAN & DISCLAIMER MEDIS", 34, Vector2.zero, Vector2.zero, theme.primaryText);
            var discTitleTmp = discTitle.GetComponent<TextMeshProUGUI>();
            discTitleTmp.fontStyle = FontStyles.Bold;
            discTitleTmp.textWrappingMode = TextWrappingModes.Normal;

            GameObject discScrollObj = new GameObject("DiscScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            discScrollObj.transform.SetParent(disclaimerCard.transform, false);
            var discScrollLe = discScrollObj.GetComponent<LayoutElement>();
            discScrollLe.flexibleHeight = 1f;
            discScrollLe.minHeight = 200f;
            discScrollObj.GetComponent<Image>().color = Color.clear;

            var discScroll = discScrollObj.GetComponent<ScrollRect>();
            discScroll.horizontal = false;
            discScroll.vertical = true;
            discScroll.scrollSensitivity = 28f;

            GameObject discVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            discVp.transform.SetParent(discScrollObj.transform, false);
            var dvpRt = discVp.GetComponent<RectTransform>();
            dvpRt.anchorMin = Vector2.zero; dvpRt.anchorMax = Vector2.one;
            dvpRt.offsetMin = Vector2.zero; dvpRt.offsetMax = Vector2.zero;
            discVp.GetComponent<Image>().color = Color.clear;

            GameObject discContent = CreateUIPanel(discVp.transform, "Content", theme.backgroundCream, "ui_card_cream");
            var dcntRt = discContent.GetComponent<RectTransform>();
            dcntRt.anchorMin = new Vector2(0f, 1f); dcntRt.anchorMax = new Vector2(1f, 1f);
            dcntRt.pivot = new Vector2(0.5f, 1f);
            dcntRt.anchoredPosition = Vector2.zero; dcntRt.sizeDelta = Vector2.zero;
            var dcntVlg = discContent.AddComponent<VerticalLayoutGroup>();
            dcntVlg.padding = new RectOffset(22, 22, 20, 20);
            dcntVlg.childControlWidth = true; dcntVlg.childControlHeight = true; dcntVlg.childForceExpandWidth = true;
            var dcntCsf = discContent.AddComponent<ContentSizeFitter>();
            dcntCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            discScroll.viewport = dvpRt;
            discScroll.content = dcntRt;

            var discBody = CreateText(discContent.transform, "DiscBody",
                "Aplikasi AR Klinik Nusantara adalah media simulasi edukasi dasar P3K bagi siswa SD kelas 4-6 (SDG 3 & SDG 4).\n\n" +
                "1. Bahan herbal & prosedur dalam aplikasi ini <b>BUKAN</b> pengganti penanganan medis profesional dokter, Puskesmas, atau rumah sakit.\n\n" +
                "2. Jika menghadapi kondisi darurat nyata, selalu panggil orang dewasa, guru UKS, atau bawa ke fasilitas kesehatan segera.\n\n" +
                "3. Seluruh materi edukasi ditujukan untuk pengenalan langkah awal pertolongan pertama di lingkungan sekolah.",
                32, Vector2.zero, Vector2.zero, theme.primaryText);
            var discBodyTmp = discBody.GetComponent<TextMeshProUGUI>();
            discBodyTmp.alignment = TextAlignmentOptions.TopLeft;
            discBodyTmp.textWrappingMode = TextWrappingModes.Normal;
            discBodyTmp.overflowMode = TextOverflowModes.Overflow;
            discBodyTmp.lineSpacing = 6f;

            GameObject btnConfirmDisc = CreateButton(disclaimerCard.transform, "Btn_SayaMengerti", "Tutup & Mulai Belajar", Vector2.zero, new Vector2(540, 92), theme.primaryButtonBg, 30, "ui_button_tactile", theme.pureWhite);
            var bcdLe = btnConfirmDisc.AddComponent<LayoutElement>();
            bcdLe.minHeight = 86f;
            bcdLe.preferredHeight = 94f;
            bcdLe.flexibleHeight = 0f;

            // Wiring Disclaimer ke MainMenuController
            SetPrivateField(mainMenuCtrl, "medicalDisclaimerModal", disclaimerModal);
            SetPrivateField(mainMenuCtrl, "confirmDisclaimerButton", btnConfirmDisc.GetComponent<Button>());
            SetPrivateField(mainMenuCtrl, "infoDisclaimerButton", btnDisclaimerInfo.GetComponent<Button>());
            SetPrivateField(mainMenuCtrl, "disclaimerContentText", discBody.GetComponent<TextMeshProUGUI>());
            SetPrivateField(mainMenuCtrl, "exploreButton", btnExplore.GetComponent<Button>());
            SetPrivateField(mainMenuCtrl, "clinicButton", btnClinic.GetComponent<Button>());
            SetPrivateField(mainMenuCtrl, "encyclopediaButton", btnEncy.GetComponent<Button>());
            SetPrivateField(mainMenuCtrl, "statsButton", btnTeacher.GetComponent<Button>());

            // ==========================================
            // 3. Panel Gameplay Mode Cari Bahan (Gaya Terang C-1, Teks >= 28 px)
            // ==========================================
            GameObject exploreHUD = CreateUIPanel(canvasObj.transform, "Panel_ModeCariBahan", Color.clear);
            exploreHUD.SetActive(false);
            GameObject exploreSafe = CreateSafeAreaContainer(exploreHUD.transform);

            // Top Status Card di Mode Cari Bahan (Kartu Krem Terang C-1)
            GameObject exploreTopCard = CreateUIPanel(exploreSafe.transform, "ExploreTopCard", theme.surfaceCardCream, "ui_card_cream");
            var expTopRect = exploreTopCard.GetComponent<RectTransform>();
            expTopRect.anchorMin = new Vector2(0f, 1f);
            expTopRect.anchorMax = new Vector2(1f, 1f);
            expTopRect.pivot = new Vector2(0.5f, 1f);
            expTopRect.anchoredPosition = new Vector2(0f, -12f);
            expTopRect.sizeDelta = new Vector2(-32f, 178f);

            var etHlg = exploreTopCard.AddComponent<HorizontalLayoutGroup>();
            etHlg.padding = new RectOffset(16, 16, 14, 14);
            etHlg.spacing = 12f;
            etHlg.childAlignment = TextAnchor.MiddleCenter;
            etHlg.childControlWidth = true;
            etHlg.childControlHeight = true;
            etHlg.childForceExpandWidth = false;
            etHlg.childForceExpandHeight = false;

            GameObject btnBackExplore = CreateButton(exploreTopCard.transform, "Btn_KembaliMenu", "< Menu", Vector2.zero, new Vector2(154, 72), theme.dangerButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            var bbeLe = btnBackExplore.AddComponent<LayoutElement>();
            bbeLe.minWidth = 148f; bbeLe.preferredWidth = 154f; bbeLe.minHeight = 68f; bbeLe.preferredHeight = 72f;

            GameObject expTitleCol = new GameObject("ExploreTitleCol", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            expTitleCol.transform.SetParent(exploreTopCard.transform, false);
            var etcVlg = expTitleCol.GetComponent<VerticalLayoutGroup>();
            etcVlg.spacing = 4f;
            etcVlg.childAlignment = TextAnchor.MiddleCenter;
            etcVlg.childControlWidth = true;
            etcVlg.childControlHeight = true;
            etcVlg.childForceExpandWidth = true;
            etcVlg.childForceExpandHeight = false;
            var etcLe = expTitleCol.GetComponent<LayoutElement>();
            etcLe.flexibleWidth = 1f;
            etcLe.minWidth = 220f;

            var expModeTitleObj = CreateText(expTitleCol.transform, "ModeTitleText", "CARI BAHAN HERBAL & P3K", 30, Vector2.zero, Vector2.zero, theme.primaryText);
            var emtTmp = expModeTitleObj.GetComponent<TextMeshProUGUI>();
            emtTmp.fontStyle = FontStyles.Bold;
            emtTmp.textWrappingMode = TextWrappingModes.Normal;
            emtTmp.enableAutoSizing = true;
            emtTmp.fontSizeMin = 28f;
            emtTmp.fontSizeMax = 30f;

            var statusBahan = CreateText(expTitleCol.transform, "StatusBahanText", "Terkumpul: 0 / 10", 28, Vector2.zero, Vector2.zero, theme.successTextGreen);
            var sbTmp = statusBahan.GetComponent<TextMeshProUGUI>();
            sbTmp.fontStyle = FontStyles.Bold;
            sbTmp.textWrappingMode = TextWrappingModes.Normal;
            sbTmp.enableAutoSizing = true;
            sbTmp.fontSizeMin = 28f;
            sbTmp.fontSizeMax = 28f;

            GameObject btnCam = CreateButton(exploreTopCard.transform, "Btn_CaptureFoto", "Foto AR", Vector2.zero, new Vector2(158, 72), theme.primaryButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            var bcamLe = btnCam.AddComponent<LayoutElement>();
            bcamLe.minWidth = 150f; bcamLe.preferredWidth = 158f; bcamLe.minHeight = 68f; bcamLe.preferredHeight = 72f;

            // Petunjuk AR di Bawah (Kartu Terang C-1 + Wrap Penuh 28 px)
            GameObject exploreHintCard = CreateUIPanel(exploreSafe.transform, "ExploreHintCard", theme.surfaceCardCream, "ui_dialog_panel");
            var hintRect = exploreHintCard.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.anchoredPosition = new Vector2(0f, 16f);
            hintRect.sizeDelta = new Vector2(-32f, 112f);
            var hintVlg = exploreHintCard.AddComponent<VerticalLayoutGroup>();
            hintVlg.padding = new RectOffset(20, 20, 12, 12);
            hintVlg.childAlignment = TextAnchor.MiddleCenter;
            hintVlg.childControlWidth = true;
            hintVlg.childControlHeight = true;
            hintVlg.childForceExpandWidth = true;
            var hintTxtObj = CreateText(exploreHintCard.transform, "HintText", "Arahkan kamera ke sekitar & ketuk bahan untuk mengambilnya!", 28, Vector2.zero, Vector2.zero, theme.primaryText);
            var hintTmp = hintTxtObj.GetComponent<TextMeshProUGUI>();
            hintTmp.textWrappingMode = TextWrappingModes.Normal;
            hintTmp.enableAutoSizing = true;
            hintTmp.fontSizeMin = 28f;
            hintTmp.fontSizeMax = 28f;

            // Kontrol Rotasi Sudut Pandang AR (Bar Krem Terang + 4 Tombol C-1 >= 28 px)
            GameObject exploreRotControls = CreateUIPanel(exploreSafe.transform, "ExploreRotationControls", theme.backgroundCream, "ui_dialog_panel");
            var rotCardRt = exploreRotControls.GetComponent<RectTransform>();
            rotCardRt.anchorMin = new Vector2(0f, 0f);
            rotCardRt.anchorMax = new Vector2(1f, 0f);
            rotCardRt.pivot = new Vector2(0.5f, 0f);
            rotCardRt.anchoredPosition = new Vector2(0f, 136f);
            rotCardRt.sizeDelta = new Vector2(-32f, 86f);

            var ercHlg = exploreRotControls.AddComponent<HorizontalLayoutGroup>();
            ercHlg.padding = new RectOffset(12, 12, 10, 10);
            ercHlg.spacing = 10f;
            ercHlg.childControlWidth = true;
            ercHlg.childControlHeight = true;
            ercHlg.childForceExpandWidth = true;
            ercHlg.childForceExpandHeight = true;

            GameObject btnExpRotL = CreateButton(exploreRotControls.transform, "Btn_RotateLeft", "< Kiri", Vector2.zero, new Vector2(210f, 64f), theme.primaryButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            GameObject btnFaceTarget = CreateButton(exploreRotControls.transform, "Btn_FaceTarget", "Cari", Vector2.zero, new Vector2(210f, 64f), theme.highlightYellow, 28, "ui_button_tactile", theme.primaryText);
            GameObject btnRespawnItems = CreateButton(exploreRotControls.transform, "Btn_RespawnItems", "Sebar", Vector2.zero, new Vector2(210f, 64f), theme.neutralNavyButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            GameObject btnExpRotR = CreateButton(exploreRotControls.transform, "Btn_RotateRight", "Kanan >", Vector2.zero, new Vector2(210f, 64f), theme.primaryButtonBg, 28, "ui_button_tactile", theme.pureWhite);

            // Radar Pointer untuk Off-Screen AR Item
            GameObject radarPointer = new GameObject("RadarPointer", typeof(RectTransform), typeof(CanvasRenderer), typeof(CanvasGroup));
            radarPointer.transform.SetParent(exploreSafe.transform, false);
            var rpRect = radarPointer.GetComponent<RectTransform>();
            rpRect.sizeDelta = new Vector2(280f, 180f);
            var rpCg = radarPointer.GetComponent<CanvasGroup>();
            rpCg.alpha = 0f;

            // Panah Arah Teal Tua C-1
            GameObject arrowObj = new GameObject("ArrowIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            arrowObj.transform.SetParent(radarPointer.transform, false);
            var arrRt = arrowObj.GetComponent<RectTransform>();
            arrRt.anchoredPosition = new Vector2(0f, 46f);
            arrRt.sizeDelta = new Vector2(68f, 68f);
            var arrImg = arrowObj.GetComponent<Image>();
            Sprite arrowSp = Resources.Load<Sprite>("UI/ui_radar_arrow");
            if (arrowSp != null) arrImg.sprite = arrowSp;
            arrImg.preserveAspect = true;
            arrImg.color = theme.primaryButtonBg;
            arrImg.raycastTarget = false;

            // Badge Jarak C-1 (Pill Putih Hangat cukup lebar untuk 2 baris 28 px tanpa meluber)
            GameObject distCard = CreateUIPanel(radarPointer.transform, "DistanceBadge", theme.surfaceCardCream, "ui_card_cream");
            var distCardRt = distCard.GetComponent<RectTransform>();
            distCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            distCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            distCardRt.pivot = new Vector2(0.5f, 0.5f);
            distCardRt.anchoredPosition = new Vector2(0f, -38f);
            distCardRt.sizeDelta = new Vector2(280f, 88f);
            var distCardImg = distCard.GetComponent<Image>();
            if (distCardImg != null) distCardImg.raycastTarget = false;

            var radarDistText = CreateText(distCard.transform, "DistanceText", "Daun Sirih\n1.2 m di kananmu", 28f, Vector2.zero, new Vector2(256f, 76f), theme.primaryText);
            var rdtTmp = radarDistText.GetComponent<TextMeshProUGUI>();
            rdtTmp.fontStyle = FontStyles.Bold;
            rdtTmp.textWrappingMode = TextWrappingModes.Normal;
            rdtTmp.enableAutoSizing = true;
            rdtTmp.fontSizeMin = 22f;
            rdtTmp.fontSizeMax = 28f;

            var exploreUI = exploreHUD.AddComponent<ExplorationModeUI>();
            SetPrivateField(exploreUI, "backToMainMenuButton", btnBackExplore.GetComponent<Button>());
            SetPrivateField(exploreUI, "rotateLeftButton", btnExpRotL.GetComponent<Button>());
            SetPrivateField(exploreUI, "rotateRightButton", btnExpRotR.GetComponent<Button>());
            SetPrivateField(exploreUI, "faceTargetButton", btnFaceTarget.GetComponent<Button>());
            SetPrivateField(exploreUI, "respawnItemsButton", btnRespawnItems.GetComponent<Button>());

            var radarUI = exploreHUD.AddComponent<SpatialRadarUI>();
            SetPrivateField(radarUI, "pointerRoot", rpRect);
            SetPrivateField(radarUI, "arrowIcon", arrImg);
            SetPrivateField(radarUI, "distanceHintText", radarDistText.GetComponent<TextMeshProUGUI>());
            SetPrivateField(radarUI, "canvasGroup", rpCg);
            var itemTrackerRef = Object.FindAnyObjectByType<ARItemTracker>();
            if (itemTrackerRef != null) SetPrivateField(radarUI, "itemTracker", itemTrackerRef);

            var captureMgr = GetOrAddComponent<ARScreenCaptureManager>(canvasObj);
            SetPrivateField(captureMgr, "capturePhotoButton", btnCam.GetComponent<Button>());

            // ==========================================
            // 4. Panel Gameplay Mode Pasien (Klinik AR - Portrait)
            // ==========================================
            GameObject clinicHUD = CreateUIPanel(canvasObj.transform, "Panel_ModePasien", Color.clear);
            clinicHUD.SetActive(false);
            GameObject clinicSafe = CreateSafeAreaContainer(clinicHUD.transform);

            // Top Header Card: Dasbor Medis Pasien (Opsi A1: Header Ringkas + Panel Info Collapsible)
            GameObject topHeaderCard = CreateUIPanel(clinicSafe.transform, "TopHeaderCard", theme.surfaceCardCream, "ui_card_cream");
            var topHeaderRect = topHeaderCard.GetComponent<RectTransform>();
            topHeaderRect.anchorMin = new Vector2(0f, 1f);
            topHeaderRect.anchorMax = new Vector2(1f, 1f);
            topHeaderRect.pivot = new Vector2(0.5f, 1f);
            topHeaderRect.anchoredPosition = new Vector2(0f, -8f);
            topHeaderRect.sizeDelta = new Vector2(-32f, 156f);
            var topCardImg = topHeaderCard.GetComponent<Image>();
            if (topCardImg != null) topCardImg.raycastTarget = false;

            var headerVlg = topHeaderCard.AddComponent<VerticalLayoutGroup>();
            headerVlg.padding = new RectOffset(12, 12, 8, 8);
            headerVlg.spacing = 6f;
            headerVlg.childAlignment = TextAnchor.UpperLeft;
            headerVlg.childControlWidth = true;
            headerVlg.childControlHeight = true;
            headerVlg.childForceExpandWidth = true;
            headerVlg.childForceExpandHeight = false;

            var headerCsf = topHeaderCard.AddComponent<ContentSizeFitter>();
            headerCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            headerCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            System.Action<GameObject, float> lockClinicBtnFont28 = (go, sz) =>
            {
                var bt = go != null ? go.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                if (bt != null)
                {
                    bt.enableAutoSizing = false;
                    bt.fontSize = sz;
                    bt.fontSizeMin = sz;
                    bt.fontSizeMax = sz;
                }
            };

            // Baris 1 Header: Avatar + Judul Kasus + Tombol Menu
            GameObject headerTopRow = new GameObject("HeaderTopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            headerTopRow.transform.SetParent(topHeaderCard.transform, false);
            var htrHlg = headerTopRow.GetComponent<HorizontalLayoutGroup>();
            htrHlg.spacing = 10f;
            htrHlg.childAlignment = TextAnchor.MiddleLeft;
            htrHlg.childControlWidth = true;
            htrHlg.childControlHeight = true;
            htrHlg.childForceExpandWidth = false;
            htrHlg.childForceExpandHeight = false;

            // Avatar Pasien di Sisi Kiri
            GameObject avatarPlate = new GameObject("PatientAvatarPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            avatarPlate.transform.SetParent(headerTopRow.transform, false);
            var avPlateLe = avatarPlate.GetComponent<LayoutElement>();
            avPlateLe.minWidth = 58f;
            avPlateLe.preferredWidth = 58f;
            avPlateLe.minHeight = 58f;
            avPlateLe.preferredHeight = 58f;
            avPlateLe.flexibleWidth = 0f;
            avPlateLe.flexibleHeight = 0f;
            var avPlateImg = avatarPlate.GetComponent<Image>();
            avPlateImg.color = theme.softTealPlate;
            Sprite avPlateSp = Resources.Load<Sprite>("UI/ui_pill_flat");
            if (avPlateSp != null) { avPlateImg.sprite = avPlateSp; avPlateImg.type = Image.Type.Sliced; }
            avPlateImg.raycastTarget = false;

            GameObject avatarImgObj = new GameObject("PatientAvatarImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            avatarImgObj.transform.SetParent(avatarPlate.transform, false);
            var avImgRect = avatarImgObj.GetComponent<RectTransform>();
            avImgRect.anchorMin = Vector2.zero;
            avImgRect.anchorMax = Vector2.one;
            avImgRect.offsetMin = new Vector2(4, 4);
            avImgRect.offsetMax = new Vector2(-4, -4);
            var avImage = avatarImgObj.GetComponent<Image>();
            avImage.preserveAspect = true;
            avImage.raycastTarget = false;
            Sprite defaultAvatar = Resources.Load<Sprite>("Icons/icon_avatar_siti");
            if (defaultAvatar != null) avImage.sprite = defaultAvatar;

            var defaultCaseAsset = Resources.Load<PatientCaseData>("GameData/Cases/Case_LukaGores");
            string initialCaseTitle = defaultCaseAsset != null ? defaultCaseAsset.CaseTitle.ToUpper() : "PEMERIKSAAN PASIEN";
            string initialCaseDesc = defaultCaseAsset != null ? $"<b>{defaultCaseAsset.PatientName}:</b> {defaultCaseAsset.PatientDialogue}" : "";
            string initialVitalSigns = defaultCaseAsset != null ? defaultCaseAsset.InitialVitalSigns : "";

            // Judul Kasus (>= 28px, bebas wrap tanpa terpotong)
            var clinicTitle = CreateText(headerTopRow.transform, "CaseTitleText", initialCaseTitle, 28f, Vector2.zero, Vector2.zero, theme.primaryText);
            var titleLe = clinicTitle.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.minWidth = 200f;
            var titleTmp = clinicTitle.GetComponent<TextMeshProUGUI>();
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.textWrappingMode = TextWrappingModes.Normal;
            titleTmp.overflowMode = TextOverflowModes.Overflow;
            titleTmp.enableAutoSizing = false;
            titleTmp.fontSizeMin = 28f;
            titleTmp.fontSizeMax = 28f;

            GameObject btnBackClinic = CreateButton(headerTopRow.transform, "Btn_KembaliMenu", "< Menu", Vector2.zero, new Vector2(144, 52), theme.dangerButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            lockClinicBtnFont28(btnBackClinic, 28f);
            var bbcLe = btnBackClinic.AddComponent<LayoutElement>();
            bbcLe.minWidth = 140f; bbcLe.preferredWidth = 144f; bbcLe.minHeight = 52f; bbcLe.preferredHeight = 52f;

            // Baris 2 Header: Badge Kasus + Langkah Progres + Tombol Info / Putar / Pindah
            string initialCaseTag;
            string initialCleanVital;
            TreatmentUIController.ExtractBracketTag(initialVitalSigns, out initialCaseTag, out initialCleanVital);

            GameObject headerMetaRow = new GameObject("HeaderMetaRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            headerMetaRow.transform.SetParent(topHeaderCard.transform, false);
            var hmrHlg = headerMetaRow.GetComponent<HorizontalLayoutGroup>();
            hmrHlg.spacing = 8f;
            hmrHlg.childAlignment = TextAnchor.MiddleLeft;
            hmrHlg.childControlWidth = true;
            hmrHlg.childControlHeight = true;
            hmrHlg.childForceExpandWidth = false;
            hmrHlg.childForceExpandHeight = false;

            GameObject caseBadgePill = CreateUIPanel(headerMetaRow.transform, "CaseCategoryPill", theme.badgeClinicCaseBg, "ui_pill_flat");
            var cbpHlg2 = caseBadgePill.AddComponent<HorizontalLayoutGroup>();
            cbpHlg2.padding = new RectOffset(14, 14, 4, 4);
            cbpHlg2.childAlignment = TextAnchor.MiddleCenter;
            cbpHlg2.childControlWidth = true;
            cbpHlg2.childControlHeight = true;
            var cbpLe2 = caseBadgePill.AddComponent<LayoutElement>();
            cbpLe2.flexibleWidth = 0f;
            cbpLe2.minHeight = 44f;
            var cbpImg = caseBadgePill.GetComponent<Image>();
            if (cbpImg != null) cbpImg.raycastTarget = false;

            var caseBadgeLabel = CreateText(caseBadgePill.transform, "Label", string.IsNullOrEmpty(initialCaseTag) ? "Kasus UKS" : initialCaseTag, 28f, Vector2.zero, Vector2.zero, theme.badgeClinicCaseText);
            var cblTmp = caseBadgeLabel.GetComponent<TextMeshProUGUI>();
            cblTmp.fontStyle = FontStyles.Bold;
            cblTmp.textWrappingMode = TextWrappingModes.NoWrap;
            cblTmp.enableAutoSizing = false;
            cblTmp.fontSizeMin = 28f;
            cblTmp.fontSizeMax = 28f;
            caseBadgePill.SetActive(!string.IsNullOrEmpty(initialCaseTag));

            var clinicProg = CreateText(headerMetaRow.transform, "ProgressStepText", "Langkah <b>0/2</b>", 28f, Vector2.zero, Vector2.zero, theme.secondaryText);
            var progLe = clinicProg.AddComponent<LayoutElement>();
            progLe.flexibleWidth = 1f;
            progLe.minWidth = 140f;
            var progTmp = clinicProg.GetComponent<TextMeshProUGUI>();
            progTmp.alignment = TextAlignmentOptions.MidlineLeft;
            progTmp.textWrappingMode = TextWrappingModes.NoWrap;
            progTmp.overflowMode = TextOverflowModes.Overflow;
            progTmp.enableAutoSizing = false;
            progTmp.fontSizeMin = 28f;
            progTmp.fontSizeMax = 28f;

            GameObject btnToggleInfo = CreateButton(headerMetaRow.transform, "Btn_ToggleCaseInfo", "Info", Vector2.zero, new Vector2(96, 48), theme.softTealPlate, 28, "ui_button_tactile", theme.primaryText);
            lockClinicBtnFont28(btnToggleInfo, 28f);
            var btiLe = btnToggleInfo.AddComponent<LayoutElement>();
            btiLe.minWidth = 92f; btiLe.preferredWidth = 96f; btiLe.minHeight = 48f; btiLe.preferredHeight = 48f;

            GameObject btnRotClinic = CreateButton(headerMetaRow.transform, "Btn_PutarKasur", "Putar", Vector2.zero, new Vector2(110, 48), theme.neutralNavyButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            lockClinicBtnFont28(btnRotClinic, 28f);
            var brcLe = btnRotClinic.AddComponent<LayoutElement>();
            brcLe.minWidth = 104f; brcLe.preferredWidth = 110f; brcLe.minHeight = 48f; brcLe.preferredHeight = 48f;

            GameObject btnPindahClinic = CreateButton(headerMetaRow.transform, "Btn_PindahKasur", "Pindah", Vector2.zero, new Vector2(124, 48), theme.primaryButtonBg, 28, "ui_button_tactile", theme.pureWhite);
            lockClinicBtnFont28(btnPindahClinic, 28f);
            var bpcLe = btnPindahClinic.AddComponent<LayoutElement>();
            bpcLe.minWidth = 118f; bpcLe.preferredWidth = 124f; bpcLe.minHeight = 48f; bpcLe.preferredHeight = 48f;

            // Sub-Panel Info Pasien Collapsible (Keluhan + Tanda Vital Lengkap dari Data, Default Tertutup)
            GameObject patientInfoPanel = CreateUIPanel(topHeaderCard.transform, "PatientInfoPanel", theme.backgroundCream, "ui_card_cream");
            var pipVlg = patientInfoPanel.AddComponent<VerticalLayoutGroup>();
            pipVlg.padding = new RectOffset(12, 12, 8, 8);
            pipVlg.spacing = 6f;
            pipVlg.childAlignment = TextAnchor.UpperLeft;
            pipVlg.childControlWidth = true;
            pipVlg.childControlHeight = true;
            pipVlg.childForceExpandWidth = true;
            pipVlg.childForceExpandHeight = false;
            var pipImg = patientInfoPanel.GetComponent<Image>();
            if (pipImg != null) pipImg.raycastTarget = false;

            var clinicDesc = CreateText(patientInfoPanel.transform, "CaseDescText", initialCaseDesc, 30f, Vector2.zero, Vector2.zero, theme.primaryText);
            var descTmp = clinicDesc.GetComponent<TextMeshProUGUI>();
            descTmp.alignment = TextAlignmentOptions.MidlineLeft;
            descTmp.textWrappingMode = TextWrappingModes.Normal;
            descTmp.overflowMode = TextOverflowModes.Overflow;
            descTmp.enableAutoSizing = false;
            descTmp.fontSizeMin = 28f;
            descTmp.fontSizeMax = 30f;

            var vitalSignsText = CreateText(patientInfoPanel.transform, "VitalSignsText", initialCleanVital, 28f, Vector2.zero, Vector2.zero, theme.deepTealLabel);
            var vitalTmp = vitalSignsText.GetComponent<TextMeshProUGUI>();
            vitalTmp.alignment = TextAlignmentOptions.MidlineLeft;
            vitalTmp.textWrappingMode = TextWrappingModes.Normal;
            vitalTmp.overflowMode = TextOverflowModes.Overflow;
            vitalTmp.enableAutoSizing = false;
            vitalTmp.fontSizeMin = 28f;
            vitalTmp.fontSizeMax = 28f;

            patientInfoPanel.SetActive(false);

            // Baris 3 Header: Bilah Progres
            GameObject progTrack = CreateUIPanel(topHeaderCard.transform, "ProgressBarTrack", theme.softBorder, "ui_progress_track");
            var trackLe = progTrack.AddComponent<LayoutElement>();
            trackLe.minHeight = 10f;
            trackLe.preferredHeight = 10f;
            var trackImg = progTrack.GetComponent<Image>();
            if (trackImg != null) trackImg.raycastTarget = false;

            GameObject progFill = CreateUIPanel(progTrack.transform, "ProgressBarFill", theme.primaryTeal, "ui_progress_fill");
            var fillRect = progFill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0.5f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = Vector2.zero;
            var fillImg = progFill.GetComponent<Image>();
            if (fillImg != null) fillImg.raycastTarget = false;

            // Banner Panduan Penempatan Kasur di Atas Meja/Lantai
            GameObject placementBanner = CreateUIPanel(clinicSafe.transform, "PlacementInstructionBanner", theme.neutralNavyButtonBg, "ui_pill_flat");
            var pbRect = placementBanner.GetComponent<RectTransform>();
            pbRect.anchorMin = new Vector2(0.5f, 0.5f);
            pbRect.anchorMax = new Vector2(0.5f, 0.5f);
            pbRect.pivot = new Vector2(0.5f, 0.5f);
            pbRect.anchoredPosition = new Vector2(0f, 220f);
            pbRect.sizeDelta = new Vector2(920f, 176f);
            var pbImg = placementBanner.GetComponent<Image>();
            if (pbImg != null) pbImg.raycastTarget = false;

            var bannerText = CreateText(placementBanner.transform, "BannerText",
                "<b><color=#FFDD66>MEMINDAI PERMUKAAN MEJA / LANTAI...</color></b>\nArahkan kamera ke meja datar yang terang & gerakkan HP perlahan",
                28f, Vector2.zero, new Vector2(880f, 156f), Color.white);
            var bannerTmp = bannerText.GetComponent<TextMeshProUGUI>();
            bannerTmp.alignment = TextAlignmentOptions.Center;
            bannerTmp.textWrappingMode = TextWrappingModes.Normal;
            bannerTmp.overflowMode = TextOverflowModes.Overflow;
            bannerTmp.enableAutoSizing = false;
            bannerTmp.fontSizeMin = 28f;
            bannerTmp.fontSizeMax = 28f;

            // Hubungkan banner ke arPlacement
            var arPlacementRef = Object.FindAnyObjectByType<ARTabletopPlacement>();
            if (arPlacementRef != null)
            {
                SetPrivateField(arPlacementRef, "placementInstructionBanner", placementBanner);
                EditorUtility.SetDirty(arPlacementRef);
            }

            // Banner Panduan Interaktif Drag & Drop Alat Medis di atas Drawer (Opsi C1 >= 28px)
            GameObject guideBanner = CreateUIPanel(clinicSafe.transform, "DrawerGuideBanner", theme.softYellowPlate, "ui_card_cream");
            var gbRt = guideBanner.GetComponent<RectTransform>();
            gbRt.anchorMin = new Vector2(0f, 0f);
            gbRt.anchorMax = new Vector2(1f, 0f);
            gbRt.pivot = new Vector2(0.5f, 0f);
            gbRt.anchoredPosition = new Vector2(0f, 348f);
            gbRt.sizeDelta = new Vector2(-32f, 80f);

            var gbHlg = guideBanner.AddComponent<HorizontalLayoutGroup>();
            gbHlg.padding = new RectOffset(14, 14, 8, 8);
            gbHlg.spacing = 12f;
            gbHlg.childAlignment = TextAnchor.MiddleLeft;
            gbHlg.childControlWidth = true;
            gbHlg.childControlHeight = true;
            gbHlg.childForceExpandWidth = false;
            gbHlg.childForceExpandHeight = false;
            var gbCsf = guideBanner.AddComponent<ContentSizeFitter>();
            gbCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            gbCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject guideIconObj = new GameObject("GuideIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            guideIconObj.transform.SetParent(guideBanner.transform, false);
            var giLe = guideIconObj.GetComponent<LayoutElement>();
            giLe.minWidth = 36f;
            giLe.preferredWidth = 36f;
            giLe.minHeight = 36f;
            giLe.preferredHeight = 36f;
            giLe.flexibleWidth = 0f;
            var giImg = guideIconObj.GetComponent<Image>();
            giImg.preserveAspect = true;
            giImg.raycastTarget = false;
            Sprite guideSp = Resources.Load<Sprite>("Icons/icon_menu_tangani_pasien");
            if (guideSp != null) giImg.sprite = guideSp;

            var guideText = CreateText(guideBanner.transform, "GuideText",
                "Tarik alat medis dari kotak ke luka pasien, atau sentuh alat lalu sentuh luka",
                28f, Vector2.zero, Vector2.zero, theme.primaryText);
            var guideTxtLe = guideText.AddComponent<LayoutElement>();
            guideTxtLe.flexibleWidth = 1f;
            var guideTmp = guideText.GetComponent<TextMeshProUGUI>();
            guideTmp.alignment = TextAlignmentOptions.MidlineLeft;
            guideTmp.textWrappingMode = TextWrappingModes.Normal;
            guideTmp.overflowMode = TextOverflowModes.Overflow;
            guideTmp.enableAutoSizing = false;
            guideTmp.fontSizeMin = 28f;
            guideTmp.fontSizeMax = 28f;
            guideBanner.SetActive(false);

            // Drawer Container di Bagian Bawah Layar (Opsi B2: 2 Kolom Scroll Vertikal >= 28px)
            GameObject drawerRoot = CreateUIPanel(clinicSafe.transform, "DrawerContainer", theme.backgroundCream, "ui_card_cream");
            var drawerRect = drawerRoot.GetComponent<RectTransform>();
            drawerRect.anchorMin = new Vector2(0f, 0f);
            drawerRect.anchorMax = new Vector2(1f, 0f);
            drawerRect.pivot = new Vector2(0.5f, 0f);
            drawerRect.anchoredPosition = new Vector2(0f, 0f);
            drawerRect.sizeDelta = new Vector2(0f, 340f);
            var drawerImg = drawerRoot.GetComponent<Image>();
            if (drawerImg != null) drawerImg.raycastTarget = false;
            drawerRoot.SetActive(false); // Mode awal adalah penempatan kasur AR (drawer belum muncul)

            // Strip Header Drawer Peralatan dengan HorizontalLayoutGroup
            GameObject drawerHeader = new GameObject("DrawerHeader", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            drawerHeader.transform.SetParent(drawerRoot.transform, false);
            var dHeadRect = drawerHeader.GetComponent<RectTransform>();
            dHeadRect.anchorMin = new Vector2(0f, 1f);
            dHeadRect.anchorMax = new Vector2(1f, 1f);
            dHeadRect.pivot = new Vector2(0.5f, 1f);
            dHeadRect.anchoredPosition = Vector2.zero;
            dHeadRect.sizeDelta = new Vector2(0f, 58f);

            var dhHlg = drawerHeader.GetComponent<HorizontalLayoutGroup>();
            dhHlg.padding = new RectOffset(18, 18, 4, 4);
            dhHlg.spacing = 12f;
            dhHlg.childAlignment = TextAnchor.MiddleCenter;
            dhHlg.childControlWidth = true;
            dhHlg.childControlHeight = true;
            dhHlg.childForceExpandWidth = false;
            dhHlg.childForceExpandHeight = true;

            var dLabel = CreateText(drawerHeader.transform, "DrawerLabel", "KOTAK OBAT", 28f, Vector2.zero, Vector2.zero, theme.primaryText);
            var dLabelLe = dLabel.AddComponent<LayoutElement>();
            dLabelLe.flexibleWidth = 1f;
            dLabelLe.minWidth = 160f;
            var dLabelTmp = dLabel.GetComponent<TextMeshProUGUI>();
            dLabelTmp.fontStyle = FontStyles.Bold;
            dLabelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            dLabelTmp.textWrappingMode = TextWrappingModes.NoWrap;
            dLabelTmp.enableAutoSizing = false;
            dLabelTmp.fontSizeMin = 28f;
            dLabelTmp.fontSizeMax = 28f;

            // Tombol Toggle Sembunyikan / Buka Drawer yang Jelas (>= 28px)
            GameObject btnToggleDrawer = CreateButton(drawerHeader.transform, "Btn_ToggleDrawer", "Tutup", Vector2.zero, new Vector2(146f, 48f), theme.neutralNavyButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            lockClinicBtnFont28(btnToggleDrawer, 28f);
            var btdLe = btnToggleDrawer.AddComponent<LayoutElement>();
            btdLe.minWidth = 140f;
            btdLe.preferredWidth = 146f;
            btdLe.flexibleWidth = 0f;

            // Tab Filter Kategori (Semua, Herbal, P3K) Label Pendek >= 28px
            GameObject filterTabsObj = new GameObject("FilterTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            filterTabsObj.transform.SetParent(drawerRoot.transform, false);
            var tabsRt = filterTabsObj.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.pivot = new Vector2(0.5f, 1f);
            tabsRt.anchoredPosition = new Vector2(0f, -60f);
            tabsRt.sizeDelta = new Vector2(-32f, 52f);

            var hlg = filterTabsObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.padding = new RectOffset(4, 4, 2, 2);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            GameObject tabAll = CreateButton(filterTabsObj.transform, "Tab_All", "Semua (10)", Vector2.zero, new Vector2(280f, 48f), theme.neutralNavyButtonBg, 28f, "ui_pill_flat", theme.pureWhite);
            GameObject tabHerbal = CreateButton(filterTabsObj.transform, "Tab_Herbal", "Herbal (3)", Vector2.zero, new Vector2(280f, 48f), theme.surfaceCardCream, 28f, "ui_pill_flat", theme.primaryText);
            GameObject tabP3K = CreateButton(filterTabsObj.transform, "Tab_P3K", "P3K (7)", Vector2.zero, new Vector2(280f, 48f), theme.surfaceCardCream, 28f, "ui_pill_flat", theme.primaryText);

            foreach (var tab in new[] { tabAll, tabHerbal, tabP3K })
            {
                lockClinicBtnFont28(tab, 28f);
                var le = tab.AddComponent<LayoutElement>();
                le.minWidth = 0f;
                le.minHeight = 48f;
                le.preferredWidth = 280f;
                le.preferredHeight = 48f;
                le.flexibleWidth = 1f;
                le.flexibleHeight = 0f;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(tabsRt);

            // ScrollView untuk Kontainer Grid Bahan & Alat
            GameObject scrollObj = new GameObject("DrawerScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
            scrollObj.transform.SetParent(drawerRoot.transform, false);
            var sRt = scrollObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.offsetMin = new Vector2(16f, 6f);
            sRt.offsetMax = new Vector2(-16f, -114f);

            var sImg = scrollObj.GetComponent<Image>();
            sImg.color = Color.clear;

            var scroll = scrollObj.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 25f;

            // Kontainer Grid 2 Kolom untuk Tombol Bahan & Alat
            GameObject gridContainer = new GameObject("DrawerGrid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            gridContainer.transform.SetParent(scrollObj.transform, false);
            var gridRect = gridContainer.GetComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0f, 1f);
            gridRect.anchorMax = new Vector2(1f, 1f);
            gridRect.pivot = new Vector2(0.5f, 1f);
            gridRect.anchoredPosition = Vector2.zero;
            gridRect.sizeDelta = new Vector2(0f, 0f);

            var drawerCsf = gridContainer.GetComponent<ContentSizeFitter>();
            drawerCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            drawerCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var grid = gridContainer.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(440f, 148f);
            grid.spacing = new Vector2(12f, 10f);
            grid.padding = new RectOffset(4, 4, 4, 10);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2; // 2 Kolom jelas & nyaman

            scroll.content = gridRect;
            scroll.viewport = sRt;

            // Card Kontrol Cepat Rotasi, Hadap, & Pindah Kasur (Sisi Kanan Layar - Nonaktif Default)
            GameObject bedControlCard = CreateUIPanel(clinicSafe.transform, "BedRotationControls", theme.surfaceCardCream, "ui_card_cream");
            var bcRect = bedControlCard.GetComponent<RectTransform>();
            bcRect.anchorMin = new Vector2(1f, 0.5f);
            bcRect.anchorMax = new Vector2(1f, 0.5f);
            bcRect.pivot = new Vector2(1f, 0.5f);
            bcRect.anchoredPosition = new Vector2(-20f, 20f);
            bcRect.sizeDelta = new Vector2(300f, 340f);
            var bcImg = bedControlCard.GetComponent<Image>();
            if (bcImg != null) bcImg.raycastTarget = false;
            bedControlCard.SetActive(false); // Mode awal adalah penempatan kasur AR

            var labelRotObj = CreateText(bedControlCard.transform, "LabelRot", "KONTROL KASUR", 28f, new Vector2(0f, 134f), new Vector2(280f, 36f), theme.primaryText);
            var lrTmp = labelRotObj.GetComponent<TextMeshProUGUI>();
            lrTmp.fontStyle = FontStyles.Bold;
            lrTmp.enableAutoSizing = false;
            lrTmp.fontSizeMin = 28f;
            lrTmp.fontSizeMax = 28f;

            GameObject btnRotL = CreateButton(bedControlCard.transform, "Btn_PutarKiri", "Kiri (-45°)", new Vector2(0f, 74f), new Vector2(268f, 56f), theme.neutralNavyButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            GameObject btnRotR = CreateButton(bedControlCard.transform, "Btn_PutarKanan", "Kanan (+45°)", new Vector2(0f, 12f), new Vector2(268f, 56f), theme.neutralNavyButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            GameObject btnResetOri = CreateButton(bedControlCard.transform, "Btn_HadapKamera", "Hadap Depan", new Vector2(0f, -50f), new Vector2(268f, 56f), theme.neutralNavyButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            GameObject btnRelocate = CreateButton(bedControlCard.transform, "Btn_PindahKasur", "Pindah Kasur", new Vector2(0f, -112f), new Vector2(268f, 56f), theme.primaryButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            lockClinicBtnFont28(btnRotL, 28f);
            lockClinicBtnFont28(btnRotR, 28f);
            lockClinicBtnFont28(btnResetOri, 28f);
            lockClinicBtnFont28(btnRelocate, 28f);

            var treatmentUI = clinicHUD.AddComponent<TreatmentUIController>();
            SetPrivateField(treatmentUI, "caseTitleText", clinicTitle.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "caseDescriptionText", clinicDesc.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "progressStepText", clinicProg.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "vitalSignsText", vitalSignsText.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "caseBadgePill", caseBadgePill);
            SetPrivateField(treatmentUI, "caseBadgePillText", cblTmp);
            SetPrivateField(treatmentUI, "stepProgressFillBar", progFill.GetComponent<Image>());
            SetPrivateField(treatmentUI, "patientAvatarImage", avImage);
            SetPrivateField(treatmentUI, "drawerContainer", drawerRoot);
            SetPrivateField(treatmentUI, "bedRotationControls", bedControlCard);
            SetPrivateField(treatmentUI, "placementBanner", placementBanner);
            SetPrivateField(treatmentUI, "drawerItemContainer", gridContainer.transform);
            SetPrivateField(treatmentUI, "backToMainMenuButton", btnBackClinic.GetComponent<Button>());
            SetPrivateField(treatmentUI, "interactiveGuideBanner", guideBanner);
            SetPrivateField(treatmentUI, "interactiveGuideText", guideText.GetComponent<TextMeshProUGUI>());

            // ==========================================
            // 4.1 Modal Pengantar Cerita Kasus (Design System C-1, LayoutGroup + ScrollRect Anti-Tumpuk)
            // ==========================================
            GameObject caseIntroModal = CreateUIPanel(canvasObj.transform, "Modal_CaseStoryIntro", theme.modalOverlayScrim);
            caseIntroModal.SetActive(false);
            GameObject caseIntroSafe = CreateSafeAreaContainer(caseIntroModal.transform);

            GameObject introCard = CreateUIPanel(caseIntroSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var introCardRt = introCard.GetComponent<RectTransform>();
            introCardRt.anchorMin = Vector2.zero;
            introCardRt.anchorMax = Vector2.one;
            introCardRt.offsetMin = new Vector2(36f, 44f);
            introCardRt.offsetMax = new Vector2(-36f, -44f);
            var introCardVlg = introCard.AddComponent<VerticalLayoutGroup>();
            introCardVlg.padding = new RectOffset(24, 24, 24, 24);
            introCardVlg.spacing = 14f;
            introCardVlg.childAlignment = TextAnchor.UpperCenter;
            introCardVlg.childControlWidth = true;
            introCardVlg.childControlHeight = true;
            introCardVlg.childForceExpandWidth = true;
            introCardVlg.childForceExpandHeight = false;

            var introTitleTmp = CreateText(introCard.transform, "IntroTitle", "PASIEN BARU DI RUANG UKS", 34f, Vector2.zero, Vector2.zero, theme.deepTealLabel);
            var itTmp = introTitleTmp.GetComponent<TextMeshProUGUI>();
            itTmp.fontStyle = FontStyles.Bold;
            itTmp.textWrappingMode = TextWrappingModes.Normal;

            // Baris Pemilih Kasus Pasien (Doni / Siti / Budi)
            GameObject caseSwitcherRow = new GameObject("CaseSwitcherRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            caseSwitcherRow.transform.SetParent(introCard.transform, false);
            var csrHlg = caseSwitcherRow.GetComponent<HorizontalLayoutGroup>();
            csrHlg.spacing = 10f;
            csrHlg.childControlWidth = true;
            csrHlg.childControlHeight = true;
            csrHlg.childForceExpandWidth = true;
            csrHlg.childForceExpandHeight = true;
            var csrLe = caseSwitcherRow.GetComponent<LayoutElement>();
            csrLe.minHeight = 64f;
            csrLe.preferredHeight = 68f;
            csrLe.flexibleHeight = 0f;

            CreateButton(caseSwitcherRow.transform, "Btn_CaseDoni", "Doni", Vector2.zero, new Vector2(265f, 64f), theme.primaryButtonBg, 28f, "ui_pill_flat", theme.pureWhite);
            CreateButton(caseSwitcherRow.transform, "Btn_CaseSiti", "Siti", Vector2.zero, new Vector2(265f, 64f), theme.backgroundCream, 28f, "ui_pill_flat", theme.primaryText);
            CreateButton(caseSwitcherRow.transform, "Btn_CaseBudi", "Budi", Vector2.zero, new Vector2(265f, 64f), theme.backgroundCream, 28f, "ui_pill_flat", theme.primaryText);

            // ScrollView konten cerita & misi kasus
            GameObject introScrollObj = new GameObject("IntroScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            introScrollObj.transform.SetParent(introCard.transform, false);
            var introScrollLe = introScrollObj.GetComponent<LayoutElement>();
            introScrollLe.flexibleHeight = 1f;
            introScrollLe.minHeight = 220f;
            introScrollObj.GetComponent<Image>().color = Color.clear;
            var introScroll = introScrollObj.GetComponent<ScrollRect>();
            introScroll.horizontal = false; introScroll.vertical = true; introScroll.scrollSensitivity = 28f;

            GameObject introVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            introVp.transform.SetParent(introScrollObj.transform, false);
            var ivpRt = introVp.GetComponent<RectTransform>();
            ivpRt.anchorMin = Vector2.zero; ivpRt.anchorMax = Vector2.one;
            ivpRt.offsetMin = Vector2.zero; ivpRt.offsetMax = Vector2.zero;
            introVp.GetComponent<Image>().color = Color.clear;

            GameObject introContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            introContent.transform.SetParent(introVp.transform, false);
            var icContentRt = introContent.GetComponent<RectTransform>();
            icContentRt.anchorMin = new Vector2(0f, 1f); icContentRt.anchorMax = new Vector2(1f, 1f);
            icContentRt.pivot = new Vector2(0.5f, 1f);
            icContentRt.anchoredPosition = Vector2.zero; icContentRt.sizeDelta = Vector2.zero;
            var icContentVlg = introContent.GetComponent<VerticalLayoutGroup>();
            icContentVlg.padding = new RectOffset(6, 6, 6, 12);
            icContentVlg.spacing = 16f;
            icContentVlg.childAlignment = TextAnchor.UpperCenter;
            icContentVlg.childControlWidth = true; icContentVlg.childControlHeight = true;
            icContentVlg.childForceExpandWidth = true; icContentVlg.childForceExpandHeight = false;
            var icContentCsf = introContent.GetComponent<ContentSizeFitter>();
            icContentCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            introScroll.viewport = ivpRt;
            introScroll.content = icContentRt;

            GameObject avRowIntro = new GameObject("AvatarRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            avRowIntro.transform.SetParent(introContent.transform, false);
            var ariLe = avRowIntro.GetComponent<LayoutElement>();
            ariLe.minHeight = 160f; ariLe.preferredHeight = 160f; ariLe.flexibleHeight = 0f;
            var ariHlg = avRowIntro.GetComponent<HorizontalLayoutGroup>();
            ariHlg.childAlignment = TextAnchor.MiddleCenter;
            ariHlg.childControlWidth = true; ariHlg.childControlHeight = true;
            ariHlg.childForceExpandWidth = false; ariHlg.childForceExpandHeight = false;

            GameObject avPlateIntro = CreateUIPanel(avRowIntro.transform, "AvatarPlate", theme.softTealPlate, "ui_card_cream");
            var avpLe = avPlateIntro.AddComponent<LayoutElement>();
            avpLe.minWidth = 156f; avpLe.preferredWidth = 156f;
            avpLe.minHeight = 156f; avpLe.preferredHeight = 156f;

            GameObject avIconIntro = new GameObject("AvatarIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            avIconIntro.transform.SetParent(avPlateIntro.transform, false);
            var aviRt = avIconIntro.GetComponent<RectTransform>();
            aviRt.anchorMin = Vector2.zero; aviRt.anchorMax = Vector2.one;
            aviRt.offsetMin = new Vector2(8, 8); aviRt.offsetMax = new Vector2(-8, -8);
            var aviImg = avIconIntro.GetComponent<Image>();
            aviImg.preserveAspect = true;
            Sprite avSp = Resources.Load<Sprite>("Icons/icon_avatar_doni");
            if (avSp != null) aviImg.sprite = avSp;

            var introNameTxt = CreateText(introContent.transform, "PatientNameBadge", "DONI (Siswa SD)", 34f, Vector2.zero, Vector2.zero, theme.primaryText);
            introNameTxt.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            string initialStoryText = defaultCaseAsset != null ? $"<b>Apa yang terjadi?</b>\n{defaultCaseAsset.IncidentStory}" : "";
            string initialMissionText = defaultCaseAsset != null ? $"<b>Misi Dokter Cilik:</b>\n{defaultCaseAsset.MissionChecklist}" : "";
            string initialCompletionNote = defaultCaseAsset != null ? defaultCaseAsset.CorrectCompletionNote : "Di Dunia Nyata:\nLakukan pertolongan pertama dengan bersih dan tenang, serta rujuk ke guru UKS atau Puskesmas bila kondisi memburuk.";

            GameObject storyBox = CreateUIPanel(introContent.transform, "StoryBox", theme.backgroundCream, "ui_card_cream");
            var sbVlg = storyBox.AddComponent<VerticalLayoutGroup>();
            sbVlg.padding = new RectOffset(20, 20, 16, 16);
            sbVlg.childControlWidth = true; sbVlg.childControlHeight = true; sbVlg.childForceExpandWidth = true;
            var introStoryTxt = CreateText(storyBox.transform, "IncidentStoryText", initialStoryText, 32f, Vector2.zero, Vector2.zero, theme.primaryText);
            var istTmp = introStoryTxt.GetComponent<TextMeshProUGUI>();
            istTmp.alignment = TextAlignmentOptions.TopLeft;
            istTmp.textWrappingMode = TextWrappingModes.Normal;
            istTmp.overflowMode = TextOverflowModes.Overflow;
            istTmp.lineSpacing = 6f;

            GameObject missionBox = CreateUIPanel(introContent.transform, "MissionBox", theme.softGreenPlate, "ui_card_cream");
            var mbVlg = missionBox.AddComponent<VerticalLayoutGroup>();
            mbVlg.padding = new RectOffset(20, 20, 16, 16);
            mbVlg.childControlWidth = true; mbVlg.childControlHeight = true; mbVlg.childForceExpandWidth = true;
            var introMissionTxt = CreateText(missionBox.transform, "MissionChecklistText", initialMissionText, 32f, Vector2.zero, Vector2.zero, theme.successTextGreen);
            var imtTmp = introMissionTxt.GetComponent<TextMeshProUGUI>();
            imtTmp.alignment = TextAlignmentOptions.TopLeft;
            imtTmp.textWrappingMode = TextWrappingModes.Normal;
            imtTmp.overflowMode = TextOverflowModes.Overflow;
            imtTmp.lineSpacing = 6f;

            GameObject btnStartIntro = CreateButton(introCard.transform, "Btn_StartTreatment", "Mulai Rawat Doni >", Vector2.zero, new Vector2(580, 92), theme.primaryButtonBg, 30f, "ui_button_tactile", theme.pureWhite);
            var bsiLe = btnStartIntro.AddComponent<LayoutElement>();
            bsiLe.minHeight = 86f; bsiLe.preferredHeight = 94f; bsiLe.flexibleHeight = 0f;

            SetPrivateField(treatmentUI, "caseIntroModal", caseIntroModal);
            SetPrivateField(treatmentUI, "introTitleText", introTitleTmp.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "introPatientNameText", introNameTxt.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "introStoryText", introStoryTxt.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "introMissionText", introMissionTxt.GetComponent<TextMeshProUGUI>());
            SetPrivateField(treatmentUI, "introAvatarImage", aviImg);
            SetPrivateField(treatmentUI, "introStartButton", btnStartIntro.GetComponent<Button>());

            // Hubungkan treatmentUI ke PatientTreatmentController
            var treatmentCtrl = Object.FindAnyObjectByType<PatientTreatmentController>();
            if (treatmentCtrl != null)
            {
                SetPrivateField(treatmentCtrl, "uiController", treatmentUI);
                SetPrivateField(treatmentUI, "treatmentController", treatmentCtrl);
                EditorUtility.SetDirty(treatmentCtrl);
                EditorUtility.SetDirty(treatmentUI);
            }

            // ==========================================
            // 5. Modal Kasus Selesai (Design System C-1 Terang, Tanpa Tag Kurung Siku, Scrollable 32 px)
            // ==========================================
            GameObject caseCompletedModal = CreateUIPanel(canvasObj.transform, "Modal_CaseCompleted", theme.modalOverlayScrim);
            caseCompletedModal.SetActive(false);
            GameObject caseCompletedSafe = CreateSafeAreaContainer(caseCompletedModal.transform);
            GameObject compCard = CreateUIPanel(caseCompletedSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var ccRt = compCard.GetComponent<RectTransform>();
            ccRt.anchorMin = Vector2.zero;
            ccRt.anchorMax = Vector2.one;
            ccRt.offsetMin = new Vector2(36f, 60f);
            ccRt.offsetMax = new Vector2(-36f, -60f);

            var ccVlg = compCard.AddComponent<VerticalLayoutGroup>();
            ccVlg.padding = new RectOffset(28, 28, 28, 28);
            ccVlg.spacing = 16f;
            ccVlg.childAlignment = TextAnchor.UpperCenter;
            ccVlg.childControlWidth = true; ccVlg.childControlHeight = true;
            ccVlg.childForceExpandWidth = true; ccVlg.childForceExpandHeight = false;

            GameObject starRow = new GameObject("BadgeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            starRow.transform.SetParent(compCard.transform, false);
            var srLe = starRow.GetComponent<LayoutElement>();
            srLe.minHeight = 60f; srLe.preferredHeight = 64f; srLe.flexibleHeight = 0f;
            var srHlg = starRow.GetComponent<HorizontalLayoutGroup>();
            srHlg.spacing = 12f;
            srHlg.childAlignment = TextAnchor.MiddleCenter;
            srHlg.childControlWidth = true; srHlg.childControlHeight = true;
            srHlg.childForceExpandWidth = false; srHlg.childForceExpandHeight = false;

            GameObject starPill = CreateUIPanel(starRow.transform, "StarRatingPill", theme.highlightYellow, "ui_pill_flat");
            var spHlg = starPill.AddComponent<HorizontalLayoutGroup>();
            spHlg.padding = new RectOffset(20, 20, 8, 8);
            spHlg.childControlWidth = true; spHlg.childControlHeight = true;
            var starTxt = CreateText(starPill.transform, "StarRating", "PRESTASI SEMPURNA", 28, Vector2.zero, Vector2.zero, theme.primaryText);
            starTxt.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject docPill = CreateUIPanel(starRow.transform, "BadgeDoctorPill", theme.successButtonBg, "ui_pill_flat");
            var dpHlg = docPill.AddComponent<HorizontalLayoutGroup>();
            dpHlg.padding = new RectOffset(20, 20, 8, 8);
            dpHlg.childControlWidth = true; dpHlg.childControlHeight = true;
            var docTxt = CreateText(docPill.transform, "BadgeDoctor", "DOKTER CILIK TELADAN", 28, Vector2.zero, Vector2.zero, theme.pureWhite);
            docTxt.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            var compTitle = CreateText(compCard.transform, "CompTitle", "PASIEN PULIH & SEMBUH TOTAL!", 34, Vector2.zero, Vector2.zero, theme.primaryText);
            var compTitleTmp = compTitle.GetComponent<TextMeshProUGUI>();
            compTitleTmp.fontStyle = FontStyles.Bold;
            compTitleTmp.textWrappingMode = TextWrappingModes.Normal;

            GameObject compScrollObj = new GameObject("CompletionScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            compScrollObj.transform.SetParent(compCard.transform, false);
            var csLe = compScrollObj.GetComponent<LayoutElement>();
            csLe.flexibleHeight = 1f; csLe.minHeight = 200f;
            compScrollObj.GetComponent<Image>().color = Color.clear;
            var compScroll = compScrollObj.GetComponent<ScrollRect>();
            compScroll.horizontal = false; compScroll.vertical = true; compScroll.scrollSensitivity = 28f;

            GameObject compVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            compVp.transform.SetParent(compScrollObj.transform, false);
            var cvpRt = compVp.GetComponent<RectTransform>();
            cvpRt.anchorMin = Vector2.zero; cvpRt.anchorMax = Vector2.one;
            cvpRt.offsetMin = Vector2.zero; cvpRt.offsetMax = Vector2.zero;
            compVp.GetComponent<Image>().color = Color.clear;

            GameObject compBox = CreateUIPanel(compVp.transform, "NoteBox", theme.softGreenPlate, "ui_card_cream");
            var cboxRt = compBox.GetComponent<RectTransform>();
            cboxRt.anchorMin = new Vector2(0f, 1f); cboxRt.anchorMax = new Vector2(1f, 1f);
            cboxRt.pivot = new Vector2(0.5f, 1f);
            cboxRt.anchoredPosition = Vector2.zero; cboxRt.sizeDelta = Vector2.zero;
            var cboxVlg = compBox.AddComponent<VerticalLayoutGroup>();
            cboxVlg.padding = new RectOffset(22, 22, 20, 20);
            cboxVlg.childControlWidth = true; cboxVlg.childControlHeight = true; cboxVlg.childForceExpandWidth = true;
            var cboxCsf = compBox.AddComponent<ContentSizeFitter>();
            cboxCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            compScroll.viewport = cvpRt;
            compScroll.content = cboxRt;

            var compNoteObj = CreateText(compBox.transform, "CompletionNoteText", initialCompletionNote, 32, Vector2.zero, Vector2.zero, theme.primaryText);
            var cnTmp = compNoteObj.GetComponent<TextMeshProUGUI>();
            cnTmp.alignment = TextAlignmentOptions.TopLeft;
            cnTmp.textWrappingMode = TextWrappingModes.Normal;
            cnTmp.overflowMode = TextOverflowModes.Overflow;
            cnTmp.lineSpacing = 6f;

            var btnNextCase = CreateButton(compCard.transform, "Btn_NextCase", "Rawat Pasien Berikutnya", Vector2.zero, new Vector2(580, 92), theme.primaryButtonBg, 30, "ui_button_tactile", theme.pureWhite);
            var bncLe = btnNextCase.AddComponent<LayoutElement>();
            bncLe.minHeight = 86f; bncLe.preferredHeight = 92f;

            var btnMenuComp = CreateButton(compCard.transform, "Btn_MenuFromCompleted", "Kembali ke Menu Utama", Vector2.zero, new Vector2(580, 86), theme.backgroundCream, 28, "ui_button_tactile", theme.primaryText);
            var bmcLe = btnMenuComp.AddComponent<LayoutElement>();
            bmcLe.minHeight = 80f; bmcLe.preferredHeight = 86f;

            // ==========================================
            // 6. Modal Detail Bahan saat Dikoleksi (Design System C-1 Hangat, Layout Tahap B Dipertahankan)
            // ==========================================
            GameObject itemCollectedModal = CreateUIPanel(canvasObj.transform, "Modal_ItemCollectedPopup", theme.modalOverlayScrim);
            itemCollectedModal.SetActive(false);
            GameObject itemCollectedSafe = CreateSafeAreaContainer(itemCollectedModal.transform);
            GameObject itemCard = CreateUIPanel(itemCollectedSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var icRt = itemCard.GetComponent<RectTransform>();
            icRt.anchorMin = Vector2.zero;
            icRt.anchorMax = Vector2.one;
            icRt.offsetMin = new Vector2(36f, 44f);
            icRt.offsetMax = new Vector2(-36f, -44f);

            var cardVlg = itemCard.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(24, 24, 24, 24);
            cardVlg.spacing = 18f;
            cardVlg.childAlignment = TextAnchor.UpperCenter;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            var itemPopupUI = itemCollectedModal.AddComponent<ItemCollectedPopupUI>();
            SetPrivateField(itemPopupUI, "popupRoot", itemCollectedModal);

            // Area Scroll Vertikal untuk Konten Informasi Bahan
            GameObject infoScrollObj = new GameObject("InfoScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            infoScrollObj.transform.SetParent(itemCard.transform, false);
            var infoScrollLe = infoScrollObj.GetComponent<LayoutElement>();
            infoScrollLe.flexibleHeight = 1f;
            infoScrollLe.minHeight = 220f;
            infoScrollObj.GetComponent<Image>().color = Color.clear;

            var infoScroll = infoScrollObj.GetComponent<ScrollRect>();
            infoScroll.horizontal = false;
            infoScroll.vertical = true;
            infoScroll.movementType = ScrollRect.MovementType.Elastic;
            infoScroll.elasticity = 0.1f;
            infoScroll.scrollSensitivity = 30f;

            GameObject infoVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            infoVp.transform.SetParent(infoScrollObj.transform, false);
            var infoVpRt = infoVp.GetComponent<RectTransform>();
            infoVpRt.anchorMin = Vector2.zero;
            infoVpRt.anchorMax = Vector2.one;
            infoVpRt.offsetMin = Vector2.zero;
            infoVpRt.offsetMax = Vector2.zero;
            infoVp.GetComponent<Image>().color = Color.clear;

            GameObject infoContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            infoContent.transform.SetParent(infoVp.transform, false);
            var infoCntRt = infoContent.GetComponent<RectTransform>();
            infoCntRt.anchorMin = new Vector2(0f, 1f);
            infoCntRt.anchorMax = new Vector2(1f, 1f);
            infoCntRt.pivot = new Vector2(0.5f, 1f);
            infoCntRt.anchoredPosition = Vector2.zero;
            infoCntRt.sizeDelta = Vector2.zero;

            var icVlg = infoContent.GetComponent<VerticalLayoutGroup>();
            icVlg.padding = new RectOffset(10, 10, 8, 16);
            icVlg.spacing = 18f;
            icVlg.childAlignment = TextAnchor.UpperCenter;
            icVlg.childControlWidth = true;
            icVlg.childControlHeight = true;
            icVlg.childForceExpandWidth = true;
            icVlg.childForceExpandHeight = false;

            var icCsf = infoContent.GetComponent<ContentSizeFitter>();
            icCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            icCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            infoScroll.viewport = infoVpRt;
            infoScroll.content = infoCntRt;

            // 1. Ikon Bahan Tetap di Atas (220 x 220 px)
            GameObject iconRow = new GameObject("IconRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            iconRow.transform.SetParent(infoContent.transform, false);
            var iconRowHlg = iconRow.GetComponent<HorizontalLayoutGroup>();
            iconRowHlg.childAlignment = TextAnchor.MiddleCenter;
            iconRowHlg.childControlWidth = false;
            iconRowHlg.childControlHeight = false;
            iconRowHlg.childForceExpandWidth = false;
            iconRowHlg.childForceExpandHeight = false;

            GameObject icIconPlate = CreateUIPanel(iconRow.transform, "IconPlate", theme.softTealPlate, "ui_card_cream");
            var icPlateRt = icIconPlate.GetComponent<RectTransform>();
            icPlateRt.sizeDelta = new Vector2(220f, 220f);
            var icPlateLe = icIconPlate.AddComponent<LayoutElement>();
            icPlateLe.minWidth = 220f;
            icPlateLe.preferredWidth = 220f;
            icPlateLe.minHeight = 220f;
            icPlateLe.preferredHeight = 220f;
            icPlateLe.flexibleWidth = 0f;
            icPlateLe.flexibleHeight = 0f;

            GameObject icIconObj = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            icIconObj.transform.SetParent(icIconPlate.transform, false);
            var icIconRt = icIconObj.GetComponent<RectTransform>();
            icIconRt.anchorMin = Vector2.zero;
            icIconRt.anchorMax = Vector2.one;
            icIconRt.offsetMin = new Vector2(12f, 12f);
            icIconRt.offsetMax = new Vector2(-12f, -12f);
            var icIconImg = icIconObj.GetComponent<Image>();
            icIconImg.preserveAspect = true;
            icIconImg.raycastTarget = false;

            // 2. Nama Bahan Besar
            var itemNameTxt = CreateText(infoContent.transform, "ItemNameText", "Nama Bahan", 46f, Vector2.zero, Vector2.zero, theme.primaryText);
            var itemNameTmp = itemNameTxt.GetComponent<TextMeshProUGUI>();
            itemNameTmp.fontStyle = FontStyles.Bold;
            itemNameTmp.textWrappingMode = TextWrappingModes.Normal;
            itemNameTmp.overflowMode = TextOverflowModes.Overflow;

            // 3. Badge Kategori (Pill C-1)
            GameObject catBadgeRow = new GameObject("CategoryBadgeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            catBadgeRow.transform.SetParent(infoContent.transform, false);
            var cbrHlg = catBadgeRow.GetComponent<HorizontalLayoutGroup>();
            cbrHlg.childAlignment = TextAnchor.MiddleCenter;
            cbrHlg.childControlWidth = true;
            cbrHlg.childControlHeight = true;
            cbrHlg.childForceExpandWidth = false;
            cbrHlg.childForceExpandHeight = false;

            GameObject catBadgePill = CreateUIPanel(catBadgeRow.transform, "CategoryBadge", theme.badgeHerbalBg, "ui_pill_flat");
            var cbpHlg = catBadgePill.AddComponent<HorizontalLayoutGroup>();
            cbpHlg.padding = new RectOffset(24, 24, 10, 10);
            cbpHlg.childAlignment = TextAnchor.MiddleCenter;
            cbpHlg.childControlWidth = true;
            cbpHlg.childControlHeight = true;

            var itemCategoryTxt = CreateText(catBadgePill.transform, "CategoryBadgeText", "Tanaman Obat Herbal Nusantara", 32f, Vector2.zero, Vector2.zero, theme.badgeHerbalText);
            var itemCatTmp = itemCategoryTxt.GetComponent<TextMeshProUGUI>();
            itemCatTmp.fontStyle = FontStyles.Bold;
            itemCatTmp.textWrappingMode = TextWrappingModes.Normal;
            itemCatTmp.overflowMode = TextOverflowModes.Overflow;

            // 4. Teks Kegunaan (Minimal 32 px)
            GameObject usageBox = CreateUIPanel(infoContent.transform, "UsageBox", theme.backgroundCream, "ui_card_cream");
            var ubVlg = usageBox.AddComponent<VerticalLayoutGroup>();
            ubVlg.padding = new RectOffset(20, 20, 16, 16);
            ubVlg.childControlWidth = true;
            ubVlg.childControlHeight = true;
            ubVlg.childForceExpandWidth = true;
            var itemBasicUsageTxt = CreateText(usageBox.transform, "BasicUsageText", "<b>Kegunaan:</b>\n...", 32f, Vector2.zero, Vector2.zero, theme.primaryText);
            var ibuTmp = itemBasicUsageTxt.GetComponent<TextMeshProUGUI>();
            ibuTmp.alignment = TextAlignmentOptions.TopLeft;
            ibuTmp.textWrappingMode = TextWrappingModes.Normal;
            ibuTmp.overflowMode = TextOverflowModes.Overflow;
            ibuTmp.lineSpacing = 6f;

            // 5. Kotak Peringatan Medis (Latar Merah Lembut, Ikon Peringatan Sprite, Minimal 32 px)
            GameObject warningBox = CreateUIPanel(infoContent.transform, "WarningBox", theme.softWarningPlate, "ui_card_cream");
            var wbHlg = warningBox.AddComponent<HorizontalLayoutGroup>();
            wbHlg.padding = new RectOffset(20, 20, 16, 16);
            wbHlg.spacing = 14f;
            wbHlg.childAlignment = TextAnchor.UpperLeft;
            wbHlg.childControlWidth = true;
            wbHlg.childControlHeight = true;
            wbHlg.childForceExpandWidth = false;
            wbHlg.childForceExpandHeight = false;

            GameObject warnIconObj = new GameObject("WarningIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            warnIconObj.transform.SetParent(warningBox.transform, false);
            var wiLe = warnIconObj.GetComponent<LayoutElement>();
            wiLe.minWidth = 38f;
            wiLe.preferredWidth = 38f;
            wiLe.minHeight = 38f;
            wiLe.preferredHeight = 38f;
            wiLe.flexibleWidth = 0f;
            wiLe.flexibleHeight = 0f;
            var wiImg = warnIconObj.GetComponent<Image>();
            wiImg.sprite = Resources.Load<Sprite>("UI/ui_icon_warning");
            wiImg.preserveAspect = true;
            wiImg.color = theme.warningTitleRed;
            wiImg.raycastTarget = false;

            var itemWarningTxt = CreateText(warningBox.transform, "LimitationWarningText", "<b>Kapan Tidak Cukup / Harus ke Dokter:</b>\n...", 32f, Vector2.zero, Vector2.zero, theme.warningTitleRed);
            var iwLe = itemWarningTxt.AddComponent<LayoutElement>();
            iwLe.flexibleWidth = 1f;
            iwLe.minWidth = 180f;
            var iwTmp = itemWarningTxt.GetComponent<TextMeshProUGUI>();
            iwTmp.alignment = TextAlignmentOptions.TopLeft;
            iwTmp.textWrappingMode = TextWrappingModes.Normal;
            iwTmp.overflowMode = TextOverflowModes.Overflow;
            iwTmp.lineSpacing = 6f;

            // 6. Bagian "Di Dunia Nyata" (Minimal 32 px)
            GameObject realWorldBox = CreateUIPanel(infoContent.transform, "RealWorldBox", theme.softTealPlate, "ui_card_cream");
            var rwbVlg = realWorldBox.AddComponent<VerticalLayoutGroup>();
            rwbVlg.padding = new RectOffset(20, 20, 16, 16);
            rwbVlg.childControlWidth = true;
            rwbVlg.childControlHeight = true;
            rwbVlg.childForceExpandWidth = true;
            var itemUsageTxt = CreateText(realWorldBox.transform, "RealWorldUsageText", "<b>Di Dunia Nyata:</b>\n...", 32f, Vector2.zero, Vector2.zero, theme.primaryText);
            var iruTmp = itemUsageTxt.GetComponent<TextMeshProUGUI>();
            iruTmp.alignment = TextAlignmentOptions.TopLeft;
            iruTmp.textWrappingMode = TextWrappingModes.Normal;
            iruTmp.overflowMode = TextOverflowModes.Overflow;
            iruTmp.lineSpacing = 6f;

            // 7. Tombol Footer Terpisah di Bawah Card (Tombol Primer C-1)
            GameObject btnCloseItemPopup = CreateButton(itemCard.transform, "Btn_ClosePopup", "Simpan & Lanjut Mencari >", Vector2.zero, new Vector2(540, 94), theme.primaryButtonBg, 32, "ui_button_tactile", theme.pureWhite);
            var bcpLe = btnCloseItemPopup.AddComponent<LayoutElement>();
            bcpLe.minHeight = 88f;
            bcpLe.preferredHeight = 96f;
            bcpLe.flexibleHeight = 0f;

            SetPrivateField(itemPopupUI, "itemIcon", icIconImg);
            SetPrivateField(itemPopupUI, "itemNameText", itemNameTmp);
            SetPrivateField(itemPopupUI, "categoryBadgeText", itemCatTmp);
            SetPrivateField(itemPopupUI, "basicUsageText", ibuTmp);
            SetPrivateField(itemPopupUI, "realWorldUsageText", iruTmp);
            SetPrivateField(itemPopupUI, "limitationWarningText", iwTmp);
            SetPrivateField(itemPopupUI, "contentScrollRect", infoScroll);
            SetPrivateField(itemPopupUI, "closeButton", btnCloseItemPopup.GetComponent<Button>());

            // Hubungkan itemPopupUI ke ARInteractionHandler
            var arInteraction = Object.FindAnyObjectByType<ARInteractionHandler>();
            if (arInteraction != null)
            {
                SetPrivateField(arInteraction, "itemInfoPopup", itemPopupUI);
                SetPrivateField(arInteraction, "treatmentDrawerPanel", drawerRoot);
                SetPrivateField(arInteraction, "drawerButtonsContainer", drawerRoot.transform);
                EditorUtility.SetDirty(arInteraction);
            }

            // ==========================================
            // 7. Modal Peringatan Medis Edukasi (Design System C-1 Terang, Tanpa Kurung Siku, 32 px)
            // ==========================================
            GameObject mistakeModal = CreateUIPanel(canvasObj.transform, "Modal_MedicalMistakeWarning", theme.modalOverlayScrim);
            mistakeModal.SetActive(false);
            GameObject mistakeSafe = CreateSafeAreaContainer(mistakeModal.transform);
            GameObject mistakeCard = CreateUIPanel(mistakeSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var mcRt = mistakeCard.GetComponent<RectTransform>();
            mcRt.anchorMin = new Vector2(0.5f, 0.5f);
            mcRt.anchorMax = new Vector2(0.5f, 0.5f);
            mcRt.pivot = new Vector2(0.5f, 0.5f);
            mcRt.anchoredPosition = Vector2.zero;
            mcRt.sizeDelta = new Vector2(940f, 760f);

            var mcVlg = mistakeCard.AddComponent<VerticalLayoutGroup>();
            mcVlg.padding = new RectOffset(28, 28, 28, 28);
            mcVlg.spacing = 18f;
            mcVlg.childAlignment = TextAnchor.UpperCenter;
            mcVlg.childControlWidth = true; mcVlg.childControlHeight = true;
            mcVlg.childForceExpandWidth = true; mcVlg.childForceExpandHeight = false;

            var mistakeDialog = mistakeModal.AddComponent<EducationalPopupDialog>();
            SetPrivateField(mistakeDialog, "dialogRoot", mistakeModal);

            GameObject misHdrBox = CreateUIPanel(mistakeCard.transform, "HeaderBanner", theme.softWarningPlate, "ui_card_cream");
            var mhHlg = misHdrBox.AddComponent<HorizontalLayoutGroup>();
            mhHlg.padding = new RectOffset(20, 20, 14, 14);
            mhHlg.spacing = 14f;
            mhHlg.childAlignment = TextAnchor.MiddleCenter;
            mhHlg.childControlWidth = true; mhHlg.childControlHeight = true;
            mhHlg.childForceExpandWidth = false; mhHlg.childForceExpandHeight = false;

            GameObject misWarnIcon = new GameObject("WarningIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            misWarnIcon.transform.SetParent(misHdrBox.transform, false);
            var mwiLe = misWarnIcon.GetComponent<LayoutElement>();
            mwiLe.minWidth = 42f; mwiLe.preferredWidth = 42f;
            mwiLe.minHeight = 42f; mwiLe.preferredHeight = 42f;
            var mwiImg = misWarnIcon.GetComponent<Image>();
            mwiImg.sprite = Resources.Load<Sprite>("UI/ui_icon_warning");
            mwiImg.preserveAspect = true;
            mwiImg.color = theme.warningTitleRed;
            mwiImg.raycastTarget = false;

            var misTitle = CreateText(misHdrBox.transform, "TitleText", "Perhatian Medis", 34, Vector2.zero, Vector2.zero, theme.warningTitleRed);
            var mtTmp = misTitle.GetComponent<TextMeshProUGUI>();
            mtTmp.fontStyle = FontStyles.Bold;
            mtTmp.alignment = TextAlignmentOptions.MidlineLeft;
            misTitle.AddComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject mistakeScrollObj = new GameObject("MessageScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            mistakeScrollObj.transform.SetParent(mistakeCard.transform, false);
            var mscLe = mistakeScrollObj.GetComponent<LayoutElement>();
            mscLe.flexibleHeight = 1f; mscLe.minHeight = 200f;
            mistakeScrollObj.GetComponent<Image>().color = Color.clear;
            var mistakeScroll = mistakeScrollObj.GetComponent<ScrollRect>();
            mistakeScroll.horizontal = false; mistakeScroll.vertical = true; mistakeScroll.scrollSensitivity = 28f;

            GameObject mistakeVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            mistakeVp.transform.SetParent(mistakeScrollObj.transform, false);
            var mvpRt = mistakeVp.GetComponent<RectTransform>();
            mvpRt.anchorMin = Vector2.zero; mvpRt.anchorMax = Vector2.one;
            mvpRt.offsetMin = Vector2.zero; mvpRt.offsetMax = Vector2.zero;
            mistakeVp.GetComponent<Image>().color = Color.clear;

            GameObject misBox = CreateUIPanel(mistakeVp.transform, "MessageBox", theme.backgroundCream, "ui_card_cream");
            var mbxRt = misBox.GetComponent<RectTransform>();
            mbxRt.anchorMin = new Vector2(0f, 1f); mbxRt.anchorMax = new Vector2(1f, 1f);
            mbxRt.pivot = new Vector2(0.5f, 1f);
            mbxRt.anchoredPosition = Vector2.zero; mbxRt.sizeDelta = Vector2.zero;
            var mbxVlg = misBox.AddComponent<VerticalLayoutGroup>();
            mbxVlg.padding = new RectOffset(22, 22, 20, 20);
            mbxVlg.childControlWidth = true; mbxVlg.childControlHeight = true; mbxVlg.childForceExpandWidth = true;
            var mbxCsf = misBox.AddComponent<ContentSizeFitter>();
            mbxCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            mistakeScroll.viewport = mvpRt;
            mistakeScroll.content = mbxRt;

            var misMsg = CreateText(misBox.transform, "MessageText", "Tindakan kurang tepat. Periksa kembali bahan pilihanmu!", 32, Vector2.zero, Vector2.zero, theme.primaryText);
            var mmTmp = misMsg.GetComponent<TextMeshProUGUI>();
            mmTmp.alignment = TextAlignmentOptions.TopLeft;
            mmTmp.textWrappingMode = TextWrappingModes.Normal;
            mmTmp.overflowMode = TextOverflowModes.Overflow;
            mmTmp.lineSpacing = 6f;

            GameObject btnMisCont = CreateButton(mistakeCard.transform, "Btn_Continue", "Coba Lagi!", Vector2.zero, new Vector2(480, 92), theme.secondaryCoralButtonBg, 30, "ui_button_tactile", theme.pureWhite);
            var bmcLe2 = btnMisCont.AddComponent<LayoutElement>();
            bmcLe2.minHeight = 86f; bmcLe2.preferredHeight = 92f;

            SetPrivateField(mistakeDialog, "titleText", mtTmp);
            SetPrivateField(mistakeDialog, "messageText", mmTmp);
            SetPrivateField(mistakeDialog, "continueButton", btnMisCont.GetComponent<Button>());
            SetPrivateField(mistakeDialog, "continueButtonText", btnMisCont.GetComponentInChildren<TextMeshProUGUI>());

            // Hubungkan juga ke TreatmentUIController untuk pop-up feedback tindakan klinis
            SetPrivateField(treatmentUI, "feedbackModalRoot", mistakeModal);
            SetPrivateField(treatmentUI, "feedbackTitleText", mtTmp);
            SetPrivateField(treatmentUI, "feedbackMessageText", mmTmp);
            SetPrivateField(treatmentUI, "feedbackDismissButton", btnMisCont.GetComponent<Button>());

            if (arInteraction != null)
            {
                SetPrivateField(arInteraction, "warningPopupDialog", mistakeDialog);
            }

            var feedbackMgr = Object.FindAnyObjectByType<FeedbackManager>();
            if (feedbackMgr != null)
            {
                SetPrivateField(feedbackMgr, "educationalDialog", mistakeDialog);
                EditorUtility.SetDirty(feedbackMgr);
            }

            // ==========================================
            // 8. Panel Ensiklopedia Lengkap (Design System C-1 Hangat & Ramah SD)
            // ==========================================
            GameObject pnlEncy = CreateUIPanel(canvasObj.transform, "Panel_Encyclopedia", theme.backgroundCream);
            pnlEncy.SetActive(false);
            GameObject encySafe = CreateSafeAreaContainer(pnlEncy.transform);
            var encySafeVlg = encySafe.AddComponent<VerticalLayoutGroup>();
            encySafeVlg.padding = new RectOffset(24, 24, 16, 16);
            encySafeVlg.spacing = 14f;
            encySafeVlg.childAlignment = TextAnchor.UpperCenter;
            encySafeVlg.childControlWidth = true; encySafeVlg.childControlHeight = true;
            encySafeVlg.childForceExpandWidth = true; encySafeVlg.childForceExpandHeight = false;

            // Header Banner Ensiklopedia (Kartu Putih Krem C-1)
            GameObject encyHeader = CreateUIPanel(encySafe.transform, "EncyHeaderCard", theme.surfaceCardCream, "ui_card_cream");
            var encyHdrVlg = encyHeader.AddComponent<VerticalLayoutGroup>();
            encyHdrVlg.padding = new RectOffset(22, 22, 16, 16);
            encyHdrVlg.spacing = 6f;
            encyHdrVlg.childAlignment = TextAnchor.MiddleCenter;
            encyHdrVlg.childControlWidth = true; encyHdrVlg.childControlHeight = true;
            encyHdrVlg.childForceExpandWidth = true; encyHdrVlg.childForceExpandHeight = false;
            var encyHdrCsf = encyHeader.AddComponent<ContentSizeFitter>();
            encyHdrCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var encyTitleObj = CreateText(encyHeader.transform, "EncyTitle", "ENSIKLOPEDIA BAHAN & P3K", 34, Vector2.zero, Vector2.zero, theme.primaryText);
            var etTmp = encyTitleObj.GetComponent<TextMeshProUGUI>();
            etTmp.fontStyle = FontStyles.Bold;
            etTmp.textWrappingMode = TextWrappingModes.Normal;
            etTmp.enableAutoSizing = true; etTmp.fontSizeMin = 30f; etTmp.fontSizeMax = 34f;

            var encySubObj = CreateText(encyHeader.transform, "EncySub", $"Katalog {itemCount} Tanaman Obat Alami & Alat P3K", 28, Vector2.zero, Vector2.zero, theme.deepTealLabel);
            var esTmp = encySubObj.GetComponent<TextMeshProUGUI>();
            esTmp.fontStyle = FontStyles.Bold;
            esTmp.textWrappingMode = TextWrappingModes.Normal;

            var encyInstObj = CreateText(encyHeader.transform, "EncyInstruction", "Ketuk kartu yang sudah ditemukan untuk membaca khasiatnya", 28, Vector2.zero, Vector2.zero, theme.secondaryText);
            encyInstObj.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;

            // ScrollView untuk Grid Kartu Ensiklopedia
            GameObject encyScrollObj = new GameObject("EncyScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            encyScrollObj.transform.SetParent(encySafe.transform, false);
            var encyScrollLe = encyScrollObj.GetComponent<LayoutElement>();
            encyScrollLe.flexibleHeight = 1f; encyScrollLe.minHeight = 220f;
            var encyScrollImg = encyScrollObj.GetComponent<Image>();
            encyScrollImg.color = Color.clear;

            var encyScroll = encyScrollObj.GetComponent<ScrollRect>();
            encyScroll.horizontal = false;
            encyScroll.vertical = true;
            encyScroll.scrollSensitivity = 28f;

            // Viewport
            GameObject encyViewport = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            encyViewport.transform.SetParent(encyScrollObj.transform, false);
            var encyVpRt = encyViewport.GetComponent<RectTransform>();
            encyVpRt.anchorMin = Vector2.zero;
            encyVpRt.anchorMax = Vector2.one;
            encyVpRt.offsetMin = Vector2.zero;
            encyVpRt.offsetMax = Vector2.zero;
            var vpImg = encyViewport.GetComponent<Image>();
            vpImg.color = Color.clear;

            // Content
            GameObject encyContent = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            encyContent.transform.SetParent(encyViewport.transform, false);
            var encyCntRt = encyContent.GetComponent<RectTransform>();
            encyCntRt.anchorMin = new Vector2(0f, 1f);
            encyCntRt.anchorMax = new Vector2(1f, 1f);
            encyCntRt.pivot = new Vector2(0.5f, 1f);
            encyCntRt.anchoredPosition = Vector2.zero;
            encyCntRt.sizeDelta = new Vector2(0f, 600f);

            var encyGrid = encyContent.GetComponent<GridLayoutGroup>();
            encyGrid.cellSize = new Vector2(450f, 176f);
            encyGrid.spacing = new Vector2(16f, 14f);
            encyGrid.padding = new RectOffset(6, 6, 8, 14);
            encyGrid.childAlignment = TextAnchor.UpperCenter;
            encyGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            encyGrid.constraintCount = 2;

            var encyFitter = encyContent.GetComponent<ContentSizeFitter>();
            encyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            encyScroll.viewport = encyVpRt;
            encyScroll.content = encyCntRt;

            // Tombol Kembali Menu Utama di Bawah
            GameObject btnCloseEncy = CreateButton(encySafe.transform, "Btn_CloseEncy", "< Kembali ke Menu Utama", Vector2.zero, new Vector2(540f, 84f), theme.dangerButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            var bceLe = btnCloseEncy.AddComponent<LayoutElement>();
            bceLe.minHeight = 82f; bceLe.preferredHeight = 86f; bceLe.flexibleHeight = 0f;

            // Pop-up Detail Modal (Selaras Penuh dengan Modal_ItemCollectedPopup C-1: Scrollable + Font >= 32 px)
            GameObject detailModal = CreateUIPanel(pnlEncy.transform, "DetailModal", theme.modalOverlayScrim);
            detailModal.SetActive(false);
            GameObject detailSafe = CreateSafeAreaContainer(detailModal.transform);

            GameObject detailCard = CreateUIPanel(detailSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var dtcRt = detailCard.GetComponent<RectTransform>();
            dtcRt.anchorMin = Vector2.zero; dtcRt.anchorMax = Vector2.one;
            dtcRt.offsetMin = new Vector2(36f, 44f); dtcRt.offsetMax = new Vector2(-36f, -44f);
            var dtcVlg = detailCard.AddComponent<VerticalLayoutGroup>();
            dtcVlg.padding = new RectOffset(24, 24, 24, 24);
            dtcVlg.spacing = 18f;
            dtcVlg.childAlignment = TextAnchor.UpperCenter;
            dtcVlg.childControlWidth = true; dtcVlg.childControlHeight = true;
            dtcVlg.childForceExpandWidth = true; dtcVlg.childForceExpandHeight = false;

            GameObject dtScrollObj = new GameObject("DetailScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            dtScrollObj.transform.SetParent(detailCard.transform, false);
            var dtsLe = dtScrollObj.GetComponent<LayoutElement>();
            dtsLe.flexibleHeight = 1f; dtsLe.minHeight = 220f;
            dtScrollObj.GetComponent<Image>().color = Color.clear;
            var dtScroll = dtScrollObj.GetComponent<ScrollRect>();
            dtScroll.horizontal = false; dtScroll.vertical = true; dtScroll.scrollSensitivity = 30f;

            GameObject dtVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            dtVp.transform.SetParent(dtScrollObj.transform, false);
            var dtvpRt = dtVp.GetComponent<RectTransform>();
            dtvpRt.anchorMin = Vector2.zero; dtvpRt.anchorMax = Vector2.one;
            dtvpRt.offsetMin = Vector2.zero; dtvpRt.offsetMax = Vector2.zero;
            dtVp.GetComponent<Image>().color = Color.clear;

            GameObject dtContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            dtContent.transform.SetParent(dtVp.transform, false);
            var dtCntRt = dtContent.GetComponent<RectTransform>();
            dtCntRt.anchorMin = new Vector2(0f, 1f); dtCntRt.anchorMax = new Vector2(1f, 1f);
            dtCntRt.pivot = new Vector2(0.5f, 1f);
            dtCntRt.anchoredPosition = Vector2.zero; dtCntRt.sizeDelta = Vector2.zero;
            var dtCntVlg = dtContent.GetComponent<VerticalLayoutGroup>();
            dtCntVlg.padding = new RectOffset(10, 10, 8, 16);
            dtCntVlg.spacing = 18f;
            dtCntVlg.childAlignment = TextAnchor.UpperCenter;
            dtCntVlg.childControlWidth = true; dtCntVlg.childControlHeight = true;
            dtCntVlg.childForceExpandWidth = true; dtCntVlg.childForceExpandHeight = false;
            var dtCntCsf = dtContent.GetComponent<ContentSizeFitter>();
            dtCntCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            dtScroll.viewport = dtvpRt;
            dtScroll.content = dtCntRt;

            GameObject dtIconRow = new GameObject("IconRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            dtIconRow.transform.SetParent(dtContent.transform, false);
            var dtiLe = dtIconRow.GetComponent<LayoutElement>();
            dtiLe.minHeight = 204f; dtiLe.preferredHeight = 204f; dtiLe.flexibleHeight = 0f;
            var dtiHlg = dtIconRow.GetComponent<HorizontalLayoutGroup>();
            dtiHlg.childAlignment = TextAnchor.MiddleCenter;
            dtiHlg.childControlWidth = true; dtiHlg.childControlHeight = true;
            dtiHlg.childForceExpandWidth = false; dtiHlg.childForceExpandHeight = false;

            GameObject dtIconPlate = CreateUIPanel(dtIconRow.transform, "DetailIconPlate", theme.softTealPlate, "ui_card_cream");
            var dtPlateLe = dtIconPlate.AddComponent<LayoutElement>();
            dtPlateLe.minWidth = 200f; dtPlateLe.preferredWidth = 200f;
            dtPlateLe.minHeight = 200f; dtPlateLe.preferredHeight = 200f;

            GameObject dtIconObj = new GameObject("DetailIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dtIconObj.transform.SetParent(dtIconPlate.transform, false);
            var dtIconRt = dtIconObj.GetComponent<RectTransform>();
            dtIconRt.anchorMin = Vector2.zero; dtIconRt.anchorMax = Vector2.one;
            dtIconRt.offsetMin = new Vector2(12, 12); dtIconRt.offsetMax = new Vector2(-12, -12);
            var dtIconImg = dtIconObj.GetComponent<Image>();
            dtIconImg.preserveAspect = true;

            var dtName = CreateText(dtContent.transform, "DetailNameText", "Nama Bahan", 44f, Vector2.zero, Vector2.zero, theme.primaryText);
            var dtNameTmp = dtName.GetComponent<TextMeshProUGUI>();
            dtNameTmp.fontStyle = FontStyles.Bold;
            dtNameTmp.textWrappingMode = TextWrappingModes.Normal;

            GameObject dtCatRow = new GameObject("CategoryBadgeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            dtCatRow.transform.SetParent(dtContent.transform, false);
            var dcrLe = dtCatRow.GetComponent<LayoutElement>();
            dcrLe.minHeight = 58f; dcrLe.preferredHeight = 62f; dcrLe.flexibleHeight = 0f;
            var dcrHlg = dtCatRow.GetComponent<HorizontalLayoutGroup>();
            dcrHlg.childAlignment = TextAnchor.MiddleCenter;
            dcrHlg.childControlWidth = true; dcrHlg.childControlHeight = true;
            dcrHlg.childForceExpandWidth = false; dcrHlg.childForceExpandHeight = false;

            GameObject dtCatPill = CreateUIPanel(dtCatRow.transform, "CategoryBadge", theme.badgeHerbalBg, "ui_pill_flat");
            var dcpHlg = dtCatPill.AddComponent<HorizontalLayoutGroup>();
            dcpHlg.padding = new RectOffset(24, 24, 10, 10);
            dcpHlg.childAlignment = TextAnchor.MiddleCenter;
            dcpHlg.childControlWidth = true; dcpHlg.childControlHeight = true;
            var dtCat = CreateText(dtCatPill.transform, "DetailCategoryText", "Tanaman Obat Herbal Nusantara", 30f, Vector2.zero, Vector2.zero, theme.badgeHerbalText);
            dtCat.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            GameObject dtUsageBox = CreateUIPanel(dtContent.transform, "UsageBox", theme.backgroundCream, "ui_card_cream");
            var dubVlg = dtUsageBox.AddComponent<VerticalLayoutGroup>();
            dubVlg.padding = new RectOffset(20, 20, 16, 16);
            dubVlg.childControlWidth = true; dubVlg.childControlHeight = true; dubVlg.childForceExpandWidth = true;
            var dtUsage = CreateText(dtUsageBox.transform, "DetailBasicUsageText", "<b>Kegunaan:</b>\n...", 32f, Vector2.zero, Vector2.zero, theme.primaryText);
            var dtuTmp = dtUsage.GetComponent<TextMeshProUGUI>();
            dtuTmp.alignment = TextAlignmentOptions.TopLeft;
            dtuTmp.textWrappingMode = TextWrappingModes.Normal; dtuTmp.overflowMode = TextOverflowModes.Overflow;
            dtuTmp.lineSpacing = 6f;

            GameObject dtWarnBox = CreateUIPanel(dtContent.transform, "WarningBox", theme.softWarningPlate, "ui_card_cream");
            var dwbHlg = dtWarnBox.AddComponent<HorizontalLayoutGroup>();
            dwbHlg.padding = new RectOffset(20, 20, 16, 16);
            dwbHlg.spacing = 14f;
            dwbHlg.childAlignment = TextAnchor.UpperLeft;
            dwbHlg.childControlWidth = true; dwbHlg.childControlHeight = true;
            dwbHlg.childForceExpandWidth = false; dwbHlg.childForceExpandHeight = false;

            GameObject dtWarnIcon = new GameObject("WarningIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            dtWarnIcon.transform.SetParent(dtWarnBox.transform, false);
            var dwiLe = dtWarnIcon.GetComponent<LayoutElement>();
            dwiLe.minWidth = 38f; dwiLe.preferredWidth = 38f;
            dwiLe.minHeight = 38f; dwiLe.preferredHeight = 38f;
            var dwiImg = dtWarnIcon.GetComponent<Image>();
            dwiImg.sprite = Resources.Load<Sprite>("UI/ui_icon_warning");
            dwiImg.preserveAspect = true;
            dwiImg.color = theme.warningTitleRed;
            dwiImg.raycastTarget = false;

            var dtWarning = CreateText(dtWarnBox.transform, "DetailLimitationWarningText", "<b>Kapan Tidak Cukup / Harus ke Dokter:</b>\n...", 32f, Vector2.zero, Vector2.zero, theme.warningTitleRed);
            dtWarning.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var dtwTmp = dtWarning.GetComponent<TextMeshProUGUI>();
            dtwTmp.alignment = TextAlignmentOptions.TopLeft;
            dtwTmp.textWrappingMode = TextWrappingModes.Normal; dtwTmp.overflowMode = TextOverflowModes.Overflow;
            dtwTmp.lineSpacing = 6f;

            GameObject dtRealBox = CreateUIPanel(dtContent.transform, "RealWorldBox", theme.softTealPlate, "ui_card_cream");
            var drbVlg = dtRealBox.AddComponent<VerticalLayoutGroup>();
            drbVlg.padding = new RectOffset(20, 20, 16, 16);
            drbVlg.childControlWidth = true; drbVlg.childControlHeight = true; drbVlg.childForceExpandWidth = true;
            var dtReal = CreateText(dtRealBox.transform, "DetailRealWorldUsageText", "<b>Di Dunia Nyata:</b>\n...", 32f, Vector2.zero, Vector2.zero, theme.primaryText);
            var dtrTmp = dtReal.GetComponent<TextMeshProUGUI>();
            dtrTmp.alignment = TextAlignmentOptions.TopLeft;
            dtrTmp.textWrappingMode = TextWrappingModes.Normal; dtrTmp.overflowMode = TextOverflowModes.Overflow;
            dtrTmp.lineSpacing = 6f;

            GameObject btnCloseDetail = CreateButton(detailCard.transform, "Btn_CloseDetail", "Tutup Informasi Medis", Vector2.zero, new Vector2(540f, 92f), theme.primaryButtonBg, 30f, "ui_button_tactile", theme.pureWhite);
            var bcdLe2 = btnCloseDetail.AddComponent<LayoutElement>();
            bcdLe2.minHeight = 86f; bcdLe2.preferredHeight = 92f;

            var encyUI = pnlEncy.AddComponent<EncyclopediaUI>();
            SetPrivateField(encyUI, "panelRoot", pnlEncy);
            SetPrivateField(encyUI, "closeButton", btnCloseEncy.GetComponent<Button>());
            SetPrivateField(encyUI, "itemGridContainer", encyContent.transform);
            SetPrivateField(encyUI, "detailPanelRoot", detailModal);
            SetPrivateField(encyUI, "detailIcon", dtIconImg);
            SetPrivateField(encyUI, "detailNameText", dtNameTmp);
            SetPrivateField(encyUI, "detailCategoryText", dtCat.GetComponent<TextMeshProUGUI>());
            SetPrivateField(encyUI, "detailBasicUsageText", dtuTmp);
            SetPrivateField(encyUI, "detailLimitationWarningText", dtwTmp);
            SetPrivateField(encyUI, "detailRealWorldUsageText", dtrTmp);
            SetPrivateField(encyUI, "closeDetailButton", btnCloseDetail.GetComponent<Button>());

            // Wire juga ke MainMenuController
            SetPrivateField(mainMenuCtrl, "encyclopediaPanel", encyUI);

            // ==========================================
            // 9. Panel Laporan Guru & Evaluasi Capaian (Design System C-1 Terang)
            // ==========================================
            GameObject pnlTeacher = CreateUIPanel(canvasObj.transform, "Panel_TeacherDashboard", theme.backgroundCream);
            pnlTeacher.SetActive(false);
            GameObject teacherSafe = CreateSafeAreaContainer(pnlTeacher.transform);
            var teacherVlg = teacherSafe.AddComponent<VerticalLayoutGroup>();
            teacherVlg.padding = new RectOffset(24, 24, 16, 16);
            teacherVlg.spacing = 12f;
            teacherVlg.childAlignment = TextAnchor.UpperCenter;
            teacherVlg.childControlWidth = true;
            teacherVlg.childControlHeight = true;
            teacherVlg.childForceExpandWidth = true;
            teacherVlg.childForceExpandHeight = false;

            // Header Card
            GameObject teacherHeader = CreateUIPanel(teacherSafe.transform, "TeacherHeaderCard", theme.surfaceCardCream, "ui_card_cream");
            var thVlg = teacherHeader.AddComponent<VerticalLayoutGroup>();
            thVlg.padding = new RectOffset(20, 20, 14, 14);
            thVlg.spacing = 6f;
            thVlg.childAlignment = TextAnchor.MiddleCenter;
            thVlg.childControlWidth = true;
            thVlg.childControlHeight = true;
            thVlg.childForceExpandWidth = true;
            thVlg.childForceExpandHeight = false;
            var thCsf = teacherHeader.AddComponent<ContentSizeFitter>();
            thCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var tchTitleObj = CreateText(teacherHeader.transform, "TeacherTitle", "LAPORAN CAPAIAN BELAJAR", 34, Vector2.zero, Vector2.zero, theme.primaryText);
            var tchTitleTmp = tchTitleObj.GetComponent<TextMeshProUGUI>();
            tchTitleTmp.fontStyle = FontStyles.Bold;
            tchTitleTmp.textWrappingMode = TextWrappingModes.Normal;
            tchTitleTmp.enableAutoSizing = true;
            tchTitleTmp.fontSizeMin = 30f;
            tchTitleTmp.fontSizeMax = 34f;

            var tchSubObj = CreateText(teacherHeader.transform, "TeacherSub", "Evaluasi Medis P3K (SDG 3) & Obat Alami (SDG 4)", 28f, Vector2.zero, Vector2.zero, theme.deepTealLabel);
            var tchSubTmp = tchSubObj.GetComponent<TextMeshProUGUI>();
            tchSubTmp.fontStyle = FontStyles.Bold;
            tchSubTmp.textWrappingMode = TextWrappingModes.Normal;

            var tchRefObj = CreateText(teacherHeader.transform, "TeacherRef", "Ringkasan sesi belajar UKS Sekolah Dasar", 28f, Vector2.zero, Vector2.zero, theme.secondaryText);
            tchRefObj.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;

            // Grid 4 Kartu Metrik Ringkasan Utama (2 Baris x 2 Kolom C-1 Terang)
            GameObject statsGrid = new GameObject("StatsGrid", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            statsGrid.transform.SetParent(teacherSafe.transform, false);
            var sgVlg = statsGrid.GetComponent<VerticalLayoutGroup>();
            sgVlg.spacing = 12f;
            sgVlg.childControlWidth = true;
            sgVlg.childControlHeight = true;
            sgVlg.childForceExpandWidth = true;
            sgVlg.childForceExpandHeight = false;
            var sgLe = statsGrid.GetComponent<LayoutElement>();
            sgLe.minHeight = 316f;
            sgLe.preferredHeight = 344f;
            sgLe.flexibleHeight = 0f;

            GameObject CreateStatsRow(string rowName)
            {
                var row = new GameObject(rowName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                row.transform.SetParent(statsGrid.transform, false);
                var rowHlg = row.GetComponent<HorizontalLayoutGroup>();
                rowHlg.spacing = 12f;
                rowHlg.childControlWidth = true;
                rowHlg.childControlHeight = true;
                rowHlg.childForceExpandWidth = true;
                rowHlg.childForceExpandHeight = true;
                var rowLe = row.GetComponent<LayoutElement>();
                rowLe.minHeight = 152f;
                rowLe.preferredHeight = 166f;
                rowLe.flexibleHeight = 0f;
                return row;
            }

            (TextMeshProUGUI primary, TextMeshProUGUI secondary) CreateTeacherStatCard(
                Transform rowParent,
                string cardName,
                Color bgColor,
                string topText,
                float topSize,
                Color topColor,
                bool topBold,
                string bottomText,
                float bottomSize,
                Color bottomColor,
                bool bottomBold,
                string topObjName = "Hdr",
                string bottomObjName = "Val")
            {
                GameObject card = CreateUIPanel(rowParent, cardName, bgColor, "ui_card_cream");
                var v = card.AddComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(14, 14, 14, 14);
                v.spacing = 8f;
                v.childAlignment = TextAnchor.MiddleCenter;
                v.childControlWidth = true;
                v.childControlHeight = true;
                v.childForceExpandWidth = true;
                v.childForceExpandHeight = false;

                var tTop = CreateText(card.transform, topObjName, topText, topSize, Vector2.zero, Vector2.zero, topColor).GetComponent<TextMeshProUGUI>();
                if (topBold) tTop.fontStyle = FontStyles.Bold;
                tTop.textWrappingMode = TextWrappingModes.Normal;
                tTop.overflowMode = TextOverflowModes.Overflow;
                tTop.enableAutoSizing = true;
                tTop.fontSizeMin = 28f;
                tTop.fontSizeMax = topSize;

                var tBot = CreateText(card.transform, bottomObjName, bottomText, bottomSize, Vector2.zero, Vector2.zero, bottomColor).GetComponent<TextMeshProUGUI>();
                if (bottomBold) tBot.fontStyle = FontStyles.Bold;
                tBot.textWrappingMode = TextWrappingModes.Normal;
                tBot.overflowMode = TextOverflowModes.Overflow;
                tBot.enableAutoSizing = true;
                tBot.fontSizeMin = 28f;
                tBot.fontSizeMax = bottomSize;

                return (tTop, tBot);
            }

            GameObject rowTop = CreateStatsRow("StatsRowTop");
            GameObject rowBottom = CreateStatsRow("StatsRowBottom");

            var (_, txtPlayTime) = CreateTeacherStatCard(
                rowTop.transform, "Card_PlayTime", theme.surfaceCardCream,
                "WAKTU BELAJAR", 28f, theme.secondaryText, true,
                "00 menit 00 detik", 30f, theme.primaryText, true);

            var (txtSdg4Ratio, txtSdg4Pct) = CreateTeacherStatCard(
                rowTop.transform, "Card_SDG4", theme.softGreenPlate,
                "Bahan Dipelajari: 0 / 10", 28f, theme.successTextGreen, true,
                "Ensiklopedia: 0.0%", 28f, theme.primaryText, false, "Ratio", "Pct");

            var (_, txtSdg3Acc) = CreateTeacherStatCard(
                rowBottom.transform, "Card_SDG3", theme.softTealPlate,
                "PROSEDUR P3K", 28f, theme.deepTealLabel, true,
                "Akurasi Prosedur P3K: -", 28f, theme.primaryText, true);

            var (_, txtCases) = CreateTeacherStatCard(
                rowBottom.transform, "Card_Cases", theme.softYellowPlate,
                "KASUS SELESAI", 28f, theme.amberTextDark, true,
                "Tepat: 0", 30f, theme.primaryText, true);

            // Input Nama Siswa / Kelas
            GameObject inputPlate = CreateUIPanel(teacherSafe.transform, "StudentInputPlate", theme.surfaceCardCream, "ui_card_cream");
            var inLe = inputPlate.AddComponent<LayoutElement>();
            inLe.minHeight = 82f;
            inLe.preferredHeight = 86f;
            inLe.flexibleHeight = 0f;
            var inHlg = inputPlate.AddComponent<HorizontalLayoutGroup>();
            inHlg.padding = new RectOffset(18, 18, 10, 10);
            inHlg.spacing = 12f;
            inHlg.childAlignment = TextAnchor.MiddleLeft;
            inHlg.childControlWidth = true;
            inHlg.childControlHeight = true;
            inHlg.childForceExpandWidth = false;
            inHlg.childForceExpandHeight = true;

            var inputLabelObj = CreateText(inputPlate.transform, "InputLabel", "Siswa / Kelas:", 28f, Vector2.zero, Vector2.zero, theme.primaryText);
            var ilTmp = inputLabelObj.GetComponent<TextMeshProUGUI>();
            ilTmp.fontStyle = FontStyles.Bold;
            ilTmp.alignment = TextAlignmentOptions.MidlineLeft;
            var inLblLe = inputLabelObj.AddComponent<LayoutElement>();
            inLblLe.minWidth = 220f;
            inLblLe.preferredWidth = 240f;
            inLblLe.flexibleWidth = 0f;

            // TMP_InputField
            GameObject inputFieldObj = new GameObject("StudentInputField", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
            inputFieldObj.transform.SetParent(inputPlate.transform, false);
            var ifLe = inputFieldObj.GetComponent<LayoutElement>();
            ifLe.flexibleWidth = 1f;
            ifLe.minHeight = 56f;
            var ifImg = inputFieldObj.GetComponent<Image>();
            ifImg.color = theme.softTealPlate;
            Sprite ifSp = Resources.Load<Sprite>("UI/ui_card_cream");
            if (ifSp != null) { ifImg.sprite = ifSp; ifImg.type = Image.Type.Sliced; }

            GameObject txtAreaObj = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            txtAreaObj.transform.SetParent(inputFieldObj.transform, false);
            var taRt = txtAreaObj.GetComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(12, 6);
            taRt.offsetMax = new Vector2(-12, -6);

            GameObject textObj2 = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj2.transform.SetParent(txtAreaObj.transform, false);
            var tRt = textObj2.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            var inputTxt = textObj2.GetComponent<TextMeshProUGUI>();
            inputTxt.fontSize = 28f;
            inputTxt.color = theme.primaryText;
            if (theme.mainFont != null) inputTxt.font = theme.mainFont;

            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            phObj.transform.SetParent(txtAreaObj.transform, false);
            var phRt = phObj.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = Vector2.zero;
            phRt.offsetMax = Vector2.zero;
            var phTxt = phObj.GetComponent<TextMeshProUGUI>();
            phTxt.text = "Ketik Nama Siswa / Kelas...";
            phTxt.fontSize = 28f;
            phTxt.fontStyle = FontStyles.Italic;
            phTxt.color = theme.secondaryText;
            if (theme.mainFont != null) phTxt.font = theme.mainFont;

            var tmpIf = inputFieldObj.GetComponent<TMP_InputField>();
            tmpIf.textViewport = taRt;
            tmpIf.textComponent = inputTxt;
            tmpIf.placeholder = phTxt;

            // Section Riwayat Evaluasi Kesalahan Medis (Mistakes List - Fleksibel & Scrollable)
            GameObject mistakesCard = CreateUIPanel(teacherSafe.transform, "MistakesListCard", theme.surfaceCardCream, "ui_dialog_panel");
            var mistakesLe = mistakesCard.AddComponent<LayoutElement>();
            mistakesLe.flexibleHeight = 1f;
            mistakesLe.minHeight = 220f;
            var mistakesCardVlg = mistakesCard.AddComponent<VerticalLayoutGroup>();
            mistakesCardVlg.padding = new RectOffset(20, 20, 16, 16);
            mistakesCardVlg.spacing = 10f;
            mistakesCardVlg.childControlWidth = true;
            mistakesCardVlg.childControlHeight = true;
            mistakesCardVlg.childForceExpandWidth = true;
            mistakesCardVlg.childForceExpandHeight = false;

            var mistakesHdrObj = CreateText(mistakesCard.transform, "MistakesHdr", "CATATAN TINDAKAN KURANG TEPAT:", 28f, Vector2.zero, Vector2.zero, theme.warningTitleRed);
            var mHdrTmp = mistakesHdrObj.GetComponent<TextMeshProUGUI>();
            mHdrTmp.fontStyle = FontStyles.Bold;
            mHdrTmp.textWrappingMode = TextWrappingModes.Normal;
            mHdrTmp.alignment = TextAlignmentOptions.MidlineLeft;

            var emptyTxt = CreateText(mistakesCard.transform, "EmptyMistakesText", "Hebat! Tidak ada kesalahan prosedur medis yang tercatat pada sesi ini.", 32f, Vector2.zero, Vector2.zero, theme.successTextGreen);
            emptyTxt.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;
            var emptyLe = emptyTxt.AddComponent<LayoutElement>();
            emptyLe.minHeight = 84f;

            // ScrollView Container for mistakes
            GameObject misScrollObj = new GameObject("MistakesScrollView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
            misScrollObj.transform.SetParent(mistakesCard.transform, false);
            var misScrollLe = misScrollObj.GetComponent<LayoutElement>();
            misScrollLe.flexibleHeight = 1f;
            misScrollLe.minHeight = 150f;
            var msImg = misScrollObj.GetComponent<Image>();
            msImg.color = Color.clear;

            var misScroll = misScrollObj.GetComponent<ScrollRect>();
            misScroll.horizontal = false;
            misScroll.vertical = true;
            misScroll.scrollSensitivity = 25f;

            GameObject misVp = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            misVp.transform.SetParent(misScrollObj.transform, false);
            var mvRt = misVp.GetComponent<RectTransform>();
            mvRt.anchorMin = Vector2.zero;
            mvRt.anchorMax = Vector2.one;
            mvRt.offsetMin = Vector2.zero;
            mvRt.offsetMax = Vector2.zero;
            var mvImg = misVp.GetComponent<Image>();
            mvImg.color = Color.clear;

            GameObject misContent = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            misContent.transform.SetParent(misVp.transform, false);
            var mcContentRt = misContent.GetComponent<RectTransform>();
            mcContentRt.anchorMin = new Vector2(0f, 1f);
            mcContentRt.anchorMax = new Vector2(1f, 1f);
            mcContentRt.pivot = new Vector2(0.5f, 1f);
            mcContentRt.anchoredPosition = Vector2.zero;
            mcContentRt.sizeDelta = new Vector2(0f, 300f);

            var vlg = misContent.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(6, 6, 6, 12);
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = misContent.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            misScroll.viewport = mvRt;
            misScroll.content = mcContentRt;

            // Notifikasi Status Ekspor
            var exportNotif = CreateText(teacherSafe.transform, "ExportStatusText", "", 28f, Vector2.zero, Vector2.zero, theme.successTextGreen);
            exportNotif.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;
            var expNotifLe = exportNotif.AddComponent<LayoutElement>();
            expNotifLe.minHeight = 32f;
            expNotifLe.preferredHeight = 36f;

            // Baris Tombol Aksi Dasbor Guru (HorizontalLayoutGroup, C-1 >= 28 px)
            GameObject teacherActionsRow = new GameObject("TeacherActionButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            teacherActionsRow.transform.SetParent(teacherSafe.transform, false);
            var tarHlg = teacherActionsRow.GetComponent<HorizontalLayoutGroup>();
            tarHlg.spacing = 12f;
            tarHlg.childControlWidth = true;
            tarHlg.childControlHeight = true;
            tarHlg.childForceExpandWidth = true;
            tarHlg.childForceExpandHeight = true;
            var tarLe = teacherActionsRow.GetComponent<LayoutElement>();
            tarLe.minHeight = 82f;
            tarLe.preferredHeight = 86f;
            tarLe.flexibleHeight = 0f;

            GameObject btnExport = CreateButton(teacherActionsRow.transform, "Btn_ExportReport", "Ekspor (.json)", Vector2.zero, new Vector2(310f, 84f), theme.primaryButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            GameObject btnResetClass = CreateButton(teacherActionsRow.transform, "Btn_ResetClassHistory", "Reset Sesi", Vector2.zero, new Vector2(300f, 84f), theme.highlightYellow, 28f, "ui_button_tactile", theme.primaryText);
            GameObject btnCloseTeacher = CreateButton(teacherActionsRow.transform, "Btn_CloseTeacher", "< Tutup", Vector2.zero, new Vector2(280f, 84f), theme.dangerButtonBg, 28f, "ui_button_tactile", theme.pureWhite);

            // Modal Konfirmasi Reset Riwayat (C-1 Terang)
            GameObject resetConfirmModal = CreateUIPanel(pnlTeacher.transform, "Modal_ConfirmReset", theme.modalOverlayScrim);
            resetConfirmModal.SetActive(false);
            GameObject resetSafe = CreateSafeAreaContainer(resetConfirmModal.transform);
            GameObject rcCard = CreateUIPanel(resetSafe.transform, "Card", theme.surfaceCardCream, "ui_dialog_panel");
            var rcRt = rcCard.GetComponent<RectTransform>();
            rcRt.anchorMin = new Vector2(0.5f, 0.5f);
            rcRt.anchorMax = new Vector2(0.5f, 0.5f);
            rcRt.pivot = new Vector2(0.5f, 0.5f);
            rcRt.anchoredPosition = Vector2.zero;
            rcRt.sizeDelta = new Vector2(920f, 540f);

            var rcVlg = rcCard.AddComponent<VerticalLayoutGroup>();
            rcVlg.padding = new RectOffset(28, 28, 28, 28);
            rcVlg.spacing = 20f;
            rcVlg.childAlignment = TextAnchor.MiddleCenter;
            rcVlg.childControlWidth = true; rcVlg.childControlHeight = true;
            rcVlg.childForceExpandWidth = true; rcVlg.childForceExpandHeight = false;

            var rcTitle = CreateText(rcCard.transform, "Title", "KONFIRMASI RESET KELAS", 34f, Vector2.zero, Vector2.zero, theme.warningTitleRed);
            rcTitle.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

            var rcBodyBox = CreateUIPanel(rcCard.transform, "BodyBox", theme.backgroundCream, "ui_card_cream");
            var rcBodyVlg = rcBodyBox.AddComponent<VerticalLayoutGroup>();
            rcBodyVlg.padding = new RectOffset(22, 22, 18, 18);
            rcBodyVlg.childControlWidth = true; rcBodyVlg.childControlHeight = true; rcBodyVlg.childForceExpandWidth = true;
            var rcBody = CreateText(rcBodyBox.transform, "Body", "Kosongkan riwayat belajar dan kesalahan tindakan medis untuk memulai sesi siswa baru?", 32f, Vector2.zero, Vector2.zero, theme.primaryText);
            rcBody.GetComponent<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.Normal;

            GameObject rcBtnRow = new GameObject("ButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rcBtnRow.transform.SetParent(rcCard.transform, false);
            var rcBrHlg = rcBtnRow.GetComponent<HorizontalLayoutGroup>();
            rcBrHlg.spacing = 16f;
            rcBrHlg.childControlWidth = true; rcBrHlg.childControlHeight = true;
            rcBrHlg.childForceExpandWidth = true; rcBrHlg.childForceExpandHeight = true;
            var rcBrLe = rcBtnRow.GetComponent<LayoutElement>();
            rcBrLe.minHeight = 86f; rcBrLe.preferredHeight = 90f;

            GameObject btnConfirmReset = CreateButton(rcBtnRow.transform, "Btn_Confirm", "Ya, Hapus Data", Vector2.zero, new Vector2(360f, 86f), theme.dangerButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            GameObject btnCancelReset = CreateButton(rcBtnRow.transform, "Btn_Cancel", "Batal", Vector2.zero, new Vector2(320f, 86f), theme.backgroundCream, 28f, "ui_button_tactile", theme.primaryText);

            var teacherUI = pnlTeacher.AddComponent<TeacherDashboardController>();
            SetPrivateField(teacherUI, "dashboardPanelRoot", pnlTeacher);
            SetPrivateField(teacherUI, "closeButton", btnCloseTeacher.GetComponent<Button>());
            SetPrivateField(teacherUI, "studentOrClassInputField", tmpIf);
            SetPrivateField(teacherUI, "totalPlayTimeText", txtPlayTime);
            SetPrivateField(teacherUI, "sdg4MaterialRatioText", txtSdg4Ratio);
            SetPrivateField(teacherUI, "sdg4PercentageText", txtSdg4Pct);
            SetPrivateField(teacherUI, "sdg3ProcedureAccuracyText", txtSdg3Acc);
            SetPrivateField(teacherUI, "sdg3CasesCompletedText", txtCases);
            SetPrivateField(teacherUI, "mistakesListContainer", misContent.transform);
            SetPrivateField(teacherUI, "emptyMistakesText", emptyTxt.GetComponent<TextMeshProUGUI>());
            SetPrivateField(teacherUI, "exportReportButton", btnExport.GetComponent<Button>());
            SetPrivateField(teacherUI, "exportStatusNotificationText", exportNotif.GetComponent<TextMeshProUGUI>());
            SetPrivateField(teacherUI, "resetClassHistoryButton", btnResetClass.GetComponent<Button>());
            SetPrivateField(teacherUI, "resetConfirmModal", resetConfirmModal);
            SetPrivateField(teacherUI, "confirmResetButton", btnConfirmReset.GetComponent<Button>());
            SetPrivateField(teacherUI, "cancelResetButton", btnCancelReset.GetComponent<Button>());

            // Wire juga ke MainMenuController statsButton
            SetPrivateField(mainMenuCtrl, "statsButton", btnTeacher.GetComponent<Button>());

            // ==========================================
            // 9. Overlay Panduan Maskot Dokter Cilik (Mascot Guide Overlay)
            // ==========================================
            GameObject mascotOverlay = CreateUIPanel(canvasObj.transform, "Overlay_MascotGuide", Color.clear);
            mascotOverlay.SetActive(false);
            GameObject mascotOverlaySafe = CreateSafeAreaContainer(mascotOverlay.transform);

            // Speech Bubble Card di Atas Banner Panduan & Laci (Opsi C1: 2 Baris Vertikal, Teks Full-Width >= 28px)
            GameObject speechCard = CreateUIPanel(mascotOverlaySafe.transform, "SpeechBubbleCard", theme.surfaceCardCream, "ui_dialog_panel");
            var scRect = speechCard.GetComponent<RectTransform>();
            scRect.anchorMin = new Vector2(0f, 0f);
            scRect.anchorMax = new Vector2(1f, 0f);
            scRect.pivot = new Vector2(0.5f, 0f);
            scRect.anchoredPosition = new Vector2(0f, 460f);
            scRect.sizeDelta = new Vector2(-32f, 220f);

            var scVlg = speechCard.AddComponent<VerticalLayoutGroup>();
            scVlg.padding = new RectOffset(16, 16, 12, 12);
            scVlg.spacing = 8f;
            scVlg.childAlignment = TextAnchor.UpperLeft;
            scVlg.childControlWidth = true;
            scVlg.childControlHeight = true;
            scVlg.childForceExpandWidth = true;
            scVlg.childForceExpandHeight = false;

            var scCsf = speechCard.AddComponent<ContentSizeFitter>();
            scCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            scCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Baris 1 Maskot: Avatar + Judul + Tombol Aksi
            GameObject mascotHeaderRow = new GameObject("MascotHeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            mascotHeaderRow.transform.SetParent(speechCard.transform, false);
            var mhrHlg = mascotHeaderRow.GetComponent<HorizontalLayoutGroup>();
            mhrHlg.spacing = 12f;
            mhrHlg.childAlignment = TextAnchor.MiddleLeft;
            mhrHlg.childControlWidth = true;
            mhrHlg.childControlHeight = true;
            mhrHlg.childForceExpandWidth = false;
            mhrHlg.childForceExpandHeight = false;

            // Avatar Maskot Dokter Cilik
            GameObject avMascotPlate = new GameObject("MascotAvatarPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            avMascotPlate.transform.SetParent(mascotHeaderRow.transform, false);
            var avmLe = avMascotPlate.GetComponent<LayoutElement>();
            avmLe.minWidth = 56f;
            avmLe.preferredWidth = 56f;
            avmLe.minHeight = 56f;
            avmLe.preferredHeight = 56f;
            avmLe.flexibleWidth = 0f;
            avmLe.flexibleHeight = 0f;
            var avmImg = avMascotPlate.GetComponent<Image>();
            avmImg.color = theme.softTealPlate;
            Sprite avmSp = Resources.Load<Sprite>("UI/ui_pill_flat");
            if (avmSp != null) { avmImg.sprite = avmSp; avmImg.type = Image.Type.Sliced; }

            GameObject avMascotIcon = new GameObject("MascotIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            avMascotIcon.transform.SetParent(avMascotPlate.transform, false);
            var avmiRt = avMascotIcon.GetComponent<RectTransform>();
            avmiRt.anchorMin = Vector2.zero;
            avmiRt.anchorMax = Vector2.one;
            avmiRt.offsetMin = new Vector2(4, 4);
            avmiRt.offsetMax = new Vector2(-4, -4);
            var avmiImg = avMascotIcon.GetComponent<Image>();
            avmiImg.preserveAspect = true;
            Sprite mascotSprite = Resources.Load<Sprite>("Icons/icon_mascot_kancil");
            if (mascotSprite != null) avmiImg.sprite = mascotSprite;

            var mascotHeaderObj = CreateText(mascotHeaderRow.transform, "MascotHeader", "PANDUAN DOKTER CILIK:", 28f, Vector2.zero, Vector2.zero, theme.deepTealLabel);
            var mhLe = mascotHeaderObj.AddComponent<LayoutElement>();
            mhLe.flexibleWidth = 1f;
            mhLe.minWidth = 180f;
            var mhTmp = mascotHeaderObj.GetComponent<TextMeshProUGUI>();
            mhTmp.fontStyle = FontStyles.Bold;
            mhTmp.alignment = TextAlignmentOptions.MidlineLeft;
            mhTmp.textWrappingMode = TextWrappingModes.Normal;
            mhTmp.overflowMode = TextOverflowModes.Overflow;
            mhTmp.enableAutoSizing = false;
            mhTmp.fontSizeMin = 28f;
            mhTmp.fontSizeMax = 28f;

            // Tombol Lanjut Maskot di Baris Atas (>= 28px)
            GameObject btnMascotNext = CreateButton(mascotHeaderRow.transform, "Btn_NextMascot", "Siap! >", Vector2.zero, new Vector2(210f, 56f), theme.primaryButtonBg, 28f, "ui_button_tactile", theme.pureWhite);
            var bmnLe = btnMascotNext.AddComponent<LayoutElement>();
            bmnLe.minWidth = 200f;
            bmnLe.preferredWidth = 216f;
            bmnLe.minHeight = 56f;
            bmnLe.preferredHeight = 56f;
            bmnLe.flexibleWidth = 0f;
            bmnLe.flexibleHeight = 0f;
            var bmnLabelTmp = btnMascotNext.GetComponentInChildren<TextMeshProUGUI>(true);
            if (bmnLabelTmp != null)
            {
                bmnLabelTmp.enableAutoSizing = false;
                bmnLabelTmp.fontSize = 28f;
                bmnLabelTmp.fontSizeMin = 28f;
                bmnLabelTmp.fontSizeMax = 28f;
            }
            var bmnLabelRt = btnMascotNext.transform.Find("Label")?.GetComponent<RectTransform>();
            if (bmnLabelRt != null)
            {
                bmnLabelRt.offsetMin = new Vector2(10f, 4f);
                bmnLabelRt.offsetMax = new Vector2(-10f, -4f);
            }

            // Baris 2 Maskot: Teks Dialog Full-Width (28px, Wrap Bebas, Tanpa Tertimpa)
            var dlgTxtObj = CreateText(speechCard.transform, "DialogueText", "Halo Dokter Cilik! Siap membantu merawat teman-teman hari ini?", 28f, Vector2.zero, Vector2.zero, theme.primaryText);
            var dlgTmp = dlgTxtObj.GetComponent<TextMeshProUGUI>();
            dlgTmp.alignment = TextAlignmentOptions.TopLeft;
            dlgTmp.textWrappingMode = TextWrappingModes.Normal;
            dlgTmp.overflowMode = TextOverflowModes.Overflow;
            dlgTmp.enableAutoSizing = false;
            dlgTmp.fontSizeMin = 28f;
            dlgTmp.fontSizeMax = 28f;

            var mascotCtrl = mascotOverlay.AddComponent<MascotUIController>();
            SetPrivateField(mascotCtrl, "mascotRoot", mascotOverlay);
            SetPrivateField(mascotCtrl, "speechBubbleRoot", speechCard);
            SetPrivateField(mascotCtrl, "mascotAvatarImage", avmiImg);
            SetPrivateField(mascotCtrl, "dialogueText", dlgTmp);
            SetPrivateField(mascotCtrl, "nextButton", btnMascotNext.GetComponent<Button>());
            SetPrivateField(mascotCtrl, "nextButtonText", btnMascotNext.GetComponentInChildren<TextMeshProUGUI>());

            Sprite spSmile = Resources.Load<Sprite>("Icons/icon_emoji_smile");
            Sprite spShiver = Resources.Load<Sprite>("Icons/icon_emoji_shiver");
            SetPrivateField(mascotCtrl, "spriteNormal", mascotSprite);
            SetPrivateField(mascotCtrl, "spriteSenang", spSmile != null ? spSmile : mascotSprite);
            SetPrivateField(mascotCtrl, "spriteBerpikir", mascotSprite);
            SetPrivateField(mascotCtrl, "spriteCemas", spShiver != null ? spShiver : mascotSprite);

            var mascotMgr = Object.FindAnyObjectByType<MascotGuideManager>();
            if (mascotMgr != null)
            {
                SetPrivateField(mascotMgr, "mascotUI", mascotCtrl);
                EditorUtility.SetDirty(mascotMgr);
            }

            // ==========================================
            // 10. Hubungkan Seluruh Referensi ke GameFlowManager
            // ==========================================
            SetPrivateField(flowMgr, "disclaimerPanel", disclaimerModal);
            SetPrivateField(flowMgr, "mainMenuPanel", menuPanel);
            SetPrivateField(flowMgr, "explorationHUDPanel", exploreHUD);
            SetPrivateField(flowMgr, "clinicHUDPanel", clinicHUD);
            SetPrivateField(flowMgr, "caseCompletedModal", caseCompletedModal);
            SetPrivateField(flowMgr, "sessionSummaryPanel", pnlTeacher);
            SetPrivateField(flowMgr, "encyclopediaPanel", pnlEncy);
            SetPrivateField(flowMgr, "explorationCounterText", statusBahan.GetComponent<TextMeshProUGUI>());
            SetPrivateField(flowMgr, "itemSpawner", Object.FindAnyObjectByType<ARWorldItemSpawner>());
            SetPrivateField(flowMgr, "tabletopPlacement", Object.FindAnyObjectByType<ARTabletopPlacement>());
            SetPrivateField(flowMgr, "treatmentController", Object.FindAnyObjectByType<PatientTreatmentController>());
            SetPrivateField(flowMgr, "teacherDashboard", teacherUI);
            SetPrivateField(flowMgr, "spatialRadar", radarUI);
            SetPrivateField(flowMgr, "interactionHandler", Object.FindAnyObjectByType<ARInteractionHandler>());
            SetPrivateField(flowMgr, "patientBedPlaceholder", bedObj);

            // Jalankan auto-wire sekarang juga agar siap dimainkan seketika
            flowMgr.AutoFindAndWireComponents();

            // Pastikan seluruh modal pop-up selalu berada di atas overlay maskot
            itemCollectedModal.transform.SetAsLastSibling();
            mistakeModal.transform.SetAsLastSibling();
            caseCompletedModal.transform.SetAsLastSibling();
        }

        #region Helper Creators
        private static GameObject CreateSafeAreaContainer(Transform parent, string name = "SafeContent")
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(ARKlinikNusantara.UI.UISafeAreaFitter));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return obj;
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Color color, string spriteName = null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = obj.GetComponent<Image>();
            img.color = color;
            // Jika panel transparan penuh, jangan memblokir raycast
            img.raycastTarget = color.a > 0.01f;

            if (!string.IsNullOrEmpty(spriteName))
            {
                Sprite sp = Resources.Load<Sprite>($"UI/{spriteName}");
                if (sp != null)
                {
                    img.sprite = sp;
                    img.type = Image.Type.Sliced;
                }
            }

            return obj;
        }

        private static GameObject CreateText(Transform parent, string name, string text, float fontSize, Vector2 anchoredPos, Vector2 sizeDelta, Color? fontColor = null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var tmp = obj.GetComponent<TextMeshProUGUI>();
            var theme = GetActiveTheme();
            if (theme != null && theme.mainFont != null) tmp.font = theme.mainFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = fontColor ?? Color.white;
            tmp.raycastTarget = false; // Teks tidak boleh memblokir klik tombol di bawahnya
            return obj;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 sizeDelta, Color btnColor, float fontSize = 24, string spriteName = "ui_button_tactile", Color? textColor = null)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(ARKlinikNusantara.UI.UIButtonFeedback));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var img = obj.GetComponent<Image>();
            img.color = btnColor;
            img.raycastTarget = true;

            if (!string.IsNullOrEmpty(spriteName))
            {
                Sprite sp = Resources.Load<Sprite>($"UI/{spriteName}");
                if (sp != null)
                {
                    img.sprite = sp;
                    img.type = Image.Type.Sliced;
                }
            }

            // PERBAIKAN TOTAL: Label tombol harus stretch mengikuti ukuran tombol (anchor 0 to 1)
            // DILARANG word wrapping agar teks tidak pernah tumpah secara vertikal per huruf!
            var textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(obj.transform, false);
            var textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(8f, 2f);
            textRt.offsetMax = new Vector2(-8f, -2f);

            var textTMP = textObj.GetComponent<TextMeshProUGUI>();
            var theme = GetActiveTheme();
            if (theme != null && theme.mainFont != null) textTMP.font = theme.mainFont;
            textTMP.text = label;
            textTMP.fontSize = fontSize;
            textTMP.fontStyle = FontStyles.Bold;
            textTMP.alignment = TextAlignmentOptions.Center;
            textTMP.color = textColor ?? Color.white;
            textTMP.raycastTarget = false;
            textTMP.textWrappingMode = TextWrappingModes.NoWrap; // Mencegah teks terpotong huruf per huruf ke bawah
            textTMP.overflowMode = TextOverflowModes.Truncate;
            textTMP.enableAutoSizing = true;
            textTMP.fontSizeMin = 10f;
            textTMP.fontSizeMax = fontSize;

            return obj;
        }

        private static GameObject CreateMenuCardButton(
            Transform parent,
            string name,
            string title,
            string badgeText,
            string subText,
            string iconName,
            string actionText,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color baseColor,
            Color accentColor,
            string cardSpriteName = "ui_button_tactile",
            string iconPlateSpriteName = "ui_card_cream",
            Color? iconPlateBgColor = null,
            Color? titleColor = null,
            Color? subtitleColor = null,
            Color? pillBgColor = null,
            Color? pillTextColor = null,
            string pillSpriteName = "ui_pill_flat")
        {
            var theme = GetActiveTheme();
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(ARKlinikNusantara.UI.UIButtonFeedback));
            btnObj.transform.SetParent(parent, false);

            var rect = btnObj.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var img = btnObj.GetComponent<Image>();
            img.color = baseColor;
            img.raycastTarget = true;
            Sprite btnSp = Resources.Load<Sprite>($"UI/{cardSpriteName}");
            if (btnSp != null)
            {
                img.sprite = btnSp;
                img.type = Image.Type.Sliced;
            }

            var btn = btnObj.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, theme.primaryText, 0.06f);
            colors.pressedColor = Color.Lerp(Color.white, theme.primaryText, 0.16f);
            colors.selectedColor = colors.highlightedColor;
            btn.colors = colors;

            var hlg = btnObj.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 14, 14);
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // 1. Icon Plate di sisi kiri tombol (Ukuran Tetap Proporsional, Sliced Rounded)
            GameObject iconPlate = new GameObject("IconPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconPlate.transform.SetParent(btnObj.transform, false);
            var plateLe = iconPlate.GetComponent<LayoutElement>();
            plateLe.minWidth = 88f;
            plateLe.minHeight = 88f;
            plateLe.preferredWidth = 95f;
            plateLe.preferredHeight = 95f;
            plateLe.flexibleWidth = 0f;
            plateLe.flexibleHeight = 0f;

            var plateImg = iconPlate.GetComponent<Image>();
            plateImg.color = iconPlateBgColor ?? theme.surfaceCardCream;
            Sprite darkPlateSp = Resources.Load<Sprite>($"UI/{iconPlateSpriteName}");
            if (darkPlateSp != null)
            {
                plateImg.sprite = darkPlateSp;
                plateImg.type = Image.Type.Sliced;
            }
            plateImg.raycastTarget = false;

            // Sprite Icon di dalam Plate
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(iconPlate.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(6, 6);
            iconRect.offsetMax = new Vector2(-6, -6);

            var iconImg = iconObj.GetComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.preserveAspect = true;
            Sprite spr = Resources.Load<Sprite>($"Icons/{iconName}");
            if (spr != null)
            {
                iconImg.sprite = spr;
            }
            else
            {
                iconImg.color = accentColor;
            }

            // 2. Teks Informasi di Tengah (Kolom Vertikal Responsif)
            GameObject textCol = new GameObject("TextColumn", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            textCol.transform.SetParent(btnObj.transform, false);
            var tcVlg = textCol.GetComponent<VerticalLayoutGroup>();
            tcVlg.spacing = 4f;
            tcVlg.childAlignment = TextAnchor.MiddleLeft;
            tcVlg.childControlWidth = true;
            tcVlg.childControlHeight = true;
            tcVlg.childForceExpandWidth = true;
            tcVlg.childForceExpandHeight = false;
            var tcLe = textCol.GetComponent<LayoutElement>();
            tcLe.flexibleWidth = 1f;
            tcLe.minWidth = 120f;

            // 2a. Badge Kategori (>= 28 px)
            GameObject badgeObj = new GameObject("BadgeText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            badgeObj.transform.SetParent(textCol.transform, false);
            var badgeTmp = badgeObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) badgeTmp.font = theme.mainFont;
            badgeTmp.text = badgeText;
            badgeTmp.fontSize = 28;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.MidlineLeft;
            badgeTmp.textWrappingMode = TextWrappingModes.Normal;
            badgeTmp.overflowMode = TextOverflowModes.Overflow;
            badgeTmp.enableAutoSizing = true;
            badgeTmp.fontSizeMin = 28f;
            badgeTmp.fontSizeMax = 28f;
            badgeTmp.color = accentColor;
            badgeTmp.raycastTarget = false;

            // 2b. Judul Utama (>= 28-32 px)
            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            titleObj.transform.SetParent(textCol.transform, false);
            var titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) titleTmp.font = theme.mainFont;
            titleTmp.text = title;
            titleTmp.fontSize = 32;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.textWrappingMode = TextWrappingModes.Normal;
            titleTmp.overflowMode = TextOverflowModes.Overflow;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontSizeMin = 28f;
            titleTmp.fontSizeMax = 34f;
            titleTmp.color = titleColor ?? Color.white;
            titleTmp.raycastTarget = false;

            // 2c. Subtitle Deskripsi (minimal 28 px, navy sekunder #4B5B7D atau lebih gelap)
            GameObject subObj = new GameObject("SubtitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            subObj.transform.SetParent(textCol.transform, false);
            var subTmp = subObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) subTmp.font = theme.mainFont;
            subTmp.text = subText;
            subTmp.fontSize = 28;
            subTmp.alignment = TextAlignmentOptions.MidlineLeft;
            subTmp.textWrappingMode = TextWrappingModes.Normal;
            subTmp.overflowMode = TextOverflowModes.Overflow;
            subTmp.enableAutoSizing = true;
            subTmp.fontSizeMin = 28f;
            subTmp.fontSizeMax = 28f;
            subTmp.color = subtitleColor ?? theme.secondaryText;
            subTmp.raycastTarget = false;

            // 3. Action Pill di Kanan (Rounded Badge Pill)
            GameObject pillObj = new GameObject("ActionPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            pillObj.transform.SetParent(btnObj.transform, false);
            var pillLe = pillObj.GetComponent<LayoutElement>();
            pillLe.minWidth = 148f;
            pillLe.minHeight = 64f;
            pillLe.preferredWidth = 158f;
            pillLe.preferredHeight = 68f;
            pillLe.flexibleWidth = 0f;
            pillLe.flexibleHeight = 0f;

            var pillImg = pillObj.GetComponent<Image>();
            pillImg.color = pillBgColor ?? theme.primaryButtonBg;
            Sprite pillSp = Resources.Load<Sprite>($"UI/{pillSpriteName}");
            if (pillSp != null)
            {
                pillImg.sprite = pillSp;
                pillImg.type = Image.Type.Sliced;
            }
            pillImg.raycastTarget = false;

            GameObject pillTxtObj = new GameObject("PillLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            pillTxtObj.transform.SetParent(pillObj.transform, false);
            var pillTxtRect = pillTxtObj.GetComponent<RectTransform>();
            pillTxtRect.anchorMin = Vector2.zero;
            pillTxtRect.anchorMax = Vector2.one;
            pillTxtRect.offsetMin = new Vector2(8f, 4f);
            pillTxtRect.offsetMax = new Vector2(-8f, -4f);

            var pillTmp = pillTxtObj.GetComponent<TextMeshProUGUI>();
            if (theme != null && theme.mainFont != null) pillTmp.font = theme.mainFont;
            pillTmp.text = actionText;
            pillTmp.fontSize = 28;
            pillTmp.fontStyle = FontStyles.Bold;
            pillTmp.alignment = TextAlignmentOptions.Center;
            pillTmp.enableAutoSizing = true;
            pillTmp.fontSizeMin = 26f;
            pillTmp.fontSizeMax = 28f;
            pillTmp.color = pillTextColor ?? Color.white;
            pillTmp.raycastTarget = false;

            return btnObj;
        }

        private static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            var comp = target.GetComponent<T>();
            if (comp == null) comp = target.AddComponent<T>();
            return comp;
        }

        private static void SetColor(GameObject target, Color color)
        {
            var r = target.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(s);
                m.color = color;
                r.material = m;
            }
        }

        private static void SetHotspotData(PatientBodyHotspot hs, BodyPartArea area, ARKlinikNusantara.Core.PatientCondition cond)
        {
            var fArea = typeof(PatientBodyHotspot).GetField("targetArea", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fArea != null) fArea.SetValue(hs, area);

            var fCond = typeof(PatientBodyHotspot).GetField("relevantCondition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fCond != null) fCond.SetValue(hs, cond);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null) return;
            var f = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null)
            {
                f.SetValue(target, value);
            }
        }
        #endregion
    }
}
