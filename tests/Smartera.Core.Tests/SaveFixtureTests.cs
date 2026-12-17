using System.Globalization;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Smartera.Web.SaveCheck;
using UnityEngine;

// M2-1: every old save form loads, is converted the way Unity converts it, and saves again unchanged.
// Hand-made saves are in Fixtures/legacy (no personal data); the Unity project's own saves are added to the list.
public class SaveFixtureTests
{
    private Save previousSession;
    private SIP previousSip;
    private List<Mission> previousMissions;
    private List<Badge> previousBadges;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        (previousMissions, previousBadges) = (LoadingManager.missions, LoadingManager.badges);
    }

    [TearDown]
    public void TearDown()
    {
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
        (LoadingManager.missions, LoadingManager.badges) = (previousMissions, previousBadges);
    }

    private static string Folder([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
    private static string LegacyFolder => Path.Combine(Folder(), "Fixtures", "legacy");
    private static string Translation(string name) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Translations", name));

    private static IEnumerable<string> AllFixtures() =>
        Directory.GetFiles(LegacyFolder, "*.json").Select(f => "legacy/" + Path.GetFileName(f))
            .Concat(Directory.GetFiles(Application.streamingAssetsPath, "*save*.json").Select(f => "unity/" + Path.GetFileName(f)))
            .OrderBy(f => f);

    private static string Read(string fixture) => fixture.StartsWith("legacy/")
        ? File.ReadAllText(Path.Combine(LegacyFolder, fixture["legacy/".Length..]))
        : File.ReadAllText(Path.Combine(Application.streamingAssetsPath, fixture["unity/".Length..]));

    // Unity's steps: opening a SIP checks missions and badges (SaveManager.AssignCurrentSIP), opening the board turns
    // ingredient names into codes (BoardView), showing SESAM fills the code of old emotion entries (SESAMHelper).
    // SaveProbe.Run does the first two and fails when a second load and save changes the text.
    private static (Save save, string saved) LoadAndConvert(string json)
    {
        SaveProbe.Run(json, Translation("en_missions.tsv"), Translation("en_badges.tsv"));
        Save save = SaveManager.currentSession;
        foreach (SIP sip in save.SIPs)
            foreach (EmotionMapEntry entry in sip.sesam?.emotionEntries ?? new List<EmotionMapEntry>())
                Dimensions.MigrateEmotionEntryCode(entry);
        string saved = SaveManager.ToJson(save);
        return (save, saved);
    }

    private (Save save, string saved) Open(string legacyName) => LoadAndConvert(Read($"legacy/{legacyName}.json"));

    [Test]
    public void FixtureSetIsComplete()
    {
        Assert.That(Directory.GetFiles(LegacyFolder, "*.json").Length, Is.EqualTo(11));
        Assert.That(AllFixtures().Count(f => f.StartsWith("unity/")), Is.EqualTo(6));
    }

    [TestCaseSource(nameof(AllFixtures))]
    public void LoadsConvertsAndRoundTrips(string fixture)
    {
        string original = Read(fixture);
        (Save save, string saved) = LoadAndConvert(original);

        Assert.That(save.SIPs.Count, Is.EqualTo(((JArray)JObject.Parse(original)["SIPs"])?.Count ?? 0));
        string again = SaveManager.ToJson(SaveManager.FromJson<Save>(saved));
        Assert.That(again, Is.EqualTo(saved), "a second load and save changes the text");
    }

    // Unity reads the converted save: converting must not lose a field that a plain load and save keeps. (Fields the
    // model no longer has, such as currentSIPName in the oldest saves, are dropped by any load, Unity's included.)
    [TestCaseSource(nameof(AllFixtures))]
    public void ConvertingLosesNoField(string fixture)
    {
        string original = Read(fixture);
        SaveManager.currentSession = new Save();
        string plain = SaveManager.ToJson(SaveManager.FromJson<Save>(original));
        JToken saved = JToken.Parse(LoadAndConvert(original).saved);
        var missing = Leaves(JToken.Parse(plain))
            .Where(v => v.Type != JTokenType.Null)
            .Select(v => v.Path)
            .Where(path => saved.SelectToken(path) == null)
            .ToList();
        Assert.That(missing, Is.Empty);
    }

    private static IEnumerable<JValue> Leaves(JToken token) => token is JContainer c ? c.Descendants().OfType<JValue>() : Enumerable.Empty<JValue>();

    [Test]
    public void FullIngredientNamesBecomeCodes()
    {
        SIP sip = Open("full-ingredient-names").save.SIPs[0];
        Assert.That(sip.GetIngredients().Select(i => i.name), Is.EqualTo(new[]
            { "people", "equipment", "economic", "political", "communication", "digital", "hardware", "legal", "further" }));
        Assert.That(sip.GetAllInstances().Select(i => i.ingredientCategory), Is.EquivalentTo(new[] { "people", "equipment", "communication", "legal" }));
    }

    [Test]
    public void IngredientCodesStayAsTheyAre()
    {
        SIP sip = Open("ingredient-codes").save.SIPs[0];
        Assert.That(sip.GetIngredients().Select(i => i.name), Is.EqualTo(new[] { "people", "equipment", "legal", "digital", "smartness", "sustainability" }));
        Assert.That(sip.GetAllInstances().Select(i => i.ingredientCategory), Is.EqualTo(new[] { "people", "equipment" }));
    }

    [Test]
    public void OldSmartnessNameBecomesItsCode()
    {
        SIP sip = Open("smartness-assessment-name").save.SIPs[0];
        Assert.That(sip.GetIngredients().Select(i => i.name), Is.All.EqualTo("smartness"));
        Assert.That(sip.GetAllInstances().Single().ingredientCategory, Is.EqualTo("smartness"));
    }

    [Test]
    public void OldSustainabilityNameBecomesItsCode()
    {
        SIP sip = Open("environmental-sustainability-name").save.SIPs[0];
        Assert.That(sip.GetIngredients().Single().name, Is.EqualTo("sustainability"));
        Assert.That(sip.GetAllInstances().Single().ingredientCategory, Is.EqualTo("sustainability"));
    }

    [Test]
    public void OldMissionsGetTheCompletionFields()
    {
        SIP sip = Open("missions-before-completion-fields").save.SIPs[0];
        Mission m1 = sip.activeMissions.Single(m => m.identifier == "m1");
        Mission m2 = sip.activeMissions.Single(m => m.identifier == "m2");

        Assert.That(m1.completionMode, Is.EqualTo("Interaction"));
        Assert.That(m1.completionThreshold, Is.EqualTo(3));
        Assert.That(m1.completionType, Is.Not.Empty);
        Assert.That((m1.type, m1.mode, m1.threshold, m1.counter), Is.EqualTo((1, 1, 3, 2)), "old fields are kept for old clients");
        Assert.That(m2.completionMode, Is.EqualTo("Creation"));
        Assert.That(m1.title, Is.EqualTo(LoadingManager.missions.Single(m => m.identifier == "m1").title), "title in the current language");

        // Missions the save lacked are added; custom missions stay apart.
        Assert.That(sip.activeMissions.Select(m => m.identifier), Is.EquivalentTo(LoadingManager.missions.Select(m => m.identifier)));
        Assert.That(sip.GetCustomMissions().Single().identifier, Is.EqualTo("custom-1"));
    }

    [Test]
    public void EmotionsSavedByNameGetTheirCode()
    {
        List<EmotionMapEntry> entries = Open("emotions-by-dimension-name").save.SIPs[0].sesam.emotionEntries;
        Assert.That(entries.Select(e => e.dimensionCode), Is.EqualTo(new[]
            { "economy_factor", "mobility_transport", "environmental_climate", "", "mobility_transport" }));
        Assert.That(entries[1].dimension, Is.EqualTo("Mobilità"), "the saved name is kept for old clients");
    }

    [Test]
    public void SesamWithoutEmotionEntriesOpens()
    {
        Save save = Open("no-emotion-entries").save;
        SesamContent content = LoadSesamContent();
        foreach (SIP sip in save.SIPs)
        {
            SaveManager.currentSIP = sip;
            var assessment = new SesamAssessment(sip, content);
            Assert.That(assessment.Data.emotionEntries, Is.Empty, sip.id);
            Assert.DoesNotThrow(() => SesamReport.Build(assessment, default), sip.id);
        }
    }

    [Test]
    public void SipsWithoutSesamOpenTheQuestionnaire()
    {
        Save save = Open("no-sesam").save;
        SesamContent content = LoadSesamContent();
        foreach (SIP sip in save.SIPs)
        {
            Assert.That(sip.sesam, Is.Null, $"{sip.id}: loading does not invent a SESAM");
            SaveManager.currentSIP = sip;
            var assessment = new SesamAssessment(sip, content);
            Assert.That(sip.sesam, Is.SameAs(assessment.Data), $"{sip.id}: opening creates it");
        }
    }

    private static SesamContent LoadSesamContent()
    {
        string Read(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));
        return SesamContent.Load(Read("Translations/en_SESAMQualitative.json"), Read("Translations/en_SESAMQuantitative.json"),
            Read("SESAMPairwiseMap.json"), Read("sesamScoring.json"), Read("dimension-ingredient_mapping.json"));
    }

    [Test]
    public void OldDateFormatsAreReadAndKept()
    {
        (Save save, string saved) = Open("old-date-formats");
        SIP sip = save.SIPs[0];
        var expected = new DateTime(2025, 5, 28, 10, 0, 0);

        Assert.That(SaveManager.TryParseDate(sip.creationDate, out DateTime created) && created == expected, sip.creationDate);
        List<Instance> instances = sip.GetAllInstances();
        Assert.That(SaveManager.TryParseDate(instances[0].creationDate, out DateTime dayFirst) && dayFirst == expected);
        Assert.That(SaveManager.TryParseDate(instances[1].creationDate, out DateTime us) && us == expected);
        Assert.That(SaveManager.TryParseDate(instances[2].creationDate, out _), Is.False);

        List<Session> sessions = sip.GetSessions();
        Assert.That(SaveManager.DurationBetween(sessions[0].startDate, sessions[0].endDate), Is.EqualTo("02:30:00"));
        Assert.That(SaveManager.DurationBetween(sessions[1].startDate, sessions[1].endDate), Is.EqualTo("01:15:00"));

        SaveManager.currentSIP = sip;
        List<TimelineItem> items = null;
        Assert.DoesNotThrow(() => items = Timeline.ItemsOf(sip, new DateTime(2025, 6, 1)));
        Assert.That(items, Is.Not.Empty);

        // The save format does not change: dates are written back as they were read.
        Assert.That(saved, Does.Contain("\"28/05/2025 10:00:00\"").And.Contain("\"5/28/2025 10:00:00 AM\"").And.Contain("\"someday\""));
    }

    [Test]
    public void SipWithoutCreatorKeepsItsPeople()
    {
        SIP sip = Open("sip-without-creator").save.SIPs[0];
        Assert.That(sip.associatedUsers.Select(u => (u.username, u.role)),
            Is.EqualTo(new[] { ("someone-else", Role.sipowner), ("tester", Role.codesigner) }));
    }

    [Test]
    public void NullAndEmptyListsAreSafe()
    {
        foreach (SIP sip in Open("empty-lists").save.SIPs)
        {
            Assert.That(sip.GetIngredients(), Is.Empty, sip.id);
            Assert.That(sip.GetSessions(), Is.Empty, sip.id);
            Assert.That(sip.GetAllInstances(), Is.Empty, sip.id);
            Assert.That(sip.GetCustomMissions(), Is.Empty, sip.id);
            Assert.That(sip.GetStakeholderTypes(), Is.Empty, sip.id);
            Assert.That(sip.activeMissions.Select(m => m.identifier), Is.EquivalentTo(LoadingManager.missions.Select(m => m.identifier)), sip.id);
        }
    }
}
