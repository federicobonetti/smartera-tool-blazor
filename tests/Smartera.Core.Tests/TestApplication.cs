using System.Runtime.CompilerServices;

// Lets the Unity tests run unchanged: points streamingAssetsPath at the repo's snapshot of the Unity files (unity-assets).
namespace UnityEngine
{
    public static class Application
    {
        public static string streamingAssetsPath { get; } = Environment.GetEnvironmentVariable("SMARTERA_STREAMING_ASSETS")
            ?? Path.GetFullPath(Path.Combine(SourceFolder(), "../../unity-assets/StreamingAssets"));
        private static string SourceFolder([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
    }
}
