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

    public static void Tick() => HapticSelection();
    public static void Light() => HapticImpact(0);
    public static void Medium() => HapticImpact(1);
    public static void Soft() => HapticImpact(3);
    public static void Success() => HapticNotification(0);
    public static void Error() => HapticNotification(2);
}
