using UnityEngine;

namespace Edukes.Visuals
{
    // ═════════════════════════════════════════════════════════════════════════════
    // ART BIBLE — KLINIK UKS NUSANTARA (AR EDUKASI PERTOLONGAN PERTAMA SD)
    // 1. Style & References: Warm, friendly, tactile miniature medical clinic inspired by
    //    Toca Life: Hospital & Two Point Hospital — clean rounded forms, soft gradients, zero clinical sterility.
    // 2. Color & Light: Warm Morning Sunlight key (#FFF8EE), Mint-Sky ambient fill (#D8EFEA),
    //    Rose-Wood ground bounce (#615149); Emerald Medical primary, Warm Amber accent, Coral Alert.
    // 3. Surface & Proportion: Chunky readable props (min 15% larger silhouette for tools/hotspots),
    //    smooth matte plastic & soft fabric roughness (0.35–0.65), zero pure black/white extremes.
    // ═════════════════════════════════════════════════════════════════════════════
    public static class Palette
    {
        // Lighting & Atmosphere (Trilight Gradient Ambient)
        public static readonly Color SunWarmKey       = new Color(1.00f, 0.97f, 0.92f, 1f);
        public static readonly Color AmbientSky       = new Color(0.84f, 0.93f, 0.96f, 1f);
        public static readonly Color AmbientEquator   = new Color(0.95f, 0.92f, 0.86f, 1f);
        public static readonly Color AmbientGround    = new Color(0.42f, 0.36f, 0.34f, 1f);

        // Primary Brand & UI Accents
        public static readonly Color EmeraldPrimary   = new Color(0.12f, 0.68f, 0.48f, 1f);
        public static readonly Color SkyAction        = new Color(0.18f, 0.56f, 0.90f, 1f);
        public static readonly Color AmberHighlight   = new Color(0.98f, 0.65f, 0.16f, 1f);
        public static readonly Color CoralAlert       = new Color(0.92f, 0.32f, 0.30f, 1f);
        public static readonly Color CreamCard        = new Color(0.99f, 0.98f, 0.95f, 1f);
        public static readonly Color NavySlateText    = new Color(0.13f, 0.18f, 0.26f, 1f);

        // Patient Character Attire (Distinct per Case)
        public static readonly Color GownDoniSky      = new Color(0.32f, 0.68f, 0.95f, 1f); // Luka Lecet
        public static readonly Color GownSitiMint     = new Color(0.26f, 0.78f, 0.62f, 1f); // Demam Tinggi
        public static readonly Color GownBudiAmber    = new Color(0.95f, 0.58f, 0.24f, 1f); // Keseleo Pergelangan
    }
}
