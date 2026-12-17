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

        [Header("Transisi Layar C-2 (Legacy - Identik Sebelum Restyle C-2)")]
        public Color sceneSunLightColor = new Color(1.0f, 0.97f, 0.92f, 1f);
        public Color sceneVignetteColor = new Color(0.04f, 0.08f, 0.14f, 1f);
        public Color legacyOverlayDark80 = new Color(0f, 0f, 0f, 0.80f);
        public Color legacyOverlayDark85 = new Color(0f, 0f, 0f, 0.85f);
        public Color legacyOverlayDark88 = new Color(0f, 0f, 0f, 0.88f);
        public Color legacyTransparentDark35 = new Color(0f, 0f, 0f, 0.35f);
        public Color legacyTransparentDark20 = new Color(0f, 0f, 0f, 0.20f);
        public Color legacyScreenBgDark = new Color(0.06f, 0.09f, 0.16f, 0.98f);
        public Color legacyHeaderCardDark = new Color(0.12f, 0.18f, 0.30f, 0.95f);
        public Color legacyExploreTopDark = new Color(0.09f, 0.13f, 0.22f, 0.95f);
        public Color legacyExploreHintPillDark = new Color(0.08f, 0.12f, 0.18f, 0.88f);
        public Color legacyExploreRotPillDark = new Color(0.08f, 0.12f, 0.20f, 0.90f);
        public Color legacyRadarBadgeDark = new Color(0.08f, 0.12f, 0.20f, 0.88f);
        public Color legacyClinicHeaderDark = new Color(0.08f, 0.12f, 0.20f, 0.94f);
        public Color legacyClinicAvatarPlateDark = new Color(0.15f, 0.22f, 0.35f, 1f);
        public Color legacyClinicTrackDark = new Color(0.12f, 0.16f, 0.24f, 1f);
        public Color legacyPlacementBannerDark = new Color(0.08f, 0.13f, 0.22f, 0.94f);
        public Color legacyDrawerGuideDark = new Color(0.08f, 0.16f, 0.28f, 0.95f);
        public Color legacyDrawerRootDark = new Color(0.06f, 0.09f, 0.15f, 0.97f);
        public Color legacyBedControlDark = new Color(0.08f, 0.12f, 0.20f, 0.88f);
        public Color legacySpeechCardDark = new Color(0.08f, 0.12f, 0.22f, 0.96f);
        public Color legacyMascotAvatarDark = new Color(0.18f, 0.28f, 0.44f, 1f);
        public Color legacyTeacherPlayCardDark = new Color(0.12f, 0.18f, 0.28f, 0.95f);
        public Color legacyTeacherSdg4CardDark = new Color(0.10f, 0.28f, 0.20f, 0.95f);
        public Color legacyTeacherSdg3CardDark = new Color(0.18f, 0.16f, 0.32f, 0.95f);
        public Color legacyTeacherCasesCardDark = new Color(0.28f, 0.20f, 0.10f, 0.95f);
        public Color legacyTeacherInputPlateDark = new Color(0.12f, 0.16f, 0.24f, 0.95f);
        public Color legacyTeacherInputFieldDark = new Color(0.06f, 0.09f, 0.14f, 1f);
        public Color legacyTeacherMistakesDark = new Color(0.09f, 0.12f, 0.20f, 0.95f);
        public Color legacyModalLight98 = new Color(0.98f, 0.98f, 0.98f, 1f);
        public Color legacyModalLight96 = new Color(0.96f, 0.98f, 1.0f, 1f);
        public Color legacyModalWarningLight = new Color(0.98f, 0.95f, 0.95f, 1f);
        public Color legacyModalResetLight = new Color(0.96f, 0.96f, 0.98f, 1f);
        public Color legacyIntroAvatarBg = new Color(0.85f, 0.92f, 0.98f, 1f);
        public Color legacyIntroStoryBg = new Color(0.92f, 0.95f, 0.98f, 1f);
        public Color legacyIntroMissionBg = new Color(0.90f, 0.97f, 0.92f, 1f);
        public Color legacyDetailAvatarDark = new Color(0.12f, 0.20f, 0.35f, 1f);

        [Header("Transisi Layar C-2 - Teks & Tombol Legacy")]
        public Color legacyTitleGold = new Color(1.0f, 0.85f, 0.25f, 1f);
        public Color legacyTitleGoldBright = new Color(1.0f, 0.85f, 0.30f, 1f);
        public Color legacyStarGold = new Color(1.0f, 0.85f, 0.20f, 1f);
        public Color legacySubtitleCyan = new Color(0.65f, 0.90f, 1.0f, 1f);
        public Color legacyVitalCyan = new Color(0.35f, 0.85f, 1.0f, 1f);
        public Color legacyProgGreen = new Color(0.65f, 0.95f, 0.70f, 1f);
        public Color legacyExploreStatusGreen = new Color(0.35f, 0.95f, 0.55f, 1f);
        public Color legacyEncyInstGreen = new Color(0.40f, 0.95f, 0.65f, 1f);
        public Color legacyGuideYellow = new Color(1.0f, 0.90f, 0.40f, 1f);
        public Color legacyRadarArrowGreen = new Color(0.20f, 0.95f, 0.45f, 1f);
        public Color legacyRadarDistYellow = new Color(1f, 0.9f, 0.35f, 1f);
        public Color legacyProgFillGreen = new Color(0.15f, 0.85f, 0.45f, 1f);
        public Color legacyBtnMenuRed = new Color(0.82f, 0.25f, 0.25f, 1f);
        public Color legacyBtnClinicMenuRed = new Color(0.85f, 0.22f, 0.22f, 1f);
        public Color legacyBtnBlueCam = new Color(0.20f, 0.55f, 0.88f, 1f);
        public Color legacyBtnTealRot = new Color(0.14f, 0.48f, 0.44f, 1f);
        public Color legacyBtnAmberTarget = new Color(0.85f, 0.55f, 0.12f, 1f);
        public Color legacyBtnBlueRespawn = new Color(0.20f, 0.45f, 0.78f, 1f);
        public Color legacyBtnTealRelocate = new Color(0.12f, 0.48f, 0.52f, 1f);
        public Color legacyBtnBlueRotate = new Color(0.18f, 0.38f, 0.60f, 1f);
        public Color legacyBtnDrawerToggle = new Color(0.20f, 0.34f, 0.54f, 1f);
        public Color legacyTabAllBlue = new Color(0.24f, 0.40f, 0.65f, 1f);
        public Color legacyTabHerbalGreen = new Color(0.12f, 0.42f, 0.22f, 1f);
        public Color legacyTabP3KBlue = new Color(0.14f, 0.32f, 0.60f, 1f);
        public Color legacyBtnBedRot = new Color(0.18f, 0.34f, 0.54f, 1f);
        public Color legacyBtnBedReset = new Color(0.14f, 0.25f, 0.40f, 1f);
        public Color legacyBtnGreenConfirm = new Color(0.12f, 0.60f, 0.32f, 1f);
        public Color legacyBtnMascotGreen = new Color(0.15f, 0.60f, 0.35f, 1f);
        public Color legacyBtnCaseActiveGreen = new Color(0.18f, 0.62f, 0.42f, 1f);
        public Color legacyBtnCaseInactive = new Color(0.14f, 0.22f, 0.34f, 1f);
        public Color legacyBtnSecondarySlate = new Color(0.35f, 0.42f, 0.55f, 1f);
        public Color legacyBtnCancelSlate = new Color(0.35f, 0.45f, 0.55f, 1f);
        public Color legacyBtnWarnOrange = new Color(0.85f, 0.45f, 0.15f, 1f);
        public Color legacyBtnExportGreen = new Color(0.15f, 0.55f, 0.32f, 1f);
        public Color legacyBtnResetAmber = new Color(0.68f, 0.42f, 0.12f, 1f);
        public Color legacyBtnDangerStrong = new Color(0.80f, 0.20f, 0.20f, 1f);
        public Color legacyModalDarkNavy = new Color(0.10f, 0.20f, 0.35f, 1f);
        public Color legacyModalDarkSlate = new Color(0.15f, 0.20f, 0.30f, 1f);
        public Color legacyModalBodyCharcoal = new Color(0.20f, 0.20f, 0.20f, 1f);
        public Color legacyModalBodyMuted = new Color(0.18f, 0.22f, 0.28f, 1f);
        public Color legacyModalBlueHeading = new Color(0.12f, 0.35f, 0.70f, 1f);
        public Color legacyModalDarkGreen = new Color(0.08f, 0.40f, 0.20f, 1f);
        public Color legacyModalBadgeDoctor = new Color(0.12f, 0.55f, 0.35f, 1f);
        public Color legacyDetailNameNavy = new Color(0.10f, 0.18f, 0.32f, 1f);
        public Color legacyDetailCatGreen = new Color(0.18f, 0.58f, 0.32f, 1f);
        public Color legacyDetailUsageSlate = new Color(0.20f, 0.25f, 0.30f, 1f);
        public Color legacyDetailWarnRed = new Color(0.78f, 0.15f, 0.15f, 1f);
        public Color legacyDetailRealBlue = new Color(0.12f, 0.45f, 0.65f, 1f);
        public Color legacyTeacherLabelBlue = new Color(0.70f, 0.85f, 1.00f, 1f);
        public Color legacyTeacherSdg4Green = new Color(0.40f, 0.95f, 0.60f, 1f);
        public Color legacyTeacherSdg3Purple = new Color(0.80f, 0.70f, 1.00f, 1f);
        public Color legacyTeacherSdg3ValueGreen = new Color(0.00f, 0.95f, 0.50f, 1f);
        public Color legacyTeacherCaseLabelAmber = new Color(1.00f, 0.85f, 0.50f, 1f);
        public Color legacyTeacherCaseValYellow = new Color(1.00f, 0.90f, 0.30f, 1f);
        public Color legacyTeacherPlaceholder = new Color(0.60f, 0.70f, 0.80f, 0.60f);
        public Color legacyTeacherMistakesHdr = new Color(1.00f, 0.65f, 0.65f, 1f);
        public Color legacyWorldLabelSub = new Color(0.88f, 0.94f, 0.98f, 0.90f);
    }
}
