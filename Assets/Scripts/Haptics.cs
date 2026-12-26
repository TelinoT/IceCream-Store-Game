using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Small taps on the iPhone. Does nothing on other devices.
public static class Haptics
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void HapticImpact(int style);
    [DllImport("__Internal")] private static extern void HapticNotification(int type);
    [DllImport("__Internal")] private static extern void HapticSelection();
#else
    private static void HapticImpact(int style) { }
    private static void HapticNotification(int type) { }
    private static void HapticSelection() { }
#endif

    public const string OffKey = "VibrationOff";

    public static bool IsOn
    {
        get => PlayerPrefs.GetInt(OffKey, 0) == 0;
        set { PlayerPrefs.SetInt(OffKey, value ? 0 : 1); PlayerPrefs.Save(); }
    }

    private static void Impact(int style) { if (IsOn) HapticImpact(style); }
    private static void Notify(int type) { if (IsOn) HapticNotification(type); }

    public static void Tick() { if (IsOn) HapticSelection(); }
    public static void Light() => Impact(0);
    public static void Medium() => Impact(1);
    public static void Soft() => Impact(3);
    public static void Success() => Notify(0);
    public static void Error() => Notify(2);
}
