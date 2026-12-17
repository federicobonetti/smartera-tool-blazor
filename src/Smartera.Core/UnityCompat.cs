using System;

// Minimal stand-ins so files shared with Unity stay (almost) identical to their originals.
namespace UnityEngine
{
    public static class Debug
    {
        public static Action<string> Logger = Console.WriteLine;
        public static void Log(object message) => Logger?.Invoke($"{message}");
        public static void LogWarning(object message) => Logger?.Invoke($"[warning] {message}");
        public static void LogError(object message) => Logger?.Invoke($"[error] {message}");
    }

    public static class Random
    {
        private static readonly System.Random Generator = new System.Random();
        public static int Range(int minInclusive, int maxExclusive)
        {
            lock (Generator) return Generator.Next(minInclusive, maxExclusive);
        }
    }

    [Serializable]
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    [Serializable]
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }

    [Serializable]
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public static class ColorUtility
    {
        private static byte Channel(float v) => (byte)Math.Round(Math.Max(0f, Math.Min(1f, v)) * 255f);
        public static string ToHtmlStringRGB(Color c) => $"{Channel(c.r):X2}{Channel(c.g):X2}{Channel(c.b):X2}";
        public static string ToHtmlStringRGBA(Color c) => ToHtmlStringRGB(c) + $"{Channel(c.a):X2}";
    }
}
