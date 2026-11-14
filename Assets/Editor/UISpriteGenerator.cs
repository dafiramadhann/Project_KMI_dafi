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

        [MenuItem("Klinik Nusantara/Generate Modern UI Sprites")]
        public static void GenerateAllUISprites()
        {
            EnsureFolder();

            CreateRoundedCard("ui_panel_dark.png", 128, 128, 26f, 2.5f, new Color(0.06f, 0.10f, 0.18f, 0.98f), new Color(0.30f, 0.65f, 0.95f, 0.80f), new Vector4(30, 30, 30, 30));
            CreateRoundedCard("ui_panel_light.png", 128, 128, 26f, 2.5f, new Color(0.97f, 0.98f, 1.0f, 0.99f), new Color(0.65f, 0.78f, 0.92f, 0.90f), new Vector4(30, 30, 30, 30));
            CreateRoundedButton("ui_button_rounded.png", 128, 128, 22f, 2.5f, Color.white, new Color(1f, 1f, 1f, 0.75f), new Vector4(26, 26, 26, 26));
            CreatePillBadge("ui_badge_pill.png", 128, 64, 30f, 2.2f, Color.white, new Color(1f, 1f, 1f, 0.75f), new Vector4(32, 16, 32, 16));
            CreateSpeechBubble("ui_speech_bubble.png", 128, 128, 24f, 2.5f, new Color(0.07f, 0.12f, 0.22f, 0.98f), new Color(0.35f, 0.75f, 1.0f, 0.85f), new Vector4(28, 28, 28, 28));
            CreateGlowReticle("ui_reticle_ring.png", 256, 256, 112f, 94f, new Color(0.15f, 0.90f, 1.0f, 0.95f), new Color(1.0f, 1.0f, 1.0f, 0.98f));

            AssetDatabase.Refresh();
            ConfigureImportSettings();

            Debug.Log("[UISpriteGenerator] Berhasil menghasilkan seluruh sprite modern UI (9-sliced).");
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

        private static void CreateRoundedCard(string filename, int w, int h, float radius, float borderWidth, Color fillColor, Color borderColor, Vector4 border)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color transparent = new Color(0, 0, 0, 0);

            for (int y = 0; y < h; y++)
            {
                float tY = (float)y / (h - 1);
                Color gradFill = Color.Lerp(fillColor * 0.88f, fillColor * 1.08f, tY); // Gradien halus atas-bawah
                gradFill.a = fillColor.a;

                for (int x = 0; x < w; x++)
                {
                    float dist = GetRoundedRectDistance(x, y, w, h, radius);
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                    else if (dist > radius - 1f)
                    {
                        float aa = 1f - (dist - (radius - 1f));
                        Color c = borderColor;
                        c.a *= aa;
                        tex.SetPixel(x, y, c);
                    }
                    else if (dist > radius - borderWidth)
                    {
                        tex.SetPixel(x, y, borderColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, gradFill);
                    }
                }
            }

            SavePNG(tex, filename);
        }

        private static void CreateRoundedButton(string filename, int w, int h, float radius, float borderWidth, Color fillColor, Color borderColor, Vector4 border)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color transparent = new Color(0, 0, 0, 0);

            for (int y = 0; y < h; y++)
            {
                float tY = (float)y / (h - 1);
                Color gradFill = Color.Lerp(fillColor * 0.85f, fillColor * 1.08f, tY);
                gradFill.a = fillColor.a;

                for (int x = 0; x < w; x++)
                {
                    float dist = GetRoundedRectDistance(x, y, w, h, radius);
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                    else if (dist > radius - 1f)
                    {
                        float aa = 1f - (dist - (radius - 1f));
                        Color c = borderColor;
                        c.a *= aa;
                        tex.SetPixel(x, y, c);
                    }
                    else if (dist > radius - borderWidth)
                    {
                        tex.SetPixel(x, y, borderColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, gradFill);
                    }
                }
            }

            SavePNG(tex, filename);
        }

        private static void CreatePillBadge(string filename, int w, int h, float radius, float borderWidth, Color fillColor, Color borderColor, Vector4 border)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color transparent = new Color(0, 0, 0, 0);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = GetRoundedRectDistance(x, y, w, h, radius);
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                    else if (dist > radius - 1f)
                    {
                        float aa = 1f - (dist - (radius - 1f));
                        Color c = borderColor;
                        c.a *= aa;
                        tex.SetPixel(x, y, c);
                    }
                    else if (dist > radius - borderWidth)
                    {
                        tex.SetPixel(x, y, borderColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }

            SavePNG(tex, filename);
        }

        private static void CreateSpeechBubble(string filename, int w, int h, float radius, float borderWidth, Color fillColor, Color borderColor, Vector4 border)
        {
            CreateRoundedCard(filename, w, h, radius, borderWidth, fillColor, borderColor, border);
        }

        private static void CreateGlowReticle(string filename, int w, int h, float outerR, float innerR, Color ringColor, Color dotColor)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color transparent = new Color(0, 0, 0, 0);
            float cx = w * 0.5f;
            float cy = h * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));

                    // Titik tengah
                    if (d <= 10f)
                    {
                        float aa = Mathf.Clamp01(10f - d);
                        Color c = dotColor;
                        c.a *= aa;
                        tex.SetPixel(x, y, c);
                    }
                    // Cincin reticle halus berpendar
                    else if (d >= innerR - 3f && d <= outerR + 3f)
                    {
                        float ringDist = Mathf.Abs(d - (innerR + outerR) * 0.5f);
                        float halfWidth = (outerR - innerR) * 0.5f;
                        float t = 1f - Mathf.Clamp01(ringDist / halfWidth);
                        Color c = ringColor;
                        c.a = Mathf.Pow(t, 0.75f) * ringColor.a;

                        // 4 Takik orientasi (North, South, East, West ticks)
                        float angle = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
                        if (angle < 0) angle += 360f;
                        bool isTick = (angle >= 87f && angle <= 93f) ||
                                      (angle >= 177f && angle <= 183f) ||
                                      (angle >= 267f && angle <= 273f) ||
                                      (angle >= 357f || angle <= 3f);
                        if (isTick && d >= innerR - 6f && d <= outerR + 6f)
                        {
                            c = dotColor;
                            c.a = 0.95f;
                        }

                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                }
            }

            SavePNG(tex, filename);
        }

        private static float GetRoundedRectDistance(int x, int y, int w, int h, float r)
        {
            float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
            float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void SavePNG(Texture2D tex, string filename)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            string path = $"{UI_DIR}/{filename}";
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureImportSettings()
        {
            SetSpriteImporter("ui_panel_dark.png", new Vector4(28, 28, 28, 28));
            SetSpriteImporter("ui_panel_light.png", new Vector4(28, 28, 28, 28));
            SetSpriteImporter("ui_button_rounded.png", new Vector4(24, 24, 24, 24));
            SetSpriteImporter("ui_badge_pill.png", new Vector4(32, 16, 32, 16));
            SetSpriteImporter("ui_speech_bubble.png", new Vector4(26, 26, 26, 26));
            SetSpriteImporter("ui_reticle_ring.png", Vector4.zero);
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
    }
}
