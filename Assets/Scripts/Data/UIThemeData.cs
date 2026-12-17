using TMPro;
using UnityEngine;

namespace ARKlinikNusantara.Data
{
    /// <summary>
    /// ScriptableObject penyimpan palet warna, tipografi Nunito, dan referensi sprite 9-slice
    /// untuk sistem desain UI ramah anak SD (Klinik Nusantara).
    /// </summary>
    [CreateAssetMenu(fileName = "KlinikNusantaraTheme", menuName = "AR Kesehatan/UI Theme Data", order = 10)]
    public class UIThemeData : ScriptableObject
    {
        public const string DefaultResourcePath = "GameData/Theme/KlinikNusantaraTheme";

        private static UIThemeData cachedDefault;

        public static UIThemeData LoadDefault()
        {
            if (cachedDefault != null) return cachedDefault;
            cachedDefault = Resources.Load<UIThemeData>(DefaultResourcePath);
            return cachedDefault;
        }

        public static void ClearCache()
        {
            cachedDefault = null;
        }

        [Header("Palet Utama C-1 (Wajib Sesuai Spesifikasi)")]
        [Tooltip("Utama #2BB8A5")]
        public Color primaryTeal = new Color(0.169f, 0.722f, 0.647f, 1f);
        [Tooltip("Latar Krem #FFF6E5")]
        public Color backgroundCream = new Color(1.000f, 0.965f, 0.898f, 1f);
        [Tooltip("Aksen Coral #FF7A59")]
        public Color accentCoral = new Color(1.000f, 0.478f, 0.349f, 1f);
        [Tooltip("Highlight Kuning #FFC93C")]
        public Color highlightYellow = new Color(1.000f, 0.788f, 0.235f, 1f);
        [Tooltip("Teks Utama Navy #2D3A5A")]
        public Color primaryText = new Color(0.176f, 0.227f, 0.353f, 1f);
        [Tooltip("Benar Hijau #4CAF7A")]
        public Color successGreen = new Color(0.298f, 0.686f, 0.478f, 1f);
        [Tooltip("Salah / Peringatan Merah #E85D5D")]
        public Color dangerRed = new Color(0.910f, 0.365f, 0.365f, 1f);

        [Header("Permukaan & Teks Turunan C-1 (Kontras >= 4.5:1)")]
        [Tooltip("Kartu Putih Hangat #FFFDF7")]
        public Color surfaceCardCream = new Color(1.000f, 0.992f, 0.969f, 1f);
        [Tooltip("Teks Sekunder Navy Pudar #4B5B7D")]
        public Color secondaryText = new Color(0.294f, 0.357f, 0.490f, 1f);
        [Tooltip("Teks Putih #FFFFFF")]
        public Color pureWhite = Color.white;
        [Tooltip("Latar Kotak Info Teal Lembut #E6F7F4")]
        public Color softTealPlate = new Color(0.902f, 0.969f, 0.957f, 1f);
        [Tooltip("Latar Kotak Highlight Kuning Lembut #FFF8E1")]
        public Color softYellowPlate = new Color(1.000f, 0.973f, 0.882f, 1f);
        [Tooltip("Latar Kotak Sukses Hijau Lembut #EDF8F1")]
        public Color softGreenPlate = new Color(0.929f, 0.973f, 0.945f, 1f);
        [Tooltip("Latar Kotak Coral Lembut #FFF0EB")]
        public Color softCoralPlate = new Color(1.000f, 0.941f, 0.922f, 1f);
        [Tooltip("Latar Kotak Peringatan Medis #FDECEC")]
        public Color softWarningPlate = new Color(0.992f, 0.925f, 0.925f, 1f);
        [Tooltip("Judul Peringatan Medis Merah Tua #991B1B (kontras 7.28:1)")]
        public Color warningTitleRed = new Color(0.600f, 0.106f, 0.106f, 1f);
        [Tooltip("Teks Label Teal Tua #14665B (kontras >= 6.16:1 pada soft/cream)")]
        public Color deepTealLabel = new Color(0.078f, 0.400f, 0.357f, 1f);
        [Tooltip("Teks Hijau Sukses Kontras Tinggi #1E6B43 (kontras >= 5.96:1 pada soft/cream)")]
        public Color successTextGreen = new Color(0.118f, 0.420f, 0.263f, 1f);
        [Tooltip("Teks Amber Hangat Gelap #8A5600 (kontras >= 5.79:1 pada yellow/cream)")]
        public Color amberTextDark = new Color(0.541f, 0.337f, 0.000f, 1f);
        [Tooltip("Kartu Ensiklopedia Terkunci Krem Hangat #EFE8DA")]
        public Color lockedCardBg = new Color(0.937f, 0.910f, 0.855f, 1f);
        [Tooltip("Siluet Ikon Terkunci #8A94A6")]
        public Color lockedSilhouetteTint = new Color(0.541f, 0.580f, 0.651f, 1f);
        [Tooltip("Garis Pembatas Lembut #D5E0EB")]
        public Color softBorder = new Color(0.835f, 0.878f, 0.922f, 1f);
        [Tooltip("Scrim Overlay Modal")]
        public Color modalOverlayScrim = new Color(0.176f, 0.227f, 0.353f, 0.72f);

