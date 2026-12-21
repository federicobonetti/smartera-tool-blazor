using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Smartera.Web.Board;
using Smartera.Web.Services;

// FIX-21: the actions Unity counts for missions m1, m2 and m4 are counted on the web pages too. Unity: Deck.Interact
// with (IngredientCard, View) and (ReflectionCard, View); every click that lifts or drops a hexagon, and its menu,
// with (Instance, Interaction).
public class MissionActionTests : ComponentTest
{
    private List<Mission>? previousMissions;
    private List<Badge>? previousBadges;
    private List<Card>? previousCards;
    private readonly HashSet<int> sessions = new();

    private static string Translations([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../unity-assets/StreamingAssets/Translations"));

    [SetUp]
    public void SetUpMissions()
    {
        (previousMissions, previousBadges, previousCards) = (LoadingManager.missions, LoadingManager.badges, LoadingManager.cards);
        LoadingManager.missions = LoadingManager.ParseMissionsTSV(File.ReadAllText(Path.Combine(Translations(), "en_missions.tsv")));
        LoadingManager.badges = LoadingManager.ParseBadgesTSV(File.ReadAllText(Path.Combine(Translations(), "en_badges.tsv")));
        LoadingManager.cards = LoadingManager.ParseIngredientCardTSV(File.ReadAllText(Path.Combine(Translations(), "en_cards.tsv")));
        SaveManager.currentSession.SIPs = new List<SIP> { Sip };
        SaveManager.currentSIP = Sip;
        LoadingManager.CheckMissions();
        LoadingManager.CheckBadges();

        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        Context.Services.AddSingleton(new HttpClient());
        Context.Services.AddSingleton<AuthState>();
        Context.Services.AddSingleton(sp => new ApiClient(new HttpClient(), sp.GetRequiredService<AuthState>(), ""));
        Context.Services.AddSingleton<StaticData>();
        Context.Services.AddSingleton<LocalStore>();
        Context.Services.AddSingleton<LocalizationService>();
        Context.Services.AddSingleton<Dialogs>();
    }

    [TearDown]
    public void TearDownMissions() =>
        (LoadingManager.missions, LoadingManager.badges, LoadingManager.cards) = (previousMissions, previousBadges, previousCards);

    private int Progress(string id) => Sip.activeMissions.Single(m => m.identifier == id).currentValue;

    [Test]
    public void OpeningTheDecksCountsForM1AndM2()
    {
        var drawer = Context.Render<CardDrawer>(p => p.Add(c => c.Ingredient, IngredientOf("people")));
        var stacks = drawer.FindAll("button.stack");
        Assert.That(stacks, Has.Count.EqualTo(2), "cards and questions");

        stacks[0].Click();
        Assert.That(Progress("m1"), Is.EqualTo(1), "card deck");
        Assert.That(Progress("m2"), Is.EqualTo(0));

        drawer.FindAll("button.stack")[1].Click();
        Assert.That(Progress("m2"), Is.EqualTo(1), "question deck");
    }

    [Test]
    public void LiftingAndDroppingAHexagonCountsForM4()
    {
        Ingredient people = IngredientOf("people");
        InstanceRules.Create(Sip, people, "one", "", (0, 0));
        var grid = Context.Render<InstanceGrid>(p => p
            .Add(c => c.Sip, Sip)
            .Add(c => c.SelectedSessions, sessions)
            .Add(c => c.Ingredient, people));

        grid.Find("button.hex").Click();
        Assert.That(Progress("m4"), Is.EqualTo(1), "lift");

        grid.FindAll(".cell")[0].Click();
        Assert.That(Progress("m4"), Is.EqualTo(2), "drop");
    }

    [Test]
    public void TheHexagonMenuCountsForM4()
    {
        Ingredient people = IngredientOf("people");
        InstanceRules.Create(Sip, people, "one", "", (0, 0));
        var grid = Context.Render<InstanceGrid>(p => p
            .Add(c => c.Sip, Sip)
            .Add(c => c.SelectedSessions, sessions)
            .Add(c => c.Ingredient, people));

        grid.Find("button.more").Click();
        Assert.That(Progress("m4"), Is.EqualTo(1));
    }

    // FIX-36: the hexagon menu's "Change session" moves the ingredient to the chosen session.
    [Test]
    public void TheHexagonMenuChangesTheSession()
    {
        Sip.AddSession(new Session { id = "s1", sessionNumber = 1, active = true });
        Sip.AddSession(new Session { id = "s2", sessionNumber = 2 });
        Ingredient people = IngredientOf("people");
        InstanceRules.Create(Sip, people, "one", "", (0, 0));
        Instance one = people.instances.Single();
        Assert.That(one.sessionNumber, Is.EqualTo(1));
        var grid = Context.Render<InstanceGrid>(p => p
            .Add(c => c.Sip, Sip)
            .Add(c => c.SelectedSessions, sessions)
            .Add(c => c.Ingredient, people));

        grid.Find("button.more").Click();
        grid.Find(".change-session").Click();
        grid.FindAll(".choice input")[1].Change(true);
        grid.Find(".confirm").Click();
        Assert.That(one.sessionNumber, Is.EqualTo(2));
    }
}
