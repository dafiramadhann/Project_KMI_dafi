using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ARKlinikNusantara.Clinic
{
    using ARKlinikNusantara.Core;
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.UI;

    /// <summary>
    /// Logika inti verifikasi medis penanganan pasien, pengecekan urutan tindakan,
    /// simulasi respon visual/gerak kondisi pasien, dan pencatatan metrik SDG.
    /// </summary>
    public class PatientTreatmentController : MonoBehaviour
    {
        [Header("State Sesi Aktif")]
        [SerializeField] private PatientCaseData currentCase;
        [SerializeField] private int currentStepIndex = 0;
        [SerializeField] private bool isCompleted = false;

        [Header("Referensi UI")]
        [SerializeField] private TreatmentUIController uiController;

        private GameObject currentPatientObject;
        private Coroutine activeAnimationCoroutine;

        public PatientCaseData CurrentCase => currentCase;
        public int CurrentStepIndex => currentStepIndex;
        public bool IsCompleted => isCompleted;
        public TreatmentUIController UIController => uiController;

        public void SetPreselectedCase(PatientCaseData c)
        {
            currentCase = c;
        }

        /// <summary>
        /// Mengganti kasus pasien aktif secara langsung berdasarkan kondisi (Doni / Siti / Budi)
        /// dan menyegarkan tampilan 3D serta UI.
        /// </summary>
        public void SwitchToCaseCondition(ARKlinikNusantara.Core.PatientCondition targetCondition, bool keepIntroOpen = true)
        {
            var allCases = Resources.LoadAll<PatientCaseData>("GameData/Cases");
            if (allCases == null || allCases.Length == 0) return;

            PatientCaseData matched = null;
            foreach (var c in allCases)
            {
                if (c != null && c.Condition == targetCondition)
                {
                    matched = c;
                    break;
                }
            }

            if (matched == null) return;

            currentCase = matched;
            currentStepIndex = 0;
            isCompleted = false;

            if (currentPatientObject != null)
            {
                var allHotspots = currentPatientObject.GetComponentsInChildren<PatientBodyHotspot>(true);
                foreach (var hs in allHotspots)
                {
                    hs.gameObject.SetActive(hs.RelevantCondition == currentCase.Condition);
                }
                InitializePatientVisualProps();
            }

            if (uiController == null) uiController = FindAnyObjectByType<TreatmentUIController>();
            if (uiController != null)
            {
                uiController.ForceResetIntroTracking();
                uiController.DisplayCaseInfo(currentCase);
                if (!keepIntroOpen)
                {
                    uiController.DismissIntroModal();
                }
            }
        }

        public void StartTreatmentSession(PatientCaseData patientCase, GameObject patientInstance)
        {
            currentCase = patientCase;
            currentPatientObject = patientInstance;
            currentStepIndex = 0;
            isCompleted = false;

            // Jika patientInstance kosong, cari kasur aktif di scene
            if (currentPatientObject == null)
            {
                var hotspots = FindObjectsByType<PatientBodyHotspot>(FindObjectsInactive.Exclude);
                if (hotspots.Length > 0)
                {
                    currentPatientObject = hotspots[0].transform.root.gameObject;
                }
            }

            // Filter Hotspots: Hanya tampilkan hotspot yang sesuai dengan kasus pasien ini
            if (currentPatientObject != null && currentCase != null)
            {
                var allHotspots = currentPatientObject.GetComponentsInChildren<PatientBodyHotspot>(true);
                foreach (var hs in allHotspots)
                {
                    bool isRelevant = hs.RelevantCondition == currentCase.Condition;
                    hs.gameObject.SetActive(isRelevant);
                }

                // Inisialisasi visual luka / keluhan pada tubuh pasien 3D
                InitializePatientVisualProps();
            }

            if (uiController == null)
            {
                uiController = FindAnyObjectByType<TreatmentUIController>();
            }

            if (uiController != null)
            {
                uiController.SetPlacementMode(false); // Keluar dari mode penempatan, buka drawer & kontrol kasur
                uiController.DisplayCaseInfo(currentCase);
                uiController.RefreshDrawerItems();
                uiController.Show();
            }
        }

        /// <summary>
        /// Mengeksekusi tindakan menggunakan bahan yang dipilih pemain dari drawer.
        /// Mengembalikan true bila langkah utama tepat atau bahan opsional diterima, false bila salah.
        /// </summary>
        public bool ApplyItemTreatment(ItemData selectedItem)
        {
            if (isCompleted || currentCase == null || selectedItem == null) return false;

            bool isCorrect = currentCase.IsStepCorrect(currentStepIndex, selectedItem);
            if (isCorrect)
            {
                if (InventoryEncyclopediaManager.Instance != null)
                {
                    InventoryEncyclopediaManager.Instance.RecordTreatmentAction(
                        true,
                        selectedItem.ItemName,
                        currentCase.Condition.ToDisplayName(),
                        ""
                    );
                }

                HandleCorrectStep(selectedItem, "", selectedItem.ItemName);
                return true;
            }

            if (currentCase.IsOptionalItemAllowed(currentStepIndex, selectedItem, out string optionalFeedback))
            {
                if (InventoryEncyclopediaManager.Instance != null)
                {
                    InventoryEncyclopediaManager.Instance.RecordTreatmentAction(
                        true,
                        selectedItem.ItemName,
                        currentCase.Condition.ToDisplayName(),
                        optionalFeedback
                    );
                }

                HandleOptionalStep(selectedItem, optionalFeedback);
                return true;
            }

            string explanation = currentCase.GetWrongActionFeedback(selectedItem);

            // Catat ke metrik SDG & log kesalahan spesifik untuk guru
            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.RecordTreatmentAction(
                    false,
                    selectedItem.ItemName,
                    currentCase.Condition.ToDisplayName(),
                    explanation
                );
            }

            HandleWrongStep(selectedItem, explanation);
            return false;
        }

        /// <summary>
        /// Mengeksekusi aksi langsung non-bahan (contoh: "Istirahatkan" pada Keseleo atau "Beri Minum Air" pada Demam).
        /// Mengembalikan true bila aksi sesuai langkah aktif, false bila salah.
        /// </summary>
        public bool ApplyActionTreatment(string actionId, string actionDisplayName)
        {
            if (isCompleted || currentCase == null || string.IsNullOrEmpty(actionId)) return false;

            bool isCorrect = currentCase.IsActionStepCorrect(currentStepIndex, actionId);
            string explanation = isCorrect ? "" : currentCase.GetWrongActionByIdFeedback(actionId);

            if (InventoryEncyclopediaManager.Instance != null)
            {
                InventoryEncyclopediaManager.Instance.RecordTreatmentAction(
                    isCorrect,
                    actionDisplayName,
                    currentCase.Condition.ToDisplayName(),
                    explanation
                );
            }

            if (isCorrect)
            {
                HandleCorrectStep(null, actionId, actionDisplayName);
                return true;
            }
            else
            {
                HandleWrongStep(null, explanation);
                return false;
            }
        }

        private void HandleCorrectStep(ItemData correctItem, string actionId, string displayName)
        {
            currentStepIndex++;
            int totalSteps = currentCase.RequiredTreatmentSteps.Count;

            // Perbarui objek visual tindakan pada model 3D pasien
            UpdateVisualPropsForTreatmentStep(correctItem, actionId);

            // Efek visual pulih/nyaman sederhana
            PlayPatientReaction(ReactionType.Relieved);

            Vector3 headPos = currentPatientObject != null ? currentPatientObject.transform.position + Vector3.up * 0.4f : Vector3.zero;

            if (currentStepIndex >= totalSteps)
            {
                // Pasien tuntas ditangani dengan benar
                isCompleted = true;

                // Sembunyikan tanda sakit tersisa
                SetPropActive("Prop_WoundScratch", false);
                SetPropActive("Prop_SwollenAnkle", false);

                if (InventoryEncyclopediaManager.Instance != null)
                {
                    InventoryEncyclopediaManager.Instance.RecordCaseCompleted(true);
                }

                string sourceLine = !string.IsNullOrEmpty(currentCase.SourceReference)
                    ? $"\n<i>Sumber: {currentCase.SourceReference}</i>"
                    : "";
                string completionFeedback = $"<b>Pasien Berhasil Sembuh!</b>\n\n{currentCase.CorrectCompletionNote}{sourceLine}";

                if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
                {
                    ARKlinikNusantara.Feedback.FeedbackManager.Instance.TriggerPatientHealed(headPos, completionFeedback, null, false);
                }

                // Panduan maskot ceria saat pasien sembuh
                if (ARKlinikNusantara.Mascot.MascotGuideManager.Instance != null)
                {
                    ARKlinikNusantara.Mascot.MascotGuideManager.Instance.TriggerTreatmentSuccessGuidance();
                }

                if (uiController != null)
                {
                    uiController.UpdateProgressIndicator(currentStepIndex, totalSteps);
                    uiController.UpdateVitalSignsForStep(currentCase.Condition, currentStepIndex);
                    uiController.ShowInteractiveGuide(currentCase.CompletedGuidePrompt);
                }

                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    StartCoroutine(DelayedCaseCompletedTransition());
                }
            }
            else
            {
                string stepFeedback = $"Tindakan benar! {displayName} berhasil dilakukan.\n" +
                                      $"Lanjutkan ke langkah berikutnya.";

                if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
                {
                    ARKlinikNusantara.Feedback.FeedbackManager.Instance.TriggerCorrectAction(headPos, stepFeedback, null, false);
                }

                if (uiController != null)
                {
                    uiController.UpdateProgressIndicator(currentStepIndex, totalSteps);
                    uiController.UpdateVitalSignsForStep(currentCase.Condition, currentStepIndex);
                    uiController.ShowInteractiveGuide(currentCase.GetGuidePromptForStep(currentStepIndex));
                }
            }
        }

        private void HandleOptionalStep(ItemData optionalItem, string optionalFeedback)
        {
            PlayPatientReaction(ReactionType.Relieved);

            Vector3 headPos = currentPatientObject != null ? currentPatientObject.transform.position + Vector3.up * 0.4f : Vector3.zero;
            string feedbackMsg = !string.IsNullOrEmpty(optionalFeedback)
                ? optionalFeedback
                : $"{optionalItem?.ItemName} selesai diberikan sebagai pelengkap. Lanjutkan langkah penutupan luka!";

            if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
            {
                ARKlinikNusantara.Feedback.FeedbackManager.Instance.TriggerCorrectAction(headPos, feedbackMsg, null, false);
            }

            if (uiController != null)
            {
                uiController.ShowInteractiveGuide(feedbackMsg);
            }
        }

        private void HandleWrongStep(ItemData wrongItem, string explanation)
        {
            if (string.IsNullOrEmpty(explanation) && wrongItem != null)
            {
                explanation = currentCase.GetWrongActionFeedback(wrongItem);
            }

            // Simulasi respon klinis visual berdasarkan kondisi pasien
            SimulateMedicalMistakeEffect(wrongItem);

            Vector3 headPos = currentPatientObject != null ? currentPatientObject.transform.position + Vector3.up * 0.4f : Vector3.zero;
            ARKlinikNusantara.Feedback.PatientExpressionType expr = GetExpressionForCondition();

            bool hasMascot = ARKlinikNusantara.Mascot.MascotGuideManager.Instance != null;

            if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
            {
                ARKlinikNusantara.Feedback.FeedbackManager.Instance.TriggerWrongAction(headPos, expr, explanation, null, !hasMascot);
            }
            else if (!hasMascot && uiController != null)
            {
                uiController.ShowFeedbackModal(false, "Peringatan Medis!", explanation, false);
            }

            // Banner bawah tetap menampilkan petunjuk langkah aktif agar pesan salah hanya tampil sekali di kartu maskot
            if (uiController != null)
            {
                uiController.OnWrongItemRejected(wrongItem, currentCase.GetGuidePromptForStep(currentStepIndex));
            }

            // Panduan edukatif maskot ramah anak saat salah menangani menggunakan penjelasan spesifik dari data
            if (hasMascot)
            {
                ARKlinikNusantara.Mascot.MascotGuideManager.Instance.TriggerMedicalMistakeGuidance(wrongItem, currentCase.Condition, explanation);
            }
        }

        private ARKlinikNusantara.Feedback.PatientExpressionType GetExpressionForCondition()
        {
            switch (currentCase.Condition)
            {
                case ARKlinikNusantara.Core.PatientCondition.DemamRingan:
                    return ARKlinikNusantara.Feedback.PatientExpressionType.ShiveringCold;
                case ARKlinikNusantara.Core.PatientCondition.KeseleoRingan:
                    return ARKlinikNusantara.Feedback.PatientExpressionType.GrimacingPain;
                default:
                    return ARKlinikNusantara.Feedback.PatientExpressionType.GrimacingPain;
            }
        }

        private void SimulateMedicalMistakeEffect(ItemData wrongItem)
        {
            switch (currentCase.Condition)
            {
                case ARKlinikNusantara.Core.PatientCondition.LukaGores:
                    // Jika luka kotor langsung diperban tanpa dibersihkan
                    PlayPatientReaction(ReactionType.Flinch);
                    break;

                case ARKlinikNusantara.Core.PatientCondition.DemamRingan:
                    // Jika demam diberi kompres es / dingin ekstrem -> menggigil
                    PlayPatientReaction(ReactionType.Shiver);
                    break;

                case ARKlinikNusantara.Core.PatientCondition.KeseleoRingan:
                    // Jika dipijat paksa / tindakan kasar -> peradangan memburuk
                    PlayPatientReaction(ReactionType.AggravatedPain);
                    break;
            }
        }

        private enum ReactionType
        {
            Relieved,
            Flinch,
            Shiver,
            AggravatedPain
        }

        private void PlayPatientReaction(ReactionType reaction)
        {
            if (currentPatientObject == null) return;

            if (activeAnimationCoroutine != null)
            {
                StopCoroutine(activeAnimationCoroutine);
            }

            activeAnimationCoroutine = StartCoroutine(AnimatePatientReaction(reaction));
        }

        private IEnumerator AnimatePatientReaction(ReactionType reaction)
        {
            Vector3 originalPos = currentPatientObject.transform.position;
            Quaternion originalRot = currentPatientObject.transform.rotation;
            float duration = 1.0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (currentPatientObject == null) yield break;

                elapsed += Time.deltaTime;

                switch (reaction)
                {
                    case ReactionType.Shiver: // Pasien menggigil (Demam + Es)
                        float shake = Mathf.Sin(elapsed * 45f) * 0.02f;
                        currentPatientObject.transform.position = originalPos + new Vector3(shake, 0, 0);
                        break;

                    case ReactionType.Flinch: // Pasien tersentak kaget karena nyeri infeksi
                        float jerk = Mathf.Sin(elapsed * 20f) * 0.04f;
                        currentPatientObject.transform.position = originalPos + new Vector3(0, Mathf.Abs(jerk), 0);
                        break;

                    case ReactionType.AggravatedPain: // Keseleo dipijat paksa
                        float tilt = Mathf.Sin(elapsed * 15f) * 3f;
                        currentPatientObject.transform.rotation = originalRot * Quaternion.Euler(0, 0, tilt);
                        break;

                    case ReactionType.Relieved: // Bernapas lega perlahan
                        float breathe = Mathf.Sin(elapsed * 4f) * 0.015f;
                        currentPatientObject.transform.position = originalPos + new Vector3(0, breathe, 0);
                        break;
                }

                yield return null;
            }

            if (currentPatientObject != null)
            {
                currentPatientObject.transform.position = originalPos;
                currentPatientObject.transform.rotation = originalRot;
            }
        }

        #region Visual Treatment Props Management
        private void InitializePatientVisualProps()
        {
            if (currentPatientObject == null || currentCase == null) return;

            SetPropActive("Prop_WoundScratch", currentCase.Condition == ARKlinikNusantara.Core.PatientCondition.LukaGores);
            SetPropActive("Prop_BandageArm", false);
            SetPropActive("Prop_PlasterArm", false);
            SetPropActive("Prop_FeverCoolingPatch", false);
            SetPropActive("Prop_GingerDrink", false);
            SetPropActive("Prop_SwollenAnkle", currentCase.Condition == ARKlinikNusantara.Core.PatientCondition.KeseleoRingan);
            SetPropActive("Prop_IcePackAnkle", false);
            SetPropActive("Prop_BandageAnkle", false);

            // Variasi warna baju pasien per karakter (Doni = Biru Langit, Siti = Hijau Mint, Budi = Oranye Amber)
            Color gownColor = Edukes.Visuals.Palette.GownDoniSky;
            if (currentCase.Condition == ARKlinikNusantara.Core.PatientCondition.DemamRingan)
                gownColor = Edukes.Visuals.Palette.GownSitiMint;
            else if (currentCase.Condition == ARKlinikNusantara.Core.PatientCondition.KeseleoRingan)
                gownColor = Edukes.Visuals.Palette.GownBudiAmber;

            TintChildRenderer("Torso_Gown", gownColor);
            TintChildRenderer("SleeveL", gownColor);
            TintChildRenderer("SleeveR", gownColor);

            // Rona pipi demam pada Siti
            Color cheekColor = currentCase.Condition == ARKlinikNusantara.Core.PatientCondition.DemamRingan
                ? new Color(0.98f, 0.42f, 0.42f, 1f)
                : new Color(0.96f, 0.65f, 0.62f, 1f);
            TintChildRenderer("CheekL", cheekColor);
            TintChildRenderer("CheekR", cheekColor);
        }

        private void TintChildRenderer(string childName, Color color)
        {
            var obj = FindProp(childName);
            if (obj == null) return;
            var r = obj.GetComponent<Renderer>();
            if (r != null && r.material != null)
            {
                r.material.color = color;
                if (r.material.HasProperty("_BaseColor"))
                {
                    r.material.SetColor("_BaseColor", color);
                }
            }
        }

        private void UpdateVisualPropsForTreatmentStep(ItemData item, string actionId = "")
        {
            if (currentPatientObject == null || currentCase == null) return;

            switch (currentCase.Condition)
            {
                case ARKlinikNusantara.Core.PatientCondition.LukaGores:
                    if (item != null && item.Id == "air_mengalir")
                    {
                        var woundObj = FindProp("Prop_WoundScratch");
                        if (woundObj != null)
                        {
                            var r = woundObj.GetComponent<Renderer>();
                            if (r != null) r.material.color = new Color(0.95f, 0.62f, 0.62f);
                        }
                    }
                    else if (item != null && item.Id == "perban_bersih")
                    {
                        SetPropActive("Prop_WoundScratch", false);
                        SetPropActiveWithPop("Prop_BandageArm");
                    }
                    else if (item != null && item.Id == "plester_cepat")
                    {
                        SetPropActive("Prop_WoundScratch", false);
                        SetPropActiveWithPop("Prop_PlasterArm");
                    }
                    break;

                case ARKlinikNusantara.Core.PatientCondition.DemamRingan:
                    if (item != null && item.Id == "kompres_hangat")
                    {
                        TintChildRenderer("Prop_FeverCoolingPatch", new Color(0.98f, 0.82f, 0.62f, 0.95f));
                        SetPropActiveWithPop("Prop_FeverCoolingPatch");
                    }
                    else if (actionId == "aksi_beri_minum_air" || (item != null && item.Id == "air_mengalir"))
                    {
                        TintChildRenderer("Prop_GingerDrink", new Color(0.55f, 0.88f, 1.0f, 0.92f));
                        SetPropActiveWithPop("Prop_GingerDrink");
                    }
                    break;

                case ARKlinikNusantara.Core.PatientCondition.KeseleoRingan:
                    if (actionId == "aksi_istirahatkan")
                    {
                        var swollenObj = FindProp("Prop_SwollenAnkle");
                        if (swollenObj != null)
                        {
                            swollenObj.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
                        }
                    }
                    else if (item != null && item.Id == "kompres_dingin")
                    {
                        SetPropActive("Prop_SwollenAnkle", false);
                        SetPropActiveWithPop("Prop_IcePackAnkle");
                    }
                    break;
            }
        }

        private void SetPropActive(string propName, bool active)
        {
            var prop = FindProp(propName);
            if (prop != null)
            {
                prop.SetActive(active);
            }
        }

        private void SetPropActiveWithPop(string propName)
        {
            var prop = FindProp(propName);
            if (prop != null)
            {
                prop.SetActive(true);
                Vector3 targetScale = prop.transform.localScale;
                if (targetScale.sqrMagnitude < 0.00001f) targetScale = Vector3.one * 0.1f;
                if (gameObject.activeInHierarchy)
                {
                    StartCoroutine(AnimatePropPopIn(prop.transform, targetScale));
                }
            }
        }

        private IEnumerator AnimatePropPopIn(Transform propTransform, Vector3 finalScale)
        {
            if (propTransform == null) yield break;
            propTransform.localScale = Vector3.zero;
            yield return ARKlinikNusantara.Utilities.Ease.Tween(0.28f, t =>
            {
                if (propTransform != null)
                    propTransform.localScale = Vector3.LerpUnclamped(Vector3.zero, finalScale, t);
            }, ARKlinikNusantara.Utilities.Ease.OutBack);
            if (propTransform != null) propTransform.localScale = finalScale;
        }

        private GameObject FindProp(string propName)
        {
            if (currentPatientObject == null) return null;
            var allChildren = currentPatientObject.GetComponentsInChildren<Transform>(true);
            foreach (var t in allChildren)
            {
                if (t.name == propName) return t.gameObject;
            }
            return null;
        }
        #endregion

        private IEnumerator DelayedCaseCompletedTransition()
        {
            yield return new WaitForSeconds(1.15f);
            if (ARKlinikNusantara.Feedback.FeedbackManager.Instance != null)
            {
                ARKlinikNusantara.Feedback.FeedbackManager.Instance.HideActiveDialog();
            }
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.ChangeState(GameFlowState.CaseCompleted);
            }
        }
    }
}
