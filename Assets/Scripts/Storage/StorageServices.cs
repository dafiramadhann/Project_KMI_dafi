using System;
using System.IO;
using UnityEngine;

namespace ARKlinikNusantara.Storage
{
    /// <summary>
    /// Implementasi penyimpanan berbasis file JSON lokal di Application.persistentDataPath (aman untuk Android).
    /// </summary>
    public class JsonFileStorageService : IStorageService
    {
        private readonly string filePath;

        public JsonFileStorageService(string fileName = "ar_klinik_save.json")
        {
            filePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        public void Save(GameSaveData data)
        {
            try
            {
                data.lastSaveTimestamp = DateTime.UtcNow.ToString("o");
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(filePath, json);
                #if UNITY_EDITOR
                Debug.Log($"[JsonStorage] Data berhasil disimpan ke: {filePath}");
                #endif
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonStorage] Gagal menyimpan file: {ex.Message}");
            }
        }

        public GameSaveData Load()
        {
            try
            {
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                    return data ?? new GameSaveData();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonStorage] Gagal memuat file save, membuat save baru: {ex.Message}");
            }

            return new GameSaveData();
        }

        public void DeleteSave()
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonStorage] Gagal menghapus save file: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Alternatif implementasi penyimpanan cepat menggunakan Unity PlayerPrefs.
    /// </summary>
    public class PlayerPrefsStorageService : IStorageService
    {
        private const string SAVE_KEY = "AR_KLINIK_NUSANTARA_SAVE_DATA";

        public void Save(GameSaveData data)
        {
            data.lastSaveTimestamp = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(SAVE_KEY, json);
            PlayerPrefs.Save();
        }

        public GameSaveData Load()
        {
            if (PlayerPrefs.HasKey(SAVE_KEY))
            {
                string json = PlayerPrefs.GetString(SAVE_KEY);
                try
                {
                    GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                    return data ?? new GameSaveData();
                }
                catch
                {
                    return new GameSaveData();
                }
            }
            return new GameSaveData();
        }

        public void DeleteSave()
        {
            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.Save();
        }
    }
}
