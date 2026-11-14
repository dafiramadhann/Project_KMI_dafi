using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    /// <summary>
    /// Generator tekstur prosedural resolusi tinggi untuk seluruh model 3D:
    /// Menghilangkan tampilan flat/polos (programmer art) dengan tekstur kaya detail:
    /// - Layar monitor tanda vital pasien (gelombang EKG bergetar, SpO2, HR 78 bpm dengan pendaran neon)
    /// - Label kantong infus saline medis (0.9% NaCl, garis takaran ml, palang biru)
    /// - Tekstur anyaman kain kasa perban steril
    /// - Tekstur perforasi breathable plester luka cepat
    /// - Label farmasi botol antiseptik amber dengan takaran ml
    /// - Urat daun sirih organik alami bercabang detail
    /// - Daging sukulen lidah buaya dengan bintik mutiara & ujung gel transparan
    /// - Anyaman tampah bambu tradisional (besek) rimpang jahe
    /// - Pola quilted gel kompres dingin dengan simbol kristal salju
    /// - Tekstur waffle weave handuk kompres hangat
    /// - Selimut katun medis rumah sakit
    /// </summary>
    public static class ModelTextureGenerator
    {
        private const string TEX_DIR = "Assets/Resources/Prefabs/Textures";

        [MenuItem("Klinik Nusantara/Generate 3D Model Textures")]
        public static void GenerateAllModelTextures()
        {
            Debug.Log("[ModelTextureGenerator] Memulai pembuatan tekstur prosedural model 3D...");

            EnsureFolder();

            // 1. Monitor EKG & Saline Infus Pasien
            CreateVitalsMonitorTexture();
            CreateSalineBagTexture();
            CreateHospitalBlanketTexture();

            // 2. Alat P3K Medis Modern
            CreateGauzeBandageTexture();
            CreatePlasterPatternTexture();
            CreateAntisepticLabelTexture();
            CreateCryoGelTexture();
            CreateWarmWaffleTexture();

            // 3. Tanaman Herbal Nusantara
            CreateLeafVeinTexture();
            CreateAloeSpearTexture();
            CreateBambooWeaveTexture();
            CreateGingerSkinTexture();

            AssetDatabase.Refresh();
            ConfigureImportSettings();

            Debug.Log("[ModelTextureGenerator] Sukses! Seluruh tekstur 3D model telah disimpan di " + TEX_DIR);
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
            if (!AssetDatabase.IsValidFolder(TEX_DIR))
                AssetDatabase.CreateFolder("Assets/Resources/Prefabs", "Textures");
        }

        // ==========================================
        // 1. MONITOR EKG TANDA VITAL PASIEN (256x256)
        // ==========================================
        private static void CreateVitalsMonitorTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bg = new Color(0.02f, 0.05f, 0.04f, 1f); // Dark medical monitor CRT
            Color grid = new Color(0.06f, 0.16f, 0.10f, 1f);
            Color waveform = new Color(0.15f, 1.0f, 0.40f, 1f); // Neon green ECG
            Color cyanText = new Color(0.20f, 0.85f, 1.0f, 1f); // SpO2
            Color yellowText = new Color(1.0f, 0.85f, 0.25f, 1f); // NIBP

            // Fill background & grid lines
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isGrid = (x % 16 == 0) || (y % 16 == 0);
                    tex.SetPixel(x, y, isGrid ? grid : bg);
                }
            }

            // Top Header: "HR 78  SPO2 99%  BP 115/75"
            // Simple 5x7 bitmap representation for crisp telemetry readouts
            DrawNumber(tex, 16, 225, 7, cyanText);
            DrawNumber(tex, 32, 225, 8, cyanText);
            DrawTextLabelHR(tex, 52, 225, cyanText);

            DrawNumber(tex, 120, 225, 9, waveform);
            DrawNumber(tex, 136, 225, 9, waveform);
            DrawTextLabelPercent(tex, 156, 225, waveform);

            DrawNumber(tex, 190, 225, 3, yellowText);
            DrawNumber(tex, 206, 225, 7, yellowText);

            // Draw ECG Waveform across middle of the screen (y = 120)
            int midY = 120;
            for (int x = 0; x < size; x++)
            {
                // Repeated heartbeat every 128 pixels (2 pulses visible)
                int phase = x % 128;
                int waveY = midY;

                if (phase >= 20 && phase < 32)
                {
                    // P-wave (small bump)
                    float t = (phase - 20) / 12f;
                    waveY += (int)(Mathf.Sin(t * Mathf.PI) * 12f);
                }
                else if (phase >= 40 && phase < 45)
                {
                    // Q-wave (small dip)
                    waveY -= 10;
                }
                else if (phase >= 45 && phase < 52)
                {
                    // R-peak (sharp tall spike up to +65px)
                    float t = (phase - 45) / 7f;
                    waveY += (int)(Mathf.Sin(t * Mathf.PI) * 65f);
                }
                else if (phase >= 52 && phase < 58)
                {
                    // S-wave (sharp dip below baseline)
                    float t = (phase - 52) / 6f;
                    waveY -= (int)(Mathf.Sin(t * Mathf.PI) * 22f);
                }
                else if (phase >= 70 && phase < 94)
                {
                    // T-wave (rounded medium wave)
                    float t = (phase - 70) / 24f;
                    waveY += (int)(Mathf.Sin(t * Mathf.PI) * 20f);
                }

                // Plot glowing line with antialiasing
                for (int dy = -2; dy <= 2; dy++)
                {
                    int py = waveY + dy;
                    if (py >= 0 && py < size)
                    {
                        float alpha = 1f - (Mathf.Abs(dy) / 2.5f);
                        Color c = Color.Lerp(tex.GetPixel(x, py), waveform, alpha);
                        tex.SetPixel(x, py, c);
                    }
                }
            }

            // Secondary wave: Respiration blue plethysmograph (y = 48)
            int respY = 48;
            for (int x = 0; x < size; x++)
            {
                float t = (x / 256f) * Mathf.PI * 4f;
                int py = respY + (int)(Mathf.Sin(t) * 15f);
                for (int dy = -1; dy <= 1; dy++)
                {
                    int yTarget = py + dy;
                    if (yTarget >= 0 && yTarget < size)
                    {
                        Color c = Color.Lerp(tex.GetPixel(x, yTarget), cyanText, 0.75f);
                        tex.SetPixel(x, yTarget, c);
                    }
                }
            }

            SavePNG(tex, "tex_vitals_ecg.png");
        }

        // ==========================================
        // 2. KANTONG INFUS SALINE 0.9% NaCl (256x256)
        // ==========================================
        private static void CreateSalineBagTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bg = new Color(0.88f, 0.94f, 0.98f, 0.85f); // Frosted clear medical bag
            Color blue = new Color(0.12f, 0.45f, 0.82f, 1f);
            Color redCross = new Color(0.85f, 0.20f, 0.20f, 1f);

            // Fill translucent frosted bag
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Gradient shading from edges
                    float edgeDist = Mathf.Min(x, size - 1 - x, y, size - 1 - y);
                    float edgeFactor = Mathf.Clamp01(edgeDist / 20f);
                    Color c = bg * (0.85f + 0.15f * edgeFactor);
                    c.a = bg.a;
                    tex.SetPixel(x, y, c);
                }
            }

            // Central Blue Medical Cross
            DrawThickCross(tex, 128, 160, 48, 14, blue);

            // Measurement tick marks (ml) on right side (100ml to 500ml)
            for (int i = 1; i <= 5; i++)
            {
                int tickY = 40 + i * 32;
                for (int x = 180; x < 220; x++)
                {
                    tex.SetPixel(x, tickY, blue);
                    tex.SetPixel(x, tickY + 1, blue);
                }
            }

            // Lower label badge
            for (int y = 50; y < 90; y++)
            {
                for (int x = 45; x < 170; x++)
                {
                    tex.SetPixel(x, y, new Color(0.98f, 0.98f, 1f, 0.95f));
                }
            }
            DrawThickCross(tex, 70, 70, 20, 6, redCross);

            SavePNG(tex, "tex_saline_bag.png");
        }

        // ==========================================
        // 3. SELIMUT KATUN KLINIS (256x256)
        // ==========================================
        private static void CreateHospitalBlanketTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseTeal = new Color(0.14f, 0.58f, 0.52f, 1f);
            Color weave1 = new Color(0.12f, 0.50f, 0.45f, 1f);
            Color weave2 = new Color(0.16f, 0.64f, 0.58f, 1f);
            Color whiteHem = new Color(0.95f, 0.98f, 1.0f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Woven textile cross pattern
                    bool cross = ((x / 4) + (y / 4)) % 2 == 0;
                    Color c = cross ? weave1 : weave2;

                    // Folded white trim hem at the top (top 28 pixels)
                    if (y >= size - 28)
                    {
                        c = whiteHem;
                        if (y == size - 28 || y == size - 27) c = new Color(0.80f, 0.85f, 0.90f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Subtle white hospital cross emblem on lower center
            DrawThickCross(tex, 128, 80, 40, 12, new Color(1f, 1f, 1f, 0.25f));

            SavePNG(tex, "tex_hospital_blanket.png");
        }

        // ==========================================
        // 4. ANYAMAN KAIN KASA PERBAN STERIL (256x256)
        // ==========================================
        private static void CreateGauzeBandageTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color gauzeWhite = new Color(0.96f, 0.97f, 0.99f, 1f);
            Color gauzeShadow = new Color(0.82f, 0.86f, 0.92f, 1f);
            Color meshDark = new Color(0.70f, 0.75f, 0.82f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Micro mesh weave pattern (simulates open-mesh sterile medical gauze)
                    int mx = x % 8;
                    int my = y % 8;

                    Color c;
                    if (mx == 0 || my == 0)
                    {
                        c = meshDark; // Weave gap
                    }
                    else if (mx == 4 || my == 4)
                    {
                        c = gauzeShadow; // Thread shadow
                    }
                    else
                    {
                        c = gauzeWhite; // Thread highlight
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            SavePNG(tex, "tex_gauze_bandage.png");
        }

        // ==========================================
        // 5. PLESTER LUKA BERPORI (256x256)
        // ==========================================
        private static void CreatePlasterPatternTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color beigeSkin = new Color(0.92f, 0.78f, 0.62f, 1f);
            Color holeDark = new Color(0.78f, 0.62f, 0.48f, 1f);
            Color padWhite = new Color(0.98f, 0.98f, 0.95f, 1f);
            Color crossRed = new Color(0.88f, 0.20f, 0.20f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Default beige adhesive wing
                    Color c = beigeSkin;

                    // Micro-perforation breathing holes (every 12 pixels)
                    int hx = x % 12;
                    int hy = y % 12;
                    if ((hx - 6) * (hx - 6) + (hy - 6) * (hy - 6) <= 4)
                    {
                        c = holeDark;
                    }

                    // Central sterile gauze pad (x between 80 and 176)
                    if (x >= 80 && x <= 176 && y >= 32 && y <= 224)
                    {
                        bool padWeave = ((x / 3) + (y / 3)) % 2 == 0;
                        c = padWeave ? padWhite : new Color(0.90f, 0.90f, 0.88f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Small red medical cross in center of the pad
            DrawThickCross(tex, 128, 128, 30, 9, crossRed);

            SavePNG(tex, "tex_plaster_pattern.png");
        }

        // ==========================================
        // 6. LABEL FARMASI BOTOL ANTISEPTIK (256x256)
        // ==========================================
        private static void CreateAntisepticLabelTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color amberGlass = new Color(0.45f, 0.24f, 0.08f, 1f);
            Color labelPaper = new Color(0.97f, 0.97f, 0.95f, 1f);
            Color redBanner = new Color(0.82f, 0.18f, 0.18f, 1f);
            Color darkText = new Color(0.15f, 0.15f, 0.18f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = amberGlass;

                    // Central white label sticker
                    if (y >= 40 && y <= 216 && x >= 24 && x <= 232)
                    {
                        c = labelPaper;

                        // Red top banner on label
                        if (y >= 180 && y <= 208)
                        {
                            c = redBanner;
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Red Cross on label
            DrawThickCross(tex, 128, 125, 42, 13, redBanner);

            // Measurement tick lines on left edge of label
            for (int i = 1; i <= 6; i++)
            {
                int tickY = 55 + i * 20;
                for (int x = 32; x < 60; x++)
                {
                    tex.SetPixel(x, tickY, darkText);
                }
            }

            SavePNG(tex, "tex_antiseptic_label.png");
        }

        // ==========================================
        // 7. POLA QUILTED GEL KOMPRES DINGIN (256x256)
        // ==========================================
        private static void CreateCryoGelTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color iceBlue = new Color(0.35f, 0.78f, 0.95f, 0.92f);
            Color seamDark = new Color(0.12f, 0.42f, 0.65f, 1f);
            Color frostWhite = new Color(0.90f, 0.98f, 1.0f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Diamond quilted pattern (heat-sealed grid)
                    int q1 = (x + y) % 36;
                    int q2 = (x - y + 512) % 36;
                    bool isSeam = (q1 <= 2) || (q2 <= 2);

                    Color c = isSeam ? seamDark : iceBlue;

                    // Subtle frost crystalline noise
                    float d = Mathf.Sin(x * 0.15f) * Mathf.Cos(y * 0.15f);
                    if (d > 0.6f && !isSeam)
                    {
                        c = Color.Lerp(c, frostWhite, 0.4f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Draw crisp white snowflake in center
            DrawSnowflake(tex, 128, 128, 48, frostWhite);

            SavePNG(tex, "tex_cryo_gel.png");
        }

        // ==========================================
        // 8. TEKSTUR WAFFLE WEAVE KOMPRES HANGAT (256x256)
        // ==========================================
        private static void CreateWarmWaffleTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color warmPeach = new Color(0.96f, 0.82f, 0.68f, 1f);
            Color waffleRidge = new Color(1.0f, 0.90f, 0.78f, 1f);
            Color wafflePit = new Color(0.85f, 0.65f, 0.48f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 3D Honeycomb waffle-weave depression
                    int wx = x % 16;
                    int wy = y % 16;
                    float distCenter = Mathf.Sqrt((wx - 8) * (wx - 8) + (wy - 8) * (wy - 8));

                    Color c;
                    if (wx <= 2 || wy <= 2 || wx >= 14 || wy >= 14)
                    {
                        c = waffleRidge; // Raised border
                    }
                    else if (distCenter <= 4)
                    {
                        c = wafflePit; // Deep indentation
                    }
                    else
                    {
                        c = warmPeach; // Sloping edge
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            // Embroidered red cross on towel fold
            DrawThickCross(tex, 128, 128, 32, 10, new Color(0.88f, 0.22f, 0.22f, 1f));

            SavePNG(tex, "tex_warm_waffle.png");
        }

        // ==========================================
        // 9. URAT DAUN SIRIH HIJAU ORGANIK (256x256)
        // ==========================================
        private static void CreateLeafVeinTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color leafDeep = new Color(0.12f, 0.48f, 0.20f, 1f);
            Color leafLight = new Color(0.24f, 0.72f, 0.32f, 1f);
            Color veinPale = new Color(0.65f, 0.95f, 0.50f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = y / 256f;
                    Color c = Color.Lerp(leafDeep, leafLight, t);

                    // Central primary vein (midrib)
                    int midX = 128;
                    int dx = Mathf.Abs(x - midX);
                    if (dx <= 2)
                    {
                        c = veinPale;
                    }
                    else if (dx <= 4)
                    {
                        c = Color.Lerp(c, veinPale, 0.5f);
                    }

                    // Secondary lateral arching veins radiating outwards (palmate leaf venation)
                    for (int k = 1; k <= 7; k++)
                    {
                        int vy = 30 + k * 30;
                        float arc = Mathf.Sin((dx / 120f) * Mathf.PI * 0.5f) * 22f;
                        if (Mathf.Abs((y - vy) - arc) <= 1.5f && dx > 2 && dx < 115)
                        {
                            c = Color.Lerp(c, veinPale, 0.75f);
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            SavePNG(tex, "tex_leaf_vein.png");
        }

        // ==========================================
        // 10. SUKULEN LIDAH BUAYA DENGAN BINTIK (256x256)
        // ==========================================
        private static void CreateAloeSpearTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color aloeBase = new Color(0.18f, 0.62f, 0.28f, 1f);
            Color aloeTip = new Color(0.40f, 0.88f, 0.60f, 0.90f);
            Color spotWhite = new Color(0.92f, 1.0f, 0.90f, 0.85f);
            Color marginSpike = new Color(0.95f, 0.98f, 0.85f, 1f);

            for (int y = 0; y < size; y++)
            {
                float tY = y / 256f;
                Color colY = Color.Lerp(aloeBase, aloeTip, tY);

                for (int x = 0; x < size; x++)
                {
                    Color c = colY;

                    // Margin serrated teeth on left and right borders
                    if (x <= 10 || x >= size - 11)
                    {
                        int tooth = y % 20;
                        if (tooth <= 5) c = marginSpike;
                    }

                    // Natural white flecks / freckles characteristic of Aloe Vera
                    int rx = (x * 73 + y * 31) % 97;
                    if (rx < 4 && x > 15 && x < size - 16)
                    {
                        c = spotWhite;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            SavePNG(tex, "tex_aloe_spear.png");
        }

        // ==========================================
        // 11. ANYAMAN BAMBU BESEK / TAMPAH JAHE (256x256)
        // ==========================================
        private static void CreateBambooWeaveTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bambooLight = new Color(0.85f, 0.72f, 0.45f, 1f);
            Color bambooDark = new Color(0.68f, 0.52f, 0.30f, 1f);
            Color bambooSeam = new Color(0.48f, 0.35f, 0.18f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Classic 2x2 herringbone twill bamboo weave
                    int bx = (x / 16) % 2;
                    int by = (y / 16) % 2;
                    bool horizontal = (bx ^ by) == 0;

                    Color c = horizontal ? bambooLight : bambooDark;

                    // Striation fiber lines along strip
                    if (horizontal)
                    {
                        if (y % 16 == 0) c = bambooSeam;
                        else if (y % 4 == 0) c = Color.Lerp(c, bambooDark, 0.3f);
                    }
                    else
                    {
                        if (x % 16 == 0) c = bambooSeam;
                        else if (x % 4 == 0) c = Color.Lerp(c, bambooLight, 0.3f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            SavePNG(tex, "tex_bamboo_weave.png");
        }

        // ==========================================
        // 12. KULIT RIMPANG JAHE ORGANIK (256x256)
        // ==========================================
        private static void CreateGingerSkinTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color skinTan = new Color(0.78f, 0.60f, 0.36f, 1f);
            Color ringBrown = new Color(0.55f, 0.40f, 0.22f, 1f);
            Color coreYellow = new Color(0.95f, 0.82f, 0.30f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = skinTan;

                    // Annular ring stripes (growth rings on ginger root)
                    if (y % 28 <= 3)
                    {
                        c = ringBrown;
                    }

                    // Exposed fresh cut ginger slice on bottom right (circle)
                    int dx = x - 180;
                    int dy = y - 70;
                    if (dx * dx + dy * dy <= 45 * 45)
                    {
                        c = coreYellow;
                        if (dx * dx + dy * dy > 41 * 41) c = skinTan; // Cortex rim
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            SavePNG(tex, "tex_ginger_skin.png");
        }

        // ==========================================
        // HELPER DRAWING METHODS
        // ==========================================
        private static void DrawThickCross(Texture2D tex, int cx, int cy, int size, int thickness, Color color)
        {
            int half = size / 2;
            int halfThick = thickness / 2;

            // Horizontal bar
            for (int y = cy - halfThick; y <= cy + halfThick; y++)
            {
                for (int x = cx - half; x <= cx + half; x++)
                {
                    if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                        tex.SetPixel(x, y, color);
                }
            }

            // Vertical bar
            for (int y = cy - half; y <= cy + half; y++)
            {
                for (int x = cx - halfThick; x <= cx + halfThick; x++)
                {
                    if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
                        tex.SetPixel(x, y, color);
                }
            }
        }

        private static void DrawSnowflake(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            for (int angleDeg = 0; angleDeg < 180; angleDeg += 60)
            {
                float rad = angleDeg * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);

                for (int r = -radius; r <= radius; r++)
                {
                    int px = cx + (int)(r * cos);
                    int py = cy + (int)(r * sin);
                    if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                    {
                        tex.SetPixel(px, py, color);
                    }
                }
            }
        }

        private static void DrawNumber(Texture2D tex, int startX, int startY, int num, Color color)
        {
            // Simple 3x5 digit renderer
            bool[,] digits = GetDigitMatrix(num);
            for (int y = 0; y < 5; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    if (digits[4 - y, x])
                    {
                        for (int sx = 0; sx < 3; sx++)
                        {
                            for (int sy = 0; sy < 3; sy++)
                            {
                                int px = startX + x * 3 + sx;
                                int py = startY + y * 3 + sy;
                                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                                    tex.SetPixel(px, py, color);
                            }
                        }
                    }
                }
            }
        }

        private static bool[,] GetDigitMatrix(int n)
        {
            switch (n)
            {
                case 1: return new bool[,] { {false,true,false}, {true,true,false}, {false,true,false}, {false,true,false}, {true,true,true} };
                case 3: return new bool[,] { {true,true,true}, {false,false,true}, {false,true,true}, {false,false,true}, {true,true,true} };
                case 7: return new bool[,] { {true,true,true}, {false,false,true}, {false,true,false}, {false,true,false}, {false,true,false} };
                case 8: return new bool[,] { {true,true,true}, {true,false,true}, {true,true,true}, {true,false,true}, {true,true,true} };
                case 9: return new bool[,] { {true,true,true}, {true,false,true}, {true,true,true}, {false,false,true}, {true,true,true} };
                default: return new bool[,] { {true,true,true}, {true,false,true}, {true,false,true}, {true,false,true}, {true,true,true} };
            }
        }

        private static void DrawTextLabelHR(Texture2D tex, int sx, int sy, Color color)
        {
            for (int y = 0; y < 14; y++)
            {
                tex.SetPixel(sx, sy + y, color);
                tex.SetPixel(sx + 8, sy + y, color);
                if (y == 7)
                {
                    for (int x = 0; x <= 8; x++) tex.SetPixel(sx + x, sy + y, color);
                }
            }
        }

        private static void DrawTextLabelPercent(Texture2D tex, int sx, int sy, Color color)
        {
            for (int i = 0; i < 12; i++)
            {
                tex.SetPixel(sx + i, sy + i, color);
            }
            tex.SetPixel(sx + 2, sy + 10, color);
            tex.SetPixel(sx + 10, sy + 2, color);
        }

        private static void SavePNG(Texture2D tex, string filename)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            string path = $"{TEX_DIR}/{filename}";
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureImportSettings()
        {
            string[] files = Directory.GetFiles(TEX_DIR, "*.png");
            foreach (var f in files)
            {
                string assetPath = f.Replace("\\", "/");
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.maxTextureSize = 512;
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
