using System.Text.Json;

namespace Smartera.Web.Services;

// M1-1: what the app takes from the login library's signed-in user.
public static class OidcUser
{
    // The library (oidc-client) keeps the user in sessionStorage under this key.
    public static string StorageKey(AppConfig config) => $"oidc.user:{config.Authority}:{config.ClientId}";

    // The API takes the id_token as its Bearer token, as in Unity (API.cs). Null when the stored user has none.
    public static string? IdToken(string? storedUser)
    {
        if (string.IsNullOrWhiteSpace(storedUser)) return null;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(storedUser);
            return doc.RootElement.TryGetProperty("id_token", out JsonElement token) && token.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(token.GetString()) ? token.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // The account name is the email, as in Unity (LoginManager.GetEmail): the stored user's profile.email. Null without one.
    public static string? Email(string? storedUser)
    {
        if (string.IsNullOrWhiteSpace(storedUser)) return null;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(storedUser);
            return doc.RootElement.TryGetProperty("profile", out JsonElement profile) && profile.ValueKind == JsonValueKind.Object
                && profile.TryGetProperty("email", out JsonElement email) && email.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(email.GetString()) ? email.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // AAC's end-session address (discovery: end_session_endpoint), back to the login page afterwards.
    public static string EndSessionUrl(AppConfig config, string? idToken, Uri loginPage)
    {
        string url = $"{config.Authority}/endsession?client_id={Uri.EscapeDataString(config.ClientId)}"
            + $"&post_logout_redirect_uri={Uri.EscapeDataString(loginPage.AbsoluteUri)}";
        return string.IsNullOrEmpty(idToken) ? url : url + $"&id_token_hint={Uri.EscapeDataString(idToken)}";
    }
}
