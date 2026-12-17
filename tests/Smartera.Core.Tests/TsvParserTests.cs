using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// TEST-1: missions/badges TSV parsing (P0L-6) and consistency of the shipped files.
public class TsvParserTests
{
    private static readonly string[] Languages = { "en", "it", "es", "bg", "bs", "sl", "fi" };

    private const string MissionHeader =
        "identifier\ttitle\tdescription\tcompletionMode\tcompletionType\tcompletionThreshold\tactivationType\tactivationThreshold";
    private const string BadgeHeader = MissionHeader + "\timageKey";

    private static string ReadTranslation(string fileName)
    {
        return File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Translations", fileName));
    }

    [Test]
    public void Missions_ValidLineParsed_MalformedLinesSkipped()
    {
        string tsv = string.Join("\r\n",
            MissionHeader,
            "m0\tTitle\tDescription\t Creation \t Instance \t3\t None \t0",
            "short\tline",
            "m_bad\tT\tD\tCreation\tInstance\tthree\tNone\t0",
            "",
            "   ");

        var missions = LoadingManager.ParseMissionsTSV(tsv);

        Assert.AreEqual(1, missions.Count);
        Mission m = missions[0];
        Assert.AreEqual("m0", m.identifier);
        Assert.AreEqual("Title", m.title);
        Assert.AreEqual("Description", m.description);
        Assert.AreEqual("Creation", m.completionMode);
        Assert.AreEqual("Instance", m.completionType);
        Assert.AreEqual(3, m.completionThreshold);
        Assert.AreEqual("None", m.activationType);
        Assert.AreEqual(0, m.activationThreshold);
    }

    [Test]
    public void Missions_HeaderOnlyOrEmpty_ReturnsEmptyList()
    {
        CollectionAssert.IsEmpty(LoadingManager.ParseMissionsTSV(MissionHeader));
        CollectionAssert.IsEmpty(LoadingManager.ParseMissionsTSV(""));
    }

    [Test]
    public void Badges_ValidLineParsed_MalformedLinesSkipped()
    {
        string tsv = string.Join("\n",
            BadgeHeader,
            "b1\tName\tDescription\tCreation\tInstance\t5\tNone\t0\t badge_img ",
            "b_short\tName\tDescription\tCreation\tInstance\t5\tNone\t0",
            "b_bad\tName\tDescription\tCreation\tInstance\t5\tNone\tx\timg");

        var badges = LoadingManager.ParseBadgesTSV(tsv);

        Assert.AreEqual(1, badges.Count);
        Badge b = badges[0];
        Assert.AreEqual("b1", b.identifier);
        Assert.AreEqual("Name", b.name);
        Assert.AreEqual(5, b.completionThreshold);
        Assert.AreEqual("badge_img", b.imageKey);
    }

    [TestCaseSource(nameof(Languages))]
    public void ShippedMissions_MatchEnglish(string lang)
    {
        var en = LoadingManager.ParseMissionsTSV(ReadTranslation("en_missions.tsv"));
        var other = LoadingManager.ParseMissionsTSV(ReadTranslation($"{lang}_missions.tsv"));

        Assert.IsNotEmpty(en);
        CollectionAssert.AreEqual(en.Select(Key), other.Select(Key));

        static string Key(Mission m) =>
            $"{m.identifier}|{m.completionMode}|{m.completionType}|{m.completionThreshold}|{m.activationType}|{m.activationThreshold}";
    }

    [TestCaseSource(nameof(Languages))]
    public void ShippedBadges_MatchEnglish(string lang)
    {
        var en = LoadingManager.ParseBadgesTSV(ReadTranslation("en_badges.tsv"));
        var other = LoadingManager.ParseBadgesTSV(ReadTranslation($"{lang}_badges.tsv"));

        Assert.IsNotEmpty(en);
        CollectionAssert.AreEqual(en.Select(Key), other.Select(Key));

        static string Key(Badge b) =>
            $"{b.identifier}|{b.completionMode}|{b.completionType}|{b.completionThreshold}|{b.activationType}|{b.activationThreshold}|{b.imageKey}";
    }
}
