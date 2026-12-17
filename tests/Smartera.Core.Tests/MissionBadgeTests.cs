// M2-4: missions and badges, with the definitions the app ships (linked from the Unity project).
public class MissionBadgeTests
{
    private static readonly string Assets = FindStreamingAssets();

    private Save previousSession;
    private SIP previousSip;
    private List<Mission> previousMissions;
    private List<Badge> previousBadges;
    private SIP sip;
    private List<string> notifications;
    private int saves;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        (previousMissions, previousBadges) = (LoadingManager.missions, LoadingManager.badges);

        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner";
        SaveManager.currentSIP = sip = new SIP(new Account("owner")) { id = "a" };
        SaveManager.currentSession.SIPs = new List<SIP> { sip };
        LoadDefinitions();

        notifications = new List<string>();
        saves = 0;
        UIManager.NotificationRequested += notifications.Add;
        SaveManager.SaveRequested += CountSave;
    }

    [TearDown]
    public void TearDown()
    {
        UIManager.NotificationRequested -= notifications.Add;
        SaveManager.SaveRequested -= CountSave;
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
        (LoadingManager.missions, LoadingManager.badges) = (previousMissions, previousBadges);
    }

    private void CountSave() => saves++;

    // ---------- Progress ----------

    [TestCase("m1", ElementType.IngredientCard, ActionMode.View, 5)]
    [TestCase("m2", ElementType.ReflectionCard, ActionMode.View, 1)]
    [TestCase("m4", ElementType.Session, ActionMode.Interaction, 3)]
    public void Mission_CompletesAfterItsNumberOfActions(string id, ElementType type, ActionMode mode, int times)
    {
        for (int i = 1; i < times; i++) FeedbackManager.ActionPerformed(type, mode);
        Assert.That(Mission(id).IsComplete(), Is.False);

        FeedbackManager.ActionPerformed(type, mode);
        Assert.That(Mission(id).IsComplete(), Is.True);
        Assert.That(notifications, Has.Count.EqualTo(1));
        Assert.That(saves, Is.EqualTo(times), "every counted action saves");

        FeedbackManager.ActionPerformed(type, mode);
        Assert.That(Mission(id).currentValue, Is.EqualTo(times), "a completed mission stops counting");
    }

    [Test]
    public void CompletedMissions_CountForHeroAndSuperhero()
    {
        FeedbackManager.ActionPerformed(ElementType.ReflectionCard, ActionMode.View);
        sip.AddStakeholderType(new StakeholderType("School", ""));
        FeedbackManager.UpdateStakeholderBadges();
        Assert.That(Badge("b_all_missions_completed").currentValue, Is.EqualTo(2));
        Assert.That(Badge("b_ten_missions_completed").currentValue, Is.EqualTo(2));
    }

    [Test]
    public void SipActionsAndNoCurrentSip_CountNothing()
    {
        FeedbackManager.ActionPerformed(ElementType.SIP, ActionMode.Interaction);
        SaveManager.currentSIP = null;
        FeedbackManager.ActionPerformed(ElementType.Instance, ActionMode.Creation);
        Assert.That(sip.activeMissions.Sum(m => m.currentValue) + sip.activeBadges.Sum(b => b.currentValue), Is.Zero);
        Assert.That(saves, Is.Zero);
    }

    [Test]
    public void ProgressIsKeptPerSip()
    {
        var other = new SIP(new Account("owner")) { id = "b" };
        SaveManager.currentSession.SIPs.Add(other);
        LoadDefinitions();
        FeedbackManager.ActionPerformed(ElementType.ReflectionCard, ActionMode.View);
        Assert.That(other.activeMissions.Any(m => m.IsComplete()), Is.False);
    }

    // ---------- Progress follows the content, not the clicks ----------

    [Test]
    public void AddMissionClicks_DoNotCountForHero()
    {
        for (int i = 0; i < 6; i++) FeedbackManager.ActionPerformed(ElementType.Mission, ActionMode.Creation);
        Assert.That(Badge("b_all_missions_completed").currentValue, Is.Zero);
    }

    [Test]
    public void Hero_IsEarnedByCompletingAllSixMissions()
    {
        SaveManager.currentSession.userPreferences.completedTutorials.Add("splash");                                     // m0
        for (int i = 0; i < 5; i++) FeedbackManager.ActionPerformed(ElementType.IngredientCard, ActionMode.View);        // m1
        FeedbackManager.ActionPerformed(ElementType.ReflectionCard, ActionMode.View);                                    // m2
        sip.AddStakeholderType(new StakeholderType("School", ""));                                                       // m3
        for (int i = 0; i < 3; i++) FeedbackManager.ActionPerformed(ElementType.Instance, ActionMode.Interaction);       // m4
        Assert.That(Badge("b_all_missions_completed").currentValue, Is.EqualTo(5));
        sip.AddUser(new User("helper", Role.codesigner));                                                                // m5
        Assert.That(FeedbackManager.UpdateCountedProgress(), Is.True);
        Assert.That(BadgeRules.Earned(sip).Select(b => b.identifier), Is.EqualTo(new[] { "b_all_missions_completed" }));
    }

    [Test]
    public void AnInstance_CountsOnceAndOnlyWhenCreated()
    {
        FeedbackManager.ActionPerformed(ElementType.Instance, ActionMode.Creation); // the "add" button
        Assert.That(BadgeRules.Earned(sip), Is.Empty);

        sip.ingredients[0].instances.Add(new Instance());
        FeedbackManager.ActionPerformed(ElementType.Instance, ActionMode.Creation); // the form is confirmed
        Assert.That(BadgeRules.Earned(sip).Select(b => b.identifier), Is.EqualTo(new[] { "b_first_ingredient" }));
        Assert.That(Badge("b_ten_ingredients").currentValue, Is.EqualTo(1));
    }

    [Test]
    public void CreatingAnInstance_SavesEvenWhenEveryBadgeIsEarned()
    {
        foreach (Badge badge in sip.activeBadges) badge.SetComplete(true);
        FeedbackManager.ActionPerformed(ElementType.Instance, ActionMode.Creation);
        Assert.That(saves, Is.EqualTo(1), "Unity relies on this save to keep the new instance");
    }

    [Test]
    public void BiggerPicture_NeedsThirteenDifferentIngredients()
    {
        for (int i = 0; i < 13; i++)
        {
            FeedbackManager.ActionPerformed(ElementType.Ingredient, ActionMode.View);
            FeedbackManager.IngredientOpened(sip.ingredients[0]);
        }
        Assert.That(Badge("b_categories_explored").currentValue, Is.EqualTo(1));
        foreach (Ingredient ingredient in sip.ingredients) FeedbackManager.IngredientOpened(ingredient);
        Assert.That(Badge("b_categories_explored").IsComplete(), Is.True);
    }

    [Test]
    public void Loading_CorrectsInflatedProgressButKeepsEarnedBadges()
    {
        Badge("b_all_missions_completed").currentValue = 5;
        Badge("b_ten_ingredients").currentValue = 8;
        Badge("b_first_ingredient").SetComplete(true);
        LoadDefinitions();
        Assert.That(Badge("b_all_missions_completed").currentValue + Badge("b_ten_ingredients").currentValue, Is.Zero);
        Assert.That(Badge("b_first_ingredient").IsComplete(), Is.True);
        Assert.That(notifications, Is.Empty);
    }

    [Test]
    public void ExploredIngredients_SurviveSavingAndOldSavesLoad()
    {
        FeedbackManager.IngredientOpened(sip.ingredients[2]);
        string json = SaveManager.ToJson(sip);
        Assert.That(SaveManager.FromJson<SIP>(json).exploredIngredients, Is.EqualTo(sip.exploredIngredients));

        var old = Newtonsoft.Json.Linq.JObject.Parse(json);
        old.Remove("exploredIngredients");
        Assert.That(SaveManager.FromJson<SIP>(old.ToString()).exploredIngredients, Is.Empty);
    }

    // ---------- Missions page ----------

    [TestCase(0, 0, ExpectedResult = "mission_progress_info")]
    [TestCase(1, 0, ExpectedResult = "mission_progress_info")]
    [TestCase(2, 5, ExpectedResult = "mission_progress_info (2/5)")]
    [TestCase(5, 5, ExpectedResult = "Completed")]
    [TestCase(6, 5, ExpectedResult = "Completed")]
    public string ProgressText(int value, int threshold)
    {
        var mission = new Mission { currentValue = value, completionThreshold = threshold };
        return MissionRules.ProgressText(mission)
            .Replace(Localization.CapGet("mission_progress_info"), "mission_progress_info")
            .Replace(Localization.CapGet("Completed"), "Completed");
    }

    [Test]
    public void ProgressText_CompletedMissionWithoutThreshold() =>
        Assert.That(MissionRules.ProgressText(new Mission { completed = true }), Is.EqualTo(Localization.CapGet("Completed")));

    [TestCase("m0", MissionDestination.None)]
    [TestCase("m1", MissionDestination.Ingredient)]
    [TestCase("m2", MissionDestination.Ingredient)]
    [TestCase("m3", MissionDestination.Stakeholders)]
    [TestCase("m4", MissionDestination.Board)]
    [TestCase("m5", MissionDestination.CoDesigners)]
    public void Destination(string id, MissionDestination expected) =>
        Assert.That(MissionRules.DestinationOf(Mission(id)), Is.EqualTo(expected));

    [Test]
    public void DestinationIngredient_HasMostInstances_FirstWhenEqual()
    {
        Assert.That(MissionRules.DestinationIngredient(sip), Is.SameAs(sip.ingredients[0]));
        sip.ingredients[3].instances.Add(new Instance());
        sip.ingredients[5].instances.Add(new Instance());
        Assert.That(MissionRules.DestinationIngredient(sip), Is.SameAs(sip.ingredients[3]));
    }

    [Test]
    public void CustomMission_AddTickUntickDelete()
    {
        Mission mission = MissionRules.AddCustom("Call the school", "Ask for the hall", "next week");
        Assert.That(sip.GetCustomMission(mission.identifier), Is.SameAs(mission));
        Assert.That((mission.title, mission.description, mission.deadline), Is.EqualTo(("Call the school", "Ask for the hall", "next week")));
        Assert.That(mission.creationDate, Is.Not.Empty);
        Assert.That(saves, Is.EqualTo(1));

        MissionRules.SetCustomCompleted(mission.identifier, true);
        Assert.That(Badge("b_ten_missions_completed").currentValue, Is.EqualTo(1));
        MissionRules.SetCustomCompleted(mission.identifier, false);
        Assert.That(Badge("b_ten_missions_completed").currentValue, Is.Zero);
        MissionRules.DeleteCustom(mission);
        Assert.That(sip.GetCustomMissions(), Is.Empty);
        Assert.That(saves, Is.EqualTo(4));
    }

    [Test]
    public void Superhero_StaysEarnedAfterUnticking()
    {
        var missions = Enumerable.Range(0, 10).Select(i => MissionRules.AddCustom("m" + i, "", "")).ToList();
        foreach (Mission m in missions) MissionRules.SetCustomCompleted(m.identifier, true);
        MissionRules.SetCustomCompleted(missions[0].identifier, false);
        Assert.That(BadgeRules.Earned(sip).Select(b => b.identifier), Is.EqualTo(new[] { "b_ten_missions_completed" }));
        Assert.That(notifications, Has.Count.EqualTo(1));
    }

    // ---------- Badges ----------

    [Test]
    public void Earned_IgnoresMissingAndUnfinished()
    {
        Assert.That(BadgeRules.Earned(null), Is.Empty);
        Assert.That(BadgeRules.Earned(new SIP(new Account("owner")) { activeBadges = null }), Is.Empty);
        sip.activeBadges.Add(null);
        Assert.That(BadgeRules.Earned(sip), Is.Empty);
    }

    [Test]
    public void EveryBadgeHasAPicture()
    {
        string resources = Path.Combine(Path.GetDirectoryName(Assets), "Resources");
        foreach (Badge badge in LoadingManager.badges)
            Assert.That(File.Exists(Path.Combine(resources, BadgeRules.PictureName(badge) + ".png")), badge.identifier);
        Assert.That(BadgeRules.PictureName(new Badge()), Is.Null);
    }

    [Test]
    public void EveryLanguage_HasTheSameRules()
    {
        string Rules(string language, string kind) => string.Join("\n", File.ReadAllLines(Definitions(language, kind))
            .Where(line => line.Trim() != "").Skip(1).Select(line => { var c = line.TrimEnd('\r').Split('\t'); return c[0] + "|" + string.Join("|", c.Skip(3)); }));
        foreach (string language in new[] { "it", "es", "fi", "bg", "bs", "sl" })
            foreach (string kind in new[] { "missions", "badges" })
                Assert.That(Rules(language, kind), Is.EqualTo(Rules("en", kind)), $"{language} {kind}");
    }

    // ---------- Helpers ----------

    private Mission Mission(string id) => sip.activeMissions.Single(m => m.identifier == id);
    private Badge Badge(string id) => sip.activeBadges.Single(b => b.identifier == id);

    private static void LoadDefinitions()
    {
        LoadingManager.missions = LoadingManager.ParseMissionsTSV(File.ReadAllText(Definitions("en", "missions")));
        LoadingManager.badges = LoadingManager.ParseBadgesTSV(File.ReadAllText(Definitions("en", "badges")));
        LoadingManager.CheckMissions();
        LoadingManager.CheckBadges();
    }

    private static string Definitions(string language, string kind) => Path.Combine(Assets, "Translations", $"{language}_{kind}.tsv");

    private static string FindStreamingAssets()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            string path = Path.Combine(folder.FullName, "Hexagons", "Assets", "StreamingAssets");
            if (Directory.Exists(path)) return path;
        }
        throw new DirectoryNotFoundException("The Unity project was not found next to SmarteraBlazor.");
    }

    // FIX-19: custom missions can be ticked and deleted by co-designers and above; adding needs the same.
    [TestCase(Role.admin, true)]
    [TestCase(Role.sipowner, true)]
    [TestCase(Role.leadcodesigner, true)]
    [TestCase(Role.codesigner, true)]
    [TestCase(Role.participant, false)]
    [TestCase(Role.guest, false)]
    [TestCase(Role.viewer, false)]
    public void CustomMissionRights(Role role, bool allowed)
    {
        var s = new SIP(new Account("x")) { associatedUsers = new List<User> { new User(SaveManager.currentSession.currentAccount.username, role) } };
        Assert.That((MissionRules.CanAdd(s), MissionRules.CanChange(s)), Is.EqualTo((allowed, allowed)));
    }

    [Test]
    public void CustomMissionsSplitByState()
    {
        var s = new SIP(new Account("x")) { customMissions = new List<Mission> { new Mission("a") { completed = true }, new Mission("b"), null } };
        Assert.That(MissionRules.Custom(s, true).Select(m => m.title), Is.EqualTo(new[] { "a" }));
        Assert.That(MissionRules.Custom(s, false).Select(m => m.title), Is.EqualTo(new[] { "b" }));
    }
}
