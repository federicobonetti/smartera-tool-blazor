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

        private static string Resources([CallerFilePath] string file = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../unity-assets/Resources"));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (Offline) throw new HttpRequestException("offline");
            string path = Path.Combine(Resources(), Path.GetFileName(request.RequestUri!.AbsolutePath));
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

    [Test]
    public void TheItalianFileIsTheRealOneToo()
    {
        string it = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Translations())!, "../Resources/it_cookie.txt"));
        Assert.That(PrivacyNotice.Format(it), Does.Contain("Titolare del Trattamento: Fondazione Bruno Kessler"));
        Assert.That(it, Does.Not.Contain("[Insert"));
    }

    private static string Translations([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../unity-assets/StreamingAssets/Translations"));
}