        [Header("Varian Tombol Kontras Tinggi C-1 (Teks Putih >= 4.5:1)")]
        [Tooltip("Tombol Primer Teal Tua #1A7F72 (putih 4.86:1)")]
        public Color primaryButtonBg = new Color(0.102f, 0.498f, 0.447f, 1f);
        [Tooltip("Tombol Sukses Hijau Tua #22784A (putih 5.45:1)")]
        public Color successButtonBg = new Color(0.133f, 0.471f, 0.290f, 1f);
        [Tooltip("Tombol Sekunder Coral Tua #B8472A (putih 5.29:1)")]
        public Color secondaryCoralButtonBg = new Color(0.722f, 0.278f, 0.165f, 1f);
        [Tooltip("Tombol Bahaya Merah Tua #C63636 (putih 5.27:1)")]
        public Color dangerButtonBg = new Color(0.776f, 0.212f, 0.212f, 1f);
        [Tooltip("Tombol Netral Navy #2D3A5A (putih 11.26:1)")]
        public Color neutralNavyButtonBg = new Color(0.176f, 0.227f, 0.353f, 1f);

        [Header("Badge Kategori & Kasus Pill")]
        public Color badgeHerbalBg = new Color(0.133f, 0.471f, 0.290f, 1f);
        public Color badgeHerbalText = Color.white;
        public Color badgeP3KBg = new Color(0.102f, 0.498f, 0.447f, 1f);
        public Color badgeP3KText = Color.white;
        public Color badgeAksiBg = new Color(1.000f, 0.788f, 0.235f, 1f);
        public Color badgeAksiText = new Color(0.176f, 0.227f, 0.353f, 1f);
        public Color badgeClinicCaseBg = new Color(1.000f, 0.788f, 0.235f, 1f);
        public Color badgeClinicCaseText = new Color(0.176f, 0.227f, 0.353f, 1f);

        [Header("Tipografi & Sprite 9-Slice C-1")]
        public TMP_FontAsset mainFont;
        public TMP_FontAsset boldFont;
        public TMP_FontAsset fallbackFont;
        public Sprite cardCreamSprite;
        public Sprite dialogPanelSprite;
        public Sprite buttonTactileSprite;
        public Sprite pillFlatSprite;
        public Sprite progressTrackSprite;
        public Sprite progressFillSprite;
        public Sprite warningIconSprite;

        [Header("Pencahayaan & Post-Processing Scene")]
        public Color sceneSunLightColor = new Color(1.0f, 0.97f, 0.92f, 1f);
        public Color sceneVignetteColor = new Color(0.04f, 0.08f, 0.14f, 1f);
    }
}
