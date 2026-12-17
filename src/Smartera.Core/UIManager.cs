using System;
using UnityEngine;

// What the shared logic needs from the UI; the app subscribes to it.
public static class UIManager
{
    public static event Action<string> NotificationRequested;
    // Unity's ColorManager palette; only "purple" (the report's chips) is used by the shared logic.
    public static Func<string, Color> ColorProvider = name => name == "purple" ? new Color(0.6901961f, 0.33333334f, 1f) : default;
    public static void ShowNotification(string text) => NotificationRequested?.Invoke(text);
    public static Color GetColor(string name) => ColorProvider(name);
}
