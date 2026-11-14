using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    /// <summary>
    /// Alat manual untuk membangun ulang aset dan scene jika diperlukan.
    /// HANYA dijalankan secara manual dari menu UKS, TIDAK PERNAH berjalan otomatis saat Unity startup.
    /// </summary>
    public static class RunCleanupAndRebuild
    {
        [MenuItem("UKS/Membangun Ulang Semua Aset & Scene (Manual)", false, 110)]
        public static void Execute()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.isLoaded)
            {
                Debug.LogWarning("[RunCleanupAndRebuild] Buka scene terlebih dahulu sebelum menjalankan rebuild.");
                return;
            }

            Debug.Log("[RunCleanupAndRebuild] Langkah 1: Membangun seluruh aset Ikon Grafis 2D...");
            IconTextureGenerator.GenerateAllIcons();

            Debug.Log("[RunCleanupAndRebuild] Langkah 2: Membangun seluruh Prefab 3D Medis & Kasur Pasien...");
            PrefabGenerator.GenerateAllPrefabs();

            Debug.Log("[RunCleanupAndRebuild] Langkah 3: Membangun ulang Hierarki Scene & UI Canvas Mobile...");
            SceneAutoBuilder.BuildCompleteScene(false);

            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RunCleanupAndRebuild] Selesai! Seluruh tampilan game kini telah dipercantik dan scene tersimpan.");
        }
    }
}
