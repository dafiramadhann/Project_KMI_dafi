using System.Collections.Generic;
using System.IO;
using System.Text;
using ARKlinikNusantara.Data;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace ARKlinikNusantara.EditorScripts
{
    /// <summary>
    /// Menghasilkan aset Design System Tahap C-1:
    /// 1. Baking static TMP Font Assets Nunito-Regular & Nunito-Bold lengkap karakter bahasa Indonesia.
    /// 2. Membuat/mengisi ScriptableObject UIThemeData (KlinikNusantaraTheme.asset).
    /// 3. Membuat 10 prefab komponen UI reusable di Assets/Prefabs/UI/.
    /// </summary>
    public static class UIThemeGenerator
    {
        private const string TmpFontFolder = "Assets/TextMesh Pro/Resources/Fonts & Materials";
        private const string RegularTtfPath = "Assets/Fonts/Nunito-Regular.ttf";
        private const string BoldTtfPath = "Assets/Fonts/Nunito-Bold.ttf";
        private const string RegularSdfPath = TmpFontFolder + "/Nunito-Regular SDF.asset";
        private const string BoldSdfPath = TmpFontFolder + "/Nunito-Bold SDF.asset";
        private const string FallbackSdfPath = TmpFontFolder + "/LiberationSans SDF.asset";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        private const string ThemeFolder = "Assets/Resources/GameData/Theme";
        private const string ThemeAssetPath = ThemeFolder + "/KlinikNusantaraTheme.asset";
        private const string PrefabFolder = "Assets/Prefabs/UI";

        [MenuItem("Klinik Nusantara/Generate C-1 Design System (Fonts, Theme & Prefabs)")]
        public static void GenerateAll()
        {
            UISpriteGenerator.GenerateC1ThemeSprites();

            TMP_FontAsset regularFont;
            TMP_FontAsset boldFont;
            TMP_FontAsset fallbackFont;
            BakeNunitoFonts(out regularFont, out boldFont, out fallbackFont);

            UIThemeData theme = CreateOrUpdateThemeAsset(regularFont, boldFont, fallbackFont);
            CreateReusablePrefabs(theme);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UIThemeData.ClearCache();

            Debug.Log("[UIThemeGenerator] Design system C-1 selesai dibuat (Nunito SDF + UIThemeData + 10 UI Prefabs).");
        }

        public static void BakeNunitoFonts(out TMP_FontAsset regularFont, out TMP_FontAsset boldFont, out TMP_FontAsset fallbackFont)
        {
            EnsureFolder(TmpFontFolder);

            fallbackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackSdfPath);
            string glyphSet = BuildIndonesianGlyphSet();

            regularFont = BakeSingleFont(RegularTtfPath, RegularSdfPath, "Nunito-Regular SDF", glyphSet, fallbackFont);
            boldFont = BakeSingleFont(BoldTtfPath, BoldSdfPath, "Nunito-Bold SDF", glyphSet, fallbackFont);

            if (regularFont != null && boldFont != null && regularFont.fontWeightTable != null && regularFont.fontWeightTable.Length > 7)
            {
                regularFont.fontWeightTable[4].regularTypeface = regularFont;
                regularFont.fontWeightTable[7].regularTypeface = boldFont;
                EditorUtility.SetDirty(regularFont);
            }

            UpdateTmpSettings(regularFont, fallbackFont);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static TMP_FontAsset BakeSingleFont(string ttfPath, string assetPath, string assetName, string glyphSet, TMP_FontAsset fallback)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[UIThemeGenerator] Font sumber tidak ditemukan di: {ttfPath}");
                return null;
            }

            if (File.Exists(assetPath))
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            // Mulai dengan Dynamic untuk mengisi atlas karakter, lalu kunci menjadi Static agar ringan & bebas kotak.
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                80,
                8,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                false);

            if (fontAsset == null)
            {
                Debug.LogError($"[UIThemeGenerator] Gagal membuat TMP_FontAsset untuk {ttfPath}");
                return null;
            }

            fontAsset.name = assetName;

            string missing;
            bool ok = fontAsset.TryAddCharacters(glyphSet, out missing, true);
            if (!ok || !string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning($"[UIThemeGenerator] {assetName} karakter belum ada di TTF: '{missing}'");
            }

            var face = fontAsset.faceInfo;
            face.scale = 1f;
            fontAsset.faceInfo = face;
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

            if (fallback != null)
            {
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            }

            // Simpan fontAsset beserta sub-asset atlas & material agar serialisasi lengkap di Unity.
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            if (fontAsset.material != null)
            {
                fontAsset.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex == null) continue;
                    tex.name = $"{assetName} Atlas {i}";
                    tex.Apply(false, false);
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }

            EditorUtility.SetDirty(fontAsset);
            Debug.Log($"[UIThemeGenerator] Berhasil bake {assetName} ({fontAsset.characterTable.Count} glyphs, scale={fontAsset.faceInfo.scale}).");
            return fontAsset;
        }

        public static string BuildIndonesianGlyphSet()
        {
            var sb = new StringBuilder(256);
            for (int c = 32; c <= 126; c++)
            {
                sb.Append((char)c);
            }

            // Karakter Indonesia, tanda baca editorial, dan simbol ukuran/suhu.
            string extra = "\u00B0\u2022\u2026\u2013\u2014\u2018\u2019\u201C\u201D\u00D7\u00F7\u00B1\u00A9\u00E9\u00E8\u00EA\u00EB\u00ED\u00EF\u00FC\u00C9";
            sb.Append(extra);
            return sb.ToString();
        }

        private static void UpdateTmpSettings(TMP_FontAsset defaultFont, TMP_FontAsset fallbackFont)
        {
            Object settings = AssetDatabase.LoadAssetAtPath<Object>(TmpSettingsPath);
            if (settings == null || defaultFont == null) return;

            SerializedObject so = new SerializedObject(settings);
            SerializedProperty defProp = so.FindProperty("m_defaultFontAsset");
            if (defProp != null)
            {
                defProp.objectReferenceValue = defaultFont;
            }

            SerializedProperty fbProp = so.FindProperty("m_fallbackFontAssets");
            if (fbProp != null && fallbackFont != null)
            {
                bool found = false;
                for (int i = 0; i < fbProp.arraySize; i++)
                {
                    if (fbProp.GetArrayElementAtIndex(i).objectReferenceValue == fallbackFont)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    int idx = fbProp.arraySize;
                    fbProp.InsertArrayElementAtIndex(idx);
                    fbProp.GetArrayElementAtIndex(idx).objectReferenceValue = fallbackFont;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        public static UIThemeData CreateOrUpdateThemeAsset(TMP_FontAsset regularFont, TMP_FontAsset boldFont, TMP_FontAsset fallbackFont)
        {
            EnsureFolder(ThemeFolder);

            UIThemeData theme = AssetDatabase.LoadAssetAtPath<UIThemeData>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UIThemeData>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            }

            // Sinkronkan referensi font dan 7 sprite C-1.
            theme.mainFont = regularFont;
            theme.boldFont = boldFont;
            theme.fallbackFont = fallbackFont;
            theme.cardCreamSprite = Resources.Load<Sprite>("UI/ui_card_cream");
            theme.dialogPanelSprite = Resources.Load<Sprite>("UI/ui_dialog_panel");
            theme.buttonTactileSprite = Resources.Load<Sprite>("UI/ui_button_tactile");
            theme.pillFlatSprite = Resources.Load<Sprite>("UI/ui_pill_flat");
            theme.progressTrackSprite = Resources.Load<Sprite>("UI/ui_progress_track");
            theme.progressFillSprite = Resources.Load<Sprite>("UI/ui_progress_fill");
            theme.warningIconSprite = Resources.Load<Sprite>("UI/ui_icon_warning");

            // Pastikan palet utama C-1 selalu sesuai spesifikasi hex user.
            theme.primaryTeal = Hex("#2BB8A5");
            theme.backgroundCream = Hex("#FFF6E5");
            theme.accentCoral = Hex("#FF7A59");
            theme.highlightYellow = Hex("#FFC93C");
            theme.primaryText = Hex("#2D3A5A");
            theme.successGreen = Hex("#4CAF7A");
            theme.dangerRed = Hex("#E85D5D");

            theme.surfaceCardCream = Hex("#FFFDF7");
            theme.secondaryText = Hex("#4B5B7D");
            theme.pureWhite = Color.white;
            theme.softTealPlate = Hex("#E6F7F4");
            theme.softYellowPlate = Hex("#FFF8E1");
            theme.softGreenPlate = Hex("#EDF8F1");
            theme.softCoralPlate = Hex("#FFF0EB");
            theme.softWarningPlate = Hex("#FDECEC");
            theme.warningTitleRed = Hex("#991B1B");
            theme.deepTealLabel = Hex("#14665B");
            theme.successTextGreen = Hex("#1E6B43");
            theme.amberTextDark = Hex("#8A5600");
            theme.lockedCardBg = Hex("#EFE8DA");
            theme.lockedSilhouetteTint = Hex("#8A94A6");
            theme.softBorder = Hex("#D5E0EB");
            theme.modalOverlayScrim = new Color(theme.primaryText.r, theme.primaryText.g, theme.primaryText.b, 0.72f);

            theme.primaryButtonBg = Hex("#1A7F72");
            theme.successButtonBg = Hex("#22784A");
            theme.secondaryCoralButtonBg = Hex("#B8472A");
            theme.dangerButtonBg = Hex("#C63636");
            theme.neutralNavyButtonBg = Hex("#2D3A5A");

            theme.badgeHerbalBg = Hex("#22784A");
            theme.badgeHerbalText = Color.white;
            theme.badgeP3KBg = Hex("#1A7F72");
            theme.badgeP3KText = Color.white;
            theme.badgeAksiBg = Hex("#FFC93C");
            theme.badgeAksiText = Hex("#2D3A5A");
            theme.badgeClinicCaseBg = Hex("#FFC93C");
            theme.badgeClinicCaseText = Hex("#2D3A5A");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return theme;
        }

        public static void CreateReusablePrefabs(UIThemeData theme)
        {
            if (theme == null) return;
            EnsureFolder(PrefabFolder);

            CreateButtonPrefab("UI_Button_Primary", theme.buttonTactileSprite, theme.primaryButtonBg, theme.pureWhite, "Tombol Utama", theme);
            CreateButtonPrefab("UI_Button_Secondary", theme.buttonTactileSprite, theme.highlightYellow, theme.primaryText, "Tombol Sekunder", theme);
            CreateButtonPrefab("UI_Button_Danger", theme.buttonTactileSprite, theme.dangerButtonBg, theme.pureWhite, "Tombol Bahaya", theme);

            CreatePanelPrefab("UI_Card", theme.cardCreamSprite, theme.surfaceCardCream, new Vector2(460f, 220f));
            CreatePanelPrefab("UI_DialogPanel", theme.dialogPanelSprite, theme.backgroundCream, new Vector2(880f, 340f));
            CreatePopupCardPrefab("UI_PopupCard", theme);

            CreateBadgePrefab("UI_Badge_Herbal", theme.pillFlatSprite, theme.badgeHerbalBg, theme.badgeHerbalText, "HERBAL ALAMI", theme);
            CreateBadgePrefab("UI_Badge_P3K", theme.pillFlatSprite, theme.badgeP3KBg, theme.badgeP3KText, "P3K MEDIS", theme);
            CreateBadgePrefab("UI_Badge_Aksi", theme.pillFlatSprite, theme.badgeAksiBg, theme.badgeAksiText, "AKSI P3K", theme);

            CreateProgressBarPrefab("UI_ProgressBar", theme);
        }

        private static void CreateButtonPrefab(string name, Sprite sprite, Color bgColor, Color labelColor, string label, UIThemeData theme)
        {
            GameObject go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(480f, 112f);

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            var lrt = lblGo.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(20f, 10f);
            lrt.offsetMax = new Vector2(-20f, -14f);

            var tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.font = theme.boldFont != null ? theme.boldFont : theme.mainFont;
            tmp.fontSize = 32f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = labelColor;
            tmp.alignment = TextAlignmentOptions.Center;

            SavePrefab(go, name);
        }

        private static void CreatePanelPrefab(string name, Sprite sprite, Color bgColor, Vector2 size)
        {
            GameObject go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            SavePrefab(go, name);
        }

        private static void CreatePopupCardPrefab(string name, UIThemeData theme)
        {
            GameObject root = new GameObject(name);
            var rrt = root.AddComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;

            var scrim = root.AddComponent<Image>();
            scrim.color = theme.modalOverlayScrim;

            GameObject card = new GameObject("Card");
            card.transform.SetParent(root.transform, false);
            var crt = card.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(920f, 1180f);

            var cardImg = card.AddComponent<Image>();
            cardImg.sprite = theme.dialogPanelSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = theme.surfaceCardCream;

            SavePrefab(root, name);
        }

        private static void CreateBadgePrefab(string name, Sprite sprite, Color bgColor, Color txtColor, string label, UIThemeData theme)
        {
            GameObject go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 52f);

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            var lrt = lblGo.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(14f, 4f);
            lrt.offsetMax = new Vector2(-14f, -4f);

            var tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.font = theme.boldFont != null ? theme.boldFont : theme.mainFont;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = txtColor;
            tmp.alignment = TextAlignmentOptions.Center;

            SavePrefab(go, name);
        }

        private static void CreateProgressBarPrefab(string name, UIThemeData theme)
        {
            GameObject track = new GameObject(name);
            var trt = track.AddComponent<RectTransform>();
            trt.sizeDelta = new Vector2(600f, 22f);

            var tImg = track.AddComponent<Image>();
            tImg.sprite = theme.progressTrackSprite;
            tImg.type = Image.Type.Sliced;
            tImg.color = theme.softBorder;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(track.transform, false);
            var frt = fill.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0.5f, 1f);
            frt.offsetMin = new Vector2(3f, 3f);
            frt.offsetMax = new Vector2(-3f, -3f);

            var fImg = fill.AddComponent<Image>();
            fImg.sprite = theme.progressFillSprite;
            fImg.type = Image.Type.Sliced;
            fImg.color = theme.primaryTeal;

            SavePrefab(track, name);
        }

        private static void SavePrefab(GameObject root, string prefabName)
        {
            string path = $"{PrefabFolder}/{prefabName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString(hex, out c);
            return c;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
