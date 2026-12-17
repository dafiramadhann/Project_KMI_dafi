using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    /// <summary>
    /// Menghasilkan sprite UI 9-sliced berkualitas tinggi beresolusi tajam:
    /// Menghilangkan tampilan kotak kaku (programmer art) dengan kartu membulat (rounded corners),
    /// border glow halus, pill badge modern, dan cincin reticle berantialiasing tinggi.
    /// </summary>
    public static class UISpriteGenerator
    {
        private const string UI_DIR = "Assets/Resources/UI";

        [MenuItem("Klinik Nusantara/Generate C-1 Theme Sprites")]
        public static void GenerateC1ThemeSprites()
        {
            EnsureFolder();

            // Menghasilkan sprite C-1 datar & lembut tanpa gradasi prosedural.
            CreateTactileFlatCard("ui_card_cream.png", 128, 128, 24f, 4f, 0.94f, 0.94f, 0.16f);
            CreateTactileFlatCard("ui_dialog_panel.png", 128, 128, 28f, 4f, 0.93f, 0.93f, 0.18f);
            CreateTactileFlatCard("ui_button_tactile.png", 128, 128, 24f, 6f, 0.78f, 0.96f, 0.18f);
            CreateFlatCapsule("ui_pill_flat.png", 128, 64, 29f, 2f);
            CreateFlatCapsule("ui_progress_track.png", 128, 32, 14f, 1f);
            CreateFlatCapsule("ui_progress_fill.png", 128, 32, 12f, 3f);
            CreateWarningTriangleIcon("ui_icon_warning.png", 128);

            AssetDatabase.Refresh();
            ConfigureC1ImportSettings();

            Debug.Log("[UISpriteGenerator] Berhasil menghasilkan 7 sprite design system C-1.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(UI_DIR))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "UI");
            }
        }

        private static void SavePNG(Texture2D tex, string filename)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            string path = $"{UI_DIR}/{filename}";
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);
        }

        private static void SetSpriteImporter(string filename, Vector4 border)
        {
            string path = $"{UI_DIR}/{filename}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureC1ImportSettings()
        {
            SetSpriteImporter("ui_card_cream.png", new Vector4(32, 32, 32, 34));
            SetSpriteImporter("ui_dialog_panel.png", new Vector4(36, 36, 36, 38));
            SetSpriteImporter("ui_button_tactile.png", new Vector4(30, 30, 30, 36));
            SetSpriteImporter("ui_pill_flat.png", new Vector4(32, 16, 32, 16));
            SetSpriteImporter("ui_progress_track.png", new Vector4(16, 16, 16, 16));
            SetSpriteImporter("ui_progress_fill.png", new Vector4(14, 14, 14, 14));
            SetSpriteImporter("ui_icon_warning.png", Vector4.zero);
        }

        private static float RoundedRectSignedDist(float px, float py, float minX, float minY, float maxX, float maxY, float radius)
        {
            float cx = (minX + maxX) * 0.5f;
            float cy = (minY + maxY) * 0.5f;
            float halfW = Mathf.Max(0f, (maxX - minX) * 0.5f - radius);
            float halfH = Mathf.Max(0f, (maxY - minY) * 0.5f - radius);
            float dx = Mathf.Max(0f, Mathf.Abs(px - cx) - halfW);
            float dy = Mathf.Max(0f, Mathf.Abs(py - cy) - halfH);
            float outside = Mathf.Sqrt(dx * dx + dy * dy) - radius;
            return outside;
        }

        private static void CreateTactileFlatCard(string filename, int w, int h, float radius, float bottomLip, float lipShade, float rimShade, float shadowAlpha)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float marginX = 4f;
            float marginTop = 3f;
            float marginBottom = 3f + bottomLip + 3f;

            float faceMinY = marginBottom;
            float faceMaxY = h - 1f - marginTop;
            float baseMinY = marginBottom - bottomLip;
            float shadowMinY = Mathf.Max(1f, baseMinY - 3.5f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dShadow = RoundedRectSignedDist(x, y, marginX - 1f, shadowMinY, w - 1f - marginX + 1f, faceMaxY - 2f, radius + 1f);
                    float dBase = RoundedRectSignedDist(x, y, marginX, baseMinY, w - 1f - marginX, faceMaxY, radius);
                    float dFace = RoundedRectSignedDist(x, y, marginX, faceMinY, w - 1f - marginX, faceMaxY, radius);

                    if (dFace <= 0.5f)
                    {
                        float aa = Mathf.Clamp01(0.5f - dFace);
                        float shade = (dFace > -1.5f) ? rimShade : 1f;
                        tex.SetPixel(x, y, new Color(shade, shade, shade, aa));
                    }
                    else if (dBase <= 0.5f)
                    {
                        float aa = Mathf.Clamp01(0.5f - dBase);
                        tex.SetPixel(x, y, new Color(lipShade, lipShade, lipShade, aa));
                    }
                    else if (dShadow <= 4.0f)
                    {
                        float t = 1f - Mathf.Clamp01((dShadow + 1f) / 5.0f);
                        float a = t * t * shadowAlpha;
                        tex.SetPixel(x, y, new Color(0.176f, 0.227f, 0.353f, a));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            SavePNG(tex, filename);
        }

        private static void CreateFlatCapsule(string filename, int w, int h, float radius, float inset)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = RoundedRectSignedDist(x, y, inset, inset, w - 1f - inset, h - 1f - inset, radius);
                    float aa = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, aa));
                }
            }
            SavePNG(tex, filename);
        }

        private static void CreateWarningTriangleIcon(string filename, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 a = new Vector2(size * 0.5f, size * 0.86f);
            Vector2 b = new Vector2(size * 0.14f, size * 0.18f);
            Vector2 c = new Vector2(size * 0.86f, size * 0.18f);
            float cornerRadius = size * 0.08f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float triDist = SignedDistTriangle(p, a, b, c) - cornerRadius;
                    float triAlpha = Mathf.Clamp01(1.0f - triDist);

                    if (triAlpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Potongan tanda seru (!) di tengah agar tetap tajam saat diwarnai via Image.color
                    float dStem = SegmentDist(p, new Vector2(size * 0.5f, size * 0.64f), new Vector2(size * 0.5f, size * 0.42f)) - (size * 0.048f);
                    float dDot = Vector2.Distance(p, new Vector2(size * 0.5f, size * 0.30f)) - (size * 0.052f);
                    float cutDist = Mathf.Min(dStem, dDot);
                    float cutAlpha = Mathf.Clamp01(cutDist + 0.5f);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, triAlpha * cutAlpha));
                }
            }

            SavePNG(tex, filename);
        }

        private static float SegmentDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SignedDistTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                            new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }
    }
}
