using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Smartera.Web.Board;
using Smartera.Web.Services;

// MOB-1: the instance view on phones: a list in the grid's reading order, the session filter, adding into the
// first free cell, the tap menu (owners and above), and the same mission counts as the grid.
public class InstanceListTests : ComponentTest
{
    private List<Mission>? previousMissions;
    private List<Badge>? previousBadges;
    private readonly HashSet<int> selected = new();

    private static string Translations([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../unity-assets/StreamingAssets/Translations"));

    [SetUp]
    public void SetUpList()
    {
        (previousMissions, previousBadges) = (LoadingManager.missions, LoadingManager.badges);
        LoadingManager.missions = LoadingManager.ParseMissionsTSV(File.ReadAllText(Path.Combine(Translations(), "en_missions.tsv")));
        LoadingManager.badges = LoadingManager.ParseBadgesTSV(File.ReadAllText(Path.Combine(Translations(), "en_badges.tsv")));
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
    public void TearDownList() => (LoadingManager.missions, LoadingManager.badges) = (previousMissions, previousBadges);

    private IRenderedComponent<InstanceList> RenderList(Ingredient? ingredient) => Context.Render<InstanceList>(p => p
        .Add(c => c.Sip, Sip)
        .Add(c => c.SelectedSessions, selected)
        .Add(c => c.Ingredient, ingredient));

    private static string[] Names(IRenderedComponent<InstanceList> cut) => cut.FindAll(".name").Select(n => n.TextContent).ToArray();

    private Instance Placed(string code, string name, (int, int) cell, int session = 1)
    {
        Instance instance = InstanceRules.Create(Sip, IngredientOf(code), name, "", cell);
        instance.sessionNumber = session;
        return instance;
    }

    private int Progress(string id) => Sip.activeMissions.Single(m => m.identifier == id).currentValue;

    [Test]
    public void RowsFollowTheGridInReadingOrder()
    {
        Placed("people", "low", (0, -1));
        Placed("people", "top right", (2, 0));
        Placed("people", "top left", (-2, 0));
        Assert.That(Names(RenderList(IngredientOf("people"))), Is.EqualTo(new[] { "top left", "top right", "low" }));
    }

    [Test]
    public void AllIngredientsGroupsByIngredient()
    {
        Placed("legal", "law", (0, 0));
        Placed("people", "person", (0, 0));
        var cut = RenderList(null);
        Assert.That(cut.FindAll("h2.group"), Has.Count.EqualTo(2), "only ingredients with instances");
        Assert.That(cut.FindAll(".add"), Is.Empty, "adding needs one ingredient");
    }

    [Test]
    public void SessionFilterFadesRows()
    {
        Placed("people", "one", (0, 0), 1);
        Placed("people", "two", (2, 0), 2);
        selected.Add(2);
        var cut = RenderList(IngredientOf("people"));
        Assert.That(cut.FindAll("li.faded .name").Select(n => n.TextContent), Is.EqualTo(new[] { "one" }));
    }

    [Test]
    public void AddingPlacesInTheFirstFreeCellAndCounts()
    {
        Ingredient people = IngredientOf("people");
        SessionRules.Activate(Sip, SessionRules.Create(Sip, "s", ""));
        Placed("people", "already", InstanceRules.FirstFreeCell(people));
        var free = InstanceRules.FirstFreeCell(people);
        var cut = RenderList(people);

        cut.Find("button.add").Click();
        cut.Find("input").Input("new one");
        cut.Find("textarea").Input("about it");
        cut.Find("form").Submit();

        Instance added = people.instances.Single(i => i.name == "new one");
        Assert.That(InstanceRules.CellOf(added.pos.x, added.pos.y), Is.EqualTo(free));
        Assert.That(added.description, Is.EqualTo("about it"));
        Assert.That(Names(cut), Does.Contain("new one"));
    }

    [Test]
    public void TapOpensTheMenuAndCountsForM4()
    {
        Placed("people", "one", (0, 0));
        var cut = RenderList(IngredientOf("people"));
        cut.Find("button.row").Click();
        Assert.That(cut.FindAll("[role=dialog]"), Has.Count.EqualTo(1));
        Assert.That(Progress("m4"), Is.EqualTo(1));
    }

    [Test]
    public void ViewersGetRowsWithoutAMenu()
    {
        Placed("people", "one", (0, 0));
        SaveManager.currentSession.currentAccount.username = "someone else";
        var cut = RenderList(IngredientOf("people"));
        Assert.That(cut.FindAll("button.row"), Is.Empty);
        Assert.That(cut.FindAll("div.row"), Has.Count.EqualTo(1));
    }

    [Test]
    public void CompactDeckButtonsCountForM1AndM2()
    {
        var cut = RenderList(IngredientOf("people"));
        var chips = cut.FindAll("button.chip");
        Assert.That(chips, Has.Count.EqualTo(1), "no cards loaded here: the questions only");
        chips[0].Click();
        Assert.That(Progress("m2"), Is.EqualTo(1));
    }

    // FIX-36: "Change session" in the menu, only with two sessions or more; confirming moves the ingredient.
    [Test]
    public void TheMenuChangesAnIngredientsSession()
    {
        Sip.AddSession(new Session { id = "s1", sessionNumber = 1 });
        Instance one = Placed("people", "one", (0, 0));
        one.sessionNumber = 1;
        var cut = RenderList(IngredientOf("people"));
        cut.Find("button.row").Click();
        Assert.That(cut.FindAll(".change-session"), Is.Empty);
        cut.Find("[role=dialog] .light, [role=dialog] button").Click();

        Sip.AddSession(new Session { id = "s2", sessionNumber = 2, title = "second" });
        cut = RenderList(IngredientOf("people"));
        cut.Find("button.row").Click();
        cut.Find(".change-session").Click();
        var choices = cut.FindAll(".choice input");
        Assert.That(choices, Has.Count.EqualTo(2));
        Assert.That(choices[0].HasAttribute("checked"), Is.True);
        choices[1].Change(true);
        cut.Find(".confirm").Click();
        Assert.That(one.sessionNumber, Is.EqualTo(2));
        Assert.That(cut.FindAll("[role=dialog]"), Is.Empty);
    }
}
