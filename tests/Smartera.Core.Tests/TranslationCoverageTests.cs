using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using UnityEngine;

// M2-3 (brought forward from M5): every text exists in all 7 languages, read with the app's own parser.
public class TranslationCoverageTests
{
    private static readonly string[] Languages = { "en", "it", "es", "fi", "bg", "bs", "sl" };

    private static string Folder([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
    private static string WebFolder => Path.GetFullPath(Path.Combine(Folder(), "../../src/Smartera.Web"));
    private static string UnityTranslations => Path.Combine(Application.streamingAssetsPath, "Translations");

    private static Dictionary<string, string> Ui(string language) =>
        Localization.LoadLocalizationData(File.ReadAllText(Path.Combine(UnityTranslations, $"{language}_ui.tsv")));

    private static Dictionary<string, string> Web(string language) =>
        Localization.LoadLocalizationData(File.ReadAllText(Path.Combine(WebFolder, "wwwroot/translations", $"{language}_web.tsv")));

    private static IEnumerable<string> OtherLanguages() => Languages.Skip(1);

    [TestCaseSource(nameof(OtherLanguages))]
    public void UnityTextsHaveTheSameKeysAsEnglish(string language) => SameKeys(Ui("en"), Ui(language));

    [TestCaseSource(nameof(OtherLanguages))]
    public void WebTextsHaveTheSameKeysAsEnglish(string language) => SameKeys(Web("en"), Web(language));

    private static void SameKeys(Dictionary<string, string> english, Dictionary<string, string> other)
    {
        Assert.That(english.Keys.Except(other.Keys), Is.Empty, "missing");
        Assert.That(other.Keys.Except(english.Keys), Is.Empty, "not in English");
    }

    [TestCaseSource(nameof(Languages))]
    public void NoTextIsEmpty(string language)
    {
        Assert.That(Ui(language).Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => t.Key), Is.Empty, "ui");
        Assert.That(Web(language).Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => t.Key), Is.Empty, "web");
    }

    // The web texts are added after Unity's: a shared key would silently replace Unity's text.
    [Test]
    public void WebKeysDoNotReplaceUnityKeys() => Assert.That(Web("en").Keys.Intersect(Ui("en").Keys), Is.Empty);

    // Every literal key the web app asks for exists. Keys built at run time (e.g. "ing_" + code) are not seen here.
    [Test]
    public void EveryKeyTheWebAppUsesExists()
    {
        var known = Ui("en").Keys.Concat(Web("en").Keys).ToHashSet();
        var used = Directory.EnumerateFiles(WebFolder, "*.*", SearchOption.AllDirectories)
            .Where(f => (f.EndsWith(".razor") || f.EndsWith(".cs")) && !f.Contains("/bin/") && !f.Contains("/obj/"))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"Localization\.(?:Cap)?Get\(""([^""]+)""\)")
                .Select(m => (key: m.Groups[1].Value, file: Path.GetFileName(f))))
            .ToList();
        Assert.That(used, Is.Not.Empty);
        Assert.That(used.Where(u => !known.Contains(u.key)).Select(u => $"{u.file}: {u.key}"), Is.Empty);
    }

    // A language switch renames missions and badges by identifier: each language must have the same ones.
    [TestCaseSource(nameof(OtherLanguages))]
    public void MissionsAndBadgesMatchEnglish(string language)
    {
        List<Mission> Missions(string l) => LoadingManager.ParseMissionsTSV(File.ReadAllText(Path.Combine(UnityTranslations, $"{l}_missions.tsv")));
        List<Badge> Badges(string l) => LoadingManager.ParseBadgesTSV(File.ReadAllText(Path.Combine(UnityTranslations, $"{l}_badges.tsv")));
        Assert.That(Missions(language).Select(m => m.identifier), Is.EqualTo(Missions("en").Select(m => m.identifier)), "missions");
        Assert.That(Badges(language).Select(b => b.identifier), Is.EqualTo(Badges("en").Select(b => b.identifier)), "badges");
    }
}
