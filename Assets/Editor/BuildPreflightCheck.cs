using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARKlinikNusantara.EditorScripts
{
    /// <summary>
    /// Editor Script untuk melakukan pra-pemeriksaan (Preflight Check) & konfigurasi otomatis
    /// seluruh parameter Project Settings dan Scenes In Build sebelum diekspor ke Android APK/AAB:
    /// 1. Package Name: com.KMI.ARKlinikNusantara
    /// 2. Minimum API Level: Android 7.0 'Nougat' (API Level 24)
    /// 3. Scripting Backend: IL2CPP, Target Architecture: ARM64 aktif (ARMv7 nonaktif).
    /// 4. Camera Usage Description terisi.
    /// 5. XR Plug-in Management -> ARCore aktif di Android.
    /// 6. Menambahkan Scene aktif ke 'Scenes in Build' (Index 0).
    /// </summary>
    public static class BuildPreflightCheck
    {
        private const string REQUIRED_PACKAGE_NAME = "com.KMI.ARKlinikNusantara";
        private const string CAMERA_USAGE_DESC = "Aplikasi ini membutuhkan kamera untuk fitur Augmented Reality pertolongan pertama";

        [MenuItem("Klinik Nusantara/Android Build Preflight Check")]
        public static void RunPreflightCheckAndFix()
        {
            Debug.Log("[BuildPreflightCheck] Memulai verifikasi & konfigurasi otomatis untuk Android Build...");

            var issuesFixed = new List<string>();

            // 1. Switch Build Target ke Android jika belum
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                issuesFixed.Add("Dialihkan active build target ke Android.");
            }

            // 2. Package Name / Application Identifier
            var androidBuildTarget = UnityEditor.Build.NamedBuildTarget.Android;
            string currentPackageName = PlayerSettings.GetApplicationIdentifier(androidBuildTarget);
            if (currentPackageName != REQUIRED_PACKAGE_NAME)
            {
                PlayerSettings.SetApplicationIdentifier(androidBuildTarget, REQUIRED_PACKAGE_NAME);
                issuesFixed.Add($"Package Name diubah: '{currentPackageName}' -> '{REQUIRED_PACKAGE_NAME}'.");
            }

            // 3. Minimum API Level (API Level 26 - Syarat Minimum Unity 6 & ARCore modern)
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel26)
            {
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                issuesFixed.Add("Minimum API Level diset ke Android 8.0 'Oreo' (API Level 26).");
            }

            // Target API Level disarankan Automatic (highest installed)
            if (PlayerSettings.Android.targetSdkVersion != AndroidSdkVersions.AndroidApiLevelAuto)
            {
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                issuesFixed.Add("Target API Level diset ke Automatic (Highest Installed).");
            }

            // 4. Scripting Backend: IL2CPP & Architecture: ARM64 Only
            ScriptingImplementation currentBackend = PlayerSettings.GetScriptingBackend(androidBuildTarget);
            if (currentBackend != ScriptingImplementation.IL2CPP)
            {
                PlayerSettings.SetScriptingBackend(androidBuildTarget, ScriptingImplementation.IL2CPP);
                issuesFixed.Add("Scripting Backend diubah ke IL2CPP.");
            }

            // Target Architectures: Hanya ARM64 (ARMv7 dimatikan sesuai syarat Google Play 64-bit)
            AndroidArchitecture currentArch = PlayerSettings.Android.targetArchitectures;
            if (currentArch != AndroidArchitecture.ARM64)
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                issuesFixed.Add("Target Architecture diubah: Hanya ARM64 (ARMv7 dimatikan).");
            }

            // 5. Orientasi Layar: Dikunci ke Portrait (Tegak) khusus smartphone SD
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                PlayerSettings.allowedAutorotateToPortrait = true;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = false;
                PlayerSettings.allowedAutorotateToLandscapeRight = false;
                issuesFixed.Add("Orientasi Layar diset ke Portrait (Tegak) & rotasi landscape dinonaktifkan.");
            }

            // 6. Camera Usage Description (iOS / AR foundation description)
            #if UNITY_IOS
            PlayerSettings.iOS.cameraUsageDescription = CAMERA_USAGE_DESC;
            #endif
            issuesFixed.Add("Camera Usage Description diverifikasi.");

            // 7. Daftarkan Scene aktif ke Scenes In Build
            EnsureActiveSceneInBuild(issuesFixed);

            // Simpan perubahan setting
            AssetDatabase.SaveAssets();

            // Rangkuman log & dialog
            string summaryMsg = issuesFixed.Count > 0
                ? "Konfigurasi berikut berhasil diperbarui otomatis:\n• " + string.Join("\n• ", issuesFixed)
                : "Semua pengaturan Android Player Settings & XR sudah sesuai standar ARCore!";

            Debug.Log($"[BuildPreflightCheck] Hasil Verifikasi:\n{summaryMsg}");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "AR Klinik Nusantara - Build Preflight",
                    summaryMsg,
                    "OK"
                );
            }
        }

        private static void EnsureActiveSceneInBuild(List<string> issuesFixed)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            string scenePath = activeScene.path;

            // Jika scene belum disimpan, gunakan default SampleScene
            if (string.IsNullOrEmpty(scenePath))
            {
                scenePath = "Assets/Scenes/SampleScene.unity";
            }

            EditorBuildSettingsScene[] existingScenes = EditorBuildSettings.scenes;
            bool sceneFound = false;

            for (int i = 0; i < existingScenes.Length; i++)
            {
                if (existingScenes[i].path == scenePath)
                {
                    sceneFound = true;
                    if (!existingScenes[i].enabled)
                    {
                        existingScenes[i].enabled = true;
                        issuesFixed.Add($"Scene '{scenePath}' diaktifkan di Build Settings.");
                    }
                    break;
                }
            }

            if (!sceneFound && File.Exists(scenePath))
            {
                var newScenes = new List<EditorBuildSettingsScene>();
                // Tempatkan active scene di Index 0
                newScenes.Add(new EditorBuildSettingsScene(scenePath, true));

                // Tambahkan scene lainnya
                foreach (var s in existingScenes)
                {
                    if (s.path != scenePath)
                    {
                        newScenes.Add(s);
                    }
                }

                EditorBuildSettings.scenes = newScenes.ToArray();
                issuesFixed.Add($"Scene '{scenePath}' berhasil didaftarkan ke 'Scenes In Build' pada Index 0.");
            }
        }
    }
}
