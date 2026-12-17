using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    using ARKlinikNusantara.Data;

    /// <summary>
    /// Generator aset grafis 2D Sprite berkualitas tinggi untuk antarmuka game:
    /// Menghasilkan ikon beresolusi 128x128 untuk seluruh 8 alat & bahan medis,
    /// 3 avatar profil pasien, dan simbol lencana medis (P3K & Herbal).
    /// Otomatis menautkannya ke field 'icon' pada ItemData ScriptableObjects.
    /// </summary>
    public static class IconTextureGenerator
    {
        private const string ICONS_DIR = "Assets/Resources/Icons";

        [MenuItem("Klinik Nusantara/Generate UI Icons")]
        public static void GenerateAllIcons()
        {
            Debug.Log("[IconTextureGenerator] Memulai pembuatan ikon grafis 2D...");

            EnsureFolder();

            // 1. Generate 10 Ikon Bahan & Alat P3K
            CreateRunningWaterIcon();
            CreateSirihLeafIcon();
            CreateAloeVeraIcon();
            CreateGingerDrinkIcon();
            CreateAntisepticBottleIcon();
            CreateBandageRollIcon();
            CreateElasticBandageIcon();
            CreatePlasterBandageIcon();
            CreateWarmCompressIcon();
            CreateColdCompressIcon();

            // 2. Generate 3 Avatar Pasien
            CreateSitiAvatar();
            CreateDoniAvatar();
            CreateBudiAvatar();

            // 3. Generate Simbol Medis Umum
            CreateRedCrossBadge();
            CreateHerbalBadge();

            // 4. Generate Ikon Ekspresi Emoji & Maskot Dokter Cilik
            CreateEmojiSmileIcon();
            CreateEmojiShiverIcon();
            CreateEmojiPainIcon();
            CreateMascotDoctorIcon();

            // 5. Generate 5 Ikon Tombol Navigasi Menu Utama
            CreateMenuCariBahanIcon();
            CreateMenuTanganiPasienIcon();
            CreateMenuEnsiklopediaIcon();
            CreateMenuLaporanGuruIcon();
            CreateMenuDisclaimerIcon();

            AssetDatabase.Refresh();

            // 4. Pastikan texture di-import sebagai Sprite (2D and UI)
            ConfigureAllAsSprites();

            // 5. Tautkan ikon ke ScriptableObjects ItemData
            LinkIconsToItemData();

            Debug.Log("[IconTextureGenerator] Sukses! Seluruh ikon grafis telah dibuat dan ditautkan.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(ICONS_DIR))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Icons");
            }
        }

        #region 1. Procedural Icon Drawing

        // Palet Datar C-1 untuk generator ikon (tanpa gradasi dan tanpa bingkai gelap)
        private static readonly Color BgTealSoft = new Color(0.902f, 0.969f, 0.957f, 1f);   // #E6F7F4
        private static readonly Color BgGreenSoft = new Color(0.929f, 0.973f, 0.945f, 1f);  // #EDF8F1
        private static readonly Color BgYellowSoft = new Color(1.000f, 0.973f, 0.882f, 1f); // #FFF8E1
        private static readonly Color BgCoralSoft = new Color(1.000f, 0.941f, 0.922f, 1f);  // #FFF0EB
        private static readonly Color BgCreamSoft = new Color(1.000f, 0.965f, 0.898f, 1f);  // #FFF6E5

        private static readonly Color ColPrimaryTeal = new Color(0.169f, 0.722f, 0.647f, 1f); // #2BB8A5
        private static readonly Color ColDarkTeal = new Color(0.102f, 0.498f, 0.447f, 1f);    // #1A7F72
        private static readonly Color ColGreenHero = new Color(0.298f, 0.686f, 0.478f, 1f);   // #4CAF7A
        private static readonly Color ColGreenDark = new Color(0.133f, 0.471f, 0.290f, 1f);   // #22784A
        private static readonly Color ColCoral = new Color(1.000f, 0.478f, 0.349f, 1f);       // #FF7A59
        private static readonly Color ColCoralDark = new Color(0.722f, 0.278f, 0.165f, 1f);   // #B8472A
        private static readonly Color ColYellow = new Color(1.000f, 0.788f, 0.235f, 1f);      // #FFC93C
        private static readonly Color ColAmberDark = new Color(0.541f, 0.337f, 0.000f, 1f);   // #8A5600
        private static readonly Color ColRedDanger = new Color(0.910f, 0.365f, 0.365f, 1f);   // #E85D5D
        private static readonly Color ColRedDark = new Color(0.776f, 0.212f, 0.212f, 1f);     // #C63636
        private static readonly Color ColNavy = new Color(0.176f, 0.227f, 0.353f, 1f);        // #2D3A5A
        private static readonly Color ColNavySoft = new Color(0.294f, 0.357f, 0.490f, 1f);    // #4B5B7D
        private static readonly Color ColCardWhite = new Color(1.000f, 0.992f, 0.969f, 1f);   // #FFFDF7
        private static readonly Color ColSkinLight = new Color(0.965f, 0.808f, 0.690f, 1f);
        private static readonly Color ColSkinWarm = new Color(0.937f, 0.765f, 0.635f, 1f);

        // 1. Daun Sirih: Daun herbal hijau datar segar dengan tetesan air bersih
        private static void CreateSirihLeafIcon()
        {
            Texture2D tex = CreateBaseTexture(BgGreenSoft);
            DrawLeaf(tex, 64, 60, 40, 56, ColGreenDark);
            DrawLeaf(tex, 64, 62, 30, 44, ColGreenHero);
            DrawCapsule(tex, 64, 46, 5, 34, 0f, BgGreenSoft);
            DrawCircle(tex, 64, 62, 9, ColPrimaryTeal);
            DrawCircle(tex, 62, 64, 3, ColCardWhite);
            SaveTexturePNG(tex, "icon_daun_sirih.png");
        }

        // 2. Lidah Buaya: Batang sukulen hijau datar dengan tetesan gel teal
        private static void CreateAloeVeraIcon()
        {
            Texture2D tex = CreateBaseTexture(BgGreenSoft);
            DrawCapsule(tex, 42, 48, 15, 50, -24f, ColGreenDark);
            DrawCapsule(tex, 86, 48, 15, 50, 24f, ColGreenDark);
            DrawCapsule(tex, 64, 62, 18, 60, 0f, ColGreenHero);
            DrawCircle(tex, 64, 34, 12, ColPrimaryTeal);
            DrawCircle(tex, 61, 37, 4, ColCardWhite);
            SaveTexturePNG(tex, "icon_lidah_buaya.png");
        }

        // 3. Air Jahe: Cangkir minuman hangat datar dengan uap coral hangat
        private static void CreateGingerDrinkIcon()
        {
            Texture2D tex = CreateBaseTexture(BgYellowSoft);
            DrawCapsule(tex, 88, 48, 10, 26, 0f, ColNavy);
            DrawCapsule(tex, 88, 48, 5, 18, 0f, BgYellowSoft);
            DrawRoundedRect(tex, 30, 26, 60, 46, 12, ColCardWhite);
            DrawRoundedRect(tex, 36, 40, 48, 26, 7, ColYellow);
            DrawRoundedRect(tex, 36, 36, 48, 8, 4, ColAmberDark);
            DrawSteamWave(tex, 50, 82, 18, ColCoralDark);
            DrawSteamWave(tex, 68, 86, 18, ColCoral);
            SaveTexturePNG(tex, "icon_jahe.png");
        }

        // 4. Cairan Antiseptik: Botol medis putih-teal datar dengan palang merah C-1
        private static void CreateAntisepticBottleIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawRoundedRect(tex, 40, 22, 48, 60, 10, ColCardWhite);
            DrawRoundedRect(tex, 48, 82, 32, 18, 5, ColDarkTeal);
            DrawRoundedRect(tex, 44, 34, 40, 34, 6, ColRedDanger);
            DrawCross(tex, 64, 51, 20, 6, Color.white);
            SaveTexturePNG(tex, "icon_cairan_antiseptik.png");
        }

        // 5. Perban Bersih: Gulungan kasa putih datar dengan inti navy & garis steril teal
        private static void CreateBandageRollIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawRoundedRect(tex, 54, 28, 48, 22, 6, ColCardWhite);
            DrawCircle(tex, 56, 62, 34, ColCardWhite);
            DrawCircle(tex, 56, 62, 20, BgTealSoft);
            DrawCircle(tex, 56, 62, 9, ColDarkTeal);
            DrawCross(tex, 82, 39, 10, 3, ColDarkTeal);
            SaveTexturePNG(tex, "icon_perban_bersih.png");
        }

        // 6. Plester Cepat: Plester luka krem-coral datar dengan bantalan putih bersih
        private static void CreatePlasterBandageIcon()
        {
            Texture2D tex = CreateBaseTexture(BgCreamSoft);
            DrawCapsule(tex, 64, 64, 28, 78, 45f, ColCoral);
            DrawRoundedRect(tex, 50, 50, 28, 28, 6, ColCardWhite);
            DrawCross(tex, 64, 64, 14, 4, ColRedDark);
            SaveTexturePNG(tex, "icon_plester_cepat.png");
        }

        // 7. Kompres Hangat: Handuk krem-coral lembut datar dengan uap hangat
        private static void CreateWarmCompressIcon()
        {
            Texture2D tex = CreateBaseTexture(BgCoralSoft);
            DrawRoundedRect(tex, 28, 28, 72, 36, 10, ColCoral);
            DrawRoundedRect(tex, 32, 42, 64, 30, 8, ColCardWhite);
            DrawSteamWave(tex, 48, 82, 18, ColCoralDark);
            DrawSteamWave(tex, 64, 86, 18, ColCoral);
            DrawSteamWave(tex, 80, 82, 18, ColCoralDark);
            SaveTexturePNG(tex, "icon_kompres_hangat.png");
        }

        // 8. Kompres Dingin / Es: Kantong es teal segar datar dengan kristal putih
        private static void CreateColdCompressIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawRoundedRect(tex, 52, 86, 24, 14, 5, ColDarkTeal);
            DrawCircle(tex, 64, 54, 38, ColPrimaryTeal);
            DrawCircle(tex, 64, 54, 30, BgTealSoft);
            DrawSnowflake(tex, 64, 54, 24, ColDarkTeal);
            SaveTexturePNG(tex, "icon_kompres_dingin.png");
        }

        // 9. Air Mengalir: Keran datar bersih & aliran air teal terang
        private static void CreateRunningWaterIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawRoundedRect(tex, 24, 80, 50, 16, 6, ColNavy);
            DrawRoundedRect(tex, 60, 68, 16, 26, 6, ColNavy);
            DrawRoundedRect(tex, 36, 96, 24, 10, 4, ColDarkTeal);
            DrawCapsule(tex, 68, 46, 12, 34, 0f, ColPrimaryTeal);
            DrawCircle(tex, 52, 30, 9, ColPrimaryTeal);
            DrawCircle(tex, 84, 32, 8, ColPrimaryTeal);
            DrawCircle(tex, 68, 22, 10, ColDarkTeal);
            SaveTexturePNG(tex, "icon_air_mengalir.png");
        }

        // 10. Perban Elastis: Gulungan perban kuning-krem datar dengan klip navy
        private static void CreateElasticBandageIcon()
        {
            Texture2D tex = CreateBaseTexture(BgYellowSoft);
            DrawRoundedRect(tex, 56, 30, 46, 22, 6, ColYellow);
            DrawCircle(tex, 56, 62, 34, ColYellow);
            DrawCircle(tex, 56, 62, 20, BgCreamSoft);
            DrawCircle(tex, 56, 62, 9, ColAmberDark);
            DrawRoundedRect(tex, 74, 34, 14, 14, 3, ColNavy);
            SaveTexturePNG(tex, "icon_perban_elastis.png");
        }

        // Avatar Siti: Pasien anak perempuan dengan kompres hangat krem datar
        private static void CreateSitiAvatar()
        {
            Texture2D tex = CreateBaseTexture(BgCoralSoft);
            DrawCircle(tex, 64, 74, 44, ColNavy);
            DrawCircle(tex, 64, 58, 38, ColSkinLight);
            DrawCircle(tex, 48, 54, 5, ColNavy);
            DrawCircle(tex, 80, 54, 5, ColNavy);
            DrawCircle(tex, 42, 44, 6, ColCoral);
            DrawCircle(tex, 86, 44, 6, ColCoral);
            DrawRoundedRect(tex, 46, 72, 36, 12, 4, ColCardWhite);
            SaveTexturePNG(tex, "icon_avatar_siti.png");
        }

        // Avatar Doni: Pasien anak laki-laki datar dengan plester pipi coral
        private static void CreateDoniAvatar()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawCircle(tex, 64, 60, 40, ColSkinLight);
            DrawCapsule(tex, 64, 86, 44, 30, 0f, ColNavy);
            DrawCircle(tex, 48, 56, 5, ColNavy);
            DrawCircle(tex, 80, 56, 5, ColNavy);
            DrawCapsule(tex, 78, 42, 16, 7, -25f, ColCoral);
            SaveTexturePNG(tex, "icon_avatar_doni.png");
        }

        // Avatar Budi: Pasien anak laki-laki datar dengan ikat kepala kuning tema
        private static void CreateBudiAvatar()
        {
            Texture2D tex = CreateBaseTexture(BgYellowSoft);
            DrawCircle(tex, 64, 60, 40, ColSkinWarm);
            DrawCapsule(tex, 64, 88, 42, 26, 0f, ColNavy);
            DrawCircle(tex, 48, 56, 5, ColNavy);
            DrawCircle(tex, 80, 56, 5, ColNavy);
            DrawRoundedRect(tex, 42, 86, 44, 10, 3, ColRedDanger);
            SaveTexturePNG(tex, "icon_avatar_budi.png");
        }

        // Lencana Medis Palang Merah datar C-1
        private static void CreateRedCrossBadge()
        {
            Texture2D tex = CreateBaseTexture(BgCoralSoft);
            DrawCircle(tex, 64, 64, 42, ColCardWhite);
            DrawCross(tex, 64, 64, 38, 12, ColRedDark);
            SaveTexturePNG(tex, "icon_badge_redcross.png");
        }

        // Lencana Herbal Daun Hijau datar C-1
        private static void CreateHerbalBadge()
        {
            Texture2D tex = CreateBaseTexture(BgGreenSoft);
            DrawCircle(tex, 64, 64, 42, ColCardWhite);
            DrawLeaf(tex, 64, 64, 34, 46, ColGreenDark);
            SaveTexturePNG(tex, "icon_badge_herbal.png");
        }

        #endregion

        #region 4. Menu Action Icons

        // 1. Ikon Cari Bahan AR datar C-1 (Kaca Pembesar Navy-Kuning + Daun Herbal)
        private static void CreateMenuCariBahanIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawCapsule(tex, 86, 36, 12, 36, -45f, ColNavy);
            DrawCircle(tex, 54, 70, 32, ColYellow);
            DrawCircle(tex, 54, 70, 24, ColCardWhite);
            DrawLeaf(tex, 54, 70, 20, 28, ColDarkTeal);
            SaveTexturePNG(tex, "icon_menu_cari_bahan.png");
        }

        // 2. Ikon Tangani Pasien AR datar C-1 (Ranjang Klinik Teal + Palang Merah)
        private static void CreateMenuTanganiPasienIcon()
        {
            Texture2D tex = CreateBaseTexture(BgCoralSoft);
            DrawCapsule(tex, 32, 30, 7, 22, 0f, ColNavy);
            DrawCapsule(tex, 96, 30, 7, 22, 0f, ColNavy);
            DrawRoundedRect(tex, 22, 40, 84, 24, 7, ColCardWhite);
            DrawRoundedRect(tex, 48, 40, 56, 20, 5, ColCoral);
            DrawCircle(tex, 64, 88, 18, ColCardWhite);
            DrawCross(tex, 64, 88, 22, 7, ColRedDark);
            SaveTexturePNG(tex, "icon_menu_tangani_pasien.png");
        }

        // 3. Ikon Ensiklopedia Bahan & P3K datar C-1 (Buku Terbuka Cream + Daun & Palang)
        private static void CreateMenuEnsiklopediaIcon()
        {
            Texture2D tex = CreateBaseTexture(BgYellowSoft);
            DrawRoundedRect(tex, 20, 32, 88, 60, 10, ColNavy);
            DrawRoundedRect(tex, 24, 36, 38, 52, 6, ColCardWhite);
            DrawRoundedRect(tex, 66, 36, 38, 52, 6, ColCardWhite);
            DrawLeaf(tex, 43, 62, 16, 22, ColGreenDark);
            DrawCross(tex, 85, 62, 16, 5, ColRedDark);
            SaveTexturePNG(tex, "icon_menu_ensiklopedia.png");
        }

        // 4. Ikon Laporan Capaian Guru datar C-1 (Papan Nilai Krem-Teal)
        private static void CreateMenuLaporanGuruIcon()
        {
            Texture2D tex = CreateBaseTexture(BgCreamSoft);
            DrawRoundedRect(tex, 28, 24, 72, 74, 10, ColNavy);
            DrawRoundedRect(tex, 34, 30, 60, 58, 6, ColCardWhite);
            DrawRoundedRect(tex, 46, 90, 36, 14, 5, ColYellow);
            DrawRoundedRect(tex, 42, 70, 36, 7, 3, ColDarkTeal);
            DrawRoundedRect(tex, 42, 54, 44, 7, 3, ColGreenHero);
            DrawRoundedRect(tex, 42, 38, 30, 7, 3, ColCoral);
            SaveTexturePNG(tex, "icon_menu_laporan_guru.png");
        }

        // 5. Ikon Info & Disclaimer Medis datar C-1
        private static void CreateMenuDisclaimerIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawCircle(tex, 64, 64, 36, ColDarkTeal);
            DrawCircle(tex, 64, 64, 28, ColCardWhite);
            DrawCross(tex, 64, 64, 20, 6, ColRedDark);
            SaveTexturePNG(tex, "icon_menu_disclaimer.png");
        }

        // 6. Emoji Senyum Ceria datar C-1
        private static void CreateEmojiSmileIcon()
        {
            Texture2D tex = CreateBaseTexture(BgYellowSoft);
            DrawCircle(tex, 64, 64, 44, ColYellow);
            DrawCapsule(tex, 48, 72, 8, 14, 20f, ColNavy);
            DrawCapsule(tex, 80, 72, 8, 14, -20f, ColNavy);
            DrawCircle(tex, 64, 48, 18, ColNavy);
            DrawCircle(tex, 64, 53, 16, ColYellow);
            DrawCircle(tex, 38, 52, 6, ColCoral);
            DrawCircle(tex, 90, 52, 6, ColCoral);
            SaveTexturePNG(tex, "icon_emoji_smile.png");
        }

        // 7. Emoji Menggigil Kedinginan datar C-1
        private static void CreateEmojiShiverIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawCircle(tex, 64, 64, 44, ColPrimaryTeal);
            DrawCircle(tex, 48, 72, 7, ColNavy);
            DrawCircle(tex, 80, 72, 7, ColNavy);
            DrawCircle(tex, 50, 74, 2, Color.white);
            DrawCircle(tex, 82, 74, 2, Color.white);
            DrawRoundedRect(tex, 44, 42, 40, 10, 4, ColNavy);
            SaveTexturePNG(tex, "icon_emoji_shiver.png");
        }

        // 8. Emoji Meringis Nyeri datar C-1
        private static void CreateEmojiPainIcon()
        {
            Texture2D tex = CreateBaseTexture(BgCoralSoft);
            DrawCircle(tex, 64, 64, 44, ColCoral);
            DrawCapsule(tex, 46, 72, 6, 16, 45f, ColNavy);
            DrawCapsule(tex, 46, 72, 6, 16, -45f, ColNavy);
            DrawCapsule(tex, 82, 72, 6, 16, 45f, ColNavy);
            DrawCapsule(tex, 82, 72, 6, 16, -45f, ColNavy);
            DrawRoundedRect(tex, 42, 42, 44, 10, 4, ColNavy);
            DrawRoundedRect(tex, 46, 45, 36, 4, 1, ColCardWhite);
            SaveTexturePNG(tex, "icon_emoji_pain.png");
        }

        // 9. Ikon Maskot Dokter Cilik (Kancil Medis) datar C-1
        private static void CreateMascotDoctorIcon()
        {
            Texture2D tex = CreateBaseTexture(BgTealSoft);
            DrawCapsule(tex, 42, 94, 12, 28, -25f, ColCoralDark);
            DrawCapsule(tex, 86, 94, 12, 28, 25f, ColCoralDark);
            DrawCircle(tex, 64, 58, 38, ColCoral);
            DrawCircle(tex, 64, 48, 22, ColCardWhite);
            DrawRoundedRect(tex, 32, 78, 64, 14, 5, ColCardWhite);
            DrawCross(tex, 64, 85, 8, 3, ColRedDark);
            DrawCircle(tex, 48, 62, 6, ColNavy);
            DrawCircle(tex, 80, 62, 6, ColNavy);
            DrawCircle(tex, 50, 64, 2, Color.white);
            DrawCircle(tex, 82, 64, 2, Color.white);
            DrawCircle(tex, 64, 52, 4, ColNavy);
            DrawCircle(tex, 64, 42, 7, ColRedDanger);
            SaveTexturePNG(tex, "icon_mascot_kancil.png");
        }

        #endregion

        #region Helper Drawing Primitives

        private static Texture2D CreateBaseTexture(Color flatBg)
        {
            Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x - 63.5f) - (64f - 22f));
                    float dy = Mathf.Max(0, Mathf.Abs(y - 63.5f) - (64f - 22f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 22f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        float aaAlpha = Mathf.Clamp01(1f - (dist - 21f));
                        tex.SetPixel(x, y, new Color(flatBg.r, flatBg.g, flatBg.b, flatBg.a * aaAlpha));
                    }
                }
            }
            return tex;
        }

        private static void DrawCircle(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            int r2 = radius * radius;
            for (int y = cy - radius; y <= cy + radius; y++)
            {
                if (y < 0 || y >= 128) continue;
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    if (x < 0 || x >= 128) continue;
                    int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d2 <= r2)
                    {
                        BlendPixel(tex, x, y, color);
                    }
                }
            }
        }

        private static void DrawRoundedRect(Texture2D tex, int x, int y, int width, int height, int radius, Color color)
        {
            for (int py = y; py < y + height; py++)
            {
                if (py < 0 || py >= 128) continue;
                for (int px = x; px < x + width; px++)
                {
                    if (px < 0 || px >= 128) continue;

                    float dx = Mathf.Max(0, Mathf.Abs(px - (x + width * 0.5f)) - (width * 0.5f - radius));
                    float dy = Mathf.Max(0, Mathf.Abs(py - (y + height * 0.5f)) - (height * 0.5f - radius));
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        BlendPixel(tex, px, py, color);
                    }
                }
            }
        }

        private static void DrawCapsule(Texture2D tex, int cx, int cy, int width, int height, float angleDeg, Color color)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            int hw = width / 2;
            int hh = height / 2;

            for (int y = cy - height; y <= cy + height; y++)
            {
                if (y < 0 || y >= 128) continue;
                for (int x = cx - height; x <= cx + height; x++)
                {
                    if (x < 0 || x >= 128) continue;

                    // Rotasi titik relatif terhadap center
                    float rx = (x - cx) * cos - (y - cy) * sin;
                    float ry = (x - cx) * sin + (y - cy) * cos;

                    float dy = Mathf.Max(0, Mathf.Abs(ry) - (hh - hw));
                    if (rx * rx + dy * dy <= hw * hw)
                    {
                        BlendPixel(tex, x, y, color);
                    }
                }
            }
        }

        private static void DrawLeaf(Texture2D tex, int cx, int cy, int width, int height, Color color)
        {
            for (int y = cy - height / 2; y <= cy + height / 2; y++)
            {
                if (y < 0 || y >= 128) continue;
                float ny = (float)(y - cy) / (height * 0.5f);
                if (Mathf.Abs(ny) > 1f) continue;

                // Bentuk daun: melengkung lebar di tengah, lancip di atas dan bawah
                float currentWidth = width * (1f - ny * ny) * (1f - ny * 0.25f);
                for (int x = cx - (int)currentWidth; x <= cx + (int)currentWidth; x++)
                {
                    if (x < 0 || x >= 128) continue;
                    BlendPixel(tex, x, y, color);
                }
            }
        }

        private static void DrawCross(Texture2D tex, int cx, int cy, int size, int thickness, Color color)
        {
            int hs = size / 2;
            int ht = thickness / 2;

            // Baris horizontal
            for (int y = cy - ht; y <= cy + ht; y++)
            {
                if (y < 0 || y >= 128) continue;
                for (int x = cx - hs; x <= cx + hs; x++)
                {
                    if (x < 0 || x >= 128) continue;
                    BlendPixel(tex, x, y, color);
                }
            }

            // Kolom vertikal
            for (int y = cy - hs; y <= cy + hs; y++)
            {
                if (y < 0 || y >= 128) continue;
                for (int x = cx - ht; x <= cx + ht; x++)
                {
                    if (x < 0 || x >= 128) continue;
                    BlendPixel(tex, x, y, color);
                }
            }
        }

        private static void DrawSteamWave(Texture2D tex, int cx, int cy, int height, Color color)
        {
            for (int y = 0; y < height; y++)
            {
                int py = cy + y;
                if (py < 0 || py >= 128) continue;
                int px = cx + (int)(Mathf.Sin(y * 0.4f) * 4f);
                BlendPixel(tex, px, py, color);
                BlendPixel(tex, px + 1, py, color);
            }
        }

        private static void DrawSnowflake(Texture2D tex, int cx, int cy, int size, Color color)
        {
            DrawCross(tex, cx, cy, size, 2, color);
            // Salib diagonal
            int hs = size / 2;
            for (int i = -hs; i <= hs; i++)
            {
                BlendPixel(tex, cx + i, cy + i, color);
                BlendPixel(tex, cx + i, cy - i, color);
            }
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            Color dst = tex.GetPixel(x, y);
            Color blended = Color.Lerp(dst, src, src.a);
            blended.a = Mathf.Max(dst.a, src.a);
            tex.SetPixel(x, y, blended);
        }

        private static void SaveTexturePNG(Texture2D tex, string filename)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            string path = $"{ICONS_DIR}/{filename}";
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);
        }

        #endregion

        #region 2. Import & Linking

        private static void ConfigureAllAsSprites()
        {
            string[] files = Directory.GetFiles(ICONS_DIR, "*.png");
            foreach (var file in files)
            {
                string assetPath = file.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }
            }
        }

        public static void LinkIconsToItemData()
        {
            var loadedItems = Resources.LoadAll<ItemData>("GameData/Items");
            if (loadedItems == null || loadedItems.Length == 0) return;

            foreach (var item in loadedItems)
            {
                if (item == null) continue;
                string iconName = $"icon_{item.Id}";
                string spritePath = $"{ICONS_DIR}/{iconName}.png";
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null)
                {
                    var iconField = typeof(ItemData).GetField("icon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (iconField != null)
                    {
                        iconField.SetValue(item, sprite);
                        EditorUtility.SetDirty(item);
                        Debug.Log($"[IconTextureGenerator] Ikon ditautkan: {item.ItemName} -> {iconName}.png");
                    }
                }
            }
            AssetDatabase.SaveAssets();
        }

        #endregion
    }
}
