using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Smartera.Web.Layout;
using Smartera.Web.Services;

// FIX-38: the top bar's SESAM button shows a ⚠ while the SIP's SESAM is not complete.
public class SesamLinkTests : ComponentTest
{
    // StaticData reads the SESAM files the app serves from wwwroot/unity, here from the Unity snapshot.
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

    private StaticData data = default!;

    [SetUp]
    public void SetUpData()
    {
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        data = new StaticData(new HttpClient(new Files()) { BaseAddress = new Uri("http://localhost/") });
        Context.Services.AddSingleton(data);
        Context.Services.AddSingleton(new HttpClient());
        Context.Services.AddSingleton<AuthState>();
        Context.Services.AddSingleton(sp => new ApiClient(new HttpClient(), sp.GetRequiredService<AuthState>(), ""));
        Context.Services.AddSingleton<LocalStore>();
        Context.Services.AddSingleton<LocalizationService>();
    }

    [Test]
    public void IncompleteSesamShowsTheWarningUntilEverythingIsAnswered()
    {
        var cut = Context.Render<SesamLink>(p => p.Add(c => c.Sip, Sip));
        cut.WaitForAssertion(() => Assert.That(cut.FindAll("a.sesam .warn"), Has.Count.EqualTo(1)));
        Assert.That(cut.Find("[role=tooltip]").TextContent, Is.EqualTo(Localization.CapGet("web_sesam_incomplete")));
        Assert.That(cut.Find("a.sesam").GetAttribute("aria-describedby"), Is.EqualTo(cut.Find("[role=tooltip]").Id));

        // Everything answered, then saved: the ⚠ goes.
        SesamContent content = data.SesamAsync(Localization.Language.en).Result;
        var assessment = new SesamAssessment(Sip, content);
        while (assessment.CanGoNext)
        {
            if (assessment.Part == MacroSection.Qualitative)
            {
                foreach (Question question in assessment.CurrentSection.questions) assessment.SetAnswer(question, 2);
                for (int i = 0; i < assessment.CurrentSection.metrics_to_monitor.Count; i++) assessment.SetRating(assessment.CurrentSection, i, 3);
            }
            else if (assessment.Part == MacroSection.EmotionMapping) assessment.AddEmotion("economy_factor", "Square", "😊", "");
            else foreach (Comparison comparison in assessment.CurrentDimension.comparisons) assessment.SetChoice(comparison, 2);
            assessment.Next();
        }
        SaveManager.Save();
        cut.WaitForAssertion(() => Assert.That(cut.FindAll(".warn"), Is.Empty));
        Assert.That(cut.Find("a.sesam").TextContent, Is.EqualTo(Localization.Get("sesam")));
    }
}
