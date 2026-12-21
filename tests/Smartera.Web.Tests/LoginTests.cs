using Smartera.Web.Services;

// M1-1: the login settings in config.json and what the app takes from the login library's signed-in user.
public class LoginTests
{
    [Test]
    public void ConfigDefaultsToUnitysAacClient()
    {
        AppConfig config = AppConfig.Parse("{}");
        Assert.That((config.Authority, config.ClientId, config.Scope),
            Is.EqualTo(("https://aac.platform.smartcommunitylab.it", "c_ecbded65c1c349fea5b952f8660abba1", "openid profile email")));
    }

    [Test]
    public void ConfigValuesReplaceTheDefaults()
    {
        AppConfig config = AppConfig.Parse("""{ "authority": " https://id.example/ ", "clientId": "x", "scope": "openid", "apiUrl": "" }""");
        Assert.That((config.Authority, config.ClientId, config.Scope, config.ApiUrl),
            Is.EqualTo(("https://id.example", "x", "openid", ApiClient.DefaultApiUrl)), "trimmed, no final slash; empty keeps the default");
    }

    [Test]
    public void TheShippedConfigNamesTheAacClient()
    {
        string file = Path.Combine(NUnit.Framework.TestContext.CurrentContext.TestDirectory, "../../../../../src/Smartera.Web/wwwroot/config.json");
        AppConfig config = AppConfig.Parse(File.ReadAllText(file));
        Assert.That((config.Authority, config.ClientId), Is.EqualTo((AppConfig.DefaultAuthority, AppConfig.DefaultClientId)));
    }

    [Test]
    public void StorageKeyIsTheLibrarys() =>
        Assert.That(OidcUser.StorageKey(AppConfig.Parse("{}")),
            Is.EqualTo("oidc.user:https://aac.platform.smartcommunitylab.it:c_ecbded65c1c349fea5b952f8660abba1"));

    [TestCase("""{"id_token":"abc","access_token":"def"}""", "abc")]
    [TestCase("""{"access_token":"def"}""", null)]
    [TestCase("""{"id_token":""}""", null)]
    [TestCase("not json", null)]
    [TestCase(null, null)]
    public void IdTokenComesFromTheStoredUser(string? stored, string? expected) => Assert.That(OidcUser.IdToken(stored), Is.EqualTo(expected));

    [TestCase("""{"profile":{"email":"a@b.c","sub":"1"}}""", "a@b.c")]
    [TestCase("""{"profile":{"sub":"1"}}""", null)]
    [TestCase("""{"email":"a@b.c"}""", null)]
    [TestCase("not json", null)]
    [TestCase(null, null)]
    public void EmailIsTheAccountName(string? stored, string? expected) => Assert.That(OidcUser.Email(stored), Is.EqualTo(expected));

    [Test]
    public void EndSessionGoesBackToTheLoginPage()
    {
        AppConfig config = AppConfig.Parse("{}");
        Assert.That(OidcUser.EndSessionUrl(config, "t.k", new Uri("https://smartera.smartcommunitylab.it/login")), Is.EqualTo(
            "https://aac.platform.smartcommunitylab.it/endsession?client_id=c_ecbded65c1c349fea5b952f8660abba1"
            + "&post_logout_redirect_uri=https%3A%2F%2Fsmartera.smartcommunitylab.it%2Flogin&id_token_hint=t.k"));
        Assert.That(OidcUser.EndSessionUrl(config, null, new Uri("http://localhost:5034/login")), Does.Not.Contain("id_token_hint"));
    }
}
