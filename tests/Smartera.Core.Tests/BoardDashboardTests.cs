using UnityEngine;

// M3-3: the board's dashboard (Unity: Session/Instance/StakeholderDashboardInfo) and earned badges (BadgePanel).
public class BoardDashboardTests
{
    private Save previousSession;
    private SIP previousSip;
    private SIP sip;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner";
        SaveManager.currentSIP = sip = new SIP(new Account("owner")) { id = "a" };
        Localization.SetLocalizedStrings(Localization.LoadLocalizationData(
            File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Translations/en_ui.tsv"))));
    }

    [TearDown]
    public void TearDown() => (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);

    [Test]
    public void NewSipShowsZeros()
    {
        Assert.That((BoardDashboard.Sessions(sip), BoardDashboard.Instances(sip), BoardDashboard.Stakeholders(sip)), Is.EqualTo((0, 0, 0)));
        Assert.That(BoardDashboard.SessionsReady(sip), Is.False);
    }

    [Test]
    public void CountsFollowTheSip()
    {
        sip.AddSession(new Session { id = "s1", sessionNumber = 1 });
        sip.AddSession(new Session { id = "s2", sessionNumber = 2 });
        sip.GetIngredients()[0].AddInstance(new Instance());
        sip.GetIngredients()[3].AddInstance(new Instance());
        sip.GetIngredients()[3].AddInstance(new Instance());
        sip.stakeholderTypes = new List<StakeholderType> { new StakeholderType(), new StakeholderType() };

        Assert.That((BoardDashboard.Sessions(sip), BoardDashboard.Instances(sip), BoardDashboard.Stakeholders(sip)), Is.EqualTo((2, 3, 2)));
    }

    [Test]
    public void SessionsReadyOnlyWithAnActiveSession()
    {
        var session = new Session { id = "s1", sessionNumber = 1 };
        sip.AddSession(session);
        Assert.That(BoardDashboard.SessionsReady(sip), Is.False, "sessions, none active: red in Unity");
        session.active = true;
        Assert.That(BoardDashboard.SessionsReady(sip), Is.True);
    }

    [Test]
    public void TextIsTheNumberAndTheCapitalisedLabel()
    {
        Assert.That(BoardDashboard.Text(3, BoardDashboard.InstancesKey), Is.EqualTo("3 Ingredients"));
        Assert.That(BoardDashboard.Text(1, BoardDashboard.SessionsKey), Is.EqualTo("1 Sessions"), "Unity uses the plural key always");
        Assert.That(BoardDashboard.Text(0, BoardDashboard.StakeholdersKey), Is.EqualTo("0 Stakeholders"));
    }

    [Test]
    public void NoSipCountsNothing()
    {
        Assert.That(BoardDashboard.Sessions(null) + BoardDashboard.Instances(null) + BoardDashboard.Stakeholders(null), Is.Zero);
        Assert.That(BoardDashboard.SessionsReady(null), Is.False);
    }

    // FIX-15: hovering an ingredient shows its own translated description (ingdesc_<code>), in every language.
    [TestCase("en")] [TestCase("it")] [TestCase("es")] [TestCase("fi")] [TestCase("bg")] [TestCase("bs")] [TestCase("sl")]
    public void EveryTileHasItsTranslatedDescription(string language)
    {
        var texts = Localization.LoadLocalizationData(
            File.ReadAllText(Path.Combine(Application.streamingAssetsPath, $"Translations/{language}_ui.tsv")));
        Localization.SetLocalizedStrings(texts);
        var seen = new HashSet<string>();
        foreach (BoardTile tile in BoardLayout.Tiles.Where(t => t.Code != BoardLayout.All))
        {
            string key = LoadingManager.IngredientDescriptionKey(tile.Code);
            Assert.That(texts.ContainsKey(key), Is.True, $"{language}: {key}");
            Assert.That(LoadingManager.GetIngredientDescription(tile.Code), Is.EqualTo(texts[key]), tile.Code);
            Assert.That(seen.Add(texts[key]), Is.True, $"{language}: {tile.Code} repeats another description");
        }
        Assert.That(seen.Count, Is.EqualTo(13));
    }

    [Test]
    public void OnlyCompletedBadgesAreShownWithTheirPicture()
    {
        sip.activeBadges = new List<Badge>
        {
            new Badge { identifier = "first", imageKey = "badge_first.png", completed = true },
            new Badge { identifier = "hero", imageKey = "badge_hero.png", completed = false },
            null
        };
        List<Badge> earned = BadgeRules.Earned(sip);
        Assert.That(earned.Select(b => b.identifier), Is.EqualTo(new[] { "first" }));
        Assert.That(BadgeRules.PictureName(earned[0]), Is.EqualTo("badge_first"));
    }
}
