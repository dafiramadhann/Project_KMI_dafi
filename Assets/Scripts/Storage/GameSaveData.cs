using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARKlinikNusantara.Storage
{
    /// <summary>
    /// Struktur data serializable untuk metrik pelaporan dampak edukasi dan kesehatan (SDG 3 & SDG 4).
    /// </summary>
    [Serializable]
    public class SDGMetricsData
    {
        [Tooltip("Jumlah bahan/item edukasi unik yang telah ditemukan dan dipelajari")]
        public int itemsDiscovered;

        [Tooltip("Jumlah kasus pasien yang diselesaikan sesuai panduan standar tanpa kesalahan fatal")]
        public int casesHandledCorrectly;

        [Tooltip("Total tindakan/langkah pengobatan yang benar yang dilakukan")]
        public int totalCorrectActions;

        [Tooltip("Total tindakan/langkah pengobatan yang salah yang dilakukan")]
        public int totalMistakesMade;

        [Tooltip("Persentase kepatuhan prosedur yang benar (0.0 - 100.0%)")]
        public float correctProcedureRate;

        [Tooltip("Jumlah kasus di mana pemain mengenali kapan harus merujuk pasien ke fasilitas kesehatan (SDG 3)")]
        public int referralCasesRecognized;

        public void RecalculateRate()
        {
            int totalAttempts = totalCorrectActions + totalMistakesMade;
            if (totalAttempts > 0)
            {
                correctProcedureRate = Mathf.Round(((float)totalCorrectActions / totalAttempts) * 100f * 10f) / 10f;
            }
            else
            {
                correctProcedureRate = 0f;
            }
        }
    }

    /// <summary>
    /// Root data yang disimpan ke penyimpanan lokal (JSON / PlayerPrefs).
    /// </summary>
    [Serializable]
    public class GameSaveData
    {
        public int saveSchemaVersion = 2;
        public List<string> discoveredItemIds = new List<string>();
        public SDGMetricsData metrics = new SDGMetricsData();
        public List<ActionMistakeEntry> loggedMistakes = new List<ActionMistakeEntry>();
        public float totalPlayTimeSeconds = 0f;
        public string lastSaveTimestamp = "";

        public GameSaveData()
        {
            saveSchemaVersion = 2;
            discoveredItemIds = new List<string>();
            metrics = new SDGMetricsData();
            loggedMistakes = new List<ActionMistakeEntry>();
            totalPlayTimeSeconds = 0f;
            lastSaveTimestamp = DateTime.UtcNow.ToString("o");
        }
    }

    /// <summary>
    /// Kontrak interface penyimpanan modular (dapat dialihkan antara PlayerPrefs atau JSON File).
    /// </summary>
    public interface IStorageService
    {
        void Save(GameSaveData data);
        GameSaveData Load();
        void DeleteSave();
    }
}
