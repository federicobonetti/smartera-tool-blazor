using UnityEngine;
// M3-4 part B: the SIP's stakeholder types (StakeholderRules), stored as Unity stores them.
public class StakeholderRulesTests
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
        Localization.SetLocalizedStrings(new Dictionary<string, string>
        {
            ["stakeholder_academic"] = "Istituti accademici e di ricerca",
            ["stakeholder_experts"] = "Esperti e professionisti",
        });
    }

    [TearDown]
    public void TearDown()
    {
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
        Localization.SetLocalizedStrings(Localization.LoadLocalizationData(
            File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Translations/en_ui.tsv"))));
    }

    [TestCase("en")]
    [TestCase("it")]
    [TestCase("es")]
    [TestCase("fi")]
    [TestCase("bg")]
    [TestCase("bs")]
    [TestCase("sl")]
    public void LabelsMatchUnitysTranslations(string language)
    {
        string file = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory,
            "../../../../../../Hexagons/Assets/StreamingAssets/Translations", $"{language}_ui.tsv"));
        var unity = File.ReadAllLines(file).Select(l => l.Split('\t')).Where(f => f.Length > 1 && f[0].StartsWith("stakeholder_"))
            .ToDictionary(f => f[0].Substring("stakeholder_".Length), f => f[1].Trim());
        int index = new[] { "en", "it", "es", "fi", "bg", "bs", "sl" }.ToList().IndexOf(language);
        Assert.That(unity.Keys, Is.EquivalentTo(StakeholderRules.Codes));
        foreach (string code in StakeholderRules.Codes)
            Assert.That(StakeholderRules.Labels[code][index], Is.EqualTo(unity[code]), $"{language} {code}");
    }

    [Test]
    public void AnyLanguagesLabelIsRecognised()
    {
        Assert.That(StakeholderRules.CodeOf("Academic and research institutions"), Is.EqualTo("academic"));
        Assert.That(StakeholderRules.CodeOf(" akademske i istraživačke institucije "), Is.EqualTo("academic"));
        Assert.That(StakeholderRules.CodeOf("experts"), Is.EqualTo("experts"));
        Assert.That(StakeholderRules.CodeOf("Farmers"), Is.Null);
        Assert.That(StakeholderRules.Label("Academic and research institutions"), Is.EqualTo("Istituti accademici e di ricerca"), "shown in the current language");
        Assert.That(StakeholderRules.Label("Farmers"), Is.EqualTo("Farmers"), "unknown: as stored, as Unity");
    }

    [Test]
    public void AddStoresTheCurrentLabelAsUnityAndRefusesTheSameTypeInAnotherLanguage()
    {
        Assert.That(StakeholderRules.Add(sip, "academic", "University of the valley"), Is.True);
        Assert.That(sip.stakeholderTypes.Single().type, Is.EqualTo("Istituti accademici e di ricerca"));
        Assert.That(sip.stakeholderTypes.Single().description, Is.EqualTo("University of the valley"));
        Assert.That(SaveManager.TryParseDate(sip.stakeholderTypes.Single().creationDate, out _), Is.True);

        sip.stakeholderTypes.Add(new StakeholderType("Experts and professionals", "Foresters")); // stored by Unity in English
        Assert.That(StakeholderRules.Has(sip, "experts"), Is.True);
        Assert.That(StakeholderRules.Add(sip, "experts", "Again"), Is.False);
        Assert.That(StakeholderRules.Add(sip, "nobody", "x"), Is.False);
        Assert.That(sip.GetStakeholderCount(), Is.EqualTo(2));
    }

    [Test]
    public void DeleteRemovesFromTheSipAndItsSessionsByValue()
    {
        var experts = new StakeholderType("Experts and professionals", "Foresters");
        var academic = new StakeholderType("Academic and research institutions", "University");
        sip.stakeholderTypes.AddRange(new[] { experts, academic });
        var session = new Session { id = "s", sessionNumber = 1 };
        session.stakeholderTypes.Add(new StakeholderType("Esperti e professionisti", "Foresters")); // a copy, as after a reload
        session.stakeholderTypes.Add(new StakeholderType("Academic and research institutions", "University"));
        sip.AddSession(session);

        StakeholderRules.Delete(sip, new StakeholderType("Experts and professionals", "Foresters"));

        Assert.That(sip.stakeholderTypes, Is.EqualTo(new[] { academic }));
        Assert.That(session.stakeholderTypes.Select(s => s.type), Is.EqualTo(new[] { "Academic and research institutions" }));
    }

    [TestCase(Role.admin, true, true)]
    [TestCase(Role.sipowner, true, true)]
    [TestCase(Role.leadcodesigner, true, false)]
    [TestCase(Role.codesigner, true, false)]
    [TestCase(Role.participant, false, false)]
    [TestCase(Role.viewer, false, false)]
    public void RightsMatchUnity(Role role, bool add, bool delete)
    {
        var s = new SIP(new Account("x")) { associatedUsers = new List<User> { new User("owner", role) } };
        Assert.That((StakeholderRules.CanAdd(s), StakeholderRules.CanDelete(s)), Is.EqualTo((add, delete)));
    }
}
