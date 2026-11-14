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

        // 1. Daun Sirih: Daun herbal hijau mengkilap dengan tetesan air antiseptik
        private static void CreateSirihLeafIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.12f, 0.38f, 0.18f, 0.95f), new Color(0.18f, 0.58f, 0.28f, 1f));
            DrawLeaf(tex, 64, 60, 42, 54, new Color(0.28f, 0.82f, 0.38f)); // Daun utama
            DrawLeaf(tex, 64, 60, 36, 46, new Color(0.35f, 0.92f, 0.45f)); // Highlight
            DrawCircle(tex, 64, 52, 9, new Color(0.4f, 0.85f, 1f, 0.9f));  // Tetesan embun
            DrawCircle(tex, 62, 54, 3, Color.white);                        // Kilauan tetesan
            SaveTexturePNG(tex, "icon_daun_sirih.png");
        }

        // 2. Lidah Buaya: Batang sukulen hijau segar dengan gel bening
        private static void CreateAloeVeraIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.10f, 0.40f, 0.22f, 0.95f), new Color(0.20f, 0.62f, 0.34f, 1f));
            DrawCapsule(tex, 44, 45, 14, 48, -25f, new Color(0.25f, 0.75f, 0.35f)); // Batang kiri
            DrawCapsule(tex, 84, 45, 14, 48, 25f, new Color(0.25f, 0.75f, 0.35f));  // Batang kanan
            DrawCapsule(tex, 64, 60, 16, 56, 0f, new Color(0.35f, 0.88f, 0.45f));   // Batang tengah
            DrawCircle(tex, 64, 34, 12, new Color(0.45f, 0.95f, 0.95f, 0.85f));    // Tetesan gel
            DrawCircle(tex, 61, 37, 4, Color.white);
            SaveTexturePNG(tex, "icon_lidah_buaya.png");
        }

        // 3. Air Jahe: Cangkir minuman hangat beruap dengan rimpang jahe
        private static void CreateGingerDrinkIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.48f, 0.30f, 0.10f, 0.95f), new Color(0.72f, 0.48f, 0.18f, 1f));
            DrawRoundedRect(tex, 32, 28, 64, 44, 10, new Color(0.95f, 0.92f, 0.85f)); // Cangkir
            DrawRoundedRect(tex, 38, 38, 52, 30, 6, new Color(0.85f, 0.55f, 0.20f));  // Teh jahe
            DrawCapsule(tex, 86, 48, 8, 24, 0f, new Color(0.95f, 0.92f, 0.85f));     // Gagang cangkir
            DrawSteamWave(tex, 52, 80, 18, Color.white * 0.9f);                        // Uap panas
            DrawSteamWave(tex, 68, 84, 18, Color.white * 0.9f);
            SaveTexturePNG(tex, "icon_jahe.png");
        }

        // 4. Cairan Antiseptik: Botol obat medis cokelat/biru dengan label palang merah
        private static void CreateAntisepticBottleIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.08f, 0.25f, 0.52f, 0.95f), new Color(0.15f, 0.42f, 0.78f, 1f));
            DrawRoundedRect(tex, 40, 24, 48, 56, 8, new Color(0.92f, 0.94f, 0.98f)); // Botol putih
            DrawRoundedRect(tex, 50, 80, 28, 16, 4, new Color(0.20f, 0.55f, 0.85f)); // Tutup botol
            DrawRoundedRect(tex, 44, 34, 40, 36, 4, new Color(0.82f, 0.20f, 0.20f)); // Label merah
            DrawCross(tex, 64, 52, 20, 6, Color.white);                                // Palang merah putih
            SaveTexturePNG(tex, "icon_cairan_antiseptik.png");
        }

        // 5. Perban Bersih: Gulungan perban kasa steril putih bersih
        private static void CreateBandageRollIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.12f, 0.28f, 0.50f, 0.95f), new Color(0.20f, 0.45f, 0.72f, 1f));
            DrawCircle(tex, 56, 60, 34, new Color(0.92f, 0.94f, 0.96f)); // Gulungan luar
            DrawCircle(tex, 56, 60, 20, new Color(0.78f, 0.82f, 0.88f)); // Lapisan dalam
            DrawCircle(tex, 56, 60, 9, new Color(0.25f, 0.35f, 0.50f));  // Lubang tengah
            DrawRoundedRect(tex, 56, 30, 46, 22, 5, new Color(0.96f, 0.97f, 0.99f)); // Ujung kain terurai
            DrawCross(tex, 78, 41, 10, 3, new Color(0.2f, 0.6f, 0.9f));
            SaveTexturePNG(tex, "icon_perban_bersih.png");
        }

        // 6. Plester Cepat: Plester luka steril berwarna krem dengan bantalan obat
        private static void CreatePlasterBandageIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.10f, 0.30f, 0.55f, 0.95f), new Color(0.18f, 0.48f, 0.78f, 1f));
            DrawCapsule(tex, 64, 64, 28, 76, 45f, new Color(0.92f, 0.78f, 0.62f)); // Plester miring
            DrawRoundedRect(tex, 52, 52, 24, 24, 4, new Color(0.98f, 0.96f, 0.90f)); // Bantalan kapas
            DrawCross(tex, 64, 64, 12, 4, new Color(0.85f, 0.25f, 0.25f));         // Palang merah kecil
            SaveTexturePNG(tex, "icon_plester_cepat.png");
        }

        // 7. Kompres Hangat: Kain handuk lembut terlipat dengan simbol uap hangat
        private static void CreateWarmCompressIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.55f, 0.32f, 0.12f, 0.95f), new Color(0.82f, 0.48f, 0.18f, 1f));
            DrawRoundedRect(tex, 30, 30, 68, 38, 8, new Color(0.96f, 0.88f, 0.72f)); // Handuk bawah
            DrawRoundedRect(tex, 34, 42, 60, 32, 6, new Color(1.0f, 0.94f, 0.82f));  // Lipatan atas
            DrawSteamWave(tex, 48, 84, 16, new Color(1.0f, 0.65f, 0.25f));          // Gelombang uap hangat
            DrawSteamWave(tex, 64, 88, 16, new Color(1.0f, 0.50f, 0.20f));
            DrawSteamWave(tex, 80, 84, 16, new Color(1.0f, 0.65f, 0.25f));
            SaveTexturePNG(tex, "icon_kompres_hangat.png");
        }

        // 8. Kompres Dingin / Es: Kantong es lembut dengan kristal salju es
        private static void CreateColdCompressIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.08f, 0.35f, 0.62f, 0.95f), new Color(0.18f, 0.55f, 0.88f, 1f));
            DrawCircle(tex, 64, 54, 38, new Color(0.40f, 0.75f, 0.95f)); // Kantong es bulat
            DrawCircle(tex, 64, 54, 32, new Color(0.60f, 0.88f, 1.0f));  // Highlight es
            DrawRoundedRect(tex, 54, 86, 20, 14, 4, new Color(0.15f, 0.35f, 0.65f)); // Penutup atas
            DrawSnowflake(tex, 64, 54, 22, Color.white);                   // Simbol es kristal
            SaveTexturePNG(tex, "icon_kompres_dingin.png");
        }

        // 9. Air Mengalir: Keran & pancuran air bersih jernih untuk membilas luka
        private static void CreateRunningWaterIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.06f, 0.36f, 0.68f, 0.95f), new Color(0.16f, 0.62f, 0.92f, 1f));
            DrawRoundedRect(tex, 26, 80, 48, 16, 5, new Color(0.85f, 0.90f, 0.96f)); // Pipa keran horizontal
            DrawRoundedRect(tex, 60, 68, 16, 26, 5, new Color(0.85f, 0.90f, 0.96f)); // Mulut keran
            DrawRoundedRect(tex, 38, 96, 22, 10, 3, new Color(0.25f, 0.75f, 0.98f)); // Putaran keran
            // Aliran air bersih mengalir dan tetesan jernih
            DrawCapsule(tex, 68, 46, 12, 34, 0f, new Color(0.55f, 0.92f, 1.0f, 0.95f));
            DrawCircle(tex, 52, 32, 9, new Color(0.65f, 0.95f, 1.0f, 0.95f));
            DrawCircle(tex, 84, 34, 8, new Color(0.65f, 0.95f, 1.0f, 0.95f));
            DrawCircle(tex, 68, 22, 11, Color.white);
            SaveTexturePNG(tex, "icon_air_mengalir.png");
        }

        // 10. Perban Elastis: Gulungan perban cokelat krem elastis dengan klip logam penyangga sendi
        private static void CreateElasticBandageIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.38f, 0.26f, 0.14f, 0.95f), new Color(0.62f, 0.44f, 0.24f, 1f));
            DrawCircle(tex, 56, 60, 34, new Color(0.88f, 0.74f, 0.56f)); // Gulungan perban elastis krem-cokelat
            DrawCircle(tex, 56, 60, 20, new Color(0.76f, 0.60f, 0.42f)); // Lapisan dalam
            DrawCircle(tex, 56, 60, 9, new Color(0.32f, 0.22f, 0.12f));  // Inti tengah
            DrawRoundedRect(tex, 56, 30, 46, 22, 5, new Color(0.92f, 0.80f, 0.62f)); // Ujung kain elastis
            DrawRoundedRect(tex, 74, 34, 14, 14, 3, new Color(0.85f, 0.88f, 0.92f)); // Klip pengait elastis
            SaveTexturePNG(tex, "icon_perban_elastis.png");
        }

        // Avatar Siti: Pasien anak perempuan dengan dahi terkompres hangat
        private static void CreateSitiAvatar()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.85f, 0.35f, 0.45f, 1f), new Color(1.0f, 0.65f, 0.75f, 1f));
            DrawCircle(tex, 64, 60, 42, new Color(0.96f, 0.80f, 0.70f)); // Wajah
            DrawCircle(tex, 64, 76, 44, new Color(0.20f, 0.12f, 0.08f)); // Rambut hitam
            DrawCircle(tex, 64, 60, 38, new Color(0.96f, 0.80f, 0.70f)); // Potong poni
            DrawCircle(tex, 48, 54, 5, new Color(0.15f, 0.10f, 0.05f));  // Mata kiri
            DrawCircle(tex, 80, 54, 5, new Color(0.15f, 0.10f, 0.05f));  // Mata kanan
            DrawCircle(tex, 42, 45, 6, new Color(1.0f, 0.55f, 0.55f, 0.5f)); // Pipi merah demam
            DrawCircle(tex, 86, 45, 6, new Color(1.0f, 0.55f, 0.55f, 0.5f));
            DrawRoundedRect(tex, 46, 72, 36, 12, 3, new Color(0.98f, 0.82f, 0.62f)); // Kain kompres hangat (krem/oranye lembut)
            SaveTexturePNG(tex, "icon_avatar_siti.png");
        }

        // Avatar Doni: Pasien anak laki-laki dengan luka lecet di pipi
        private static void CreateDoniAvatar()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.20f, 0.55f, 0.85f, 1f), new Color(0.45f, 0.75f, 1.0f, 1f));
            DrawCircle(tex, 64, 60, 42, new Color(0.94f, 0.78f, 0.66f)); // Wajah
            DrawCapsule(tex, 64, 85, 46, 32, 0f, new Color(0.18f, 0.12f, 0.08f)); // Rambut pendek
            DrawCircle(tex, 48, 56, 5, new Color(0.15f, 0.10f, 0.05f));  // Mata kiri
            DrawCircle(tex, 80, 56, 5, new Color(0.15f, 0.10f, 0.05f));  // Mata kanan
            DrawCapsule(tex, 78, 42, 14, 6, -30f, new Color(0.85f, 0.25f, 0.25f)); // Luka gores kecil
            SaveTexturePNG(tex, "icon_avatar_doni.png");
        }

        // Avatar Budi: Pasien anak laki-laki cedera sepak bola
        private static void CreateBudiAvatar()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.85f, 0.55f, 0.15f, 1f), new Color(1.0f, 0.75f, 0.35f, 1f));
            DrawCircle(tex, 64, 60, 42, new Color(0.92f, 0.75f, 0.62f)); // Wajah
            DrawCapsule(tex, 64, 88, 44, 28, 0f, new Color(0.12f, 0.08f, 0.05f)); // Rambut spiky
            DrawCircle(tex, 48, 56, 5, new Color(0.15f, 0.10f, 0.05f));
            DrawCircle(tex, 80, 56, 5, new Color(0.15f, 0.10f, 0.05f));
            DrawRoundedRect(tex, 44, 90, 40, 8, 2, new Color(0.95f, 0.2f, 0.2f)); // Headband merah
            SaveTexturePNG(tex, "icon_avatar_budi.png");
        }

        // Lencana Medis Palang Merah
        private static void CreateRedCrossBadge()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.85f, 0.20f, 0.20f, 1f), new Color(1.0f, 0.35f, 0.35f, 1f));
            DrawCircle(tex, 64, 64, 46, Color.white);
            DrawCross(tex, 64, 64, 42, 14, new Color(0.85f, 0.18f, 0.18f));
            SaveTexturePNG(tex, "icon_badge_redcross.png");
        }

        // Lencana Herbal Daun Hijau
        private static void CreateHerbalBadge()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.15f, 0.65f, 0.25f, 1f), new Color(0.25f, 0.85f, 0.40f, 1f));
            DrawCircle(tex, 64, 64, 46, Color.white);
            DrawLeaf(tex, 64, 64, 38, 48, new Color(0.18f, 0.72f, 0.32f));
            SaveTexturePNG(tex, "icon_badge_herbal.png");
        }

        #endregion

        #region 4. Menu Action Icons

        // 1. Ikon Cari Bahan AR (Kaca Pembesar Emas + Daun Herbal + Kilauan AR)
        private static void CreateMenuCariBahanIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.08f, 0.38f, 0.20f, 0.98f), new Color(0.18f, 0.70f, 0.36f, 1f));
            DrawCircle(tex, 56, 70, 32, new Color(0.96f, 0.82f, 0.25f));
            DrawCircle(tex, 56, 70, 26, new Color(0.20f, 0.70f, 0.90f, 0.85f));
            DrawCapsule(tex, 86, 36, 12, 38, -45f, new Color(0.85f, 0.55f, 0.20f));
            DrawCapsule(tex, 74, 48, 14, 16, -45f, new Color(0.96f, 0.82f, 0.25f));
            DrawLeaf(tex, 56, 70, 22, 30, new Color(0.28f, 0.92f, 0.42f));
            DrawCircle(tex, 46, 80, 5, Color.white);
            SaveTexturePNG(tex, "icon_menu_cari_bahan.png");
        }

        // 2. Ikon Tangani Pasien AR (Ranjang Rumah Sakit + Palang Merah + Detak Jantung)
        private static void CreateMenuTanganiPasienIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.10f, 0.32f, 0.68f, 0.98f), new Color(0.22f, 0.54f, 0.92f, 1f));
            DrawRoundedRect(tex, 24, 40, 80, 24, 6, new Color(0.95f, 0.98f, 1.0f));
            DrawRoundedRect(tex, 28, 52, 28, 16, 4, new Color(1.0f, 0.98f, 0.88f));
            DrawRoundedRect(tex, 48, 40, 54, 20, 4, new Color(0.14f, 0.65f, 0.55f));
            DrawCapsule(tex, 32, 28, 6, 20, 0f, new Color(0.70f, 0.75f, 0.82f));
            DrawCapsule(tex, 96, 28, 6, 20, 0f, new Color(0.70f, 0.75f, 0.82f));
            DrawCircle(tex, 64, 88, 18, Color.white);
            DrawCross(tex, 64, 88, 22, 7, new Color(0.90f, 0.18f, 0.18f));
            SaveTexturePNG(tex, "icon_menu_tangani_pasien.png");
        }

        // 3. Ikon Ensiklopedia Bahan & P3K (Buku Terbuka Emas + Daun & Salib Medis)
        private static void CreateMenuEnsiklopediaIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.60f, 0.36f, 0.08f, 0.98f), new Color(0.92f, 0.60f, 0.18f, 1f));
            DrawRoundedRect(tex, 22, 36, 40, 52, 6, new Color(0.98f, 0.95f, 0.88f));
            DrawRoundedRect(tex, 66, 36, 40, 52, 6, new Color(0.96f, 0.93f, 0.85f));
            DrawCapsule(tex, 64, 62, 6, 54, 0f, new Color(0.50f, 0.28f, 0.10f));
            DrawLeaf(tex, 42, 62, 16, 22, new Color(0.25f, 0.75f, 0.35f));
            DrawCross(tex, 86, 62, 16, 5, new Color(0.85f, 0.22f, 0.22f));
            DrawCircle(tex, 64, 100, 10, new Color(1.0f, 0.88f, 0.25f));
            SaveTexturePNG(tex, "icon_menu_ensiklopedia.png");
        }

        // 4. Ikon Laporan Capaian Guru (Clipboard Penilaian + Bintang Prestasi)
        private static void CreateMenuLaporanGuruIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.38f, 0.16f, 0.62f, 0.98f), new Color(0.65f, 0.32f, 0.92f, 1f));
            DrawRoundedRect(tex, 28, 26, 72, 70, 8, new Color(0.92f, 0.86f, 0.76f));
            DrawRoundedRect(tex, 34, 30, 60, 56, 4, Color.white);
            DrawRoundedRect(tex, 46, 90, 36, 14, 4, new Color(0.70f, 0.75f, 0.80f));
            DrawRoundedRect(tex, 40, 70, 34, 6, 2, new Color(0.25f, 0.75f, 0.35f));
            DrawRoundedRect(tex, 40, 54, 38, 6, 2, new Color(0.20f, 0.60f, 0.88f));
            DrawRoundedRect(tex, 40, 38, 28, 6, 2, new Color(0.95f, 0.65f, 0.15f));
            DrawCircle(tex, 82, 52, 9, new Color(1.0f, 0.85f, 0.20f));
            SaveTexturePNG(tex, "icon_menu_laporan_guru.png");
        }

        // 5. Ikon Info & Disclaimer Medis
        private static void CreateMenuDisclaimerIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.20f, 0.26f, 0.36f, 0.98f), new Color(0.42f, 0.52f, 0.68f, 1f));
            DrawCircle(tex, 64, 64, 34, new Color(0.95f, 0.85f, 0.30f));
            DrawCircle(tex, 64, 64, 28, new Color(0.12f, 0.45f, 0.80f));
            DrawCross(tex, 64, 64, 18, 6, Color.white);
            SaveTexturePNG(tex, "icon_menu_disclaimer.png");
        }

        // 6. Emoji Senyum Ceria (Langkah Tepat / Pasien Sembuh)
        private static void CreateEmojiSmileIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.95f, 0.70f, 0.15f, 0.95f), new Color(1.0f, 0.88f, 0.30f, 1f));
            DrawCircle(tex, 64, 64, 46, new Color(1.0f, 0.85f, 0.25f)); // Wajah kuning
            DrawCircle(tex, 64, 64, 42, new Color(1.0f, 0.92f, 0.35f)); // Highlight
            // Mata tersenyum lengkung
            DrawCapsule(tex, 48, 72, 8, 14, 20f, new Color(0.25f, 0.15f, 0.08f));
            DrawCapsule(tex, 80, 72, 8, 14, -20f, new Color(0.25f, 0.15f, 0.08f));
            // Senyum lebar ceria
            DrawCircle(tex, 64, 48, 18, new Color(0.25f, 0.15f, 0.08f));
            DrawCircle(tex, 64, 52, 16, new Color(1.0f, 0.92f, 0.35f)); // Tutup atas agar jadi busur senyum
            // Pipi merona
            DrawCircle(tex, 36, 52, 7, new Color(1.0f, 0.45f, 0.45f, 0.65f));
            DrawCircle(tex, 92, 52, 7, new Color(1.0f, 0.45f, 0.45f, 0.65f));
            SaveTexturePNG(tex, "icon_emoji_smile.png");
        }

        // 7. Emoji Menggigil Kedinginan (Demam Diberi Es)
        private static void CreateEmojiShiverIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.18f, 0.55f, 0.85f, 0.95f), new Color(0.35f, 0.75f, 0.98f, 1f));
            DrawCircle(tex, 64, 64, 46, new Color(0.55f, 0.82f, 1.0f)); // Wajah biru dingin
            DrawCircle(tex, 64, 64, 42, new Color(0.70f, 0.90f, 1.0f)); // Highlight
            // Mata bundar kedinginan
            DrawCircle(tex, 48, 72, 7, new Color(0.10f, 0.20f, 0.35f));
            DrawCircle(tex, 80, 72, 7, new Color(0.10f, 0.20f, 0.35f));
            DrawCircle(tex, 50, 74, 2, Color.white);
            DrawCircle(tex, 82, 74, 2, Color.white);
            // Mulut menggigil bergelombang
            DrawRoundedRect(tex, 44, 44, 40, 8, 3, new Color(0.10f, 0.20f, 0.35f));
            // Tetesan keringat dingin
            DrawCircle(tex, 94, 76, 5, new Color(0.85f, 0.95f, 1.0f));
            SaveTexturePNG(tex, "icon_emoji_shiver.png");
        }

        // 8. Emoji Meringis Nyeri (Keseleo / Luka Iritasi)
        private static void CreateEmojiPainIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.85f, 0.35f, 0.15f, 0.95f), new Color(0.98f, 0.55f, 0.25f, 1f));
            DrawCircle(tex, 64, 64, 46, new Color(0.98f, 0.60f, 0.35f)); // Wajah peach/oranye
            DrawCircle(tex, 64, 64, 42, new Color(1.0f, 0.70f, 0.45f));
            // Mata meringis tertutup miring (> <)
            DrawCapsule(tex, 46, 72, 6, 16, 45f, new Color(0.35f, 0.10f, 0.08f));
            DrawCapsule(tex, 46, 72, 6, 16, -45f, new Color(0.35f, 0.10f, 0.08f));
            DrawCapsule(tex, 82, 72, 6, 16, 45f, new Color(0.35f, 0.10f, 0.08f));
            DrawCapsule(tex, 82, 72, 6, 16, -45f, new Color(0.35f, 0.10f, 0.08f));
            // Mulut meringis tegang
            DrawRoundedRect(tex, 42, 42, 44, 10, 4, new Color(0.35f, 0.10f, 0.08f));
            DrawRoundedRect(tex, 46, 45, 36, 4, 1, Color.white); // Gigi meringis
            SaveTexturePNG(tex, "icon_emoji_pain.png");
        }

        // 9. Ikon Maskot Dokter Cilik (Kancil Cerdik Medis)
        private static void CreateMascotDoctorIcon()
        {
            Texture2D tex = CreateBaseTexture(new Color(0.12f, 0.42f, 0.48f, 0.95f), new Color(0.20f, 0.65f, 0.70f, 1f));
            // Telinga kancil ramah
            DrawCapsule(tex, 42, 94, 12, 28, -25f, new Color(0.78f, 0.52f, 0.32f));
            DrawCapsule(tex, 86, 94, 12, 28, 25f, new Color(0.78f, 0.52f, 0.32f));
            // Kepala maskot kancil
            DrawCircle(tex, 64, 58, 38, new Color(0.85f, 0.58f, 0.36f)); // Bulu coklat muda
            DrawCircle(tex, 64, 50, 22, new Color(0.96f, 0.88f, 0.78f)); // Moncong putih
            // Topi / Ikat Kepala Dokter Putih
            DrawRoundedRect(tex, 32, 78, 64, 14, 4, Color.white);
            DrawCross(tex, 64, 85, 8, 3, new Color(0.88f, 0.20f, 0.20f)); // Palang merah kecil
            // Mata ceria berbinar
            DrawCircle(tex, 48, 62, 6, new Color(0.15f, 0.10f, 0.08f));
            DrawCircle(tex, 80, 62, 6, new Color(0.15f, 0.10f, 0.08f));
            DrawCircle(tex, 50, 64, 2, Color.white);
            DrawCircle(tex, 82, 64, 2, Color.white);
            // Hidung & senyum manis
            DrawCircle(tex, 64, 52, 4, new Color(0.35f, 0.18f, 0.12f));
            DrawCircle(tex, 64, 43, 8, new Color(0.85f, 0.35f, 0.35f));
            SaveTexturePNG(tex, "icon_mascot_kancil.png");
        }

        #endregion

        #region Helper Drawing Primitives

        private static Texture2D CreateBaseTexture(Color bg1, Color bg2)
        {
            Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            {
                float t = (float)y / 128f;
                Color col = Color.Lerp(bg1, bg2, t);
                for (int x = 0; x < 128; x++)
                {
                    // Efek sudut melengkung pada latar belakang ikon (Rounded Rect)
                    float dx = Mathf.Max(0, Mathf.Abs(x - 63.5f) - (64 - 18));
                    float dy = Mathf.Max(0, Mathf.Abs(y - 63.5f) - (64 - 18));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 18f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        // Border halus di tepi
                        float borderAlpha = Mathf.Clamp01(1f - (dist - 17f));
                        tex.SetPixel(x, y, new Color(col.r, col.g, col.b, col.a * borderAlpha));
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
