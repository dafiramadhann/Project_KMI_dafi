using UnityEngine;

namespace ARKlinikNusantara.Utilities
{
    /// <summary>
    /// Utility haptic feedback ringan untuk smartphone (Android/iOS):
    /// - Sentuhan tombol UI: subtle tick (15ms).
    /// - Tindakan benar / item terkumpul: success pulse.
    /// - Peringatan / kesalahan tindakan: warning pulse.
    /// Aman dan bebas alokasi GC (no-op di PC / Editor).
    /// </summary>
    public static class MobileHapticFeedback
    {
        public static void TriggerSelectionClick()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null && vibrator.Call<bool>("hasVibrator"))
                    {
                        using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                        {
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", 18L, 70))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                    }
                }
            }
            catch { }
#endif
        }

        public static void TriggerSuccess()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null && vibrator.Call<bool>("hasVibrator"))
                    {
                        using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                        {
                            long[] timings = new long[] { 0, 30, 60, 45 };
                            int[] amplitudes = new int[] { 0, 100, 0, 160 };
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                    }
                }
            }
            catch { }
#endif
        }

        public static void TriggerWarning()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null && vibrator.Call<bool>("hasVibrator"))
                    {
                        using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                        {
                            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", 80L, 120))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                    }
                }
            }
            catch { }
#endif
        }
    }
}
