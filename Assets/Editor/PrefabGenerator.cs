using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Core;
    using ARKlinikNusantara.Visuals;

    /// <summary>
    /// Editor Script untuk membuat seluruh aset 3D Prefabs berbasis Unity Primitives secara otomatis:
    /// 1. Prefab Kasur Pasien (Kasur, bantal, dummy karakter, 3 hotspot collider, shadow receiver).
    /// 2. Prefab Bahan Herbal (Sirih, Lidah Buaya, Jahe).
    /// 3. Prefab Alat P3K (Perban Kasa, Plester, Botol Antiseptik).
    /// 4. Prefab Reticle AR (Cincin penanda permukaan meja/lantai).
    /// Menyimpan semua prefab ke 'Assets/Resources/Prefabs/' dan otomatis menautkannya
    /// ke field 'prefabModel' pada ItemData dan 'patientPrefab' pada PatientCaseData.
    /// </summary>
    public static class PrefabGenerator
    {
        private const string PREFAB_DIR = "Assets/Resources/Prefabs";
        private const string MAT_DIR = "Assets/Resources/Prefabs/Materials";
        private const string SHADOW_RECEIVER_SHADER_PATH = "Assets/MobileARTemplateAssets/Shaders/URPShadowReceiver.shader";
        private const string MESH_DIR = "Assets/Resources/Prefabs/Meshes";
        private const string LOW_POLY_SPHERE_PATH = "Assets/Resources/Prefabs/Meshes/Mesh_LowPolySphere.asset";
        private const string LOW_POLY_CAPSULE_PATH = "Assets/Resources/Prefabs/Meshes/Mesh_LowPolyCapsule.asset";
        private const string HOTSPOT_RING_PATH = "Assets/Resources/Prefabs/Meshes/Mesh_HotspotRing.asset";
        private const string DONI_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/Doni.fbx";
        private const string DONI_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/Doni-Atlas.png";
        private const string SITI_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/Siti.fbx";
        private const string SITI_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/Siti-Atlas.png";
        private const string BUDI_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/Budi.fbx";
        private const string BUDI_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/Budi-Atlas.png";
        private const string CLINIC_BED_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/ClinicBed.fbx";
        private const string CLINIC_BED_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/ClinicBed.png";
        private const string CABINET_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/BedsideCabinet.fbx";
        private const string CABINET_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/BedsideCabinet-BaseColor.png";
        private const string MONITOR_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/PatientMonitor.fbx";
        private const string MONITOR_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/PatientMonitor-BaseColor.png";
        private const string FIRST_AID_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/FirstAidKit.fbx";
        private const string FIRST_AID_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/FirstAidKit-Atlas.png";
        private const string IV_STAND_FBX_PATH = "Assets/ThirdParty/ClinicARNusantara/IVStand.fbx";
        private const string IV_STAND_TEX_PATH = "Assets/ThirdParty/ClinicARNusantara/Textures/IVStand-Atlas.png";
        private const string DONI_MAT_DIR = "Assets/ThirdParty/ClinicARNusantara/Materials";
        private const string VERTEX_COLOR_SHADER_NAME = "KlinikNusantara/URP VertexColor Lit";
        private const string WARM_COMPRESS_MESH_PATH = "Assets/Resources/Prefabs/Meshes/Mesh_WarmCompressCloth.asset";

        public static void EnsureLowPolyPrimitiveMeshes(out Mesh lowPolySphere, out Mesh lowPolyCapsule)
        {
            if (!AssetDatabase.IsValidFolder(MESH_DIR))
            {
                AssetDatabase.CreateFolder(PREFAB_DIR, "Meshes");
            }

            lowPolySphere = AssetDatabase.LoadAssetAtPath<Mesh>(LOW_POLY_SPHERE_PATH);
            if (lowPolySphere == null)
            {
                lowPolySphere = BuildLowPolySphereMesh(lonSegments: 12, latSegments: 7, radius: 0.5f);
                lowPolySphere.name = "Mesh_LowPolySphere";
                AssetDatabase.CreateAsset(lowPolySphere, LOW_POLY_SPHERE_PATH);
            }

            lowPolyCapsule = AssetDatabase.LoadAssetAtPath<Mesh>(LOW_POLY_CAPSULE_PATH);
            if (lowPolyCapsule == null)
            {
                lowPolyCapsule = BuildLowPolyCapsuleMesh(lonSegments: 12, hemiRings: 3, radius: 0.5f, cylinderHeight: 1.0f);
                lowPolyCapsule.name = "Mesh_LowPolyCapsule";
                AssetDatabase.CreateAsset(lowPolyCapsule, LOW_POLY_CAPSULE_PATH);
            }
        }

        public static int ReplaceSphereAndCapsuleMeshes(GameObject root, Mesh lowPolySphere, Mesh lowPolyCapsule)
        {
            if (root == null) return 0;
            int replaced = 0;
            var filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                string mName = mf.sharedMesh.name;
                if (mName == "Sphere" && lowPolySphere != null)
                {
                    mf.sharedMesh = lowPolySphere;
                    replaced++;
                }
                else if (mName == "Capsule" && lowPolyCapsule != null)
                {
                    mf.sharedMesh = lowPolyCapsule;
                    replaced++;
                }
            }
            return replaced;
        }

        private static void AddOutwardTri(System.Collections.Generic.List<int> tris, System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<Vector3> norms, int a, int b, int c)
        {
            Vector3 v0 = verts[a], v1 = verts[b], v2 = verts[c];
            Vector3 nAvg = norms[a] + norms[b] + norms[c];
            if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), nAvg) < 0f)
            {
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
            else
            {
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
        }

        private static Mesh BuildLowPolySphereMesh(int lonSegments, int latSegments, float radius)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var norms = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            int stride = lonSegments + 1;
            for (int lat = 0; lat <= latSegments; lat++)
            {
                float v = (float)lat / latSegments;
                float phi = v * Mathf.PI;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);

                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = (float)lon / lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(sinPhi * Mathf.Cos(theta), cosPhi, sinPhi * Mathf.Sin(theta)).normalized;
                    verts.Add(n * radius);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }

            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int i0 = lat * stride + lon;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    if (lat != 0) AddOutwardTri(tris, verts, norms, i0, i1, i3);
                    if (lat != latSegments - 1) AddOutwardTri(tris, verts, norms, i0, i3, i2);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildLowPolyCapsuleMesh(int lonSegments, int hemiRings, float radius, float cylinderHeight)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var norms = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            float halfCyl = cylinderHeight * 0.5f;
            float totalH = cylinderHeight + radius * 2f;
            var rings = new System.Collections.Generic.List<(float y, float r, float cy)>();

            // Top hemisphere (pole down to top cylinder edge)
            for (int r = 0; r <= hemiRings; r++)
            {
                float alpha = ((float)r / hemiRings) * (Mathf.PI * 0.5f);
                rings.Add((halfCyl + Mathf.Cos(alpha) * radius, Mathf.Sin(alpha) * radius, halfCyl));
            }
            // Bottom hemisphere (bottom cylinder edge down to pole)
            for (int r = 0; r <= hemiRings; r++)
            {
                float alpha = ((float)r / hemiRings) * (Mathf.PI * 0.5f);
                rings.Add((-halfCyl - Mathf.Sin(alpha) * radius, Mathf.Cos(alpha) * radius, -halfCyl));
            }

            int stride = lonSegments + 1;
            int ringCount = rings.Count;
            for (int ri = 0; ri < ringCount; ri++)
            {
                var ring = rings[ri];
                float v = (ring.y + totalH * 0.5f) / totalH;
                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float u = (float)lon / lonSegments;
                    float theta = u * Mathf.PI * 2f;
                    float x = Mathf.Cos(theta) * ring.r;
                    float z = Mathf.Sin(theta) * ring.r;
                    Vector3 pos = new Vector3(x, ring.y, z);
                    Vector3 n = (pos - new Vector3(0f, ring.cy, 0f)).normalized;
                    if (n.sqrMagnitude < 0.001f) n = Vector3.up;
                    verts.Add(pos);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int ri = 0; ri < ringCount - 1; ri++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int i0 = ri * stride + lon;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    if (ri != 0) AddOutwardTri(tris, verts, norms, i0, i1, i3);
                    if (ri != ringCount - 2) AddOutwardTri(tris, verts, norms, i0, i3, i2);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static int StripDecorativeColliders(GameObject root, bool keepRootCollider, bool keepHotspotColliders)
        {
            if (root == null) return 0;
            int removed = 0;
            var colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                var col = colliders[i];
                if (col == null) continue;
                bool keep = (keepRootCollider && col.gameObject == root) ||
                            (keepHotspotColliders && col.GetComponent<PatientBodyHotspot>() != null);
                if (!keep)
                {
                    Object.DestroyImmediate(col);
                    removed++;
                }
            }
            return removed;
        }

        public static Shader EnsureShadowReceiverShaderAlwaysIncluded()
        {
            Shader shadowShader = AssetDatabase.LoadAssetAtPath<Shader>(SHADOW_RECEIVER_SHADER_PATH);
            if (shadowShader == null)
            {
                Debug.LogWarning($"[PrefabGenerator] URPShadowReceiver.shader tidak ditemukan di {SHADOW_RECEIVER_SHADER_PATH}");
                return null;
            }

            Object graphicsSettings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings != null)
            {
                var graphicsSO = new SerializedObject(graphicsSettings);
                var alwaysIncluded = graphicsSO.FindProperty("m_AlwaysIncludedShaders");
                if (alwaysIncluded != null && alwaysIncluded.isArray)
                {
                    bool exists = false;
                    for (int i = 0; i < alwaysIncluded.arraySize; i++)
                    {
                        var elem = alwaysIncluded.GetArrayElementAtIndex(i);
                        if (elem.objectReferenceValue == shadowShader)
                        {
                            exists = true;
                            break;
                        }
                    }

                    if (!exists)
                    {
                        int idx = alwaysIncluded.arraySize;
                        alwaysIncluded.InsertArrayElementAtIndex(idx);
                        alwaysIncluded.GetArrayElementAtIndex(idx).objectReferenceValue = shadowShader;
                        graphicsSO.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            return shadowShader;
        }

        [MenuItem("Klinik Nusantara/Rebuild Patient Bed Prefab")]
        public static void RebuildPatientBedPrefab()
        {
            Debug.Log("[PrefabGenerator] Membangun ulang Prefab_PatientBed...");
            EnsureFolders();
            CreatePatientBedPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrefabGenerator] Sukses! Prefab_PatientBed.prefab berhasil dibangun ulang.");
        }

        [MenuItem("Klinik Nusantara/Generate 3D Prefabs")]
        public static void GenerateAllPrefabs()
        {
            Debug.Log("[PrefabGenerator] Memulai pembuatan prefab 3D...");

            EnsureFolders();

            // 1. Buat Prefab Kasur Pasien Lengkap
            GameObject bedPrefab = CreatePatientBedPrefab();

            // 2. Buat Prefab Reticle AR
            GameObject reticlePrefab = CreateARReticlePrefab();

            // 3. Buat Prefab Bahan Herbal (3 jenis)
            GameObject sirihPrefab = CreateHerbalPlantPrefab("Prefab_Item_DaunSirih", new Color(0.18f, 0.65f, 0.25f));
            GameObject aloePrefab = CreateAloePlantPrefab("Prefab_Item_LidahBuaya", new Color(0.25f, 0.75f, 0.35f));
            GameObject jahePrefab = CreateGingerRootPrefab("Prefab_Item_Jahe", new Color(0.75f, 0.55f, 0.25f));

            // 4. Buat Prefab Alat P3K (7 jenis)
            GameObject airMengalirPrefab = CreateRunningWaterPrefab("Prefab_Item_AirMengalir");
            GameObject perbanPrefab = CreateBandageRollPrefab("Prefab_Item_PerbanBersih");
            GameObject perbanElastisPrefab = CreateElasticBandagePrefab("Prefab_Item_PerbanElastis");
            GameObject plesterPrefab = CreatePlasterBoxPrefab("Prefab_Item_PlesterCepat");
            GameObject antiseptikPrefab = CreateAntisepticBottlePrefab("Prefab_Item_CairanAntiseptik");
            GameObject dinginPrefab = CreateColdCompressPrefab("Prefab_Item_KompresDingin");
            GameObject hangatPrefab = CreateWarmCompressPrefab("Prefab_Item_KompresHangat");

            // 5. Buat Prefab Partikel Visual Efek (Sparkle Bintang & Konfeti Sembuh)
            CreateSparkleParticlePrefab();
            CreateConfettiParticlePrefab();

            // 6. Sambungkan ke ScriptableObjects (ItemData & PatientCaseData)
            LinkPrefabsToScriptableObjects(
                bedPrefab,
                airMengalirPrefab,
                sirihPrefab,
                aloePrefab,
                jahePrefab,
                perbanPrefab,
                perbanElastisPrefab,
                plesterPrefab,
                antiseptikPrefab,
                dinginPrefab,
                hangatPrefab
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[PrefabGenerator] Sukses! Seluruh 3D Prefabs telah dibuat dan ditautkan ke ScriptableObjects.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(PREFAB_DIR))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
            }
            if (!AssetDatabase.IsValidFolder(MAT_DIR))
            {
                AssetDatabase.CreateFolder(PREFAB_DIR, "Materials");
            }
        }

        private static Material GetOrCreateMaterial(string name, Color color, float smoothness = 0.2f, float metallic = 0.0f, Color? emission = null, string textureName = null, string emissionTexName = null)
        {
            string path = $"{MAT_DIR}/Mat_{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            // Auto-deteksi tekstur kaya detail berdasarkan nama material
            if (string.IsNullOrEmpty(textureName))
            {
                if (name.Contains("MonitorScreenDark")) { textureName = "tex_vitals_ecg"; emissionTexName = "tex_vitals_ecg"; }
                else if (name.Contains("SalineClear") || name.Contains("IVFluidBag")) textureName = "tex_saline_bag";
                else if (name.Contains("BlanketTeal")) textureName = "tex_hospital_blanket";
                else if (name.Contains("BandageWhite") || name.Contains("Gauze")) textureName = "tex_gauze_bandage";
                else if (name.Contains("PlasterBeige") || name.Contains("PlasterWhite")) textureName = "tex_plaster_pattern";
                else if (name.Contains("BottleAmber") || name.Contains("Antiseptic")) textureName = "tex_antiseptic_label";
                else if (name.Contains("ColdIceBlue") || name.Contains("IcePackBlue") || name.Contains("CryoGel")) textureName = "tex_cryo_gel";
                else if (name.Contains("WarmTowelAmber") || name.Contains("WarmTowelTrim")) textureName = "tex_warm_waffle";
                else if (name.Contains("Sirih") || name.Contains("LeafVein")) textureName = "tex_leaf_vein";
                else if (name.Contains("Aloe") && !name.Contains("Gel")) textureName = "tex_aloe_spear";
                else if (name.Contains("Bamboo") || name.Contains("Woven")) textureName = "tex_bamboo_weave";
                else if (name.Contains("Ginger") && !name.Contains("Drink")) textureName = "tex_ginger_skin";
            }

            if (!string.IsNullOrEmpty(textureName))
            {
                Texture2D mainTex = Resources.Load<Texture2D>($"Prefabs/Textures/{textureName}");
                if (mainTex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
                }
            }

            if (!string.IsNullOrEmpty(emissionTexName))
            {
                Texture2D emTex = Resources.Load<Texture2D>($"Prefabs/Textures/{emissionTexName}");
                if (emTex != null)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", emTex);
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.white * 1.5f);
                }
            }
            else if (emission.HasValue && emission.Value != Color.black)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else if (string.IsNullOrEmpty(emissionTexName))
            {
                mat.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        #region 1. Prefab Kasur Pasien
        private static GameObject CreatePatientBedPrefab()
        {
            string savePath = $"{PREFAB_DIR}/Prefab_PatientBed.prefab";

            GameObject root = new GameObject("PatientBed");

            // 1. Kasur Klinik (ClinicBed.fbx jika tersedia; fallback ke primitif lama)
            GameObject clinicBedFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CLINIC_BED_FBX_PATH);
            bool useClinicBedFbx = clinicBedFbx != null;
            const float BED_UNIFORM_SCALE = 0.90f;
            float mattressTopY = 0.17f;

            if (useClinicBedFbx)
            {
                ConfigureClinicBedImportSettingsAndMaterials(out Material bedMat);

                GameObject bedInst = Object.Instantiate(clinicBedFbx, root.transform, false);
                bedInst.name = "ClinicBed_FBX";
                bedInst.transform.localPosition = Vector3.zero;
                // Preserve the FBX root's imported X rotation (single-mesh FBX stores Blender Z-up -> Y-up on root)
                bedInst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f) * bedInst.transform.localRotation;
                bedInst.transform.localScale = Vector3.one * BED_UNIFORM_SCALE;

                bool hasBedBounds = false;
                Bounds bedBounds = default;
                foreach (var r in bedInst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = bedMat;
                    if (!hasBedBounds) { bedBounds = r.bounds; hasBedBounds = true; }
                    else bedBounds.Encapsulate(r.bounds);
                }
                if (hasBedBounds)
                {
                    bedInst.transform.localPosition += new Vector3(
                        -bedBounds.center.x,
                        -bedBounds.min.y,
                        -bedBounds.center.z
                    );
                }

                // Tinggi permukaan kasur teal di ClinicBed.blend adalah Z = 0.510
                mattressTopY = 0.510f * BED_UNIFORM_SCALE;
            }
            else
            {
                // 1. Rangka Kasur Rumah Sakit (Medical Bed Frame) - PBR Enamel Halus
                GameObject bedFrame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bedFrame.name = "BedFrame";
                bedFrame.transform.SetParent(root.transform, false);
                bedFrame.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                bedFrame.transform.localScale = new Vector3(0.82f, 0.10f, 1.62f);
                bedFrame.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalFrame", new Color(0.92f, 0.94f, 0.96f), 0.78f, 0.20f);

                // Kasur Busa Medis (Mattress) - Kain Halus Matte
                GameObject mattress = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mattress.name = "Mattress";
                mattress.transform.SetParent(root.transform, false);
                mattress.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                mattress.transform.localScale = new Vector3(0.78f, 0.18f, 1.56f);
                mattress.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("MattressSheet", new Color(0.92f, 0.96f, 1.0f), 0.05f, 0.0f);

                // Sandaran Kepala (Headboard)
                GameObject headboard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                headboard.name = "Headboard";
                headboard.transform.SetParent(root.transform, false);
                headboard.transform.localPosition = new Vector3(0f, 0.22f, 0.80f);
                headboard.transform.localScale = new Vector3(0.82f, 0.44f, 0.08f);
                headboard.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalFrame", new Color(0.92f, 0.94f, 0.96f), 0.78f, 0.20f);

                // Sandaran Kaki (Footboard)
                GameObject footboard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                footboard.name = "Footboard";
                footboard.transform.SetParent(root.transform, false);
                footboard.transform.localPosition = new Vector3(0f, 0.14f, -0.80f);
                footboard.transform.localScale = new Vector3(0.82f, 0.32f, 0.08f);
                footboard.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalFrame", new Color(0.92f, 0.94f, 0.96f), 0.78f, 0.20f);

                // Pagar Pengaman Samping Kasur (Side Safety Rails) - Stainless Steel Chrome
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    rail.name = $"SideRail_{(side > 0 ? "R" : "L")}";
                    rail.transform.SetParent(root.transform, false);
                    rail.transform.localPosition = new Vector3(side * 0.41f, 0.22f, 0.15f);
                    rail.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    rail.transform.localScale = new Vector3(0.025f, 0.35f, 0.025f);
                    rail.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BedLegMetal", new Color(0.78f, 0.82f, 0.86f), 0.90f, 0.88f);
                }

                // Kaki Kasur dengan Roda Klinis (Bed Legs & Casters)
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        leg.name = $"BedLeg_{x}_{z}";
                        leg.transform.SetParent(root.transform, false);
                        leg.transform.localPosition = new Vector3(x * 0.36f, -0.22f, z * 0.70f);
                        leg.transform.localScale = new Vector3(0.045f, 0.14f, 0.045f);
                        leg.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BedLegMetal", new Color(0.78f, 0.82f, 0.86f), 0.90f, 0.88f);

                        // Roda kecil klinis dengan karet hitam halus
                        GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        wheel.name = "Wheel";
                        wheel.transform.SetParent(leg.transform, false);
                        wheel.transform.localPosition = new Vector3(0f, -0.95f, 0f);
                        wheel.transform.localScale = new Vector3(1.4f, 0.6f, 1.4f);
                        wheel.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WheelBlack", new Color(0.18f, 0.18f, 0.20f), 0.25f, 0.05f);
                    }
                }

                // Bantal Lembut Pasien (Comfortable Pillow) - Lembut Matte
                GameObject pillow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillow.name = "Pillow";
                pillow.transform.SetParent(root.transform, false);
                pillow.transform.localPosition = new Vector3(0f, 0.20f, 0.55f);
                pillow.transform.localScale = new Vector3(0.58f, 0.10f, 0.30f);
                pillow.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PillowCloth", new Color(1.0f, 0.98f, 0.92f), 0.05f, 0.0f);
            }

            float legacyDeltaY = mattressTopY - 0.17f;

            // Selimut Pasien Rumah Sakit (Medical Hospital Blanket) - Kain Teal Halus (untuk fallback Budi)
            GameObject blanket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blanket.name = "PatientBlanket";
            blanket.transform.SetParent(root.transform, false);
            blanket.transform.localPosition = new Vector3(0f, 0.23f + legacyDeltaY, -0.25f);
            blanket.transform.localScale = new Vector3(useClinicBedFbx ? 0.70f : 0.76f, 0.16f, 0.98f);
            blanket.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BlanketTeal", new Color(0.12f, 0.55f, 0.48f), 0.08f, 0.0f);

            // Lipatan Putih di Tepi Selimut (Blanket Fold Trim)
            GameObject blanketTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blanketTrim.name = "BlanketTrim";
            blanketTrim.transform.SetParent(root.transform, false);
            blanketTrim.transform.localPosition = new Vector3(0f, 0.25f + legacyDeltaY, 0.24f);
            blanketTrim.transform.localScale = new Vector3(useClinicBedFbx ? 0.71f : 0.77f, 0.13f, 0.10f);
            blanketTrim.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SheetWhite", new Color(0.96f, 0.98f, 1.0f), 0.08f, 0.0f);

            // 1b. Tiang Infus Medis (IVStand.fbx jika tersedia; fallback ke primitif lama)
            bool hasCabinetFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CABINET_FBX_PATH) != null;
            GameObject ivStandFbx = AssetDatabase.LoadAssetAtPath<GameObject>(IV_STAND_FBX_PATH);
            if (ivStandFbx != null)
            {
                ConfigureIVStandImportSettingsAndMaterials(out Material ivMat);
                GameObject ivStand = Object.Instantiate(ivStandFbx, root.transform, false);
                ivStand.name = "IVStand";
                ivStand.transform.localPosition = Vector3.zero;
                // Face mid-pole chart paper & IV bag label forward-left toward player camera
                ivStand.transform.localRotation = Quaternion.Euler(0f, 160f, 0f) * ivStand.transform.localRotation;
                ivStand.transform.localScale = Vector3.one;

                bool hasIvBounds = false;
                Bounds ivBounds = default;
                foreach (var r in ivStand.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = ivMat;
                    if (!hasIvBounds) { ivBounds = r.bounds; hasIvBounds = true; }
                    else ivBounds.Encapsulate(r.bounds);
                }

                Vector3 targetPos = useClinicBedFbx
                    ? new Vector3(0.64f, 0f, 0.78f)
                    : new Vector3(0.58f, -0.22f, 0.72f);
                if (hasIvBounds)
                {
                    ivStand.transform.localPosition = new Vector3(
                        targetPos.x - ivBounds.center.x,
                        targetPos.y - ivBounds.min.y,
                        targetPos.z - ivBounds.center.z
                    );
                }
                else
                {
                    ivStand.transform.localPosition = targetPos;
                }
            }
            else
            {
                GameObject ivStand = new GameObject("IVStand");
                ivStand.transform.SetParent(root.transform, false);
                ivStand.transform.localPosition = useClinicBedFbx
                    ? new Vector3(hasCabinetFbx ? 0.62f : 0.58f, 0.17f, hasCabinetFbx ? 0.78f : 0.72f)
                    : new Vector3(0.55f, 0f, 0.65f);

                GameObject ivPole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ivPole.name = "Pole";
                ivPole.transform.SetParent(ivStand.transform, false);
                ivPole.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                ivPole.transform.localScale = new Vector3(0.025f, 0.70f, 0.025f);
                ivPole.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BedLegMetal", new Color(0.82f, 0.85f, 0.88f), 0.95f, 0.90f);

                for (int r = 0; r < 4; r++)
                {
                    GameObject ivLeg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    ivLeg.name = $"IVLeg_{r}";
                    ivLeg.transform.SetParent(ivStand.transform, false);
                    ivLeg.transform.localPosition = new Vector3(0f, -0.15f, 0f);
                    ivLeg.transform.localRotation = Quaternion.Euler(90f, r * 90f, 0f);
                    ivLeg.transform.localScale = new Vector3(0.02f, 0.15f, 0.02f);
                    ivLeg.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BedLegMetal", new Color(0.82f, 0.85f, 0.88f), 0.95f, 0.90f);
                }

                GameObject ivHook = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ivHook.name = "Hook";
                ivHook.transform.SetParent(ivStand.transform, false);
                ivHook.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                ivHook.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                ivHook.transform.localScale = new Vector3(0.015f, 0.12f, 0.015f);
                ivHook.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BedLegMetal", new Color(0.82f, 0.85f, 0.88f), 0.95f, 0.90f);

                GameObject salineBag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                salineBag.name = "SalineBag";
                salineBag.transform.SetParent(ivStand.transform, false);
                salineBag.transform.localPosition = new Vector3(-0.08f, 1.10f, 0f);
                salineBag.transform.localScale = new Vector3(0.08f, 0.18f, 0.04f);
                salineBag.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SalineClear", new Color(0.85f, 0.95f, 1.0f, 0.75f), 0.85f, 0.1f);

                GameObject dripChamber = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dripChamber.name = "DripChamber";
                dripChamber.transform.SetParent(salineBag.transform, false);
                dripChamber.transform.localPosition = new Vector3(0f, -0.65f, 0f);
                dripChamber.transform.localScale = new Vector3(0.35f, 0.20f, 0.35f);
                dripChamber.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SalineClear", new Color(0.85f, 0.95f, 1.0f, 0.80f), 0.85f, 0.1f);
            }

            // 1c. Monitor Tanda Vital Pasien (Bedside Vital Signs Monitor)
            GameObject monitorStand = new GameObject("VitalsMonitor");
            monitorStand.transform.SetParent(root.transform, false);
            monitorStand.transform.localPosition = useClinicBedFbx ? new Vector3(-0.56f, 0.56f, 0.62f) : new Vector3(-0.52f, 0.28f, 0.70f);

            GameObject monArm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            monArm.name = "Arm";
            monArm.transform.SetParent(monitorStand.transform, false);
            monArm.transform.localPosition = new Vector3(0.08f, -0.15f, 0f);
            monArm.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            monArm.transform.localScale = new Vector3(0.02f, 0.18f, 0.02f);
            monArm.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BedLegMetal", new Color(0.78f, 0.82f, 0.86f), 0.90f, 0.88f);

            GameObject monBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            monBody.name = "MonitorBody";
            monBody.transform.SetParent(monitorStand.transform, false);
            monBody.transform.localRotation = Quaternion.Euler(15f, 25f, 0f);
            monBody.transform.localScale = new Vector3(0.24f, 0.18f, 0.06f);
            monBody.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalFrame", new Color(0.92f, 0.94f, 0.96f), 0.78f, 0.20f);

            GameObject monScreen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            monScreen.name = "Screen";
            monScreen.transform.SetParent(monBody.transform, false);
            monScreen.transform.localPosition = new Vector3(0f, 0f, -0.52f);
            monScreen.transform.localScale = new Vector3(0.88f, 0.82f, 0.05f);
            monScreen.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("MonitorScreenDark", new Color(0.04f, 0.08f, 0.06f), 0.90f, 0.1f, new Color(0.15f, 0.85f, 0.35f) * 0.45f);

            // 2. Karakter Pasien Anak Stylized (Cute Low-Poly Pediatric Patient)
            GameObject patientRoot = new GameObject("PatientCharacter");
            patientRoot.transform.SetParent(root.transform, false);
            patientRoot.transform.localPosition = new Vector3(0f, legacyDeltaY, 0f);

            // Badan & Baju Pasien (Gown) - Katun Halus Mint
            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "TorsoGown";
            torso.transform.SetParent(patientRoot.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.24f, 0.26f);
            torso.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            torso.transform.localScale = new Vector3(0.34f, 0.26f, 0.28f);
            torso.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PatientGownMint", new Color(0.65f, 0.88f, 0.80f), 0.08f, 0.0f);
            torso.AddComponent<PatientBreathingIdle>();

            // Kerah Baju Pasien (Gown Collar Trim)
            GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "GownCollar";
            collar.transform.SetParent(patientRoot.transform, false);
            collar.transform.localPosition = new Vector3(0f, 0.245f, 0.38f);
            collar.transform.localScale = new Vector3(0.20f, 0.02f, 0.16f);
            collar.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SheetWhite", new Color(0.96f, 0.98f, 1.0f), 0.08f, 0.0f);

            // Leher Karakter (Neck)
            GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name = "Neck";
            neck.transform.SetParent(patientRoot.transform, false);
            neck.transform.localPosition = new Vector3(0f, 0.25f, 0.41f);
            neck.transform.localScale = new Vector3(0.12f, 0.04f, 0.12f);
            neck.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildSkin", new Color(0.96f, 0.82f, 0.72f), 0.15f, 0.0f);

            // Lencana Palang Medis pada Baju Pasien
            GameObject gownBadge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gownBadge.name = "MedicalCrossBadge";
            gownBadge.transform.SetParent(torso.transform, false);
            gownBadge.transform.localPosition = new Vector3(0.25f, 0f, -0.52f);
            gownBadge.transform.localScale = new Vector3(0.25f, 0.25f, 0.06f);
            gownBadge.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CrossRed", new Color(0.92f, 0.18f, 0.18f), 0.35f, 0.0f);

            // Kepala Anak (Head) - Kulit Bersih Matte
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(patientRoot.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.28f, 0.54f);
            head.transform.localScale = new Vector3(0.30f, 0.28f, 0.28f);
            head.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildSkin", new Color(0.96f, 0.82f, 0.72f), 0.15f, 0.0f);

            // Telinga Lucu di Kiri & Kanan Kepala (Ears)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject ear = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ear.name = $"Ear_{(side > 0 ? "R" : "L")}";
                ear.transform.SetParent(head.transform, false);
                ear.transform.localPosition = new Vector3(side * 0.48f, 0f, 0f);
                ear.transform.localRotation = Quaternion.Euler(0f, side * 15f, 0f);
                ear.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
                ear.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildSkin", new Color(0.96f, 0.82f, 0.72f), 0.15f, 0.0f);
            }

            // Rambut Bergaya (Cute Hair)
            GameObject hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hair.name = "Hair";
            hair.transform.SetParent(head.transform, false);
            hair.transform.localPosition = new Vector3(0f, 0.20f, 0.15f);
            hair.transform.localScale = new Vector3(1.08f, 0.90f, 1.05f);
            hair.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildHairDark", new Color(0.18f, 0.12f, 0.08f), 0.22f, 0.0f);

            // Poni Rambut Lucu (Cute Hair Bangs framing the face)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject bang = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bang.name = $"HairBang_{(side > 0 ? "R" : "L")}";
                bang.transform.SetParent(head.transform, false);
                bang.transform.localPosition = new Vector3(side * 0.24f, 0.30f, -0.28f);
                bang.transform.localRotation = Quaternion.Euler(-25f, side * 20f, side * 15f);
                bang.transform.localScale = new Vector3(0.38f, 0.22f, 0.26f);
                bang.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildHairDark", new Color(0.18f, 0.12f, 0.08f), 0.22f, 0.0f);
            }

            // Mata Pasien Lucu & Ekspresif (Cute Stylized Eyes)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = $"Eye_{(side > 0 ? "R" : "L")}";
                eye.transform.SetParent(head.transform, false);
                eye.transform.localPosition = new Vector3(side * 0.28f, 0.04f, -0.42f);
                eye.transform.localScale = new Vector3(0.18f, 0.22f, 0.12f);
                eye.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildEyeDark", new Color(0.12f, 0.08f, 0.06f), 0.95f, 0.0f);

                // Kilauan cahaya di mata (Glossy with Bloom Emission)
                GameObject shine = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                shine.name = "Shine";
                shine.transform.SetParent(eye.transform, false);
                shine.transform.localPosition = new Vector3(0.22f, 0.25f, -0.45f);
                shine.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);
                shine.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("EyeShineWhite", Color.white, 0.95f, 0.0f, Color.white * 1.5f);

                // Alis lembut
                GameObject brow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                brow.name = "Eyebrow";
                brow.transform.SetParent(head.transform, false);
                brow.transform.localPosition = new Vector3(side * 0.28f, 0.20f, -0.42f);
                brow.transform.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
                brow.transform.localScale = new Vector3(0.16f, 0.04f, 0.04f);
                brow.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildHairDark", new Color(0.18f, 0.12f, 0.08f), 0.22f, 0.0f);
            }

            // Senyum / Mulut Pasien Ramah
            GameObject mouth = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mouth.name = "Mouth";
            mouth.transform.SetParent(head.transform, false);
            mouth.transform.localPosition = new Vector3(0f, -0.22f, -0.42f);
            mouth.transform.localScale = new Vector3(0.16f, 0.08f, 0.08f);
            mouth.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildMouthRose", new Color(0.88f, 0.45f, 0.45f), 0.3f, 0.0f);

            // Pipi Merona / Blush
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject blush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blush.name = $"CheekBlush_{(side > 0 ? "R" : "L")}";
                blush.transform.SetParent(head.transform, false);
                blush.transform.localPosition = new Vector3(side * 0.40f, -0.15f, -0.32f);
                blush.transform.localScale = new Vector3(0.20f, 0.12f, 0.10f);
                blush.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CheekBlush", new Color(1.0f, 0.60f, 0.60f, 0.6f), 0.1f, 0.0f);
            }

            // Kain Kompres Hangat di Dahi (Prop_FeverCoolingPatch - Warna Hangat Krem/Oranye Lembut)
            GameObject coolingPatch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coolingPatch.name = "Prop_FeverCoolingPatch";
            coolingPatch.transform.SetParent(head.transform, false);
            coolingPatch.transform.localPosition = new Vector3(0f, 0.28f, -0.35f);
            coolingPatch.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            coolingPatch.transform.localScale = new Vector3(0.48f, 0.16f, 0.06f);
            coolingPatch.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WarmCompressPatch", new Color(0.98f, 0.82f, 0.62f, 0.95f), 0.12f, 0.0f);
            var cpCol = coolingPatch.GetComponent<Collider>();
            if (cpCol != null) Object.DestroyImmediate(cpCol);
            coolingPatch.SetActive(false);

            // Lengan & Tangan Pasien (Arms & Hands resting over blanket)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                arm.name = $"Arm_{(side > 0 ? "R" : "L")}";
                arm.transform.SetParent(patientRoot.transform, false);
                arm.transform.localPosition = new Vector3(side * 0.26f, 0.26f, 0.16f);
                arm.transform.localRotation = Quaternion.Euler(75f, side * 10f, 0f);
                arm.transform.localScale = new Vector3(0.09f, 0.18f, 0.09f);
                arm.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PatientGownMint", new Color(0.65f, 0.88f, 0.80f));

                GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hand.name = "Hand";
                hand.transform.SetParent(arm.transform, false);
                hand.transform.localPosition = new Vector3(0f, -1.0f, 0f);
                hand.transform.localScale = new Vector3(1.1f, 0.9f, 1.1f);
                hand.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildSkin", new Color(0.96f, 0.82f, 0.72f));

                // Visual Props Luka Gores & Perban di Lengan Kanan (Arm_R)
                if (side > 0)
                {
                    // 1. Bekas Luka Gores Merah
                    GameObject wound = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wound.name = "Prop_WoundScratch";
                    wound.transform.SetParent(arm.transform, false);
                    wound.transform.localPosition = new Vector3(0f, 0.05f, -0.95f);
                    wound.transform.localScale = new Vector3(0.35f, 0.85f, 0.10f);
                    wound.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WoundRed", new Color(0.85f, 0.18f, 0.18f));
                    var wCol = wound.GetComponent<Collider>();
                    if (wCol != null) Object.DestroyImmediate(wCol);
                    wound.SetActive(false);

                    // 2. Perban Bersih Melilit Lengan
                    GameObject bandageArm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    bandageArm.name = "Prop_BandageArm";
                    bandageArm.transform.SetParent(arm.transform, false);
                    bandageArm.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                    bandageArm.transform.localScale = new Vector3(1.18f, 0.45f, 1.18f);
                    bandageArm.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BandageWhite", new Color(0.95f, 0.95f, 0.98f));
                    var bCol = bandageArm.GetComponent<Collider>();
                    if (bCol != null) Object.DestroyImmediate(bCol);
                    bandageArm.SetActive(false);

                    // 3. Plester Cepat
                    GameObject plasterArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    plasterArm.name = "Prop_PlasterArm";
                    plasterArm.transform.SetParent(arm.transform, false);
                    plasterArm.transform.localPosition = new Vector3(0f, 0.05f, -0.98f);
                    plasterArm.transform.localScale = new Vector3(0.65f, 0.35f, 0.12f);
                    plasterArm.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PlasterBeige", new Color(0.88f, 0.72f, 0.55f));
                    var pCol = plasterArm.GetComponent<Collider>();
                    if (pCol != null) Object.DestroyImmediate(pCol);
                    plasterArm.SetActive(false);
                }
            }

            // Kaki Pasien yang Muncul di Bawah Selimut
            GameObject feetRoot = new GameObject("PatientFeet");
            feetRoot.transform.SetParent(patientRoot.transform, false);
            feetRoot.transform.localPosition = new Vector3(0f, 0.22f, -0.42f);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject foot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                foot.name = $"Foot_{(side < 0 ? "L" : "R")}";
                foot.transform.SetParent(feetRoot.transform, false);
                foot.transform.localPosition = new Vector3(side * 0.14f, 0f, 0f);
                foot.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
                foot.transform.localScale = new Vector3(0.09f, 0.12f, 0.09f);
                foot.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ChildSkin", new Color(0.96f, 0.82f, 0.72f));

                // Visual Props Keseleo di Kaki Kiri (Foot_L)
                if (side < 0)
                {
                    // 1. Bengkak Merah Keseleo
                    GameObject swollen = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    swollen.name = "Prop_SwollenAnkle";
                    swollen.transform.SetParent(foot.transform, false);
                    swollen.transform.localPosition = new Vector3(0f, 0f, -0.5f);
                    swollen.transform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
                    swollen.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SwollenRed", new Color(0.85f, 0.30f, 0.35f, 0.85f));
                    var sCol = swollen.GetComponent<Collider>();
                    if (sCol != null) Object.DestroyImmediate(sCol);
                    swollen.SetActive(false);

                    // 2. Kantong Kompres Es Dingin
                    GameObject icePack = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    icePack.name = "Prop_IcePackAnkle";
                    icePack.transform.SetParent(foot.transform, false);
                    icePack.transform.localPosition = new Vector3(0f, 0.2f, -0.6f);
                    icePack.transform.localScale = new Vector3(1.8f, 0.9f, 1.2f);
                    icePack.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("IcePackBlue", new Color(0.25f, 0.75f, 1.0f, 0.9f));
                    var ipCol = icePack.GetComponent<Collider>();
                    if (ipCol != null) Object.DestroyImmediate(ipCol);
                    icePack.SetActive(false);

                    // 3. Perban Elastis Pembalut Kaki
                    GameObject bandageAnkle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    bandageAnkle.name = "Prop_BandageAnkle";
                    bandageAnkle.transform.SetParent(foot.transform, false);
                    bandageAnkle.transform.localPosition = new Vector3(0f, 0f, 0f);
                    bandageAnkle.transform.localScale = new Vector3(1.35f, 0.65f, 1.35f);
                    bandageAnkle.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BandageWhite", new Color(0.95f, 0.95f, 0.98f));
                    var baCol = bandageAnkle.GetComponent<Collider>();
                    if (baCol != null) Object.DestroyImmediate(baCol);
                    bandageAnkle.SetActive(false);
                }
            }



            // 4. Meja Nakas & Monitor Detak Jantung di Samping Kanan (Bedside Cabinet & Monitor)
            GameObject cabinet = new GameObject("BedsideCabinet");
            cabinet.transform.SetParent(root.transform, false);

            GameObject cabinetFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CABINET_FBX_PATH);
            bool useCabinetFbx = cabinetFbx != null;
            float cabTopLocalY;

            if (useCabinetFbx)
            {
                ConfigureBedsideCabinetImportSettingsAndMaterials(out Material cabMat);
                cabinet.transform.localPosition = useClinicBedFbx
                    ? new Vector3(0.62f, 0f, 0.36f)
                    : new Vector3(0.58f, -0.22f, 0.42f);

                GameObject cabInst = Object.Instantiate(cabinetFbx, cabinet.transform, false);
                cabInst.name = "BedsideCabinet_FBX";
                cabInst.transform.localPosition = Vector3.zero;
                cabInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * cabInst.transform.localRotation;
                cabInst.transform.localScale = Vector3.one * 0.42f;

                bool hasCabBounds = false;
                Bounds cabBounds = default;
                foreach (var r in cabInst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = cabMat;
                    if (!hasCabBounds) { cabBounds = r.bounds; hasCabBounds = true; }
                    else cabBounds.Encapsulate(r.bounds);
                }
                if (hasCabBounds)
                {
                    Vector3 worldCenter = cabinet.transform.position;
                    cabInst.transform.localPosition += new Vector3(
                        worldCenter.x - cabBounds.center.x,
                        worldCenter.y - cabBounds.min.y,
                        worldCenter.z - cabBounds.center.z
                    );
                    cabTopLocalY = cabBounds.max.y - cabBounds.min.y;
                }
                else
                {
                    cabTopLocalY = 0.42f;
                }
            }
            else
            {
                cabinet.transform.localPosition = useClinicBedFbx ? new Vector3(0.58f, 0.21f, 0.34f) : new Vector3(0.54f, -0.06f, 0.42f);

                GameObject cabinetBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cabinetBody.name = "CabinetBody";
                cabinetBody.transform.SetParent(cabinet.transform, false);
                cabinetBody.transform.localScale = useClinicBedFbx ? new Vector3(0.28f, 0.42f, 0.28f) : new Vector3(0.28f, 0.32f, 0.28f);
                cabinetBody.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalFrame", new Color(0.94f, 0.95f, 0.98f), 0.78f, 0.20f);
                cabTopLocalY = useClinicBedFbx ? 0.21f : 0.16f;
            }

            // Monitor Detak Jantung (Heart Rate / ECG Monitor)
            GameObject monitorFbx = AssetDatabase.LoadAssetAtPath<GameObject>(MONITOR_FBX_PATH);
            if (monitorFbx != null)
            {
                ConfigurePatientMonitorImportSettingsAndMaterials(out Material monMat);
                GameObject monInst = Object.Instantiate(monitorFbx, cabinet.transform, false);
                monInst.name = "ECGMonitor";
                monInst.transform.localPosition = Vector3.zero;
                // Face the blue ECG screen forward (-Z, toward drawers / player camera)
                monInst.transform.localRotation = Quaternion.Euler(0f, 85f, 0f) * monInst.transform.localRotation;
                monInst.transform.localScale = Vector3.one * 0.22f;

                bool hasMonBounds = false;
                Bounds monBounds = default;
                foreach (var r in monInst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = monMat;
                    if (!hasMonBounds) { monBounds = r.bounds; hasMonBounds = true; }
                    else monBounds.Encapsulate(r.bounds);
                }
                if (hasMonBounds)
                {
                    Vector2 targetLocalXZ = useCabinetFbx ? new Vector2(0.01f, 0.055f) : Vector2.zero;
                    Vector3 targetWorld = cabinet.transform.TransformPoint(new Vector3(targetLocalXZ.x, cabTopLocalY, targetLocalXZ.y));
                    monInst.transform.localPosition += new Vector3(
                        targetWorld.x - monBounds.center.x,
                        targetWorld.y - monBounds.min.y,
                        targetWorld.z - monBounds.center.z
                    );
                }
            }
            else
            {
                GameObject ecgScreen = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ecgScreen.name = "ECGMonitor";
                ecgScreen.transform.SetParent(cabinet.transform, false);
                if (useCabinetFbx)
                {
                    ecgScreen.transform.localPosition = new Vector3(-0.04f, cabTopLocalY + 0.07f, 0.08f);
                    ecgScreen.transform.localRotation = Quaternion.Euler(0f, -20f, 0f);
                    ecgScreen.transform.localScale = new Vector3(0.20f, 0.14f, 0.05f);
                }
                else
                {
                    ecgScreen.transform.localPosition = new Vector3(0f, useClinicBedFbx ? 0.31f : 0.26f, 0f);
                    ecgScreen.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
                    ecgScreen.transform.localScale = new Vector3(0.22f, 0.16f, 0.06f);
                }
                ecgScreen.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("MonitorDark", new Color(0.08f, 0.10f, 0.14f), 0.75f, 0.10f);

                // Garis Detak Jantung Hijau Menyala (Green Vital Wave with Bloom Emission)
                GameObject ecgWave = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ecgWave.name = "ECGWave";
                ecgWave.transform.SetParent(ecgScreen.transform, false);
                ecgWave.transform.localPosition = new Vector3(0f, 0f, -0.55f);
                ecgWave.transform.localScale = new Vector3(0.85f, 0.15f, 0.1f);
                ecgWave.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ECGGlowingGreen", new Color(0.1f, 1.0f, 0.45f), 0.5f, 0.0f, new Color(0.1f, 1.0f, 0.45f) * 2.2f);
            }

            // Kotak P3K di atas meja nakas (FirstAidKit.fbx jika tersedia; fallback ke primitif lama)
            GameObject firstAidFbx = AssetDatabase.LoadAssetAtPath<GameObject>(FIRST_AID_FBX_PATH);
            if (firstAidFbx != null)
            {
                ConfigureFirstAidKitImportSettingsAndMaterials(out Material kitMat);
                GameObject kitInst = Object.Instantiate(firstAidFbx, cabinet.transform, false);
                kitInst.name = "FirstAidKit";
                kitInst.transform.localPosition = Vector3.zero;
                kitInst.transform.localRotation = Quaternion.Euler(0f, 192f, 0f) * kitInst.transform.localRotation;
                kitInst.transform.localScale = Vector3.one * 0.56f;

                bool hasKitBounds = false;
                Bounds kitBounds = default;
                foreach (var r in kitInst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = kitMat;
                    if (!hasKitBounds) { kitBounds = r.bounds; hasKitBounds = true; }
                    else kitBounds.Encapsulate(r.bounds);
                }
                if (hasKitBounds)
                {
                    Vector2 kitXZ = useCabinetFbx ? new Vector2(-0.088f, -0.090f) : new Vector2(0f, -0.04f);
                    Vector3 targetWorld = cabinet.transform.TransformPoint(new Vector3(kitXZ.x, cabTopLocalY, kitXZ.y));
                    kitInst.transform.localPosition += new Vector3(
                        targetWorld.x - kitBounds.center.x,
                        targetWorld.y - kitBounds.min.y,
                        targetWorld.z - kitBounds.center.z
                    );
                }
            }
            else
            {
                GameObject aidKit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                aidKit.name = "FirstAidKit";
                aidKit.transform.SetParent(cabinet.transform, false);
                if (useCabinetFbx)
                {
                    aidKit.transform.localPosition = new Vector3(-0.085f, cabTopLocalY + 0.028f, -0.095f);
                    aidKit.transform.localScale = new Vector3(0.13f, 0.055f, 0.09f);
                }
                else
                {
                    aidKit.transform.localPosition = new Vector3(0f, useClinicBedFbx ? 0.24f : 0.19f, -0.04f);
                    aidKit.transform.localScale = new Vector3(0.14f, 0.06f, 0.10f);
                }
                aidKit.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("KitWhite", Color.white, 0.65f, 0.05f);

                GameObject kitCross = GameObject.CreatePrimitive(PrimitiveType.Cube);
                kitCross.name = "KitCross";
                kitCross.transform.SetParent(aidKit.transform, false);
                kitCross.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                kitCross.transform.localScale = new Vector3(0.35f, 0.1f, 0.35f);
                kitCross.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CrossRed", new Color(0.92f, 0.18f, 0.18f), 0.35f, 0.0f);
            }

            // Cangkir Minuman Herbal Jahe Hangat (Prop_GingerDrink)
            GameObject mug = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mug.name = "Prop_GingerDrink";
            mug.transform.SetParent(cabinet.transform, false);
            mug.transform.localPosition = useCabinetFbx
                ? new Vector3(0.10f, cabTopLocalY + 0.06f, -0.090f)
                : new Vector3(0.08f, useClinicBedFbx ? 0.25f : 0.20f, 0.08f);
            mug.transform.localScale = new Vector3(0.06f, 0.06f, 0.06f);
            mug.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GingerDrinkGold", new Color(0.85f, 0.65f, 0.25f), 0.70f, 0.20f);
            var mCol = mug.GetComponent<Collider>();
            if (mCol != null) Object.DestroyImmediate(mCol);
            mug.SetActive(false);

            // 5. Hotspot Holografik Medis yang Halus (Holographic AR Target Rings)
            // Hotspot 1: HeadHotspot (Dahi / Demam)
            GameObject headHotspot = CreateHolographicHotspot("HeadHotspot", new Vector3(0f, 0.32f + legacyDeltaY, 0.54f), new Color(1.0f, 0.35f, 0.35f, 0.85f));
            headHotspot.transform.SetParent(root.transform, false);
            var hsHead = headHotspot.AddComponent<PatientBodyHotspot>();
            SetHotspotField(hsHead, BodyPartArea.HeadArea, PatientCondition.DemamRingan);

            // Hotspot 2: ArmHotspot (Lengan / Luka Gores)
            GameObject armHotspot = CreateHolographicHotspot("ArmHotspot", new Vector3(0.26f, 0.28f + legacyDeltaY, 0.16f), new Color(1.0f, 0.65f, 0.15f, 0.85f));
            armHotspot.transform.SetParent(root.transform, false);
            var hsArm = armHotspot.AddComponent<PatientBodyHotspot>();
            SetHotspotField(hsArm, BodyPartArea.WoundArea, PatientCondition.LukaGores);

            // Hotspot 3: AnkleHotspot (Kaki Terkilir / Keseleo)
            GameObject ankleHotspot = CreateHolographicHotspot("AnkleHotspot", new Vector3(-0.12f, 0.22f + legacyDeltaY, -0.42f), new Color(0.25f, 0.80f, 1.0f, 0.85f));
            ankleHotspot.transform.SetParent(root.transform, false);
            var hsAnkle = ankleHotspot.AddComponent<PatientBodyHotspot>();
            SetHotspotField(hsAnkle, BodyPartArea.AnkleArea, PatientCondition.KeseleoRingan);

            float charScale = useClinicBedFbx ? BED_UNIFORM_SCALE : 0.96f;
            float charOffsetZ = useClinicBedFbx ? 0.09f : 0f;

            // 6. Integrasi Model FBX Karakter Doni (Kasus 1: Luka Gores)
            GameObject doniFbx = AssetDatabase.LoadAssetAtPath<GameObject>(DONI_FBX_PATH);
            if (doniFbx != null)
            {
                ConfigureDoniImportSettingsAndMaterials(out Material bodyMat, out Material woundMat, out Material bandageMat);

                GameObject doniInst = Object.Instantiate(doniFbx, root.transform, false);
                doniInst.name = "PatientDoni_FBX";
                doniInst.transform.localPosition = Vector3.zero;
                doniInst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                doniInst.transform.localScale = Vector3.one * charScale;

                Transform woundTransform = null;
                Renderer woundRenderer = null;
                bool hasCombinedBounds = false;
                Bounds combinedBounds = default;

                foreach (var r in doniInst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "Wound_Doni")
                    {
                        r.sharedMaterial = woundMat;
                        r.gameObject.SetActive(true);
                        woundTransform = r.transform;
                        woundRenderer = r;
                    }
                    else if (r.name == "Wound_Doni_Bandaged")
                    {
                        r.sharedMaterial = bandageMat;
                        r.gameObject.SetActive(false);
                    }
                    else
                    {
                        r.sharedMaterial = bodyMat;
                        if (!hasCombinedBounds)
                        {
                            combinedBounds = r.bounds;
                            hasCombinedBounds = true;
                        }
                        else
                        {
                            combinedBounds.Encapsulate(r.bounds);
                        }
                    }
                }

                // Pastikan Doni pas di atas kasur (Y = 0.17f) dan terpusat di sumbu X
                if (hasCombinedBounds)
                {
                    Vector3 offset = new Vector3(
                        -combinedBounds.center.x,
                        mattressTopY - combinedBounds.min.y,
                        charOffsetZ
                    );
                    doniInst.transform.localPosition += offset;
                }

                // Pastikan posisi ArmHotspot tepat di atas luka Doni agar raycast & drop presisi
                if (woundRenderer != null)
                {
                    Vector3 woundCenterLocal = root.transform.InverseTransformPoint(woundRenderer.bounds.center);
                    armHotspot.transform.localPosition = woundCenterLocal;

                    var glowRing = armHotspot.transform.Find("GlowRing");
                    if (glowRing != null)
                    {
                        var ringMf = glowRing.GetComponent<MeshFilter>();
                        if (ringMf != null) ringMf.sharedMesh = EnsureHotspotRingMesh();
                        glowRing.localPosition = new Vector3(-0.010f, 0.014f, 0f);
                        glowRing.localRotation = Quaternion.Euler(0f, 0f, 35f);
                        glowRing.localScale = Vector3.one;

                        var ringRenderer = glowRing.GetComponent<Renderer>();
                        if (ringRenderer != null && ringRenderer.sharedMaterial != null)
                        {
                            Material glowMat = ringRenderer.sharedMaterial;
                            if (glowMat.HasProperty("_Surface")) glowMat.SetFloat("_Surface", 1f);
                            if (glowMat.HasProperty("_Blend")) glowMat.SetFloat("_Blend", 0f);
                            if (glowMat.HasProperty("_SrcBlend")) glowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            if (glowMat.HasProperty("_DstBlend")) glowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                            if (glowMat.HasProperty("_ZWrite")) glowMat.SetFloat("_ZWrite", 0f);
                            if (glowMat.HasProperty("_AlphaClip")) glowMat.SetFloat("_AlphaClip", 0f);
                            glowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                            glowMat.SetOverrideTag("RenderType", "Transparent");
                            glowMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                            Color ringColor = new Color(1.0f, 0.65f, 0.15f, 0.65f);
                            glowMat.color = ringColor;
                            if (glowMat.HasProperty("_BaseColor")) glowMat.SetColor("_BaseColor", ringColor);
                            if (glowMat.HasProperty("_EmissionColor")) glowMat.SetColor("_EmissionColor", new Color(1.0f, 0.65f, 0.15f) * 1.4f);
                            glowMat.EnableKeyword("_EMISSION");
                            EditorUtility.SetDirty(glowMat);
                        }
                    }

                    var coreDot = armHotspot.transform.Find("CoreDot");
                    if (coreDot != null)
                    {
                        coreDot.localPosition = new Vector3(-0.02f, 0.085f, 0f);
                        coreDot.localScale = Vector3.one * 0.026f;
                    }
                }
                else if (woundTransform != null)
                {
                    Vector3 woundLocal = root.transform.InverseTransformPoint(woundTransform.position);
                    armHotspot.transform.localPosition = woundLocal;
                }

                // Default prefab preview menampilkan Doni (Kasus 1); Siti & Budi otomatis ditukar di runtime
                doniInst.SetActive(true);
                patientRoot.SetActive(false);
                blanket.SetActive(false);
                blanketTrim.SetActive(false);
            }

            // 7. Integrasi Model FBX Karakter Siti (Kasus 2: Demam Ringan)
            GameObject sitiFbx = AssetDatabase.LoadAssetAtPath<GameObject>(SITI_FBX_PATH);
            if (sitiFbx != null)
            {
                ConfigureSitiImportSettingsAndMaterials(out Material sitiBodyMat);

                GameObject sitiInst = Object.Instantiate(sitiFbx, root.transform, false);
                sitiInst.name = "PatientSiti_FBX";
                sitiInst.transform.localPosition = Vector3.zero;
                sitiInst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                sitiInst.transform.localScale = Vector3.one * charScale;

                Renderer sitiHeadRenderer = null;
                bool hasSitiBounds = false;
                Bounds sitiCombinedBounds = default;

                foreach (var r in sitiInst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = sitiBodyMat;
                    if (r.name == "Siti_Head") sitiHeadRenderer = r;
                    if (!hasSitiBounds)
                    {
                        sitiCombinedBounds = r.bounds;
                        hasSitiBounds = true;
                    }
                    else
                    {
                        sitiCombinedBounds.Encapsulate(r.bounds);
                    }
                }

                // Pastikan Siti pas di atas kasur (Y = 0.17f) dan terpusat di sumbu X
                if (hasSitiBounds)
                {
                    Vector3 offset = new Vector3(
                        -sitiCombinedBounds.center.x,
                        mattressTopY - sitiCombinedBounds.min.y,
                        charOffsetZ
                    );
                    sitiInst.transform.localPosition += offset;
                }

                // Posisi dahi Siti untuk kompres hangat & HeadHotspot
                if (sitiHeadRenderer != null)
                {
                    Bounds hb = sitiHeadRenderer.bounds;
                    Vector3 foreheadWorld = new Vector3(hb.center.x, hb.max.y + 0.003f, hb.center.z + hb.extents.z * 0.17f);
                    Vector3 foreheadLocal = root.transform.InverseTransformPoint(foreheadWorld);

                    GameObject compressObj = new GameObject("Prop_Siti_WarmCompress", typeof(MeshFilter), typeof(MeshRenderer));
                    compressObj.GetComponent<MeshFilter>().sharedMesh = EnsureWarmCompressClothMesh();
                    compressObj.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateMaterial(
                        "WarmCompressPatch",
                        new Color(0.98f, 0.84f, 0.65f, 1.0f),
                        0.10f,
                        0.0f,
                        null,
                        "tex_warm_waffle"
                    );
                    compressObj.transform.SetParent(root.transform, false);
                    compressObj.transform.localPosition = foreheadLocal;
                    compressObj.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
                    compressObj.transform.SetParent(sitiInst.transform, true);
                    compressObj.transform.localScale = Vector3.one;
                    compressObj.SetActive(false);

                    headHotspot.transform.localPosition = foreheadLocal;
                    var headGlowRing = headHotspot.transform.Find("GlowRing");
                    if (headGlowRing != null)
                    {
                        var hRingMf = headGlowRing.GetComponent<MeshFilter>();
                        if (hRingMf != null) hRingMf.sharedMesh = EnsureHotspotRingMesh();
                        headGlowRing.localPosition = new Vector3(0f, 0.016f, 0f);
                        headGlowRing.localRotation = Quaternion.Euler(6f, 0f, 0f);
                        headGlowRing.localScale = Vector3.one * 1.05f;

                        var hRingRenderer = headGlowRing.GetComponent<Renderer>();
                        if (hRingRenderer != null && hRingRenderer.sharedMaterial != null)
                        {
                            Material hGlowMat = hRingRenderer.sharedMaterial;
                            if (hGlowMat.HasProperty("_Surface")) hGlowMat.SetFloat("_Surface", 1f);
                            if (hGlowMat.HasProperty("_Blend")) hGlowMat.SetFloat("_Blend", 0f);
                            if (hGlowMat.HasProperty("_SrcBlend")) hGlowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            if (hGlowMat.HasProperty("_DstBlend")) hGlowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                            if (hGlowMat.HasProperty("_ZWrite")) hGlowMat.SetFloat("_ZWrite", 0f);
                            if (hGlowMat.HasProperty("_AlphaClip")) hGlowMat.SetFloat("_AlphaClip", 0f);
                            hGlowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                            hGlowMat.SetOverrideTag("RenderType", "Transparent");
                            hGlowMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                            Color hRingColor = new Color(1.0f, 0.35f, 0.35f, 0.65f);
                            hGlowMat.color = hRingColor;
                            if (hGlowMat.HasProperty("_BaseColor")) hGlowMat.SetColor("_BaseColor", hRingColor);
                            if (hGlowMat.HasProperty("_EmissionColor")) hGlowMat.SetColor("_EmissionColor", new Color(1.0f, 0.35f, 0.35f) * 1.4f);
                            hGlowMat.EnableKeyword("_EMISSION");
                            EditorUtility.SetDirty(hGlowMat);
                        }
                    }

                    var headCoreDot = headHotspot.transform.Find("CoreDot");
                    if (headCoreDot != null)
                    {
                        headCoreDot.localPosition = new Vector3(0f, 0.085f, 0f);
                        headCoreDot.localScale = Vector3.one * 0.026f;
                    }
                }

                // Default prefab preview tetap Doni (Kasus 1); Siti aktif saat Kasus 2
                sitiInst.SetActive(false);
            }

            // 8. Integrasi Model FBX Karakter Budi (Kasus 3: Keseleo Ringan)
            GameObject budiFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BUDI_FBX_PATH);
            if (budiFbx != null)
            {
                ConfigureBudiImportSettingsAndMaterials(out Material budiBodyMat, out Material budiSwellingMat);

                GameObject budiInst = Object.Instantiate(budiFbx, root.transform, false);
                budiInst.name = "PatientBudi_FBX";
                budiInst.transform.localPosition = Vector3.zero;
                budiInst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                budiInst.transform.localScale = Vector3.one * charScale;

                Renderer budiFootRenderer = null;
                bool hasBudiBounds = false;
                Bounds budiCombinedBounds = default;

                foreach (var r in budiInst.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = budiBodyMat;
                    if (r.name == "Budi_RightFoot") budiFootRenderer = r;
                    if (!hasBudiBounds)
                    {
                        budiCombinedBounds = r.bounds;
                        hasBudiBounds = true;
                    }
                    else
                    {
                        budiCombinedBounds.Encapsulate(r.bounds);
                    }
                }

                // Pastikan Budi pas di atas kasur dan terpusat di sumbu X
                if (hasBudiBounds)
                {
                    Vector3 offset = new Vector3(
                        -budiCombinedBounds.center.x,
                        mattressTopY - budiCombinedBounds.min.y,
                        charOffsetZ
                    );
                    budiInst.transform.localPosition += offset;
                }

                // Posisi pergelangan kaki kanan Budi untuk bengkak, bantal penyangga, kompres dingin & AnkleHotspot
                if (budiFootRenderer != null)
                {
                    Bounds fb = budiFootRenderer.bounds;
                    // Profil Budi_RightFoot: jari/telapak di min.z (-0.524..-0.460), pergelangan kaki di min.z + 25% (-0.428, cx=-0.132, y=0.461..0.533)
                    Vector3 ankleWorld = new Vector3(
                        fb.center.x - 0.013f,
                        fb.min.y + 0.037f,
                        fb.min.z + fb.size.z * 0.25f
                    );
                    Vector3 ankleLocal = root.transform.InverseTransformPoint(ankleWorld);

                    // 1. Efek bengkak merah transparan halus di pergelangan kaki kanan
                    GameObject swellingObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    swellingObj.name = "Prop_Budi_SwollenAnkle";
                    var swCol = swellingObj.GetComponent<Collider>();
                    if (swCol != null) Object.DestroyImmediate(swCol);
                    swellingObj.GetComponent<Renderer>().sharedMaterial = budiSwellingMat;
                    swellingObj.transform.SetParent(root.transform, false);
                    swellingObj.transform.localPosition = ankleLocal;
                    swellingObj.transform.localScale = new Vector3(0.092f, 0.072f, 0.090f);
                    swellingObj.transform.SetParent(budiInst.transform, true);
                    swellingObj.SetActive(false);

                    // 2. Bantal guling penyangga betis bawah (aktif saat aksi "Istirahatkan")
                    GameObject restPillow = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    restPillow.name = "Prop_Budi_RestPillow";
                    var rpCol = restPillow.GetComponent<Collider>();
                    if (rpCol != null) Object.DestroyImmediate(rpCol);
                    restPillow.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PillowCloth", new Color(1.0f, 0.98f, 0.92f), 0.05f, 0.0f);
                    restPillow.transform.SetParent(root.transform, false);
                    restPillow.transform.localPosition = new Vector3(ankleLocal.x + 0.008f, mattressTopY + 0.015f, ankleLocal.z + 0.095f);
                    restPillow.transform.localRotation = Quaternion.Euler(0f, -6f, 90f);
                    restPillow.transform.localScale = new Vector3(0.036f, 0.072f, 0.058f);
                    restPillow.transform.SetParent(budiInst.transform, true);
                    restPillow.SetActive(false);

                    // 3. Kompres dingin berbalut kain krem di atas pergelangan kaki kanan
                    GameObject icePackRoot = new GameObject("Prop_Budi_IcePack");
                    icePackRoot.transform.SetParent(root.transform, false);
                    icePackRoot.transform.localPosition = new Vector3(ankleLocal.x, fb.min.y - root.transform.position.y + 0.080f, ankleLocal.z);
                    icePackRoot.transform.localRotation = Quaternion.Euler(0f, -6f, 0f);

                    GameObject iceBody = new GameObject("IcePackBody", typeof(MeshFilter), typeof(MeshRenderer));
                    iceBody.GetComponent<MeshFilter>().sharedMesh = EnsureWarmCompressClothMesh();
                    iceBody.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateMaterial(
                        "IcePackBlue",
                        new Color(0.25f, 0.75f, 1.0f, 0.95f),
                        0.30f,
                        0.0f,
                        null,
                        "tex_cryo_gel"
                    );
                    iceBody.transform.SetParent(icePackRoot.transform, false);
                    iceBody.transform.localPosition = Vector3.zero;
                    iceBody.transform.localScale = Vector3.one;

                    GameObject clothWrap = new GameObject("ClothWrap", typeof(MeshFilter), typeof(MeshRenderer));
                    clothWrap.GetComponent<MeshFilter>().sharedMesh = EnsureWarmCompressClothMesh();
                    clothWrap.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateMaterial("PillowCloth", new Color(1.0f, 0.98f, 0.92f), 0.05f, 0.0f);
                    clothWrap.transform.SetParent(icePackRoot.transform, false);
                    clothWrap.transform.localPosition = new Vector3(0f, 0.0005f, 0f);
                    clothWrap.transform.localScale = new Vector3(0.50f, 1.25f, 1.08f);

                    icePackRoot.transform.SetParent(budiInst.transform, true);
                    icePackRoot.transform.localScale = Vector3.one;
                    icePackRoot.SetActive(false);

                    // 4. Selaraskan AnkleHotspot dengan cincin berlubang transparan biru langit
                    ankleHotspot.transform.localPosition = ankleLocal;
                    var ankleGlowRing = ankleHotspot.transform.Find("GlowRing");
                    if (ankleGlowRing != null)
                    {
                        var aRingMf = ankleGlowRing.GetComponent<MeshFilter>();
                        if (aRingMf != null) aRingMf.sharedMesh = EnsureHotspotRingMesh();
                        ankleGlowRing.localPosition = new Vector3(0f, 0.048f, 0f);
                        ankleGlowRing.localRotation = Quaternion.identity;
                        ankleGlowRing.localScale = Vector3.one;

                        var aRingRenderer = ankleGlowRing.GetComponent<Renderer>();
                        if (aRingRenderer != null && aRingRenderer.sharedMaterial != null)
                        {
                            Material aGlowMat = aRingRenderer.sharedMaterial;
                            if (aGlowMat.HasProperty("_Surface")) aGlowMat.SetFloat("_Surface", 1f);
                            if (aGlowMat.HasProperty("_Blend")) aGlowMat.SetFloat("_Blend", 0f);
                            if (aGlowMat.HasProperty("_SrcBlend")) aGlowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            if (aGlowMat.HasProperty("_DstBlend")) aGlowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                            if (aGlowMat.HasProperty("_ZWrite")) aGlowMat.SetFloat("_ZWrite", 0f);
                            if (aGlowMat.HasProperty("_AlphaClip")) aGlowMat.SetFloat("_AlphaClip", 0f);
                            aGlowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                            aGlowMat.SetOverrideTag("RenderType", "Transparent");
                            aGlowMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                            Color aRingColor = new Color(0.25f, 0.80f, 1.0f, 0.65f);
                            aGlowMat.color = aRingColor;
                            if (aGlowMat.HasProperty("_BaseColor")) aGlowMat.SetColor("_BaseColor", aRingColor);
                            if (aGlowMat.HasProperty("_EmissionColor")) aGlowMat.SetColor("_EmissionColor", new Color(0.25f, 0.80f, 1.0f) * 1.4f);
                            aGlowMat.EnableKeyword("_EMISSION");
                            EditorUtility.SetDirty(aGlowMat);
                        }
                    }

                    var ankleCoreDot = ankleHotspot.transform.Find("CoreDot");
                    if (ankleCoreDot != null)
                    {
                        ankleCoreDot.localPosition = new Vector3(0f, 0.110f, 0f);
                        ankleCoreDot.localScale = Vector3.one * 0.026f;
                    }
                }

                // Default prefab preview tetap Doni (Kasus 1); Budi aktif saat Kasus 3
                budiInst.SetActive(false);
            }

            // Komponen Shadow Receiver & Manipulasi Kasur (Drag/Rotate)
            var shadowSpawner = root.AddComponent<ARShadowPlaneSpawner>();
            var shadowShader = EnsureShadowReceiverShaderAlwaysIncluded();
            if (shadowShader != null)
            {
                var spawnerSO = new SerializedObject(shadowSpawner);
                var shaderProp = spawnerSO.FindProperty("shadowShader");
                if (shaderProp != null)
                {
                    shaderProp.objectReferenceValue = shadowShader;
                    spawnerSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            root.AddComponent<AR.ARBedManipulator>();
            StripDecorativeColliders(root, keepRootCollider: false, keepHotspotColliders: true);
            EnsureLowPolyPrimitiveMeshes(out Mesh bedLpSphere, out Mesh bedLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, bedLpSphere, bedLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void ConfigureFirstAidKitImportSettingsAndMaterials(out Material kitMat)
        {
            var texImporter = AssetImporter.GetAtPath(FIRST_AID_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texImporter.textureCompression != TextureImporterCompression.CompressedHQ)
                {
                    texImporter.textureCompression = TextureImporterCompression.CompressedHQ;
                    texChanged = true;
                }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(FIRST_AID_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelImporter.importNormals != ModelImporterNormals.Import) { modelImporter.importNormals = ModelImporterNormals.Import; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            string kitMatPath = $"{DONI_MAT_DIR}/Mat_FirstAidKit.mat";
            kitMat = AssetDatabase.LoadAssetAtPath<Material>(kitMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (kitMat == null)
            {
                kitMat = new Material(urpLit);
                AssetDatabase.CreateAsset(kitMat, kitMatPath);
            }
            kitMat.shader = urpLit;
            Texture2D kitTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FIRST_AID_TEX_PATH);
            if (kitMat.HasProperty("_BaseMap")) kitMat.SetTexture("_BaseMap", kitTex);
            if (kitMat.HasProperty("_MainTex")) kitMat.SetTexture("_MainTex", kitTex);
            if (kitMat.HasProperty("_BaseColor")) kitMat.SetColor("_BaseColor", Color.white);
            kitMat.color = Color.white;
            if (kitMat.HasProperty("_Smoothness")) kitMat.SetFloat("_Smoothness", 0.25f);
            if (kitMat.HasProperty("_Metallic")) kitMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(kitMat);
        }

        private static void ConfigureIVStandImportSettingsAndMaterials(out Material ivMat)
        {
            var texImporter = AssetImporter.GetAtPath(IV_STAND_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texImporter.textureCompression != TextureImporterCompression.CompressedHQ)
                {
                    texImporter.textureCompression = TextureImporterCompression.CompressedHQ;
                    texChanged = true;
                }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(IV_STAND_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelImporter.importNormals != ModelImporterNormals.Import) { modelImporter.importNormals = ModelImporterNormals.Import; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            string ivMatPath = $"{DONI_MAT_DIR}/Mat_IVStand.mat";
            ivMat = AssetDatabase.LoadAssetAtPath<Material>(ivMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (ivMat == null)
            {
                ivMat = new Material(urpLit);
                AssetDatabase.CreateAsset(ivMat, ivMatPath);
            }
            ivMat.shader = urpLit;
            Texture2D ivTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IV_STAND_TEX_PATH);
            if (ivMat.HasProperty("_BaseMap")) ivMat.SetTexture("_BaseMap", ivTex);
            if (ivMat.HasProperty("_MainTex")) ivMat.SetTexture("_MainTex", ivTex);
            if (ivMat.HasProperty("_BaseColor")) ivMat.SetColor("_BaseColor", Color.white);
            ivMat.color = Color.white;
            if (ivMat.HasProperty("_Smoothness")) ivMat.SetFloat("_Smoothness", 0.30f);
            if (ivMat.HasProperty("_Metallic")) ivMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(ivMat);
        }

        private static void ConfigurePatientMonitorImportSettingsAndMaterials(out Material monMat)
        {
            var texImporter = AssetImporter.GetAtPath(MONITOR_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texImporter.textureCompression != TextureImporterCompression.CompressedHQ)
                {
                    texImporter.textureCompression = TextureImporterCompression.CompressedHQ;
                    texChanged = true;
                }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(MONITOR_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelImporter.importNormals != ModelImporterNormals.Import) { modelImporter.importNormals = ModelImporterNormals.Import; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            string monMatPath = $"{DONI_MAT_DIR}/Mat_PatientMonitor.mat";
            monMat = AssetDatabase.LoadAssetAtPath<Material>(monMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (monMat == null)
            {
                monMat = new Material(urpLit);
                AssetDatabase.CreateAsset(monMat, monMatPath);
            }
            monMat.shader = urpLit;
            Texture2D monTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MONITOR_TEX_PATH);
            if (monMat.HasProperty("_BaseMap")) monMat.SetTexture("_BaseMap", monTex);
            if (monMat.HasProperty("_MainTex")) monMat.SetTexture("_MainTex", monTex);
            if (monMat.HasProperty("_BaseColor")) monMat.SetColor("_BaseColor", Color.white);
            monMat.color = Color.white;
            if (monMat.HasProperty("_Smoothness")) monMat.SetFloat("_Smoothness", 0.10f);
            if (monMat.HasProperty("_Metallic")) monMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(monMat);
        }

        private static void ConfigureBedsideCabinetImportSettingsAndMaterials(out Material cabMat)
        {
            var texImporter = AssetImporter.GetAtPath(CABINET_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(CABINET_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            string cabMatPath = $"{DONI_MAT_DIR}/Mat_BedsideCabinet.mat";
            cabMat = AssetDatabase.LoadAssetAtPath<Material>(cabMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (cabMat == null)
            {
                cabMat = new Material(urpLit);
                AssetDatabase.CreateAsset(cabMat, cabMatPath);
            }
            cabMat.shader = urpLit;
            Texture2D cabTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CABINET_TEX_PATH);
            if (cabMat.HasProperty("_BaseMap")) cabMat.SetTexture("_BaseMap", cabTex);
            if (cabMat.HasProperty("_MainTex")) cabMat.SetTexture("_MainTex", cabTex);
            if (cabMat.HasProperty("_BaseColor")) cabMat.SetColor("_BaseColor", Color.white);
            cabMat.color = Color.white;
            if (cabMat.HasProperty("_Smoothness")) cabMat.SetFloat("_Smoothness", 0.22f);
            if (cabMat.HasProperty("_Metallic")) cabMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(cabMat);
        }

        private static void ConfigureClinicBedImportSettingsAndMaterials(out Material bedMat)
        {
            var texImporter = AssetImporter.GetAtPath(CLINIC_BED_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(CLINIC_BED_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            string bedMatPath = $"{DONI_MAT_DIR}/Mat_ClinicBed_TealPorcelain.mat";
            bedMat = AssetDatabase.LoadAssetAtPath<Material>(bedMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (bedMat == null)
            {
                bedMat = new Material(urpLit);
                AssetDatabase.CreateAsset(bedMat, bedMatPath);
            }
            bedMat.shader = urpLit;
            Texture2D bedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CLINIC_BED_TEX_PATH);
            if (bedMat.HasProperty("_BaseMap")) bedMat.SetTexture("_BaseMap", bedTex);
            if (bedMat.HasProperty("_MainTex")) bedMat.SetTexture("_MainTex", bedTex);
            if (bedMat.HasProperty("_BaseColor")) bedMat.SetColor("_BaseColor", Color.white);
            bedMat.color = Color.white;
            if (bedMat.HasProperty("_Smoothness")) bedMat.SetFloat("_Smoothness", 0.47f);
            if (bedMat.HasProperty("_Metallic")) bedMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(bedMat);
        }

        private static void ConfigureDoniImportSettingsAndMaterials(out Material bodyMat, out Material woundMat, out Material bandageMat)
        {
            var texImporter = AssetImporter.GetAtPath(DONI_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(DONI_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            // 1. Material badan Doni (URP/Lit + Doni-Atlas.png)
            string bodyMatPath = $"{DONI_MAT_DIR}/Mat_Doni_ClinicChibi.mat";
            bodyMat = AssetDatabase.LoadAssetAtPath<Material>(bodyMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (bodyMat == null)
            {
                bodyMat = new Material(urpLit);
                AssetDatabase.CreateAsset(bodyMat, bodyMatPath);
            }
            bodyMat.shader = urpLit;
            Texture2D atlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DONI_TEX_PATH);
            if (bodyMat.HasProperty("_BaseMap")) bodyMat.SetTexture("_BaseMap", atlasTex);
            if (bodyMat.HasProperty("_MainTex")) bodyMat.SetTexture("_MainTex", atlasTex);
            if (bodyMat.HasProperty("_BaseColor")) bodyMat.SetColor("_BaseColor", Color.white);
            bodyMat.color = Color.white;
            if (bodyMat.HasProperty("_Smoothness")) bodyMat.SetFloat("_Smoothness", 0.28f);
            if (bodyMat.HasProperty("_Metallic")) bodyMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(bodyMat);

            Shader vcolShader = Shader.Find(VERTEX_COLOR_SHADER_NAME);
            if (vcolShader == null)
            {
                Debug.LogWarning($"[PrefabGenerator] Shader '{VERTEX_COLOR_SHADER_NAME}' tidak ditemukan; fallback ke URP/Lit.");
                vcolShader = urpLit;
            }

            // 2. Material luka Doni (Vertex Color + Alpha Transparan)
            string woundMatPath = $"{DONI_MAT_DIR}/Mat_Doni_Wound.mat";
            woundMat = AssetDatabase.LoadAssetAtPath<Material>(woundMatPath);
            if (woundMat == null)
            {
                woundMat = new Material(vcolShader);
                AssetDatabase.CreateAsset(woundMat, woundMatPath);
            }
            woundMat.shader = vcolShader;
            if (woundMat.HasProperty("_BaseColor")) woundMat.SetColor("_BaseColor", Color.white);
            if (woundMat.HasProperty("_WhiteBlend")) woundMat.SetFloat("_WhiteBlend", 0f);
            if (woundMat.HasProperty("_UseVertexAlpha")) woundMat.SetFloat("_UseVertexAlpha", 1f);
            if (woundMat.HasProperty("_AlphaScale")) woundMat.SetFloat("_AlphaScale", 1f);
            if (woundMat.HasProperty("_AmbientBoost")) woundMat.SetFloat("_AmbientBoost", 0.35f);
            if (woundMat.HasProperty("_SrcBlend")) woundMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (woundMat.HasProperty("_DstBlend")) woundMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (woundMat.HasProperty("_ZWrite")) woundMat.SetFloat("_ZWrite", 0f);
            woundMat.SetOverrideTag("RenderType", "Transparent");
            woundMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(woundMat);

            // 3. Material perban/plester Doni (Vertex Color Opaque, dukung _WhiteBlend untuk kasa steril)
            string bandageMatPath = $"{DONI_MAT_DIR}/Mat_Doni_Bandage.mat";
            bandageMat = AssetDatabase.LoadAssetAtPath<Material>(bandageMatPath);
            if (bandageMat == null)
            {
                bandageMat = new Material(vcolShader);
                AssetDatabase.CreateAsset(bandageMat, bandageMatPath);
            }
            bandageMat.shader = vcolShader;
            if (bandageMat.HasProperty("_BaseColor")) bandageMat.SetColor("_BaseColor", Color.white);
            if (bandageMat.HasProperty("_WhiteBlend")) bandageMat.SetFloat("_WhiteBlend", 0f);
            if (bandageMat.HasProperty("_UseVertexAlpha")) bandageMat.SetFloat("_UseVertexAlpha", 0f);
            if (bandageMat.HasProperty("_AlphaScale")) bandageMat.SetFloat("_AlphaScale", 1f);
            if (bandageMat.HasProperty("_AmbientBoost")) bandageMat.SetFloat("_AmbientBoost", 0.35f);
            if (bandageMat.HasProperty("_SrcBlend")) bandageMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (bandageMat.HasProperty("_DstBlend")) bandageMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            if (bandageMat.HasProperty("_ZWrite")) bandageMat.SetFloat("_ZWrite", 1f);
            bandageMat.SetOverrideTag("RenderType", "Opaque");
            bandageMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            EditorUtility.SetDirty(bandageMat);
        }

        private static void ConfigureSitiImportSettingsAndMaterials(out Material sitiBodyMat)
        {
            var texImporter = AssetImporter.GetAtPath(SITI_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(SITI_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            string bodyMatPath = $"{DONI_MAT_DIR}/Mat_Siti_ClinicChibi.mat";
            sitiBodyMat = AssetDatabase.LoadAssetAtPath<Material>(bodyMatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sitiBodyMat == null)
            {
                sitiBodyMat = new Material(urpLit);
                AssetDatabase.CreateAsset(sitiBodyMat, bodyMatPath);
            }
            sitiBodyMat.shader = urpLit;
            Texture2D atlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SITI_TEX_PATH);
            if (sitiBodyMat.HasProperty("_BaseMap")) sitiBodyMat.SetTexture("_BaseMap", atlasTex);
            if (sitiBodyMat.HasProperty("_MainTex")) sitiBodyMat.SetTexture("_MainTex", atlasTex);
            if (sitiBodyMat.HasProperty("_BaseColor")) sitiBodyMat.SetColor("_BaseColor", Color.white);
            sitiBodyMat.color = Color.white;
            if (sitiBodyMat.HasProperty("_Smoothness")) sitiBodyMat.SetFloat("_Smoothness", 0.28f);
            if (sitiBodyMat.HasProperty("_Metallic")) sitiBodyMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(sitiBodyMat);
        }

        private static void ConfigureBudiImportSettingsAndMaterials(out Material budiBodyMat, out Material budiSwellingMat)
        {
            var texImporter = AssetImporter.GetAtPath(BUDI_TEX_PATH) as TextureImporter;
            if (texImporter != null)
            {
                bool texChanged = false;
                if (texImporter.maxTextureSize != 1024) { texImporter.maxTextureSize = 1024; texChanged = true; }
                if (!texImporter.sRGBTexture) { texImporter.sRGBTexture = true; texChanged = true; }
                if (texChanged) texImporter.SaveAndReimport();
            }

            var modelImporter = AssetImporter.GetAtPath(BUDI_FBX_PATH) as ModelImporter;
            if (modelImporter != null)
            {
                bool modelChanged = false;
                if (modelImporter.addCollider) { modelImporter.addCollider = false; modelChanged = true; }
                if (modelImporter.importCameras) { modelImporter.importCameras = false; modelChanged = true; }
                if (modelImporter.importLights) { modelImporter.importLights = false; modelChanged = true; }
                if (modelImporter.importAnimation) { modelImporter.importAnimation = false; modelChanged = true; }
                if (modelChanged) modelImporter.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(DONI_MAT_DIR))
            {
                AssetDatabase.CreateFolder("Assets/ThirdParty/ClinicARNusantara", "Materials");
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 1. Material badan Budi (URP/Lit + Budi-Atlas.png)
            string bodyMatPath = $"{DONI_MAT_DIR}/Mat_Budi_ClinicChibi.mat";
            budiBodyMat = AssetDatabase.LoadAssetAtPath<Material>(bodyMatPath);
            if (budiBodyMat == null)
            {
                budiBodyMat = new Material(urpLit);
                AssetDatabase.CreateAsset(budiBodyMat, bodyMatPath);
            }
            budiBodyMat.shader = urpLit;
            Texture2D atlasTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BUDI_TEX_PATH);
            if (budiBodyMat.HasProperty("_BaseMap")) budiBodyMat.SetTexture("_BaseMap", atlasTex);
            if (budiBodyMat.HasProperty("_MainTex")) budiBodyMat.SetTexture("_MainTex", atlasTex);
            if (budiBodyMat.HasProperty("_BaseColor")) budiBodyMat.SetColor("_BaseColor", Color.white);
            budiBodyMat.color = Color.white;
            if (budiBodyMat.HasProperty("_Smoothness")) budiBodyMat.SetFloat("_Smoothness", 0.28f);
            if (budiBodyMat.HasProperty("_Metallic")) budiBodyMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(budiBodyMat);

            // 2. Material efek bengkak keseleo Budi (URP Transparent merah lembut)
            string swellingMatPath = $"{DONI_MAT_DIR}/Mat_Budi_Swelling.mat";
            budiSwellingMat = AssetDatabase.LoadAssetAtPath<Material>(swellingMatPath);
            if (budiSwellingMat == null)
            {
                budiSwellingMat = new Material(urpLit);
                AssetDatabase.CreateAsset(budiSwellingMat, swellingMatPath);
            }
            budiSwellingMat.shader = urpLit;
            if (budiSwellingMat.HasProperty("_Surface")) budiSwellingMat.SetFloat("_Surface", 1f);
            if (budiSwellingMat.HasProperty("_Blend")) budiSwellingMat.SetFloat("_Blend", 0f);
            if (budiSwellingMat.HasProperty("_SrcBlend")) budiSwellingMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (budiSwellingMat.HasProperty("_DstBlend")) budiSwellingMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (budiSwellingMat.HasProperty("_ZWrite")) budiSwellingMat.SetFloat("_ZWrite", 0f);
            if (budiSwellingMat.HasProperty("_AlphaClip")) budiSwellingMat.SetFloat("_AlphaClip", 0f);
            budiSwellingMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            budiSwellingMat.SetOverrideTag("RenderType", "Transparent");
            budiSwellingMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Color swellColor = new Color(0.95f, 0.28f, 0.30f, 0.45f);
            budiSwellingMat.color = swellColor;
            if (budiSwellingMat.HasProperty("_BaseColor")) budiSwellingMat.SetColor("_BaseColor", swellColor);
            if (budiSwellingMat.HasProperty("_Smoothness")) budiSwellingMat.SetFloat("_Smoothness", 0.15f);
            if (budiSwellingMat.HasProperty("_Metallic")) budiSwellingMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(budiSwellingMat);
        }

        private static Mesh EnsureWarmCompressClothMesh()
        {
            if (!AssetDatabase.IsValidFolder(MESH_DIR))
            {
                AssetDatabase.CreateFolder(PREFAB_DIR, "Meshes");
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(WARM_COMPRESS_MESH_PATH);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh();
                mesh.name = "Mesh_WarmCompressCloth";
            }
            else
            {
                mesh.Clear();
            }

            const int segX = 8;
            const int segZ = 4;
            const float width = 0.112f;
            const float depth = 0.046f;
            const float thickness = 0.010f;

            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            Vector3 EvalPoint(int ix, int iz, bool top)
            {
                float fx = (float)ix / segX;
                float fz = (float)iz / segZ;
                float u = fx * 2f - 1f;
                float v = fz * 2f - 1f;
                float x = u * (width * 0.5f);
                float z = v * (depth * 0.5f);
                float yArc = -0.010f * u * u;
                float edgeTaper = 1f - 0.12f * v * v;
                float y = yArc + (top ? thickness * 0.5f : -thickness * 0.5f) * edgeTaper;
                return new Vector3(x, y, z);
            }

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    Vector2 uv00 = new Vector2((float)ix / segX, (float)iz / segZ);
                    Vector2 uv10 = new Vector2((float)(ix + 1) / segX, (float)iz / segZ);
                    Vector2 uv11 = new Vector2((float)(ix + 1) / segX, (float)(iz + 1) / segZ);
                    Vector2 uv01 = new Vector2((float)ix / segX, (float)(iz + 1) / segZ);

                    // Top (+Y)
                    Vector3 t00 = EvalPoint(ix, iz, true);
                    Vector3 t10 = EvalPoint(ix + 1, iz, true);
                    Vector3 t11 = EvalPoint(ix + 1, iz + 1, true);
                    Vector3 t01 = EvalPoint(ix, iz + 1, true);
                    AddQuad(t00, t01, t11, t10, uv00, uv01, uv11, uv10);

                    // Bottom (-Y)
                    Vector3 b00 = EvalPoint(ix, iz, false);
                    Vector3 b10 = EvalPoint(ix + 1, iz, false);
                    Vector3 b11 = EvalPoint(ix + 1, iz + 1, false);
                    Vector3 b01 = EvalPoint(ix, iz + 1, false);
                    AddQuad(b00, b10, b11, b01, uv00, uv10, uv11, uv01);
                }
            }

            // Front (-Z) & Back (+Z) edges
            for (int ix = 0; ix < segX; ix++)
            {
                float u0 = (float)ix / segX, u1 = (float)(ix + 1) / segX;
                AddQuad(
                    EvalPoint(ix, 0, false), EvalPoint(ix, 0, true), EvalPoint(ix + 1, 0, true), EvalPoint(ix + 1, 0, false),
                    new Vector2(u0, 0f), new Vector2(u0, 1f), new Vector2(u1, 1f), new Vector2(u1, 0f)
                );
                AddQuad(
                    EvalPoint(ix + 1, segZ, false), EvalPoint(ix + 1, segZ, true), EvalPoint(ix, segZ, true), EvalPoint(ix, segZ, false),
                    new Vector2(u1, 0f), new Vector2(u1, 1f), new Vector2(u0, 1f), new Vector2(u0, 0f)
                );
            }

            // Left (-X) & Right (+X) edges
            for (int iz = 0; iz < segZ; iz++)
            {
                float v0 = (float)iz / segZ, v1 = (float)(iz + 1) / segZ;
                AddQuad(
                    EvalPoint(0, iz + 1, false), EvalPoint(0, iz + 1, true), EvalPoint(0, iz, true), EvalPoint(0, iz, false),
                    new Vector2(v1, 0f), new Vector2(v1, 1f), new Vector2(v0, 1f), new Vector2(v0, 0f)
                );
                AddQuad(
                    EvalPoint(segX, iz, false), EvalPoint(segX, iz, true), EvalPoint(segX, iz + 1, true), EvalPoint(segX, iz + 1, false),
                    new Vector2(v0, 0f), new Vector2(v0, 1f), new Vector2(v1, 1f), new Vector2(v1, 0f)
                );
            }

            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, WARM_COMPRESS_MESH_PATH);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static Mesh EnsureHotspotRingMesh()
        {
            if (!AssetDatabase.IsValidFolder(MESH_DIR))
            {
                AssetDatabase.CreateFolder(PREFAB_DIR, "Meshes");
            }

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(HOTSPOT_RING_PATH);
            if (existing != null) return existing;

            const int segments = 24;
            const float innerR = 0.048f;
            const float outerR = 0.062f;
            const float halfH = 0.002f;

            var verts = new System.Collections.Generic.List<Vector3>();
            var norms = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            for (int s = 0; s < segments; s++)
            {
                float a0 = (float)s / segments * Mathf.PI * 2f;
                float a1 = (float)(s + 1) / segments * Mathf.PI * 2f;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 ti0 = new Vector3(c0 * innerR, halfH, s0 * innerR);
                Vector3 ti1 = new Vector3(c1 * innerR, halfH, s1 * innerR);
                Vector3 to0 = new Vector3(c0 * outerR, halfH, s0 * outerR);
                Vector3 to1 = new Vector3(c1 * outerR, halfH, s1 * outerR);

                Vector3 bi0 = new Vector3(c0 * innerR, -halfH, s0 * innerR);
                Vector3 bi1 = new Vector3(c1 * innerR, -halfH, s1 * innerR);
                Vector3 bo0 = new Vector3(c0 * outerR, -halfH, s0 * outerR);
                Vector3 bo1 = new Vector3(c1 * outerR, -halfH, s1 * outerR);

                Vector3 nOut = new Vector3((c0 + c1) * 0.5f, 0f, (s0 + s1) * 0.5f).normalized;

                AddQuad(ti0, ti1, to1, to0, Vector3.up);
                AddQuad(bo0, bo1, bi1, bi0, Vector3.down);
                AddQuad(to0, to1, bo1, bo0, nOut);
                AddQuad(bi0, bi1, ti1, ti0, -nOut);
            }

            Mesh mesh = new Mesh();
            mesh.name = "Mesh_HotspotRing";
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, HOTSPOT_RING_PATH);
            return mesh;
        }

        private static GameObject CreateHolographicHotspot(string name, Vector3 localPos, Color glowColor)
        {
            GameObject hotspotObj = new GameObject(name);
            hotspotObj.transform.localPosition = localPos;

            // Cincin Hologram Halus dengan Pendar Bloom
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "GlowRing";
            ring.transform.SetParent(hotspotObj.transform, false);
            ring.transform.localScale = new Vector3(0.18f, 0.005f, 0.18f);
            var ringCol = ring.GetComponent<Collider>();
            if (ringCol != null) Object.DestroyImmediate(ringCol);
            ring.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial($"Glow_{name}", glowColor, 0.6f, 0.0f, glowColor * 1.8f);

            // Titik Inti Berpendar
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "CoreDot";
            core.transform.SetParent(hotspotObj.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            core.transform.localScale = Vector3.one * 0.07f;
            var coreCol = core.GetComponent<Collider>();
            if (coreCol != null) Object.DestroyImmediate(coreCol);
            core.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial($"Core_{name}", Color.white, 0.8f, 0.0f, Color.white * 2.2f);

            // Collider Utama untuk Raycast & Drop
            var sphereCol = hotspotObj.AddComponent<SphereCollider>();
            sphereCol.isTrigger = true;
            sphereCol.radius = 0.14f;

            return hotspotObj;
        }
        #endregion

        #region 2. Prefab Reticle AR
        private static GameObject CreateARReticlePrefab()
        {
            string savePath = $"{PREFAB_DIR}/Prefab_ARReticle.prefab";

            GameObject root = new GameObject("AR_Reticle");

            // Lingkaran cincin datar
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ReticleRing";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localScale = new Vector3(0.35f, 0.005f, 0.35f);

            var col = ring.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            ring.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ReticleColor", new Color(0.15f, 0.85f, 0.95f, 0.75f), 0.7f, 0.1f, new Color(0.15f, 0.85f, 1.0f) * 1.6f);

            // Titik tengah
            GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "ReticleDot";
            dot.transform.SetParent(root.transform, false);
            dot.transform.localScale = Vector3.one * 0.06f;

            var dotCol = dot.GetComponent<Collider>();
            if (dotCol != null) Object.DestroyImmediate(dotCol);

            dot.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ReticleDotColor", Color.white, 0.8f, 0.1f, Color.white * 2.0f);

            EnsureLowPolyPrimitiveMeshes(out Mesh retLpSphere, out Mesh retLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, retLpSphere, retLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }
        #endregion

        #region 3. Prefab Bahan Herbal (3 jenis)
        private static void CreateBaseAuraDisc(GameObject parent, Color auraColor, float scale)
        {
            GameObject aura = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            aura.name = "AuraHalo";
            aura.transform.SetParent(parent.transform, false);
            aura.transform.localPosition = new Vector3(0f, -0.075f, 0f);
            aura.transform.localScale = new Vector3(scale, 0.002f, scale);
            var col = aura.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            aura.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ItemHaloAura", auraColor, 0.8f, 0.0f, auraColor * 1.5f);
        }

        private static GameObject CreateHerbalPlantPrefab(string prefabName, Color leafColor)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // 1. Pot Keramik Terracotta Berglazur
            GameObject potSaucer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            potSaucer.name = "PotSaucer";
            potSaucer.transform.SetParent(root.transform, false);
            potSaucer.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            potSaucer.transform.localScale = new Vector3(0.24f, 0.015f, 0.24f);
            potSaucer.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PotTerracottaDark", new Color(0.62f, 0.28f, 0.16f), 0.55f, 0.05f);

            GameObject potBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            potBody.name = "PotBody";
            potBody.transform.SetParent(root.transform, false);
            potBody.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            potBody.transform.localScale = new Vector3(0.21f, 0.08f, 0.21f);
            potBody.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PotTerracotta", new Color(0.78f, 0.38f, 0.22f), 0.45f, 0.05f);

            GameObject potRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            potRim.name = "PotRim";
            potRim.transform.SetParent(root.transform, false);
            potRim.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            potRim.transform.localScale = new Vector3(0.23f, 0.018f, 0.23f);
            potRim.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PotTerracottaDark", new Color(0.62f, 0.28f, 0.16f), 0.65f, 0.05f);

            // Tanah Humus Gelap Subur
            GameObject soil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            soil.name = "Soil";
            soil.transform.SetParent(root.transform, false);
            soil.transform.localPosition = new Vector3(0f, 0.095f, 0f);
            soil.transform.localScale = new Vector3(0.20f, 0.012f, 0.20f);
            soil.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SoilDark", new Color(0.22f, 0.16f, 0.12f), 0.10f, 0.0f);

            // Tiang Penyangga Bambu Alami (Trellis)
            GameObject trellis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trellis.name = "BambooTrellis";
            trellis.transform.SetParent(root.transform, false);
            trellis.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            trellis.transform.localScale = new Vector3(0.018f, 0.18f, 0.018f);
            trellis.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BambooYellow", new Color(0.72f, 0.65f, 0.35f), 0.35f, 0.0f);

            // 8 Daun Sirih Berbentuk Hati Berlapis Spiral (Betel Leaves)
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 48f * Mathf.Deg2Rad;
                float height = 0.12f + i * 0.035f;
                float radius = 0.075f + Mathf.Sin(i * 0.5f) * 0.02f;

                GameObject leafCluster = new GameObject($"LeafCluster_{i}");
                leafCluster.transform.SetParent(root.transform, false);
                leafCluster.transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                leafCluster.transform.localRotation = Quaternion.Euler(20f + i * 4f, -i * 48f + 90f, 15f * Mathf.Sin(i));

                GameObject leafBody = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leafBody.name = "LeafBody";
                leafBody.transform.SetParent(leafCluster.transform, false);
                leafBody.transform.localScale = new Vector3(0.12f, 0.018f, 0.15f);
                leafBody.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SirihLeafEmerald", new Color(0.12f, 0.58f, 0.26f), 0.70f, 0.0f);

                GameObject leafTip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leafTip.name = "LeafTip";
                leafTip.transform.SetParent(leafCluster.transform, false);
                leafTip.transform.localPosition = new Vector3(0f, 0f, 0.07f);
                leafTip.transform.localScale = new Vector3(0.045f, 0.012f, 0.06f);
                leafTip.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SirihLeafEmerald", new Color(0.12f, 0.58f, 0.26f), 0.70f, 0.0f);

                GameObject vein = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                vein.name = "Vein";
                vein.transform.SetParent(leafCluster.transform, false);
                vein.transform.localPosition = new Vector3(0f, 0.006f, 0.01f);
                vein.transform.localScale = new Vector3(0.008f, 0.06f, 0.008f);
                vein.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                vein.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("LeafVeinJade", new Color(0.45f, 0.85f, 0.45f), 0.50f, 0.0f);

                if (i % 3 == 0)
                {
                    GameObject dew = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dew.name = "DewDrop";
                    dew.transform.SetParent(leafCluster.transform, false);
                    dew.transform.localPosition = new Vector3(0.025f, 0.012f, -0.01f);
                    dew.transform.localScale = Vector3.one * 0.02f;
                    dew.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("DewDrop", new Color(0.85f, 0.95f, 1.0f, 0.95f), 0.95f, 0.0f, new Color(0.4f, 0.8f, 1.0f) * 0.8f);
                }
            }

            CreateBaseAuraDisc(root, new Color(0.20f, 0.95f, 0.45f, 0.65f), 0.36f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.24f;
            col.center = new Vector3(0, 0.18f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateAloePlantPrefab(string prefabName, Color aloeColor)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Pot Porselen Putih Fluted Modern dengan Lis Emas
            GameObject potSaucer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            potSaucer.name = "PotSaucer";
            potSaucer.transform.SetParent(root.transform, false);
            potSaucer.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            potSaucer.transform.localScale = new Vector3(0.22f, 0.015f, 0.22f);
            potSaucer.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PorcelainWhite", new Color(0.96f, 0.98f, 1.0f), 0.85f, 0.05f);

            GameObject pot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pot.name = "Pot";
            pot.transform.SetParent(root.transform, false);
            pot.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            pot.transform.localScale = new Vector3(0.20f, 0.08f, 0.20f);
            pot.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PorcelainWhite", new Color(0.96f, 0.98f, 1.0f), 0.85f, 0.05f);

            GameObject goldRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            goldRim.name = "GoldRim";
            goldRim.transform.SetParent(root.transform, false);
            goldRim.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            goldRim.transform.localScale = new Vector3(0.215f, 0.015f, 0.215f);
            goldRim.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GoldTrim", new Color(0.92f, 0.75f, 0.25f), 0.80f, 0.65f);

            // Tanah Pot dengan Batu Hias Putih
            GameObject soil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            soil.name = "Soil";
            soil.transform.SetParent(root.transform, false);
            soil.transform.localPosition = new Vector3(0f, 0.095f, 0f);
            soil.transform.localScale = new Vector3(0.185f, 0.01f, 0.185f);
            soil.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SoilDark", new Color(0.22f, 0.16f, 0.12f), 0.10f, 0.0f);

            // 9 Batang Lidah Buaya Fleshy Sukulen Berlapis Roset (4 tegak dalam, 5 melengkung luar)
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40f * Mathf.Deg2Rad;
                bool isInner = i < 4;
                float height = isInner ? 0.20f : 0.14f;
                float tilt = isInner ? 12f : 32f;
                float rad = isInner ? 0.045f : 0.075f;

                GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                blade.name = $"AloeBlade_{i}";
                blade.transform.SetParent(root.transform, false);
                blade.transform.localPosition = new Vector3(Mathf.Cos(angle) * rad, height, Mathf.Sin(angle) * rad);
                blade.transform.localRotation = Quaternion.Euler(Mathf.Sin(angle) * tilt, -i * 40f + 90f, Mathf.Cos(angle) * tilt);
                blade.transform.localScale = isInner ? new Vector3(0.045f, 0.18f, 0.028f) : new Vector3(0.055f, 0.14f, 0.035f);

                Color tipGlow = new Color(0.35f, 0.95f, 0.55f) * 0.45f;
                blade.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("AloeFleshyGreen", new Color(0.22f, 0.72f, 0.38f), 0.60f, 0.0f, tipGlow);

                // Tetesan Gel Penyembuh Bening di Ujung Batang
                if (i == 1 || i == 5)
                {
                    GameObject gel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    gel.name = "HealingGelDrop";
                    gel.transform.SetParent(blade.transform, false);
                    gel.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                    gel.transform.localScale = new Vector3(0.55f, 0.18f, 0.55f);
                    gel.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("AloeGelClear", new Color(0.65f, 0.98f, 0.75f, 0.85f), 0.95f, 0.0f, new Color(0.2f, 0.9f, 0.5f) * 0.9f);
                }
            }

            CreateBaseAuraDisc(root, new Color(0.15f, 0.85f, 0.65f, 0.65f), 0.35f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.24f;
            col.center = new Vector3(0, 0.18f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateGingerRootPrefab(string prefabName, Color rootColor)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Tampah / Piring Anyaman Bambu Tradisional Nusantara
            GameObject tray = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tray.name = "BambooTray";
            tray.transform.SetParent(root.transform, false);
            tray.transform.localPosition = new Vector3(0f, -0.04f, 0f);
            tray.transform.localScale = new Vector3(0.28f, 0.012f, 0.24f);
            tray.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WovenBamboo", new Color(0.74f, 0.58f, 0.32f), 0.25f, 0.0f);

            GameObject trayRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trayRim.name = "TrayRim";
            trayRim.transform.SetParent(root.transform, false);
            trayRim.transform.localPosition = new Vector3(0f, -0.03f, 0f);
            trayRim.transform.localScale = new Vector3(0.29f, 0.018f, 0.25f);
            trayRim.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("BambooDarkRim", new Color(0.52f, 0.38f, 0.20f), 0.35f, 0.0f);

            // Rimpang Jahe Alami Beruas-ruas Organik (4 segmen bercabang)
            GameObject rimpangMain = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rimpangMain.name = "Rhizome_Main";
            rimpangMain.transform.SetParent(root.transform, false);
            rimpangMain.transform.localPosition = new Vector3(-0.02f, 0.02f, 0f);
            rimpangMain.transform.localRotation = Quaternion.Euler(10f, 25f, 5f);
            rimpangMain.transform.localScale = new Vector3(0.22f, 0.11f, 0.13f);
            rimpangMain.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GingerSkin", new Color(0.72f, 0.52f, 0.28f), 0.28f, 0.0f);

            GameObject rimpangBranch1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rimpangBranch1.name = "Rhizome_Branch1";
            rimpangBranch1.transform.SetParent(root.transform, false);
            rimpangBranch1.transform.localPosition = new Vector3(0.08f, 0.06f, 0.05f);
            rimpangBranch1.transform.localRotation = Quaternion.Euler(-15f, 45f, 20f);
            rimpangBranch1.transform.localScale = new Vector3(0.12f, 0.085f, 0.09f);
            rimpangBranch1.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GingerSkin", new Color(0.72f, 0.52f, 0.28f), 0.28f, 0.0f);

            GameObject rimpangBranch2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rimpangBranch2.name = "Rhizome_Branch2";
            rimpangBranch2.transform.SetParent(root.transform, false);
            rimpangBranch2.transform.localPosition = new Vector3(-0.09f, 0.045f, -0.04f);
            rimpangBranch2.transform.localRotation = Quaternion.Euler(20f, -30f, -15f);
            rimpangBranch2.transform.localScale = new Vector3(0.10f, 0.075f, 0.08f);
            rimpangBranch2.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GingerSkin", new Color(0.72f, 0.52f, 0.28f), 0.28f, 0.0f);

            // Irisan Jahe Segar (Ginger Slice) Menampilkan Daging Kuning Emas Aromatik
            GameObject gingerSlice = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gingerSlice.name = "FreshGingerSlice";
            gingerSlice.transform.SetParent(root.transform, false);
            gingerSlice.transform.localPosition = new Vector3(0.06f, 0.015f, -0.06f);
            gingerSlice.transform.localRotation = Quaternion.Euler(25f, -40f, 0f);
            gingerSlice.transform.localScale = new Vector3(0.08f, 0.014f, 0.08f);
            gingerSlice.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GingerFleshGolden", new Color(0.95f, 0.85f, 0.32f), 0.65f, 0.0f, new Color(0.85f, 0.70f, 0.20f) * 0.4f);

            // Tunas Daun Hijau Segar Tumbuh dari Mata Tunas Jahe
            for (int s = 0; s < 2; s++)
            {
                GameObject sprout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sprout.name = $"Sprout_{s}";
                sprout.transform.SetParent(root.transform, false);
                sprout.transform.localPosition = new Vector3(0.05f + s * 0.04f, 0.12f, 0.02f - s * 0.03f);
                sprout.transform.localRotation = Quaternion.Euler(-10f, s * 45f, 15f);
                sprout.transform.localScale = new Vector3(0.012f, 0.08f, 0.012f);
                sprout.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SproutGreen", new Color(0.35f, 0.82f, 0.28f), 0.50f, 0.0f);

                GameObject sproutLeaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sproutLeaf.name = "SproutLeaf";
                sproutLeaf.transform.SetParent(sprout.transform, false);
                sproutLeaf.transform.localPosition = new Vector3(0f, 0.85f, 0.15f);
                sproutLeaf.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                sproutLeaf.transform.localScale = new Vector3(0.8f, 0.15f, 1.4f);
                sproutLeaf.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SproutGreen", new Color(0.35f, 0.82f, 0.28f), 0.50f, 0.0f);
            }

            CreateBaseAuraDisc(root, new Color(0.95f, 0.68f, 0.18f, 0.65f), 0.34f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.22f;
            col.center = new Vector3(0, 0.08f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }
        #endregion

        #region 4. Prefab Alat P3K (5 jenis)
        private static GameObject CreateBandageRollPrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Spul Inti Plastik Medis Biru
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "BandageCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = new Vector3(0.06f, 0.095f, 0.06f);
            core.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PlasticCoreBlue", new Color(0.20f, 0.45f, 0.75f), 0.70f, 0.0f);

            // Gulungan Kasa Tebal Bertekstur Katun Medis
            GameObject roll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            roll.name = "GauzeRoll";
            roll.transform.SetParent(root.transform, false);
            roll.transform.localScale = new Vector3(0.18f, 0.09f, 0.18f);
            roll.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GauzeWhite", new Color(0.97f, 0.98f, 1.0f), 0.10f, 0.0f);

            // Ujung Pita Perban yang Terurai Melengkung
            GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.name = "UnrolledTail";
            tail.transform.SetParent(root.transform, false);
            tail.transform.localPosition = new Vector3(0.11f, 0f, 0.04f);
            tail.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            tail.transform.localScale = new Vector3(0.08f, 0.085f, 0.012f);
            tail.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("GauzeWhite", new Color(0.97f, 0.98f, 1.0f), 0.10f, 0.0f);

            // Klip Penjepit Logam / Safety Pin Chrome
            GameObject clip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            clip.name = "MetalClip";
            clip.transform.SetParent(roll.transform, false);
            clip.transform.localPosition = new Vector3(0.48f, 0f, 0f);
            clip.transform.localScale = new Vector3(0.08f, 0.45f, 0.18f);
            clip.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ClipChrome", new Color(0.85f, 0.88f, 0.92f), 0.95f, 0.85f);

            CreateBaseAuraDisc(root, new Color(0.35f, 0.75f, 1.0f, 0.65f), 0.32f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.20f;
            col.center = new Vector3(0, 0.04f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreatePlasterBoxPrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Kotak Kaleng Medis Putih Enamel
            GameObject tinBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tinBox.name = "PlasterTin";
            tinBox.transform.SetParent(root.transform, false);
            tinBox.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            tinBox.transform.localScale = new Vector3(0.19f, 0.06f, 0.15f);
            tinBox.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalTinWhite", new Color(0.96f, 0.98f, 1.0f), 0.80f, 0.15f);

            // Tutup Kaleng Terbuka Miring (Hinged Lid)
            GameObject lid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lid.name = "TinLid";
            lid.transform.SetParent(root.transform, false);
            lid.transform.localPosition = new Vector3(0f, 0.09f, -0.07f);
            lid.transform.localRotation = Quaternion.Euler(-42f, 0f, 0f);
            lid.transform.localScale = new Vector3(0.195f, 0.014f, 0.155f);
            lid.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("HospitalTinWhite", new Color(0.96f, 0.98f, 1.0f), 0.80f, 0.15f);

            // Palang Merah Timbul di Depan Kotak
            GameObject crossH = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossH.name = "CrossH";
            crossH.transform.SetParent(tinBox.transform, false);
            crossH.transform.localPosition = new Vector3(0f, 0f, 0.52f);
            crossH.transform.localScale = new Vector3(0.35f, 0.12f, 0.04f);
            crossH.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CrossRed", new Color(0.92f, 0.18f, 0.18f), 0.40f, 0.0f);

            GameObject crossV = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crossV.name = "CrossV";
            crossV.transform.SetParent(tinBox.transform, false);
            crossV.transform.localPosition = new Vector3(0f, 0f, 0.52f);
            crossV.transform.localScale = new Vector3(0.12f, 0.35f, 0.04f);
            crossV.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CrossRed", new Color(0.92f, 0.18f, 0.18f), 0.40f, 0.0f);

            // 1 Lembar Plester Cepat Siap Pakai Melayang Anggun (Ready Plaster Strip)
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "ActiveBandageStrip";
            strip.transform.SetParent(root.transform, false);
            strip.transform.localPosition = new Vector3(0f, 0.15f, 0.02f);
            strip.transform.localRotation = Quaternion.Euler(18f, 15f, -8f);
            strip.transform.localScale = new Vector3(0.20f, 0.008f, 0.075f);
            strip.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PlasterBeigeFabric", new Color(0.88f, 0.74f, 0.58f), 0.12f, 0.0f);

            // Bantalan Kasa Steril di Tengah Plester
            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "GauzePad";
            pad.transform.SetParent(strip.transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            pad.transform.localScale = new Vector3(0.38f, 0.6f, 0.88f);
            pad.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PlasterPadWhite", Color.white, 0.05f, 0.0f);

            CreateBaseAuraDisc(root, new Color(0.95f, 0.55f, 0.35f, 0.65f), 0.34f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.22f;
            col.center = new Vector3(0, 0.10f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateAntisepticBottlePrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Botol Farmasi Kaca Amber Berbahu Membulat
            GameObject bottle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bottle.name = "AmberBottle";
            bottle.transform.SetParent(root.transform, false);
            bottle.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            bottle.transform.localScale = new Vector3(0.12f, 0.14f, 0.12f);
            bottle.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("AntisepticAmberGlass", new Color(0.68f, 0.28f, 0.08f), 0.85f, 0.05f);

            // Leher Ulir Botol
            GameObject neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neck.name = "BottleNeck";
            neck.transform.SetParent(root.transform, false);
            neck.transform.localPosition = new Vector3(0f, 0.145f, 0f);
            neck.transform.localScale = new Vector3(0.065f, 0.025f, 0.065f);
            neck.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("AntisepticAmberGlass", new Color(0.68f, 0.28f, 0.08f), 0.85f, 0.05f);

            // Tutup Tetes Flip-Nozzle Merah Medis
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "DropperCap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            cap.transform.localScale = new Vector3(0.07f, 0.045f, 0.07f);
            cap.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CapRed", new Color(0.88f, 0.18f, 0.18f), 0.65f, 0.0f);

            // Corong Tetesan Halus (Nozzle Tip)
            GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tip.name = "NozzleTip";
            tip.transform.SetParent(cap.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            tip.transform.localScale = new Vector3(0.35f, 0.60f, 0.35f);
            tip.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CapWhite", Color.white, 0.65f, 0.0f);

            // Label Farmasi Putih dengan Palang Medis
            GameObject label = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            label.name = "MedicalLabel";
            label.transform.SetParent(bottle.transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, 0f);
            label.transform.localScale = new Vector3(1.02f, 0.65f, 1.02f);
            label.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PaperLabelWhite", new Color(0.98f, 0.98f, 0.98f), 0.15f, 0.0f);

            // Palang Merah pada Label
            GameObject labelCross = GameObject.CreatePrimitive(PrimitiveType.Cube);
            labelCross.name = "LabelCross";
            labelCross.transform.SetParent(label.transform, false);
            labelCross.transform.localPosition = new Vector3(0f, 0f, -0.52f);
            labelCross.transform.localScale = new Vector3(0.24f, 0.24f, 0.06f);
            labelCross.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("CrossRed", new Color(0.92f, 0.18f, 0.18f), 0.40f, 0.0f);

            CreateBaseAuraDisc(root, new Color(0.95f, 0.40f, 0.15f, 0.65f), 0.32f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.20f;
            col.center = new Vector3(0, 0.11f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateColdCompressPrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Kantong Gel Cryo Medis Segi Empat Berquilting dengan Sudut Membulat
            GameObject gelPouch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gelPouch.name = "CryoGelPouch";
            gelPouch.transform.SetParent(root.transform, false);
            gelPouch.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            gelPouch.transform.localScale = new Vector3(0.22f, 0.045f, 0.18f);
            gelPouch.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("IceGelCrystalline", new Color(0.25f, 0.75f, 0.98f, 0.88f), 0.90f, 0.1f, new Color(0.2f, 0.8f, 1.0f) * 0.85f);

            // Bingkai Lis Keliling Kain Biru Tua (Fabric Rim Seal)
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rim.name = "FabricRim";
            rim.transform.SetParent(gelPouch.transform, false);
            rim.transform.localScale = new Vector3(1.08f, 0.65f, 1.08f);
            rim.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("NavyTrim", new Color(0.12f, 0.25f, 0.48f), 0.30f, 0.0f);

            // Lambang Kristal Es / Snowflake Putih Bercahaya
            GameObject snowH = GameObject.CreatePrimitive(PrimitiveType.Cube);
            snowH.name = "SnowflakeH";
            snowH.transform.SetParent(gelPouch.transform, false);
            snowH.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            snowH.transform.localScale = new Vector3(0.38f, 0.15f, 0.10f);
            snowH.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("FrostWhite", Color.white, 0.85f, 0.0f, Color.white * 1.5f);

            GameObject snowV = GameObject.CreatePrimitive(PrimitiveType.Cube);
            snowV.name = "SnowflakeV";
            snowV.transform.SetParent(gelPouch.transform, false);
            snowV.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            snowV.transform.localScale = new Vector3(0.10f, 0.15f, 0.38f);
            snowV.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("FrostWhite", Color.white, 0.85f, 0.0f, Color.white * 1.5f);

            for (int d = -1; d <= 1; d += 2)
            {
                GameObject frostDot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                frostDot.name = $"FrostDrop_{d}";
                frostDot.transform.SetParent(gelPouch.transform, false);
                frostDot.transform.localPosition = new Vector3(d * 0.35f, 0.60f, d * 0.35f);
                frostDot.transform.localScale = Vector3.one * 0.12f;
                frostDot.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("FrostWhite", Color.white, 0.95f, 0.0f, Color.white * 1.8f);
            }

            CreateBaseAuraDisc(root, new Color(0.25f, 0.85f, 1.0f, 0.70f), 0.34f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.20f;
            col.center = new Vector3(0, 0.06f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateWarmCompressPrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Handuk Medis Lembut Berlapis Tiga (Tri-Fold Plush Towel)
            GameObject towelBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            towelBase.name = "TowelBase";
            towelBase.transform.SetParent(root.transform, false);
            towelBase.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            towelBase.transform.localScale = new Vector3(0.24f, 0.045f, 0.18f);
            towelBase.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WarmPlushPeach", new Color(0.96f, 0.65f, 0.45f), 0.08f, 0.0f);

            // Lipatan Atas Handuk yang Empuk
            GameObject towelFold = GameObject.CreatePrimitive(PrimitiveType.Cube);
            towelFold.name = "TowelFold";
            towelFold.transform.SetParent(root.transform, false);
            towelFold.transform.localPosition = new Vector3(0f, 0.075f, 0.01f);
            towelFold.transform.localScale = new Vector3(0.22f, 0.04f, 0.15f);
            towelFold.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WarmPlushTrim", new Color(1.0f, 0.85f, 0.70f), 0.08f, 0.0f);

            // Bordir Palang Medis Hangat di Atas Handuk
            GameObject cross = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cross.name = "EmbroideredCross";
            cross.transform.SetParent(towelFold.transform, false);
            cross.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            cross.transform.localScale = new Vector3(0.28f, 0.15f, 0.28f);
            cross.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WarmAccentRed", new Color(0.92f, 0.22f, 0.18f), 0.25f, 0.0f);

            // Uap Hangat Menenangkan Melayang di Atas (Warm Steam Orbs)
            for (int s = 0; s < 3; s++)
            {
                GameObject steam = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                steam.name = $"SteamVapor_{s}";
                steam.transform.SetParent(root.transform, false);
                steam.transform.localPosition = new Vector3((s - 1) * 0.05f, 0.16f + s * 0.03f, Mathf.Sin(s) * 0.02f);
                steam.transform.localScale = Vector3.one * (0.022f + s * 0.006f);
                steam.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("SteamWarmGlow", new Color(1.0f, 0.90f, 0.80f, 0.75f), 0.65f, 0.0f, new Color(1.0f, 0.75f, 0.45f) * 0.8f);
            }

            CreateBaseAuraDisc(root, new Color(1.0f, 0.65f, 0.35f, 0.65f), 0.34f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.20f;
            col.center = new Vector3(0, 0.07f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateRunningWaterPrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Teko / Wadah Pembilas Air Bersih Mengalir
            GameObject pitcher = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pitcher.name = "WaterPitcher";
            pitcher.transform.SetParent(root.transform, false);
            pitcher.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            pitcher.transform.localScale = new Vector3(0.16f, 0.12f, 0.16f);
            pitcher.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("WaterPitcherBlue", new Color(0.22f, 0.72f, 0.96f, 0.90f), 0.85f, 0.05f);

            GameObject spout = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spout.name = "WaterStream";
            spout.transform.SetParent(root.transform, false);
            spout.transform.localPosition = new Vector3(0f, 0.16f, 0.05f);
            spout.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            spout.transform.localScale = new Vector3(0.05f, 0.08f, 0.05f);
            spout.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("PureWaterClear", new Color(0.60f, 0.94f, 1.0f, 0.92f), 0.95f, 0.0f);

            CreateBaseAuraDisc(root, new Color(0.25f, 0.85f, 1.0f, 0.65f), 0.32f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.20f;
            col.center = new Vector3(0, 0.08f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateElasticBandagePrefab(string prefabName)
        {
            string savePath = $"{PREFAB_DIR}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);

            // Gulungan Perban Elastis Krem Cokelat
            GameObject roll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            roll.name = "ElasticRoll";
            roll.transform.SetParent(root.transform, false);
            roll.transform.localScale = new Vector3(0.19f, 0.095f, 0.19f);
            roll.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ElasticBandageTan", new Color(0.86f, 0.72f, 0.54f), 0.15f, 0.0f);

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "ElasticCore";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = new Vector3(0.06f, 0.10f, 0.06f);
            core.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ElasticCoreBrown", new Color(0.42f, 0.28f, 0.16f), 0.40f, 0.0f);

            GameObject clip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            clip.name = "ElasticClip";
            clip.transform.SetParent(roll.transform, false);
            clip.transform.localPosition = new Vector3(0.50f, 0f, 0f);
            clip.transform.localScale = new Vector3(0.08f, 0.48f, 0.22f);
            clip.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("ClipChrome", new Color(0.85f, 0.88f, 0.92f), 0.90f, 0.80f);

            CreateBaseAuraDisc(root, new Color(0.92f, 0.72f, 0.38f, 0.65f), 0.32f);

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.20f;
            col.center = new Vector3(0, 0.04f, 0);

            root.AddComponent<ARItemOutlineHighlight>();
            root.AddComponent<ARItemFloatingJuice>();
            StripDecorativeColliders(root, keepRootCollider: true, keepHotspotColliders: false);
            EnsureLowPolyPrimitiveMeshes(out Mesh itemLpSphere, out Mesh itemLpCapsule);
            ReplaceSphereAndCapsuleMeshes(root, itemLpSphere, itemLpCapsule);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return prefab;
        }
        #endregion

        #region 5. Prefab Partikel Visual Efek
        private static GameObject CreateSparkleParticlePrefab()
        {
            string savePath = $"{PREFAB_DIR}/Prefab_StarSparkle.prefab";
            GameObject go = new GameObject("StarSparkleParticle");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.0f;
            main.loop = false;
            main.startLifetime = 0.85f;
            main.startSpeed = 1.8f;
            main.startSize = 0.12f;
            main.startColor = new Color(1.0f, 0.85f, 0.25f, 1f);
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 25) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.9f, 0.3f), 0f), new GradientColorKey(new Color(0.2f, 0.9f, 0.5f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Mat_Particle_StarSparkle.mat");
            if (psr != null && mat != null) psr.sharedMaterial = mat;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, savePath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateConfettiParticlePrefab()
        {
            string savePath = $"{PREFAB_DIR}/Prefab_ConfettiCelebration.prefab";
            GameObject go = new GameObject("ConfettiCelebrationParticle");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1.5f;
            main.loop = false;
            main.startLifetime = 2.2f;
            main.startSpeed = 3.2f;
            main.startSize = 0.14f;
            main.gravityModifier = 0.75f;
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 60) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = 0.25f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.25f, 0.45f), 0f), new GradientColorKey(new Color(0.25f, 0.85f, 1f), 0.5f), new GradientColorKey(new Color(1f, 0.88f, 0.15f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Mat_Particle_Confetti.mat");
            if (psr != null && mat != null) psr.sharedMaterial = mat;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, savePath);
            Object.DestroyImmediate(go);
            return prefab;
        }
        #endregion

        #region 6. Auto-Link ke ScriptableObjects
        private static void LinkPrefabsToScriptableObjects(
            GameObject bedPrefab,
            GameObject airMengalirPrefab,
            GameObject sirihPrefab,
            GameObject aloePrefab,
            GameObject jahePrefab,
            GameObject perbanPrefab,
            GameObject perbanElastisPrefab,
            GameObject plesterPrefab,
            GameObject antiseptikPrefab,
            GameObject dinginPrefab,
            GameObject hangatPrefab)
        {
            // Tautkan ke 10 ItemData
            SetItemPrefab("air_mengalir", airMengalirPrefab);
            SetItemPrefab("daun_sirih", sirihPrefab);
            SetItemPrefab("lidah_buaya", aloePrefab);
            SetItemPrefab("jahe", jahePrefab);
            SetItemPrefab("perban_bersih", perbanPrefab);
            SetItemPrefab("perban_elastis", perbanElastisPrefab);
            SetItemPrefab("plester_cepat", plesterPrefab);
            SetItemPrefab("cairan_antiseptik", antiseptikPrefab);
            SetItemPrefab("kompres_dingin", dinginPrefab);
            SetItemPrefab("kompres_hangat", hangatPrefab);

            // Tautkan Kasur Pasien ke seluruh PatientCaseData
            PatientCaseData[] allCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
            if (allCases != null)
            {
                for (int i = 0; i < allCases.Length; i++)
                {
                    var c = allCases[i];
                    if (c == null) continue;

                    var f = typeof(PatientCaseData).GetField("patientPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (f != null)
                    {
                        f.SetValue(c, bedPrefab);
                        EditorUtility.SetDirty(c);
                    }
                }
            }
        }

        private static void SetItemPrefab(string itemId, GameObject prefab)
        {
            ItemData[] allItems = Resources.LoadAll<ItemData>("GameData/Items");
            if (allItems == null) return;

            for (int i = 0; i < allItems.Length; i++)
            {
                var item = allItems[i];
                if (item != null && item.Id == itemId)
                {
                    var f = typeof(ItemData).GetField("prefabModel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (f != null)
                    {
                        f.SetValue(item, prefab);
                        EditorUtility.SetDirty(item);
                        Debug.Log($"[PrefabGenerator] Ditautkan prefab '{prefab.name}' ke ItemData '{item.ItemName}'.");
                    }
                    break;
                }
            }
        }

        private static void SetHotspotField(PatientBodyHotspot hs, BodyPartArea area, PatientCondition cond)
        {
            var fArea = typeof(PatientBodyHotspot).GetField("targetArea", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fArea != null) fArea.SetValue(hs, area);

            var fCond = typeof(PatientBodyHotspot).GetField("relevantCondition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fCond != null) fCond.SetValue(hs, cond);
        }
        #endregion
    }
}
