using System.Text.Json;

namespace Smartera.Web.Services;

// wwwroot/config.json, read once at start (Unity: StreamingAssets/loginConfig.json). Read without reflection,
// so trimming cannot remove anything it needs.
public sealed class AppConfig
{
    public string ApiUrl { get; private init; } = ApiClient.DefaultApiUrl;

    public static async Task<AppConfig> LoadAsync(HttpClient http)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync("config.json"));
            string? apiUrl = doc.RootElement.TryGetProperty("apiUrl", out JsonElement value) ? value.GetString() : null;
            // As in Unity, an empty value keeps the default.
            return new AppConfig { ApiUrl = string.IsNullOrWhiteSpace(apiUrl) ? ApiClient.DefaultApiUrl : apiUrl.Trim() };
        }
        catch (Exception e) when (e is HttpRequestException or JsonException)
        {
            Console.WriteLine($"config.json not read, using defaults: {e.Message}");
            return new AppConfig();
        }
    }
}
