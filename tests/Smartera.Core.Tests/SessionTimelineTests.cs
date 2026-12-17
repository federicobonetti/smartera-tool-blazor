using System.Globalization;
using UnityEngine;

// M2-4: working sessions and the timeline.
public class SessionTimelineTests
{
    private Save previousSession;
    private SIP previousSip;
    private SIP sip;
    private int saves;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner";
        SaveManager.currentSIP = sip = new SIP(new Account("owner")) { id = "a" };
        Localization.SetLocalizedStrings(Localization.LoadLocalizationData(ReadFile("Translations/en_ui.tsv")));
        saves = 0;
        SaveManager.SaveRequested += CountSave;
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.SaveRequested -= CountSave;
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
    }

    private void CountSave() => saves++;

    private static string ReadFile(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));

    private static List<SIP> DemoSips() => SaveManager.FromJson<Save>(ReadFile("demo_save.json")).SIPs;

    private static string Ago(TimeSpan time) =>
        DateTime.Now.Subtract(time).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    // ---------- Sessions ----------

    [Test]
    public void Create_NumbersSessionsAndLeavesOnlyTheNewOneActive()
    {
        Assert.That(SessionRules.CanAddInstance(sip), Is.False);
        Assert.That(SessionRules.NeedsClosingFirst(sip), Is.False);
        Session first = SessionRules.Create(sip, "One", "");
        Assert.That(SessionRules.NeedsClosingFirst(sip), Is.True);
        Session second = SessionRules.Create(sip, "Two", "");

        Assert.That((first.sessionNumber, second.sessionNumber), Is.EqualTo((1, 2)));
        Assert.That((first.active, second.active), Is.EqualTo((false, true)));
        Assert.That(first.endDate, Is.Not.Empty);
        Assert.That(second.startDate, Is.EqualTo(second.creationDate));
        Assert.That(SessionRules.CanAddInstance(sip), Is.True);
        Assert.That(saves, Is.EqualTo(2));
    }

    [Test]
    public void Create_ContinuesFromTheHighestNumber()
    {
        sip.AddSession(new Session { id = "x", sessionNumber = 7 });
        sip.AddSession(new Session { id = "y", sessionNumber = 3 });
        Assert.That(SessionRules.Create(sip, "", "").sessionNumber, Is.EqualTo(8));
    }

    [Test]
    public void Activate_ClosesTheOtherSessionAndCountsItsTime()
    {
        Session first = SessionRules.Create(sip, "One", "");
        Session second = SessionRules.Create(sip, "Two", "");
        second.restartDate = Ago(TimeSpan.FromHours(26));
        second.cumulativeDuration = "01:00:00";
        Assert.That(SessionRules.NeedsClosingFirst(sip, first), Is.True);
        Assert.That(SessionRules.NeedsClosingFirst(sip, second), Is.False);

        SessionRules.Activate(sip, first);

        Assert.That((first.active, second.active), Is.EqualTo((true, false)));
        Assert.That(second.duration, Does.StartWith("1.02:00:0"));
        Assert.That(second.cumulativeDuration, Does.StartWith("1.03:00:0"));
        Assert.That(saves, Is.EqualTo(3));
    }

    [Test]
    public void Deactivate_WithoutARestartDate_CountsFromTheStart()
    {
        Session session = SessionRules.Create(sip, "One", "");
        session.startDate = Ago(TimeSpan.FromMinutes(90));
        session.restartDate = "";
        SessionRules.Deactivate(session);
        Assert.That(session.cumulativeDuration, Does.StartWith("01:30:0"));
        Assert.That(SessionRules.CanAddInstance(sip), Is.False);
    }

    [TestCase("28/05/2025 10:00:00", false)]
    [TestCase("not a date", true)]
    public void Deactivate_WithAnOldOrUnreadableDate_StillClosesAndSaves(string restartDate, bool countsNothing)
    {
        Session session = SessionRules.Create(sip, "One", "");
        (session.restartDate, session.cumulativeDuration) = (restartDate, "02:00:00");
        SessionRules.Deactivate(session);
        Assert.That(session.active, Is.False);
        Assert.That(session.cumulativeDuration == "02:00:00", Is.EqualTo(countsNothing));
        Assert.That(saves, Is.EqualTo(2));
    }

    // Durations stored by Unity are the time between the last activation and the end.
    [Test]
    public void StoredDurations_FollowTheSameRule()
    {
        foreach (Session s in DemoSips().SelectMany(demo => demo.GetSessions()))
            Assert.That((SaveManager.InvariantParse(s.endDate) - SaveManager.InvariantParse(s.restartDate)).ToString(),
                Is.EqualTo(s.duration));
    }

    [Test]
    public void Texts_MatchUnitysSessionList()
    {
        Session session = DemoSips()[0].GetSessions()[0];
        session.title = "Kick-off";
        SessionRules.Edit(session, " Kick-off ", "  ");
        Assert.That(SessionRules.TitleText(session), Is.EqualTo("Session 1 - Kick-off"));
        Assert.That(SessionRules.DetailsText(session),
            Is.EqualTo($"{session.startDate} - Duration: 02:30:00 - No description"));
    }

    // ---------- Timeline ----------

    [Test]
    public void Timeline_PlacesEverythingBetweenCreationAndNow()
    {
        SIP demo = DemoSips()[0];
        List<TimelineItem> items = Timeline.ItemsOf(demo, new DateTime(2026, 12, 16));

        Assert.That(items.GroupBy(i => i.Type).ToDictionary(g => g.Key, g => g.Count()), Is.EqualTo(
            new Dictionary<ElementType, int> { { ElementType.Instance, 22 }, { ElementType.Session, 4 }, { ElementType.Stakeholder, 6 } }));
        Assert.That(items.Select(i => i.Position), Is.All.InRange(0, 1));
        Assert.That(items.Where(i => i.Type == ElementType.Instance).Select(i => i.Lane), Is.All.InRange(2, 14));
    }

    [Test]
    public void Timeline_PositionIsTheShareOfTimePassed()
    {
        sip.creationDate = "2026-01-01 00:00:00";
        sip.AddSession(new Session { title = "Middle", creationDate = "2026-01-03 00:00:00" });
        TimelineItem item = Timeline.ItemsOf(sip, new DateTime(2026, 1, 5)).Single();
        Assert.That((item.Position, item.Lane, item.Title), Is.EqualTo((0.5, Timeline.SessionLane, "Middle")));
    }

    [Test]
    public void Timeline_SkipsItemsWithoutADate_AndCanStartAtTheEarliestItem()
    {
        sip.creationDate = "";
        sip.AddSession(new Session { title = "Undated", creationDate = null });
        sip.AddSession(new Session { title = "First", creationDate = "01/02/2026 00:00:00" });
        sip.AddSession(new Session { title = "Second", creationDate = "2026-02-03 00:00:00" });
        var items = Timeline.ItemsOf(sip, new DateTime(2026, 2, 5));
        Assert.That(items.Select(i => (i.Title, i.Position)), Is.EqualTo(new[] { ("First", 0.0), ("Second", 0.5) }));
    }

    [Test]
    public void Timeline_OfASipCreatedNow_HasNoInvalidPositions()
    {
        sip.creationDate = "2026-02-05 00:00:00";
        sip.AddSession(new Session { creationDate = "2026-02-05 00:00:00" });
        Assert.That(Timeline.ItemsOf(sip, new DateTime(2026, 2, 5)).Single().Position, Is.EqualTo(1));
    }

    [Test]
    public void Timeline_EveryIngredientHasItsOwnLane()
    {
        List<int> lanes = sip.GetIngredients().Select(i => Timeline.LaneOf(i.name)).ToList();
        Assert.That(lanes, Is.EquivalentTo(Enumerable.Range(2, 13)));
        Assert.That(Timeline.LaneOf("Smartness assessment"), Is.EqualTo(Timeline.LaneOf("further")));
    }

    [Test]
    public void TimelineView_StartsSingleAndIsRemembered()
    {
        Assert.That(Timeline.ViewOf(sip), Is.EqualTo(Timeline.Single));
        Timeline.ToggleView(sip);
        Assert.That(sip.favTimelineView, Is.EqualTo("multi"));
        Timeline.ToggleView(sip);
        Assert.That(sip.favTimelineView, Is.EqualTo("single"));
    }
}
