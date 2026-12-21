using System.Text.Json;

namespace Smartera.Web.Services;

// wwwroot/config.json, read once at start (Unity: StreamingAssets/loginConfig.json). Read without reflection,
// so trimming cannot remove anything it needs. As in Unity, a missing or empty value keeps the default.
public sealed class AppConfig
{
    // M1-1: Unity's AAC client (LoginManager, LoginType.FBKWeb): public, PKCE, no secret.
    public const string DefaultAuthority = "https://aac.platform.smartcommunitylab.it";
    public const string DefaultClientId = "c_ecbded65c1c349fea5b952f8660abba1";
    public const string DefaultScope = "openid profile email";

    public string ApiUrl { get; private init; } = ApiClient.DefaultApiUrl;
    public string Authority { get; private init; } = DefaultAuthority;
    public string ClientId { get; private init; } = DefaultClientId;
    public string Scope { get; private init; } = DefaultScope;

    public static AppConfig Parse(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        string Read(string name, string fallback) =>
            doc.RootElement.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()!.Trim() : fallback;
        return new AppConfig
        {
            ApiUrl = Read("apiUrl", ApiClient.DefaultApiUrl),
            Authority = Read("authority", DefaultAuthority).TrimEnd('/'),
            ClientId = Read("clientId", DefaultClientId),
            Scope = Read("scope", DefaultScope)
        };
    }

    public static async Task<AppConfig> LoadAsync(HttpClient http)
    {
        try
        {
            return Parse(await http.GetStringAsync("config.json"));
        }
        catch (Exception e) when (e is HttpRequestException or JsonException)
        {
            Console.WriteLine($"config.json not read, using defaults: {e.Message}");
            return new AppConfig();
        }
    }
}
