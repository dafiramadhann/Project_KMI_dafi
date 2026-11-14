using System;
using System.Collections.Generic;

namespace ARKlinikNusantara.Storage
{
    /// <summary>
    /// Catatan satu jenis kesalahan tindakan medis yang dilakukan siswa selama sesi permainan.
    /// </summary>
    [Serializable]
    public class ActionMistakeEntry
    {
        public string itemName;
        public string conditionName;
        public string riskExplanation;
        public int count;

        public ActionMistakeEntry() { }

        public ActionMistakeEntry(string item, string condition, string risk)
        {
            itemName = item;
            conditionName = condition;
            riskExplanation = risk;
            count = 1;
        }
    }

    /// <summary>
    /// Model data laporan evaluasi lengkap yang diekspor ke file JSON lokal untuk guru/evaluator.
    /// </summary>
    [Serializable]
    public class TeacherSessionReport
    {
        public string reportId;
        public string studentOrClassLabel;
        public string sessionTimestamp;
        public string totalPlayTimeFormatted;
        public float totalPlayTimeSeconds;

        // Metrik SDG 4 (Pendidikan Berkualitas)
        public int itemsDiscovered;
        public int totalItemsInGame;
        public float encyclopediaCompletionPercentage;

        // Metrik SDG 3 (Kesehatan yang Baik)
        public int casesHandledCorrectly;
        public int totalCorrectActions;
        public int totalMistakesMade;
        public float correctProcedureRate;
        public int referralCasesRecognized;

        // Daftar detail kesalahan penanganan medis
        public List<ActionMistakeEntry> loggedMistakes = new List<ActionMistakeEntry>();
    }
}
