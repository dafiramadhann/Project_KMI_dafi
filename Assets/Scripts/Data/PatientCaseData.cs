using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARKlinikNusantara.Data
{
    using ARKlinikNusantara.Core;

    /// <summary>
    /// Struktur data untuk umpan balik edukatif spesifik ketika pemain memilih
    /// bahan atau aksi yang kurang tepat (atau urutan langkah yang belum tepat) pada suatu kasus.
    /// </summary>
    [Serializable]
    public class WrongActionFeedback
    {
        [Tooltip("Bahan yang dipilih secara keliru atau belum sesuai urutan langkah")]
        public ItemData wrongItem;

        [Tooltip("ID aksi non-bahan jika menggunakan aksi klinis pada langkah/kasus yang keliru")]
        public string wrongActionId;

        [Tooltip("Penjelasan edukatif ramah anak SD kelas 4-6 mengapa bahan/aksi ini kurang tepat")]
        [TextArea(2, 4)]
        public string medicalRiskExplanation;
    }

    /// <summary>
    /// Struktur tahapan tindakan berurutan dalam menangani suatu kasus pasien.
    /// Mendukung langkah berbasis bahan (ItemData) maupun langkah aksi langsung ("Istirahatkan", "Beri Minum Air").
    /// </summary>
    [Serializable]
    public class TreatmentStep
    {
        [Tooltip("Deskripsi singkat langkah (Contoh: Langkah 1 - Cuci luka dengan Air Mengalir)")]
        public string stepDescription;

        [Tooltip("ID aksi khusus jika langkah ini berupa aksi langsung (contoh: aksi_istirahatkan, aksi_beri_minum_air)")]
        public string requiredActionId;

        [Tooltip("Label tombol aksi khusus pada UI jika langkah ini berupa aksi langsung")]
        public string requiredActionLabel;

        [Tooltip("Daftar bahan yang valid/diterima untuk menyelesaikan langkah ini")]
        public List<ItemData> acceptedItems = new List<ItemData>();

        [Tooltip("Daftar bahan opsional yang tetap diterima pada langkah ini tanpa memajukan atau menggagalkan langkah")]
        public List<ItemData> optionalAcceptedItems = new List<ItemData>();

        [Tooltip("Umpan balik positif saat bahan opsional dipakai pada langkah ini")]
        [TextArea(1, 3)]
        public string optionalAcceptedFeedback;

        public bool IsActionStep => !string.IsNullOrEmpty(requiredActionId);

        public bool IsItemAccepted(ItemData item)
        {
            return item != null && acceptedItems != null && acceptedItems.Contains(item);
        }

        public bool IsOptionalItemAccepted(ItemData item)
        {
            return item != null && optionalAcceptedItems != null && optionalAcceptedItems.Contains(item);
        }

        public bool IsActionAccepted(string actionId)
        {
            return !string.IsNullOrEmpty(requiredActionId) &&
                   string.Equals(requiredActionId, actionId, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// ScriptableObject satu sumber kebenaran (Single Source of Truth) untuk seluruh teks,
    /// alur langkah tindakan, tanda vital, dialog, dan umpan balik pada skenario kasus pasien.
    /// </summary>
    [CreateAssetMenu(fileName = "NewPatientCase", menuName = "Klinik Nusantara/Patient Case Data", order = 2)]
    public class PatientCaseData : ScriptableObject
    {
        [Header("Identitas Kasus & Pasien")]
        [Tooltip("Judul kasus (Contoh: Kasus 1: Luka Gores di Lengan Kanan)")]
        [SerializeField] private string caseTitle;

        [Tooltip("Nama panggilan anak pasien (Contoh: Doni, Siti, Budi)")]
        [SerializeField] private string patientName;

        [Tooltip("Path sprite avatar pasien di folder Resources (Contoh: Icons/icon_avatar_doni)")]
        [SerializeField] private string avatarResourcePath;

        [Tooltip("Jenis keluhan/kondisi pasien")]
        [SerializeField] private PatientCondition condition;

        [Header("Narasi, Dialog & Pengantar Kasus (Bahasa SD Kelas 4-6)")]
        [Tooltip("Kalimat keluhan langsung pasien pada kartu atas layar klinik")]
        [TextArea(2, 4)]
        [SerializeField] private string patientDialogue;

        [Tooltip("Narasi ringkas kondisi pasien")]
        [TextArea(3, 5)]
        [SerializeField] private string caseNarrative;

        [Tooltip("Cerita penyebab awal kejadian di modal pengantar kasus")]
        [TextArea(2, 4)]
        [SerializeField] private string incidentStory;

        [Tooltip("Daftar misi langkah pertolongan pertama untuk siswa")]
        [TextArea(2, 4)]
        [SerializeField] private string missionChecklist;

        [Header("Tanda Vital & Petunjuk Interaktif per Langkah")]
        [Tooltip("Teks tanda vital & tugas awal sebelum Langkah 1")]
        [TextArea(1, 3)]
        [SerializeField] private string initialVitalSigns;

        [Tooltip("Teks tanda vital & tugas setelah Langkah 1 selesai")]
        [TextArea(1, 3)]
        [SerializeField] private string step1VitalSigns;

        [Tooltip("Teks tanda vital saat seluruh langkah selesai dan pasien pulih")]
        [TextArea(1, 3)]
        [SerializeField] private string completedVitalSigns;

        [Tooltip("Teks panduan banner interaktif untuk Langkah 1")]
        [TextArea(1, 3)]
        [SerializeField] private string step1GuidePrompt;

        [Tooltip("Teks panduan banner interaktif untuk Langkah 2")]
        [TextArea(1, 3)]
        [SerializeField] private string step2GuidePrompt;

        [Tooltip("Teks panduan banner interaktif saat pasien sudah sembuh")]
        [TextArea(1, 3)]
        [SerializeField] private string completedGuidePrompt;

        [Tooltip("Teks hasil pemeriksaan saat titik keluhan (hotspot) disentuh tanpa alat")]
        [TextArea(2, 3)]
        [SerializeField] private string examinationTip;

        [Header("Aset Pasien 3D")]
        [Tooltip("Prefab model/tempat tidur pasien untuk AR Tabletop")]
        [SerializeField] private GameObject patientPrefab;

        [Header("Urutan Langkah Penanganan yang Benar")]
        [Tooltip("Urutan langkah pertolongan pertama yang wajib diikuti secara berurutan")]
        [SerializeField] private List<TreatmentStep> requiredTreatmentSteps = new List<TreatmentStep>();

        [Header("Umpan Balik Spesifik untuk Setiap Bahan & Aksi (Tanpa Fallback Generik)")]
        [Tooltip("Daftar respons edukatif spesifik untuk seluruh 10 bahan dan aksi pada kasus ini")]
        [SerializeField] private List<WrongActionFeedback> wrongActionFeedbacks = new List<WrongActionFeedback>();

        [Header("Catatan Penyelesaian & Verifikasi Guru")]
        [Tooltip("Pesan edukasi 'Di Dunia Nyata' ketika seluruh langkah penanganan selesai dengan benar")]
        [TextArea(2, 4)]
        [SerializeField] private string correctCompletionNote;

        [Tooltip("Ringkasan materi kasus dalam bahasa anak SD kelas 4-6")]
        [TextArea(2, 4)]
        [SerializeField] private string ageLevelText;

        [Tooltip("Referensi sumber resmi (diisi sendiri oleh pengguna/guru; kosongkan secara default)")]
        [SerializeField] private string sourceReference = "";

        [Tooltip("Status verifikasi konten oleh guru UKS / pembina PMI")]
        [SerializeField] private VerificationStatus verificationStatus = VerificationStatus.Belum;

        // Public Getters
        public string CaseId => condition == PatientCondition.LukaGores ? "kasus_luka_gores"
                              : condition == PatientCondition.DemamRingan ? "kasus_demam_ringan"
                              : "kasus_keseleo_ringan";
        public string CaseTitle => caseTitle;
        public string PatientName => patientName;
        public string AvatarResourcePath => avatarResourcePath;
        public PatientCondition Condition => condition;
        public string PatientDialogue => patientDialogue;
        public string CaseNarrative => caseNarrative;
        public string IncidentStory => incidentStory;
        public string MissionChecklist => missionChecklist;
        public string InitialVitalSigns => initialVitalSigns;
        public string Step1VitalSigns => step1VitalSigns;
        public string CompletedVitalSigns => completedVitalSigns;
        public string Step1GuidePrompt => step1GuidePrompt;
        public string Step2GuidePrompt => step2GuidePrompt;
        public string CompletedGuidePrompt => completedGuidePrompt;
        public string ExaminationTip => examinationTip;
        public GameObject PatientPrefab => patientPrefab;
        public IReadOnlyList<TreatmentStep> RequiredTreatmentSteps => requiredTreatmentSteps;
        public IReadOnlyList<WrongActionFeedback> WrongActionFeedbacks => wrongActionFeedbacks;
        public string CorrectCompletionNote => correctCompletionNote;
        public string AgeLevelText => ageLevelText;
        public string SourceReference => sourceReference;
        public VerificationStatus VerificationStatus => verificationStatus;

        /// <summary>
        /// Mengecek apakah bahan yang dipilih pemain sesuai untuk tahapan (stepIndex) saat ini.
        /// </summary>
        public bool IsStepCorrect(int stepIndex, ItemData chosenItem)
        {
            if (stepIndex < 0 || stepIndex >= requiredTreatmentSteps.Count)
                return false;

            return requiredTreatmentSteps[stepIndex].IsItemAccepted(chosenItem);
        }

        /// <summary>
        /// Mengecek apakah bahan termasuk langkah opsional yang diizinkan pada stepIndex saat ini
        /// (tidak menggagalkan siswa dan tidak menandai langkah utama selesai sebelum bahan utama diberikan).
        /// </summary>
        public bool IsOptionalItemAllowed(int stepIndex, ItemData chosenItem, out string optionalFeedback)
        {
            optionalFeedback = string.Empty;
            if (chosenItem == null || stepIndex < 0 || stepIndex >= requiredTreatmentSteps.Count)
                return false;

            var step = requiredTreatmentSteps[stepIndex];
            if (step != null && step.IsOptionalItemAccepted(chosenItem))
            {
                optionalFeedback = step.optionalAcceptedFeedback;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Mengecek apakah aksi langsung yang dipilih pemain sesuai untuk tahapan (stepIndex) saat ini.
        /// </summary>
        public bool IsActionStepCorrect(int stepIndex, string actionId)
        {
            if (stepIndex < 0 || stepIndex >= requiredTreatmentSteps.Count)
                return false;

            return requiredTreatmentSteps[stepIndex].IsActionAccepted(actionId);
        }

        /// <summary>
        /// Mengambil pesan edukatif spesifik ketika pemain memilih bahan yang salah atau belum sesuai urutan.
        /// Seluruh kombinasi (10 bahan x 3 kasus) didefinisikan secara eksplisit di wrongActionFeedbacks.
        /// </summary>
        public string GetWrongActionFeedback(ItemData chosenItem)
        {
            if (chosenItem == null) return string.Empty;

            for (int i = 0; i < wrongActionFeedbacks.Count; i++)
            {
                var entry = wrongActionFeedbacks[i];
                if (entry != null && entry.wrongItem != null &&
                    (entry.wrongItem == chosenItem || entry.wrongItem.Id == chosenItem.Id))
                {
                    return entry.medicalRiskExplanation;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Mengambil pesan edukatif spesifik ketika pemain menekan tombol aksi pada kasus atau langkah yang salah.
        /// </summary>
        public string GetWrongActionByIdFeedback(string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) return string.Empty;

            for (int i = 0; i < wrongActionFeedbacks.Count; i++)
            {
                var entry = wrongActionFeedbacks[i];
                if (entry != null && !string.IsNullOrEmpty(entry.wrongActionId) &&
                    string.Equals(entry.wrongActionId, actionId, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.medicalRiskExplanation;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Mengambil teks tanda vital sesuai langkah saat ini dari ScriptableObject.
        /// </summary>
        public string GetVitalSignsForStep(int stepIndex)
        {
            if (stepIndex <= 0) return initialVitalSigns;
            if (stepIndex == 1) return step1VitalSigns;
            return completedVitalSigns;
        }

        /// <summary>
        /// Mengambil teks panduan banner sesuai langkah saat ini dari ScriptableObject.
        /// </summary>
        public string GetGuidePromptForStep(int stepIndex)
        {
            if (stepIndex <= 0) return step1GuidePrompt;
            if (stepIndex == 1) return step2GuidePrompt;
            return completedGuidePrompt;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Helper khusus Editor untuk mengisi data kasus awal (Seed Data) secara lengkap.
        /// </summary>
        public void SetCaseData(
            string caseTitle,
            string patientName,
            string avatarResourcePath,
            PatientCondition condition,
            string patientDialogue,
            string caseNarrative,
            string incidentStory,
            string missionChecklist,
            string initialVitalSigns,
            string step1VitalSigns,
            string completedVitalSigns,
            string step1GuidePrompt,
            string step2GuidePrompt,
            string completedGuidePrompt,
            string examinationTip,
            List<TreatmentStep> steps,
            List<WrongActionFeedback> wrongFeedbacks,
            string completionNote,
            string ageLevelText,
            string sourceReference = "",
            VerificationStatus verificationStatus = VerificationStatus.Belum)
        {
            this.caseTitle = caseTitle;
            this.patientName = patientName;
            this.avatarResourcePath = avatarResourcePath;
            this.condition = condition;
            this.patientDialogue = patientDialogue;
            this.caseNarrative = caseNarrative;
            this.incidentStory = incidentStory;
            this.missionChecklist = missionChecklist;
            this.initialVitalSigns = initialVitalSigns;
            this.step1VitalSigns = step1VitalSigns;
            this.completedVitalSigns = completedVitalSigns;
            this.step1GuidePrompt = step1GuidePrompt;
            this.step2GuidePrompt = step2GuidePrompt;
            this.completedGuidePrompt = completedGuidePrompt;
            this.examinationTip = examinationTip;
            this.requiredTreatmentSteps = steps;
            this.wrongActionFeedbacks = wrongFeedbacks;
            this.correctCompletionNote = completionNote;
            this.ageLevelText = ageLevelText;
            this.sourceReference = sourceReference ?? "";
            this.verificationStatus = verificationStatus;
        }
#endif
    }
}
