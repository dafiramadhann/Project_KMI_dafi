#if UNITY_EDITOR_WIN
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menyembunyikan jendela console prompt hitam (conhost.exe) yang muncul di Windows 10/11
/// saat Unity atau worker proses berjalan.
/// AMAN: Melindungi jendela GUI Unity Editor utama agar tidak tersentuh sama sekali.
/// </summary>
public static class ConsoleWindowHider
{
    private const int SW_HIDE = 0;
    private const int STD_INPUT_HANDLE = -10;
    private const uint ENABLE_QUICK_EDIT_MODE = 0x0040;
    private const uint ENABLE_EXTENDED_FLAGS = 0x0080;
    private const uint WM_KEYDOWN = 0x0100;
    private const uint WM_KEYUP = 0x0101;
    private const int VK_RETURN = 0x0D;
    private const int VK_ESCAPE = 0x1B;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [InitializeOnLoadMethod]
    private static void OnEditorLoad()
    {
        // Periksa dan sembunyikan jendela hitam secara berkala yang aman
        EditorApplication.delayCall += () =>
        {
            HideAllConsoleWindows();
        };

        EditorApplication.update += PeriodicCheck;
    }

    private static double _lastCheckTime = 0;
    private static void PeriodicCheck()
    {
        // Periksa setiap 3 detik tanpa membebani sistem
        if (EditorApplication.timeSinceStartup - _lastCheckTime > 3.0)
        {
            _lastCheckTime = EditorApplication.timeSinceStartup;
            HideAllConsoleWindows();
        }
    }

    [MenuItem("UKS/Sembunyikan Jendela Terminal Hitam", false, 90)]
    public static void ManualHide()
    {
        DisableQuickEdit();
        int hiddenCount = HideAllConsoleWindows();
        UnityEngine.Debug.Log($"[ConsoleWindowHider] Selesai membersihkan. {hiddenCount} jendela terminal disembunyikan/dibersihkan.");
    }

    [MenuItem("UKS/Diagnosa Semua Jendela", false, 91)]
    public static string DumpWindows()
    {
        var sb = new StringBuilder();
        var sbClass = new StringBuilder(512);
        var sbTitle = new StringBuilder(512);

        EnumWindows((hWnd, lParam) =>
        {
            try
            {
                if (IsWindowVisible(hWnd))
                {
                    sbClass.Clear();
                    GetClassName(hWnd, sbClass, 512);
                    string className = sbClass.ToString();

                    sbTitle.Clear();
                    GetWindowText(hWnd, sbTitle, 512);
                    string title = sbTitle.ToString();

                    uint pid = 0;
                    GetWindowThreadProcessId(hWnd, out pid);

                    if (title.Length > 0 || className.IndexOf("Console", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sb.AppendLine($"HWND={hWnd}, PID={pid}, Class={className}, Title='{title}'");
                    }
                }
            }
            catch { }
            return true;
        }, IntPtr.Zero);

        string result = sb.ToString();
        UnityEngine.Debug.Log($"[DumpWindows]\n{result}");
        return result;
    }
    // (ManualHide is defined above)

    public static void DisableQuickEdit()
    {
        try
        {
            IntPtr stdIn = GetStdHandle(STD_INPUT_HANDLE);
            if (stdIn != IntPtr.Zero && stdIn != new IntPtr(-1))
            {
                if (GetConsoleMode(stdIn, out uint mode))
                {
                    mode &= ~ENABLE_QUICK_EDIT_MODE;
                    mode |= ENABLE_EXTENDED_FLAGS;
                    SetConsoleMode(stdIn, mode);
                }
            }
        }
        catch { }
    }

    public static int HideAllConsoleWindows()
    {
        int hiddenCount = 0;
        try
        {
            IntPtr mainEditorHwnd = Process.GetCurrentProcess().MainWindowHandle;
            int currentPid = Process.GetCurrentProcess().Id;

            var sbClass = new StringBuilder(512);
            var sbTitle = new StringBuilder(512);

            EnumWindows((hWnd, lParam) =>
            {
                try
                {
                    // KEAMANAN UTAMA: Jangan pernah sentuh MainWindowHandle milik Unity
                    if (hWnd == mainEditorHwnd)
                        return true;

                    if (IsWindowVisible(hWnd))
                    {
                        sbClass.Clear();
                        GetClassName(hWnd, sbClass, 512);
                        string className = sbClass.ToString();

                        sbTitle.Clear();
                        GetWindowText(hWnd, sbTitle, 512);
                        string title = sbTitle.ToString();

                        // KEAMANAN KEDUA: Jangan sentuh jendela GUI Unity (UnityContainerWndClass dll)
                        if (className.IndexOf("Unity", StringComparison.OrdinalIgnoreCase) >= 0 && className != "ConsoleWindowClass")
                            return true;

                        // KEAMANAN KETIGA: Jika judul jendela berisi nama project, ini adalah editor utama
                        if (title.IndexOf("Project_KMI_dafi", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;

                        bool isConsole = (className == "ConsoleWindowClass");
                        bool isUnityWorkerConsole = title.IndexOf("Unity.exe", StringComparison.OrdinalIgnoreCase) >= 0 
                                                 || title.IndexOf("AssetImportWorker", StringComparison.OrdinalIgnoreCase) >= 0
                                                 || title.StartsWith("Select C:\\Program Files\\Unity", StringComparison.OrdinalIgnoreCase);

                        if (isConsole || isUnityWorkerConsole)
                        {
                            // Jika jendela terjebak dalam mode "Select" (QuickEdit Windows yang membekukan proses),
                            // kirim tombol Escape / Enter agar unfreeze
                            if (title.StartsWith("Select ", StringComparison.OrdinalIgnoreCase))
                            {
                                PostMessage(hWnd, WM_KEYDOWN, (IntPtr)VK_ESCAPE, IntPtr.Zero);
                                PostMessage(hWnd, WM_KEYUP, (IntPtr)VK_ESCAPE, IntPtr.Zero);
                                PostMessage(hWnd, WM_KEYDOWN, (IntPtr)VK_RETURN, IntPtr.Zero);
                                PostMessage(hWnd, WM_KEYUP, (IntPtr)VK_RETURN, IntPtr.Zero);
                            }

                            ShowWindow(hWnd, SW_HIDE);
                            hiddenCount++;
                        }
                    }
                }
                catch { }
                return true;
            }, IntPtr.Zero);
        }
        catch { }

        return hiddenCount;
    }
}
#endif
