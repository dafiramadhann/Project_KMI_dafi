using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ARKlinikNusantara.Managers
{
    /// <summary>
    /// Mode permainan utama dalam AR Klinik Nusantara.
    /// </summary>
    public enum GameMode
    {
        MainMenu,
        ExplorationMode, // Mode Pencarian Bahan Herbal/P3K via AR
        ClinicMode       // Mode Penanganan Pasien via AR
    }

    /// <summary>
    /// Manager sentral untuk mengelola state transisi antar mode/scene.
    /// Bersifat persistent (DontDestroyOnLoad) sehingga aman digunakan di seluruh siklus hidup aplikasi Android.
    /// </summary>
    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        [Header("Konfigurasi Nama Scene")]
        [Tooltip("Nama scene menu utama")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Tooltip("Nama scene mode pencarian bahan via AR")]
        [SerializeField] private string explorationSceneName = "ExplorationScene";

        [Tooltip("Nama scene mode klinik penanganan pasien via AR")]
        [SerializeField] private string clinicSceneName = "ClinicScene";

        [Header("State Aktif")]
        [SerializeField] private GameMode currentMode = GameMode.MainMenu;

        public GameMode CurrentMode => currentMode;

        public event Action<GameMode> OnGameModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Berpindah ke Mode Eksplorasi (Pencarian Bahan Herbal/P3K).
        /// Tombol ini berdiri sendiri dan tidak bergantung pada status mode lain.
        /// </summary>
        public void LoadExplorationMode()
        {
            SetModeAndLoadScene(GameMode.ExplorationMode, explorationSceneName);
        }

        /// <summary>
        /// Berpindah ke Mode Klinik (Penanganan Kasus Pasien).
        /// Tombol ini berdiri sendiri dan langsung dapat diakses tanpa mengunci fitur lain.
        /// </summary>
        public void LoadClinicMode()
        {
            SetModeAndLoadScene(GameMode.ClinicMode, clinicSceneName);
        }

        /// <summary>
        /// Kembali ke menu utama.
        /// </summary>
        public void LoadMainMenu()
        {
            SetModeAndLoadScene(GameMode.MainMenu, mainMenuSceneName);
        }

        private void SetModeAndLoadScene(GameMode targetMode, string targetSceneName)
        {
            currentMode = targetMode;
            OnGameModeChanged?.Invoke(currentMode);

            if (GameFlowManager.Instance != null)
            {
                switch (targetMode)
                {
                    case GameMode.ExplorationMode:
                        GameFlowManager.Instance.ChangeState(GameFlowState.ExplorationMode);
                        return;
                    case GameMode.ClinicMode:
                        GameFlowManager.Instance.ChangeState(GameFlowState.ClinicMode);
                        return;
                    case GameMode.MainMenu:
                        GameFlowManager.Instance.ChangeState(GameFlowState.MainMenu);
                        return;
                }
            }

            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                SceneManager.LoadScene(targetSceneName);
            }
            else
            {
                Debug.Log($"[GameModeManager] Mode beralih ke: {targetMode}");
            }
        }
    }
}
