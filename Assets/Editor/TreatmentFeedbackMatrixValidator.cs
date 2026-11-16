using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ARKlinikNusantara.EditorScripts
{
    using ARKlinikNusantara.Clinic;
    using ARKlinikNusantara.Core;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Feedback;
    using ARKlinikNusantara.Mascot;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Uji otomatis seluruh kombinasi (10 bahan + 2 aksi) x 3 kasus x setiap langkah penanganan,
    /// mencatat hasil evaluasi, teks maskot, teks banner panduan, teks modal feedback,
    /// pendeteksian fallback generik, dan pendeteksian pesan sukses keliru ke Docs/FeedbackMatrix.md.
    /// </summary>
    public static class TreatmentFeedbackMatrixValidator
    {
        private struct ComboCheckResult
        {
            public string CaseName;
            public int StepIndex;
            public string StepLabel;
            public string InputName;
            public string InputId;
            public string Outcome;
            public bool ReturnedTrue;
            public bool StepAdvancedOrCompleted;
            public bool IsGenericFallback;
            public bool HasFalseSuccessText;
            public bool HasDoubleWrongMessage;
            public string MascotMessage;
            public string GuideBannerText;
            public string DialogMessage;
        }

        [MenuItem("Klinik Nusantara/Validate Feedback Matrix")]
        public static void ValidateAllMenu()
        {
            ValidateAll(showDialog: true);
        }

        public static string ValidateAll(bool showDialog = false)
        {
            ItemData[] items = Resources.LoadAll<ItemData>("GameData/Items");
            PatientCaseData[] cases = Resources.LoadAll<PatientCaseData>("GameData/Cases");

            Array.Sort(items, (a, b) => string.Compare(a.Id, b.Id, StringComparison.Ordinal));
            Array.Sort(cases, (a, b) => ((int)a.Condition).CompareTo((int)b.Condition));

            var actions = new (string id, string label)[]
            {
                ("aksi_istirahatkan", "Istirahatkan"),
                ("aksi_beri_minum_air", "Beri Minum Air")
            };

            // Buat harness terisolasi di Editor untuk menjalankan PatientTreatmentController + UI + Mascot + Feedback
            GameObject root = new GameObject("__FeedbackMatrixTestHarness");
            root.hideFlags = HideFlags.HideAndDontSave;

            var prevMascotInstance = MascotGuideManager.Instance;
            var prevFeedbackInstance = FeedbackManager.Instance;

            List<ComboCheckResult> results = new List<ComboCheckResult>();
            try
            {
                // Banner text
                var bannerGo = new GameObject("GuideBanner", typeof(RectTransform), typeof(TextMeshProUGUI));
                bannerGo.transform.SetParent(root.transform, false);
                var guideBannerTmp = bannerGo.GetComponent<TextMeshProUGUI>();

                var uiCtrl = root.AddComponent<TreatmentUIController>();
                SetPrivateField(uiCtrl, "interactiveGuideBanner", bannerGo);
                SetPrivateField(uiCtrl, "interactiveGuideText", guideBannerTmp);

                // Educational dialog
                var dialogGo = new GameObject("EducationalDialog", typeof(RectTransform));
                dialogGo.transform.SetParent(root.transform, false);
                var dlgTitleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                dlgTitleGo.transform.SetParent(dialogGo.transform, false);
                var dlgMsgGo = new GameObject("Msg", typeof(RectTransform), typeof(TextMeshProUGUI));
                dlgMsgGo.transform.SetParent(dialogGo.transform, false);
                var dlgBtnGo = new GameObject("Btn", typeof(RectTransform), typeof(TextMeshProUGUI));
                dlgBtnGo.transform.SetParent(dialogGo.transform, false);

                var eduDialog = dialogGo.AddComponent<EducationalPopupDialog>();
                SetPrivateField(eduDialog, "dialogRoot", dialogGo);
                SetPrivateField(eduDialog, "titleText", dlgTitleGo.GetComponent<TextMeshProUGUI>());
                SetPrivateField(eduDialog, "messageText", dlgMsgGo.GetComponent<TextMeshProUGUI>());
                SetPrivateField(eduDialog, "continueButtonText", dlgBtnGo.GetComponent<TextMeshProUGUI>());

                // FeedbackManager (force set static Instance for EditMode test without DontDestroyOnLoad crash)
                var feedbackGo = new GameObject("FeedbackMgr");
                feedbackGo.transform.SetParent(root.transform, false);
                var feedbackMgr = feedbackGo.AddComponent<FeedbackManager>();
                SetPrivateField(feedbackMgr, "educationalDialog", eduDialog);
                SetAutoPropertyBackingField(typeof(FeedbackManager), "Instance", feedbackMgr);

                // MascotUIController & MascotGuideManager
                var mascotUIGo = new GameObject("MascotUI", typeof(RectTransform));
                mascotUIGo.transform.SetParent(root.transform, false);
                var mascotDlgGo = new GameObject("MascotDialogue", typeof(RectTransform), typeof(TextMeshProUGUI));
                mascotDlgGo.transform.SetParent(mascotUIGo.transform, false);
                var mascotDialogueTmp = mascotDlgGo.GetComponent<TextMeshProUGUI>();

                var mascotUI = mascotUIGo.AddComponent<MascotUIController>();
                SetPrivateField(mascotUI, "mascotRoot", mascotUIGo);
                SetPrivateField(mascotUI, "speechBubbleRoot", mascotUIGo);
                SetPrivateField(mascotUI, "dialogueText", mascotDialogueTmp);

                var mascotMgrGo = new GameObject("MascotMgr");
                mascotMgrGo.transform.SetParent(root.transform, false);
                var mascotMgr = mascotMgrGo.AddComponent<MascotGuideManager>();
                SetPrivateField(mascotMgr, "mascotUI", mascotUI);
                SetAutoPropertyBackingField(typeof(MascotGuideManager), "Instance", mascotMgr);

                string capturedMascotSpeech = "";
                mascotMgr.onMascotSpeak += (msg, _) => capturedMascotSpeech = msg;

                var tc = root.AddComponent<PatientTreatmentController>();
                SetPrivateField(tc, "uiController", uiCtrl);

                foreach (var patientCase in cases)
                {
                    if (patientCase == null || patientCase.RequiredTreatmentSteps == null) continue;
                    int stepCount = patientCase.RequiredTreatmentSteps.Count;

                    for (int stepIdx = 0; stepIdx < stepCount; stepIdx++)
                    {
                        string stepLabel = $"Langkah {stepIdx + 1}";

                        // Uji semua 10 bahan
                        foreach (var item in items)
                        {
                            ResetHarnessState(tc, patientCase, stepIdx, uiCtrl, guideBannerTmp, dlgMsgGo.GetComponent<TextMeshProUGUI>(), ref capturedMascotSpeech);

                            bool isOptionalExpected = patientCase.IsOptionalItemAllowed(stepIdx, item, out _);
                            bool isMainExpected = patientCase.IsStepCorrect(stepIdx, item);

                            bool applied = tc.ApplyItemTreatment(item);
                            if (applied)
                            {
                                uiCtrl.OnItemApplied(item, null);
                            }

                            var res = BuildResult(
                                patientCase,
                                stepIdx,
                                stepLabel,
                                item.ItemName,
                                item.Id,
                                applied,
                                isMainExpected,
                                isOptionalExpected,
                                tc.CurrentStepIndex,
                                tc.IsCompleted,
                                capturedMascotSpeech,
                                guideBannerTmp.text,
                                dlgMsgGo.GetComponent<TextMeshProUGUI>().text
                            );
                            results.Add(res);
                        }

                        // Uji kedua aksi langsung
                        foreach (var act in actions)
                        {
                            ResetHarnessState(tc, patientCase, stepIdx, uiCtrl, guideBannerTmp, dlgMsgGo.GetComponent<TextMeshProUGUI>(), ref capturedMascotSpeech);

                            bool isMainExpected = patientCase.IsActionStepCorrect(stepIdx, act.id);

                            bool applied = tc.ApplyActionTreatment(act.id, act.label);

                            var res = BuildResult(
                                patientCase,
                                stepIdx,
                                stepLabel,
                                $"[Aksi] {act.label}",
                                act.id,
                                applied,
                                isMainExpected,
                                false,
                                tc.CurrentStepIndex,
                                tc.IsCompleted,
                                capturedMascotSpeech,
                                guideBannerTmp.text,
                                dlgMsgGo.GetComponent<TextMeshProUGUI>().text
                            );
                            results.Add(res);
                        }
                    }
                }
            }
            finally
            {
                SetAutoPropertyBackingField(typeof(MascotGuideManager), "Instance", prevMascotInstance);
                SetAutoPropertyBackingField(typeof(FeedbackManager), "Instance", prevFeedbackInstance);
                UnityEngine.Object.DestroyImmediate(root);
            }

            string reportPath = WriteMarkdownReport(results, items.Length, actions.Length, cases.Length);

            int wrongCount = 0;
            int genericCount = 0;
            int falseSuccessCount = 0;
            int doubleMsgCount = 0;
            foreach (var r in results)
            {
                if (r.Outcome == "Salah") wrongCount++;
                if (r.IsGenericFallback) genericCount++;
                if (r.HasFalseSuccessText) falseSuccessCount++;
                if (r.HasDoubleWrongMessage) doubleMsgCount++;
            }

            Debug.Log($"[TreatmentFeedbackMatrixValidator] Total kombinasi diuji: {results.Count} | Salah: {wrongCount} | Fallback generik: {genericCount} | Pesan sukses salah: {falseSuccessCount} | Pesan dobel: {doubleMsgCount} | Laporan: {reportPath}");

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Validasi Matriks Umpan Balik Selesai",
                    $"Total uji: {results.Count}\n" +
                    $"Tindakan salah: {wrongCount}\n" +
                    $"Masih pakai teks generik: {genericCount}\n" +
                    $"Pesan sukses keliru: {falseSuccessCount}\n" +
                    $"Pesan salah tampil dobel: {doubleMsgCount}\n\n" +
                    $"Hasil dicatat ke: Docs/FeedbackMatrix.md",
                    "OK"
                );
            }

            return reportPath;
        }

        private static void ResetHarnessState(
            PatientTreatmentController tc,
            PatientCaseData patientCase,
            int stepIdx,
            TreatmentUIController uiCtrl,
            TextMeshProUGUI bannerTmp,
            TextMeshProUGUI dialogMsgTmp,
            ref string capturedMascotSpeech)
        {
            SetPrivateField(tc, "currentCase", patientCase);
            SetPrivateField(tc, "currentStepIndex", stepIdx);
            SetPrivateField(tc, "isCompleted", false);
            bannerTmp.text = patientCase.GetGuidePromptForStep(stepIdx);
            dialogMsgTmp.text = "";
            capturedMascotSpeech = "";
            uiCtrl.OnWrongItemRejected(null, null);
            bannerTmp.text = patientCase.GetGuidePromptForStep(stepIdx);
        }

        private static ComboCheckResult BuildResult(
            PatientCaseData patientCase,
            int stepIdx,
            string stepLabel,
            string inputName,
            string inputId,
            bool applied,
            bool isMainExpected,
            bool isOptionalExpected,
            int afterStepIndex,
            bool afterCompleted,
            string mascotMsg,
            string bannerText,
            string dialogMsg)
        {
            string outcome;
            if (isMainExpected) outcome = "Benar";
            else if (isOptionalExpected) outcome = "Opsional (Diterima)";
            else outcome = "Salah";

            bool stepChanged = (afterStepIndex != stepIdx) || afterCompleted;

            string displayedText = outcome == "Salah"
                ? (!string.IsNullOrEmpty(mascotMsg) ? mascotMsg : (!string.IsNullOrEmpty(dialogMsg) ? dialogMsg : bannerText))
                : bannerText;

            bool isGeneric = false;
            if (outcome == "Salah")
            {
                if (string.IsNullOrWhiteSpace(mascotMsg) ||
                    mascotMsg.StartsWith("Ingat urutan merawat", StringComparison.OrdinalIgnoreCase) ||
                    mascotMsg.Contains("belum tepat untuk kondisi ini. Yuk cek petunjuk langkahnya"))
                {
                    isGeneric = true;
                }
            }

            bool hasFalseSuccess = false;
            bool hasDoubleWrong = false;
            if (outcome == "Salah")
            {
                string combined = $"{mascotMsg} | {bannerText} | {dialogMsg}".ToLowerInvariant();
                if (combined.Contains("bagus sekali") ||
                    combined.Contains("berhasil diberikan") ||
                    combined.Contains("tindakan benar") ||
                    combined.Contains("pasien berhasil sembuh") ||
                    stepChanged ||
                    applied)
                {
                    hasFalseSuccess = true;
                }

                bool mascotShown = !string.IsNullOrWhiteSpace(mascotMsg);
                bool bannerRepeatedWrong = !string.IsNullOrWhiteSpace(bannerText) &&
                    ((!string.IsNullOrWhiteSpace(mascotMsg) && bannerText.Contains(mascotMsg)) ||
                     bannerText.StartsWith("Kurang tepat:", StringComparison.OrdinalIgnoreCase));
                bool dialogAlsoShown = !string.IsNullOrWhiteSpace(dialogMsg);
                if (mascotShown && (bannerRepeatedWrong || dialogAlsoShown))
                {
                    hasDoubleWrong = true;
                }
            }

            return new ComboCheckResult
            {
                CaseName = $"{patientCase.PatientName} ({patientCase.Condition})",
                StepIndex = stepIdx,
                StepLabel = stepLabel,
                InputName = inputName,
                InputId = inputId,
                Outcome = outcome,
                ReturnedTrue = applied,
                StepAdvancedOrCompleted = stepChanged,
                IsGenericFallback = isGeneric,
                HasFalseSuccessText = hasFalseSuccess,
                HasDoubleWrongMessage = hasDoubleWrong,
                MascotMessage = SanitizeCell(mascotMsg),
                GuideBannerText = SanitizeCell(bannerText),
                DialogMessage = SanitizeCell(dialogMsg)
            };
        }

        private static string WriteMarkdownReport(List<ComboCheckResult> results, int itemCount, int actionCount, int caseCount)
        {
            string docsDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs");
            if (!Directory.Exists(docsDir)) Directory.CreateDirectory(docsDir);
            string fullPath = Path.Combine(docsDir, "FeedbackMatrix.md");

            int correctCount = 0;
            int optionalCount = 0;
            int wrongCount = 0;
            int genericCount = 0;
            int falseSuccessCount = 0;
            int doubleMsgCount = 0;

            foreach (var r in results)
            {
                if (r.Outcome == "Benar") correctCount++;
                else if (r.Outcome.StartsWith("Opsional")) optionalCount++;
                else wrongCount++;

                if (r.IsGenericFallback) genericCount++;
                if (r.HasFalseSuccessText) falseSuccessCount++;
                if (r.HasDoubleWrongMessage) doubleMsgCount++;
            }

            var sb = new StringBuilder();
            sb.AppendLine("# Matriks Uji Umpan Balik Tindakan & Maskot");
            sb.AppendLine();
            sb.AppendLine($"Dihasilkan otomatis oleh `TreatmentFeedbackMatrixValidator.ValidateAll` pada `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`.");
            sb.AppendLine();
            sb.AppendLine("## Ringkasan Hasil Uji");
            sb.AppendLine();
            sb.AppendLine($"- Total bahan diuji: **{itemCount}**");
            sb.AppendLine($"- Total aksi langsung diuji: **{actionCount}**");
            sb.AppendLine($"- Total kasus diuji: **{caseCount}**");
            sb.AppendLine($"- Total kombinasi diuji (`({itemCount} bahan + {actionCount} aksi) x semua langkah x {caseCount} kasus`): **{results.Count}**");
            sb.AppendLine($"- Hasil Benar: **{correctCount}** | Opsional (Diterima): **{optionalCount}** | Salah: **{wrongCount}**");
            sb.AppendLine($"- Kombinasi Salah yang masih memakai fallback generik: **{genericCount}**");
            sb.AppendLine($"- Kombinasi Salah yang memunculkan pesan sukses keliru / memajukan langkah: **{falseSuccessCount}**");
            sb.AppendLine($"- Kombinasi Salah yang tampil dobel (Maskot + Banner / Dialog): **{doubleMsgCount}**");
            sb.AppendLine();
            sb.AppendLine("## Detail Seluruh Kombinasi");
            sb.AppendLine();
            sb.AppendLine("| Kasus | Langkah | Bahan / Aksi | Hasil | Fallback Generik? | Pesan Sukses Salah? | Pesan Dobel? | Teks Maskot / Dialog | Teks Banner Panduan |");
            sb.AppendLine("| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |");

            foreach (var r in results)
            {
                string genericFlag = r.IsGenericFallback ? "YA" : "Tidak";
                string falseSuccFlag = r.HasFalseSuccessText ? "YA" : "Tidak";
                string doubleFlag = r.HasDoubleWrongMessage ? "YA" : "Tidak";
                string primaryMsg = r.Outcome == "Salah"
                    ? r.MascotMessage
                    : (string.IsNullOrEmpty(r.DialogMessage) ? r.GuideBannerText : r.DialogMessage);

                sb.AppendLine($"| {r.CaseName} | {r.StepLabel} | {r.InputName} (`{r.InputId}`) | {r.Outcome} | {genericFlag} | {falseSuccFlag} | {doubleFlag} | {primaryMsg} | {r.GuideBannerText} |");
            }

            File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            return fullPath;
        }

        private static string SanitizeCell(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "-";
            return raw.Replace("\r", " ").Replace("\n", " ").Replace("|", "/").Trim();
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }

        private static void SetAutoPropertyBackingField(Type type, string propName, object value)
        {
            var field = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }
    }
}
