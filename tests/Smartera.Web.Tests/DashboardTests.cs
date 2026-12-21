using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Smartera.Web.Board;
using Smartera.Web.Services;
using Smartera.Web.Shared;

// The board's dashboard (Unity: SessionDashboardInfo, StakeholderDashboardInfo).
public class DashboardTests : ComponentTest
{
    // FIX-37: StaticData reads the SESAM files the app serves from wwwroot/unity, here from the Unity snapshot.
    private sealed class Files : HttpMessageHandler
    {
        private static string Assets([CallerFilePath] string file = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../unity-assets/StreamingAssets"));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            string path = request.RequestUri!.AbsolutePath.TrimStart('/');
            string local = path.StartsWith("unity/translations/") ? Path.Combine(Assets(), "Translations", path["unity/translations/".Length..])
                : Path.Combine(Assets(), path["unity/data/".Length..]);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(File.ReadAllText(local)) });
        }
    }

    [SetUp]
    public void SetUpData()
    {
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        Context.Services.AddSingleton(new StaticData(new HttpClient(new Files()) { BaseAddress = new Uri("http://localhost/") }));
        Context.Services.AddSingleton(new HttpClient());
        Context.Services.AddSingleton<AuthState>();
        Context.Services.AddSingleton(sp => new ApiClient(new HttpClient(), sp.GetRequiredService<AuthState>(), ""));
        Context.Services.AddSingleton<LocalStore>();
        Context.Services.AddSingleton<LocalizationService>();
    }

    private IRenderedComponent<Dashboard> RenderDashboard() => Context.Render<Dashboard>(p => p.Add(c => c.Sip, Sip));

    [Test]
    public void NewSipShowsZerosAndTheRedSessionsButton()
    {
        var cut = RenderDashboard();
        Assert.That(cut.Find("a.sessions").ClassList.Contains("none"), Is.True);
        Assert.That(cut.Find("a.sessions").TextContent.Trim(), Is.EqualTo("0 Sessions"));
        Assert.That(cut.Find("a.stakeholders").TextContent.Trim(), Is.EqualTo("0 Stakeholders"));
    }

    [Test]
    public void ActiveSessionTurnsTheButtonGreen()
    {
        Sip.AddSession(new Session { id = "s1", sessionNumber = 1 });
        Sip.AddSession(new Session { id = "s2", sessionNumber = 2, active = true });
        Sip.stakeholderTypes = new List<StakeholderType> { new StakeholderType() };
        var cut = RenderDashboard();
        Assert.That(cut.Find("a.sessions").ClassList.Contains("ready"), Is.True);
        Assert.That(cut.Find("a.sessions").TextContent.Trim(), Is.EqualTo("2 Sessions"));
        Assert.That(cut.Find("a.stakeholders").TextContent.Trim(), Is.EqualTo("1 Stakeholders"));
    }

    [Test]
    public void ASaveRefreshesTheSessionsButton()
    {
        var session = new Session { id = "s1", sessionNumber = 1 };
        Sip.AddSession(session);
        var cut = RenderDashboard();
        session.active = true;
        SaveManager.Save();
        cut.WaitForAssertion(() => Assert.That(cut.Find("a.sessions").ClassList.Contains("ready"), Is.True));
    }

    // FIX-35: Unity's guide beside the red button, only while no session is active.
    [Test]
    public void GuideShowsBesideTheRedButtonUntilASessionIsActive()
    {
        var cut = RenderDashboard();
        var guide = cut.Find("p.guide");
        Assert.That(guide.TextContent, Is.EqualTo(Localization.CapGet("g_create_new_session")));
        Assert.That(cut.Find("a.sessions").GetAttribute("aria-describedby"), Is.EqualTo(guide.Id));

        Sip.AddSession(new Session { id = "s1", sessionNumber = 1, active = true });
        SaveManager.Save();
        cut.WaitForAssertion(() => Assert.That(cut.FindAll("p.guide"), Is.Empty));
    }

    // FIX-37: SESAM not complete, with an (i) that explains it.
    [Test]
    public void AnUnansweredSesamShowsTheChipAndTheExplanation()
    {
        var cut = RenderDashboard();
        cut.WaitForAssertion(() => Assert.That(cut.Find(".sesam-open").TextContent, Does.Contain(Localization.CapGet("web_sesam_incomplete"))));
        Assert.That(cut.Find(".sesam-open").GetAttribute("href"), Is.EqualTo(Links.Sesam(Sip)));
        cut.Find(".sesam-info").Click();
        Assert.That(cut.Find(".sesam-about").TextContent, Is.EqualTo(Localization.CapGet("web_sesam_explained")));
    }
}
