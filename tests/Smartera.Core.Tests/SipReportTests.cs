using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

// M2-4: what the SIP report holds and in which order (Unity: the scene under TemplateView.contentParent).
public class SipReportTests
{
    private Save previousSession;
    private SIP previousSip;
    private CultureInfo previousCulture;
    private SIP sip;
    private int saves;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip, previousCulture) =
            (SaveManager.currentSession, SaveManager.currentSIP, CultureInfo.CurrentCulture);
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner";
        Load(0);
        Localization.SetLocalizedStrings(Localization.LoadLocalizationData(ReadFile("Translations/en_ui.tsv")));
        saves = 0;
        SaveManager.SaveRequested += CountSave;
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.SaveRequested -= CountSave;
        (SaveManager.currentSession, SaveManager.currentSIP, CultureInfo.CurrentCulture) =
            (previousSession, previousSip, previousCulture);
    }

    private void CountSave() => saves++;

    private static string ReadFile(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));

    private void Load(int index) =>
        SaveManager.currentSIP = sip = SaveManager.FromJson<Save>(ReadFile("demo_save.json")).SIPs[index];

    private void SignInAs(Role role)
    {
        sip.associatedUsers.RemoveAll(u => u.username == "owner");
        sip.associatedUsers.Add(new User("owner", role));
    }

    private static List<string> Headings(string html, int level) =>
        Regex.Matches(html, $"<h{level}><b>(.*?)</b></h{level}>").Select(m => m.Groups[1].Value).ToList();

    [Test]
    public void Page_HasTheSectionsInUnityOrder()
    {
        string html = new SipReport().BuildHtml();

        Assert.That(Headings(html, 1), Is.EqualTo(new[] { "SIP report" }));
        Assert.That(Headings(html, 2),
            Is.EqualTo(new[] { "Dimensions", "Context", "Ingredients", "Stakeholders", "Sessions" }));
        Assert.That(Headings(html, 3).Take(3), Is.EqualTo(new[] { "Title", "Description", "Challenges addressed" }));
        Assert.That(html.IndexOf("<h2><b>Ingredients"), Is.LessThan(html.IndexOf(SipReport.ImageIdentifier)));
        Assert.That(Regex.Matches(html, "<div").Count, Is.EqualTo(Regex.Matches(html, "</div>").Count));
    }

    [Test]
    public void Page_LeavesOutBlankFieldsAndUncheckedDimensions()
    {
        sip.template.country = " ";
        sip.template.region = null;

        List<string> boxes = Headings(new SipReport().BuildHtml(), 3);

        Assert.That(boxes, Does.Not.Contain("Country").And.Not.Contain("Region").And.Contain("Place"));
        Assert.That(boxes, Does.Contain("Enabling factors").And.Not.Contain("Mobility and transport"));
    }

    [Test]
    public void Page_ListsOnlyActiveIngredientsWithInstances()
    {
        Ingredient inactive = sip.GetIngredients().First(i => i.instances.Count > 0);
        inactive.active = false;

        var report = new SipReport();

        Assert.That(report.GetIngredients(), Is.Not.Empty);
        Assert.That(report.GetIngredients(), Has.None.SameAs(inactive));
        Assert.That(report.GetIngredients(), Has.All.Matches<Ingredient>(i => i.active && i.instances.Count > 0));
        Assert.That(Headings(report.BuildHtml(), 4),
            Has.Count.EqualTo(report.GetIngredients().Sum(i => i.instances.Count(n => !string.IsNullOrWhiteSpace(n.name)))));
    }

    [Test]
    public void SessionStakeholders_AreInsideTheSessionBox()
    {
        sip.sessions = new List<Session>
        {
            new Session { title = "Kick-off", stakeholderTypes = new List<StakeholderType> { new StakeholderType("School", "") } },
            new Session { title = "Review" },
        };

        Assert.That(new SipReport().BuildHtml(), Does.Contain(
            "<div class=\"info-box\"><h3><b>Kick-off</b></h3><div class=\"chip\">School</div></div>" +
            "<div class=\"info-box\"><h3><b>Review</b></h3></div>"));
    }

    [Test]
    public void Chips_HaveUnitysPurple() =>
        Assert.That(new SipReport().BuildHtml(), Does.Contain("background-color: #B055FFFF;"));

    [Test]
    public void WithoutPicture_TheRestOfThePageIsTheSame()
    {
        var report = new SipReport();

        string without = report.BuildHtml(withImage: false);

        Assert.That(without, Does.Not.Contain("<img"));
        Assert.That(Regex.Replace(report.BuildHtml(), "<img[^>]*>", ""), Is.EqualTo(without));
    }

    [Test]
    public void Title_DefaultsToTheSipTitle_AndEditingKeepsTheSipTitle()
    {
        Load(1);
        SignInAs(Role.sipowner);
        string sipTitle = sip.GetTitle();
        var report = new SipReport();
        Assert.That(report.Get(SipReportField.Title), Is.EqualTo(sipTitle));

        report.Set(SipReportField.Title, "Final report");

        Assert.That(report.Get(SipReportField.Title), Is.EqualTo("Final report"));
        Assert.That(sip.GetTitle(), Is.EqualTo(sipTitle));
        Assert.That(report.FileName, Is.EqualTo(sipTitle + "_report.html"));
    }

    [Test]
    public void Edits_GoToTheSavedFields_AndSaveOnce()
    {
        SignInAs(Role.codesigner);
        sip.template = null; // a save without report data
        var report = new SipReport();
        foreach (SipReportField field in Enum.GetValues<SipReportField>())
            report.Set(field, field.ToString());
        foreach (SipReportDimension dimension in SipReport.Dimensions)
            report.SetChecked(dimension, true);

        Assert.That(saves, Is.EqualTo(7 + 6));
        Template t = sip.template;
        Assert.That(new[] { t.title, t.description, t.challengesAddressed, t.country, t.region, t.place, t.populationAffected },
            Is.EqualTo(new[] { "Title", "Description", "Challenges", "Country", "Region", "Place", "Population" }));
        Assert.That(new[] { t.enabling, t.mobility, t.government, t.economy, t.environment, t.services }, Has.All.True);
        Assert.That(SipReport.MainFields.Concat(SipReport.ContextFields), Is.EquivalentTo(Enum.GetValues<SipReportField>()));
    }

    // REPORT-6
    [TestCase(Role.codesigner, true)]
    [TestCase(Role.participant, false)]
    [TestCase(Role.viewer, false)]
    public void OnlyCodesignersAndAbove_Edit(Role role, bool allowed)
    {
        SignInAs(role);
        var report = new SipReport();
        bool before = report.IsChecked(SipReportDimension.Mobility);

        report.Set(SipReportField.Place, "Elsewhere");
        report.SetChecked(SipReportDimension.Mobility, !before);

        Assert.That(report.CanEdit, Is.EqualTo(allowed));
        Assert.That(report.Get(SipReportField.Place) == "Elsewhere", Is.EqualTo(allowed));
        Assert.That(report.IsChecked(SipReportDimension.Mobility) != before, Is.EqualTo(allowed));
        Assert.That(saves, Is.EqualTo(allowed ? 2 : 0));
    }

    [Test]
    public void SomeoneOutsideTheSip_ReadsButDoesNotEdit()
    {
        sip.associatedUsers.Clear();
        Assert.That(new SipReport().CanEdit, Is.False);
        Assert.That(new SipReport().BuildHtml(), Does.Contain("Smart forest management"));
    }

    [Test]
    public void InvisibleCharactersFromUnity_AreNotText()
    {
        sip.template.country = "\u200B\u200B";
        sip.template.place = "Pine Valley\u200B";
        sip.template.title = "\u200B";
        var report = new SipReport();

        Assert.That(report.Get(SipReportField.Title), Is.EqualTo(sip.GetTitle()));
        Assert.That(report.Get(SipReportField.Place), Is.EqualTo("Pine Valley"));
        Assert.That(Headings(report.BuildHtml(), 3), Does.Not.Contain("Country"));
    }

    [Test]
    public void DimensionNames_ArePrintedOnce() =>
        Assert.That(new SipReport().BuildHtml(), Does.Contain("<h3><b>Enabling factors</b></h3></div>"));

    [Test]
    public void OpeningAndPrinting_SavesNothing()
    {
        new SipReport().BuildHtml();
        Assert.That(saves, Is.Zero);
    }

    [Test]
    public void Labels_ExistInEveryLanguage([Values("en", "it", "es", "fi", "bg", "bs", "sl")] string language)
    {
        string[] keys = File.ReadAllLines(Path.Combine(Application.streamingAssetsPath, "Translations", $"{language}_ui.tsv"))
            .Select(line => line.Split('\t')[0]).ToArray();

        IEnumerable<string> needed = Enum.GetValues<SipReportField>().Select(SipReport.LabelKey)
            .Concat(SipReport.Dimensions.Select(SipReport.LabelKey))
            .Concat(new[] { "sip_report", "dimensions", "context", "ingredients", "stakeholders", "sessions" });

        Assert.That(needed, Is.SubsetOf(keys));
    }
}
