using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARKlinikNusantara.Managers
{
    using ARKlinikNusantara.Data;
    using ARKlinikNusantara.Storage;

    /// <summary>
    /// Manager utama untuk inventori ensiklopedia dan pencatatan metrik capaian SDG (SDG 3 & SDG 4).
    /// Bersifat independen dari sistem stok (bahan tidak dibatasi jumlahnya, status terbuka berfungsi membuka ensiklopedia).
    /// Mendukung penyimpanan otomatis ke JSON atau PlayerPrefs.
    /// </summary>
    public class InventoryEncyclopediaManager : MonoBehaviour
    {
        public static InventoryEncyclopediaManager Instance { get; private set; }

        public enum StorageBackend
        {
            JsonFile,
            PlayerPrefs
        }

        [Header("Pilihan Sistem Penyimpanan")]
        [SerializeField] private StorageBackend storageBackend = StorageBackend.JsonFile;

        [Header("Katalog Database Master (ScriptableObjects)")]
        [Tooltip("Daftar seluruh ItemData yang terdaftar dalam game")]
        [SerializeField] private List<ItemData> allAvailableItems = new List<ItemData>();

        // Cache runtime untuk akses cepat berdasarkan ID
        private readonly Dictionary<string, ItemData> itemLookup = new Dictionary<string, ItemData>();
        private readonly HashSet<string> discoveredItemSet = new HashSet<string>();

        private IStorageService storageService;
        private GameSaveData activeSaveData;

        #region Events untuk UI & Audio
        public event Action<ItemData> OnItemDiscovered;
        public event Action<SDGMetricsData> OnMetricsUpdated;
        #endregion

        #region Properties
        public SDGMetricsData Metrics => activeSaveData?.metrics ?? new SDGMetricsData();
        public IReadOnlyList<ItemData> AllAvailableItems => allAvailableItems;
        public IReadOnlyList<ActionMistakeEntry> LoggedMistakes => activeSaveData?.loggedMistakes ?? new List<ActionMistakeEntry>();
        public float CurrentSessionPlayTimeSeconds => currentSessionPlayTimeSeconds;
        public float TotalPlayTimeSeconds => activeSaveData != null ? activeSaveData.totalPlayTimeSeconds + sessionTimer : sessionTimer;
        #endregion

        private float currentSessionPlayTimeSeconds = 0f;
        private float sessionTimer = 0f;

        private void Update()
        {
            // Hitung waktu hanya saat bermain aktif di Mode Cari Bahan / Mode Klinik dan aplikasi fokus (bukan idle menu/jeda)
            if (!Application.isFocused || Time.timeScale <= 0f) return;

            var flow = GameFlowManager.Instance;
            if (flow == null) return;

            if (flow.CurrentState == GameFlowState.ExplorationMode || flow.CurrentState == GameFlowState.ClinicMode)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                currentSessionPlayTimeSeconds += dt;
                sessionTimer += dt;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeStorage();
            BuildItemLookup();
            LoadData();
        }

        private void InitializeStorage()
        {
            if (storageBackend == StorageBackend.JsonFile)
            {
                storageService = new JsonFileStorageService();
            }
            else
            {
                storageService = new PlayerPrefsStorageService();
            }
        }

        private void BuildItemLookup()
        {
            itemLookup.Clear();
            foreach (var item in allAvailableItems)
            {
                if (item != null && !string.IsNullOrEmpty(item.Id))
                {
                    if (!itemLookup.ContainsKey(item.Id))
                    {
                        itemLookup.Add(item.Id, item);
                    }
                    else
                    {
                        Debug.LogWarning($"[InventoryManager] Ditemukan ID ganda pada item: {item.Id}");
                    }
                }
            }
        }

        #region Data Persistence
        public void LoadData()
        {
            activeSaveData = storageService.Load();
            discoveredItemSet.Clear();

            // Migrasi skema lama agar akumulasi waktu idle antar-sesi lama tidak terbawa
            if (activeSaveData.saveSchemaVersion < 2)
            {
                activeSaveData.totalPlayTimeSeconds = 0f;
                activeSaveData.saveSchemaVersion = 2;
            }

            if (activeSaveData.discoveredItemIds != null)
            {
                foreach (var id in activeSaveData.discoveredItemIds)
                {
                    discoveredItemSet.Add(id);
                }
            }

            // Sinkronisasi metrik jumlah item terbuka
            activeSaveData.metrics.itemsDiscovered = discoveredItemSet.Count;
            activeSaveData.metrics.RecalculateRate();
        }

        public void SaveData()
        {
            if (activeSaveData == null) return;

            activeSaveData.discoveredItemIds = new List<string>(discoveredItemSet);
            activeSaveData.metrics.itemsDiscovered = discoveredItemSet.Count;
            activeSaveData.metrics.RecalculateRate();

            activeSaveData.totalPlayTimeSeconds += sessionTimer;
            sessionTimer = 0f; // Reset buffer session

            storageService.Save(activeSaveData);
            OnMetricsUpdated?.Invoke(activeSaveData.metrics);
        }

        public void ResetAllProgress()
        {
            storageService.DeleteSave();
            activeSaveData = new GameSaveData();
            discoveredItemSet.Clear();
            currentSessionPlayTimeSeconds = 0f;
            sessionTimer = 0f;
            SaveData();
            Debug.Log("[InventoryManager] Seluruh progres pemain berhasil di-reset.");
        }
        #endregion

        #region Discovery & Encyclopedia
        /// <summary>
        /// Menandai bahwa bahan tertentu telah ditemukan (misalnya saat discan via AR di kelas/lingkungan sekolah).
        /// Membuka ensiklopedia terkait bahan tersebut secara permanen.
        /// </summary>
        public bool DiscoverItem(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.Id)) return false;
            return DiscoverItem(item.Id);
        }

        public bool DiscoverItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;

            if (!discoveredItemSet.Contains(itemId))
            {
                discoveredItemSet.Add(itemId);
                SaveData();

                if (itemLookup.TryGetValue(itemId, out var itemData))
                {
                    OnItemDiscovered?.Invoke(itemData);
                }

                return true; // Berhasil membuka item baru
            }

            return false; // Item sudah pernah ditemukan sebelumnya
        }

        /// <summary>
        /// Mengecek apakah suatu item sudah pernah ditemukan dan terbuka di ensiklopedia.
        /// </summary>
        public bool IsItemDiscovered(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return discoveredItemSet.Contains(itemId);
        }

        public bool IsItemDiscovered(ItemData item)
        {
            if (item == null) return false;
            return IsItemDiscovered(item.Id);
        }

        /// <summary>
        /// Mengambil daftar semua item yang sudah terbuka di ensiklopedia pemain.
        /// </summary>
        public List<ItemData> GetDiscoveredItems()
        {
            var list = new List<ItemData>();
            foreach (var id in discoveredItemSet)
            {
                if (itemLookup.TryGetValue(id, out var item))
                {
                    list.Add(item);
                }
            }
            return list;
        }
        #endregion

        #region SDG Metrics Reporting (SDG 3 & SDG 4)
        /// <summary>
        /// Mencatat keberhasilan penyelesaian suatu kasus pertolongan pertama secara tepat.
        /// </summary>
        public void RecordCaseCompleted(bool completedCorrectly)
        {
            if (completedCorrectly)
            {
                activeSaveData.metrics.casesHandledCorrectly++;
            }
            SaveData();
        }

        /// <summary>
        /// Mencatat aksi tindakan pengobatan (benar atau salah) untuk menghitung correctProcedureRate.
        /// </summary>
        public void RecordTreatmentAction(bool isCorrectStep, string itemName = "", string conditionName = "", string riskExplanation = "")
        {
            if (isCorrectStep)
            {
                activeSaveData.metrics.totalCorrectActions++;
            }
            else
            {
                activeSaveData.metrics.totalMistakesMade++;

                // Catat daftar kesalahan spesifik untuk evaluasi guru
                if (!string.IsNullOrEmpty(itemName))
                {
                    if (activeSaveData.loggedMistakes == null)
                    {
                        activeSaveData.loggedMistakes = new List<ActionMistakeEntry>();
                    }

                    var existing = activeSaveData.loggedMistakes.Find(m => m.itemName == itemName && m.conditionName == conditionName);
                    if (existing != null)
                    {
                        existing.count++;
                    }
                    else
                    {
                        activeSaveData.loggedMistakes.Add(new ActionMistakeEntry(itemName, conditionName, riskExplanation));
                    }
                }
            }

            SaveData();
        }

        /// <summary>
        /// Mencatat pemahaman siswa ketika mengenali bahwa kondisi pasien memerlukan rujukan ke Puskesmas/Dokter (SDG 3).
        /// </summary>
        public void RecordReferralRecognized()
        {
            activeSaveData.metrics.referralCasesRecognized++;
            SaveData();
        }
        #endregion

        #region Helper Lookup
        public ItemData GetItemById(string itemId)
        {
            if (itemLookup.TryGetValue(itemId, out var item))
            {
                return item;
            }
            return null;
        }
        #endregion

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveData();
            }
        }

        private void OnApplicationQuit()
        {
            SaveData();
        }
    }
}
