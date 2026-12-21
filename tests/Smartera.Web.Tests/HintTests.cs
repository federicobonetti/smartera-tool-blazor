using Microsoft.Extensions.DependencyInjection;
using Smartera.Web.Services;
using Smartera.Web.Shared;

// ONB-1: first-use hints (HintService, HintHost).
public class HintTests : ComponentTest
{
    private HintService service = default!;

    private static readonly IReadOnlyList<HintService.Hint> Two =
    [
        new("board_category", "[data-hint=category]", "web_hint_category", "right"),
        new("board_all", "[data-hint=all]", "web_hint_all", "right"),
    ];

    [SetUp]
    public void SetUpHints()
    {
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        service = new HintService();
        Context.Services.AddSingleton(service);
    }

    private IRenderedComponent<HintHost> Render() => Context.Render<HintHost>(p => p.Add(c => c.Hints, Two));

    [Test]
    public void HintsShowInOrderAndNextMarksThemRead()
    {
        var cut = Render();
        Assert.That(cut.Find(".hint-text").TextContent, Is.EqualTo(Localization.CapGet("web_hint_category")));
        Assert.That(cut.Find(".hint-step").TextContent, Is.EqualTo("1 / 2"));
        Assert.That(cut.Find(".hint-next").TextContent, Is.EqualTo("Next"));

        cut.Find(".hint-next").Click();
        cut.WaitForAssertion(() => Assert.That(cut.Find(".hint-text").TextContent, Is.EqualTo(Localization.CapGet("web_hint_all"))));
        Assert.That(cut.Find(".hint-step").TextContent, Is.EqualTo("2 / 2"));
        Assert.That(cut.Find(".hint-next").TextContent, Is.EqualTo("Got it"));

        cut.Find(".hint-next").Click();
        cut.WaitForAssertion(() => Assert.That(cut.FindAll(".hint"), Is.Empty));
        Assert.That(SaveManager.currentSession.userPreferences.completedTutorials,
            Is.EquivalentTo(new[] { "hint:board_category", "hint:board_all" }));
    }

    [Test]
    public void ReadHintsDoNotShowAgain()
    {
        SaveManager.currentSession.userPreferences.completedTutorials = ["splash", "hint:board_category"];
        var cut = Render();
        Assert.That(cut.Find(".hint-text").TextContent, Is.EqualTo(Localization.CapGet("web_hint_all")));
    }

    [Test]
    public void SkipMarksEveryHintReadAndResetBringsThemBack()
    {
        SaveManager.currentSession.userPreferences.completedTutorials = ["splash"];
        var cut = Render();
        cut.Find(".hint-skip").Click();
        cut.WaitForAssertion(() => Assert.That(cut.FindAll(".hint"), Is.Empty));
        foreach (string id in HintService.AllIds) Assert.That(service.IsDone(id), Is.True, id);

        service.Reset();
        cut.WaitForAssertion(() => Assert.That(cut.Find(".hint-text").TextContent, Is.EqualTo(Localization.CapGet("web_hint_category"))));
        Assert.That(SaveManager.currentSession.userPreferences.completedTutorials, Is.EqualTo(new[] { "splash" }));
    }

    [Test]
    public void AMissingTargetIsSkippedForThisVisit()
    {
        var cut = Render();
        cut.InvokeAsync(() => cut.Instance.Missing());
        cut.WaitForAssertion(() => Assert.That(cut.Find(".hint-text").TextContent, Is.EqualTo(Localization.CapGet("web_hint_all"))));
        Assert.That(service.IsDone("board_category"), Is.False);
    }

    [Test]
    public void TheBoardMarksItsHintTargets()
    {
        // Only "legal" active: it carries the category hint.
        foreach (Ingredient i in Sip.GetIngredients()) i.active = i == IngredientOf("legal");
        var cut = Context.Render<Smartera.Web.Board.IngredientBoard>(p => p
            .Add(c => c.Sip, Sip).Add(c => c.SelectedSessions, new HashSet<int>()));
        Assert.That(cut.FindAll("[data-hint=all]"), Has.Count.EqualTo(1));
        Assert.That(cut.FindAll("[data-hint=category]"), Has.Count.EqualTo(1));
        Assert.That(HintService.FirstCategory(Sip, BoardLayout.Tiles), Is.EqualTo("legal"));
    }

    // ONB-2: every hint's target is marked somewhere in the app's markup, and its text exists in the 7 languages.
    [Test]
    public void EveryHintHasAMarkedTargetAndItsTexts()
    {
        string web = Path.GetFullPath(Path.Combine(NUnit.Framework.TestContext.CurrentContext.TestDirectory, "../../../../../src/Smartera.Web"));
        string markup = string.Concat(Directory.GetFiles(web, "*.razor", SearchOption.AllDirectories).Select(File.ReadAllText));
        string[] languages = ["en", "it", "es", "fi", "bg", "bs", "sl"];
        var texts = languages.ToDictionary(l => l, l => File.ReadAllLines(Path.Combine(web, $"wwwroot/translations/{l}_web.tsv")).Select(line => line.Split('\t')[0]).ToHashSet());
        var hints = new[] { HintService.Board, HintService.PhoneBoard, HintService.Instances, HintService.PhoneInstances, HintService.Sips,
            HintService.Sessions, HintService.Stakeholders, HintService.Missions, HintService.Timeline, HintService.Sesam,
            HintService.Report, HintService.Access }.SelectMany(h => h).ToList();
        foreach (HintService.Hint hint in hints)
        {
            var mark = System.Text.RegularExpressions.Regex.Match(hint.Target, @"\[data-hint=([a-z-]+)\]");
            if (mark.Success)
                Assert.That(markup.Contains($"data-hint=\"{mark.Groups[1].Value}\"") || hint.Target.Contains("category") || hint.Target.Contains("all"),
                    Is.True, hint.Id);
            foreach (string l in languages) Assert.That(texts[l], Does.Contain(hint.TextKey), $"{l}: {hint.TextKey}");
        }
        foreach (string l in languages) Assert.That(texts[l], Does.Contain("web_hint_page"), l);
    }

    // ONB-2: the top bar's "?" brings back the hints of the page on screen only.
    [Test]
    public void ResettingAPageKeepsTheOtherPagesRead()
    {
        service.SkipAll();
        var cut = Render();
        Assert.That(service.Page, Is.SameAs(Two));
        service.Reset(service.Page);
        cut.WaitForAssertion(() => Assert.That(cut.Find(".hint-text").TextContent, Is.EqualTo(Localization.CapGet("web_hint_category"))));
        Assert.That(service.IsDone("sessions_add"), Is.True);
        Assert.That(service.IsDone("board_all"), Is.False);

        Context.DisposeComponentsAsync().GetAwaiter().GetResult();
        Assert.That(service.Page, Is.Null);
    }
}
