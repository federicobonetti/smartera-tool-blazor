using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Smartera.Web.Services;
using Smartera.Web.Shared;

// FIX-40: the privacy notice is Unity's Resources/<language>_cookie.txt, not the scene's placeholder draft.
public class PrivacyNoticeTests : ComponentTest
{
    private sealed class Files : HttpMessageHandler
    {
        public bool Offline;

        public static string Folder([CallerFilePath] string file = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../src/Smartera.Web/wwwroot/privacy"));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (Offline) throw new HttpRequestException("offline");
            string path = Path.Combine(Folder(), Path.GetFileName(request.RequestUri!.AbsolutePath));
            return Task.FromResult(File.Exists(path)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(File.ReadAllText(path)) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private Files files = default!;

    [SetUp]
    public void SetUpNotice()
    {
        files = new Files(); // NUnit keeps one fixture object for all its tests
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        var http = new HttpClient(files) { BaseAddress = new Uri("http://localhost/") };
        Context.Services.AddSingleton(http);
        Context.Services.AddSingleton(new StaticData(http));
        Context.Services.AddSingleton<AuthState>();
        Context.Services.AddSingleton(sp => new ApiClient(http, sp.GetRequiredService<AuthState>(), ""));
        Context.Services.AddSingleton<LocalStore>();
        Context.Services.AddSingleton<LocalizationService>();
    }

    [TearDown]
    public void TearDownNotice() => files.Dispose();

    [Test]
    public void ShowsTheRealNoticeWithoutPlaceholders()
    {
        var cut = Context.Render<PrivacyNotice>();
        cut.WaitForAssertion(() => Assert.That(cut.Find(".notice").TextContent, Does.Contain("Fondazione Bruno Kessler")));
        string text = cut.Find(".notice").TextContent;
        Assert.That(text, Does.Contain("privacy@fbk.eu"));
        Assert.That(text, Does.Not.Contain("[Insert"));
        Assert.That(cut.Find(".notice").GetAttribute("lang"), Is.EqualTo("en"));
        Assert.That(cut.FindAll(".notice b"), Is.Not.Empty, "bold kept");
    }

    [Test]
    public void OnlyBoldAndItalicBecomeMarkup()
    {
        Assert.That(PrivacyNotice.Format("<b>A</b> <i>B</i> <script>x</script> \\u00e8"),
            Is.EqualTo("<b>A</b> <i>B</i> &lt;script&gt;x&lt;/script&gt; è"));
    }

    [Test]
    public void OfflineSaysSoInsteadOfAnEmptyNotice()
    {
        files.Offline = true;
        var cut = Context.Render<PrivacyNotice>();
        cut.WaitForAssertion(() => Assert.That(cut.Find(".failed").TextContent, Is.EqualTo(Localization.CapGet("web_privacy_unavailable"))));
    }

    // FIX-41: the web's own notices, in the 7 languages: FBK's details, no placeholder, nothing about Unity.
    [TestCase("en"), TestCase("it"), TestCase("es"), TestCase("fi"), TestCase("bg"), TestCase("bs"), TestCase("sl")]
    public void EveryLanguageIsTheRealWebNotice(string language)
    {
        string text = File.ReadAllText(Path.Combine(Files.Folder(), $"{language}.txt"));
        Assert.That(text, Does.Contain("Fondazione Bruno Kessler"));
        Assert.That(text, Does.Contain("privacy@fbk.eu"));
        Assert.That(text, Does.Contain("Session Storage"));
        Assert.That(text, Does.Not.Contain("[Insert"));
        Assert.That(text, Does.Not.Match("(?i)unity|webgl|playerprefs"));
    }
}
