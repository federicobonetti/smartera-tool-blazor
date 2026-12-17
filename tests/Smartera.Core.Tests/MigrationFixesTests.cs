using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// FIX-1, FIX-2, FIX-10, FIX-15 (PLAN.md 7h): bugs found by the migration inventory.
public class MigrationFixesTests
{
    private Save previousSession;
    private List<Mission> previousMissions;

    [SetUp]
    public void SetUp()
    {
        previousSession = SaveManager.currentSession;
        previousMissions = LoadingManager.missions;
        SaveManager.currentSession = new Save();
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.currentSession = previousSession;
        LoadingManager.missions = previousMissions;
    }

    // FIX-1: the first period used to be counted twice when the total was still empty.
    [Test]
    public void AddDuration_FirstPeriod_IsCountedOnce()
    {
        Assert.AreEqual("01:30:00", Session.AddDuration(null, "01:30:00"));
        Assert.AreEqual("01:30:00", Session.AddDuration("", "01:30:00"));
    }

    [Test]
    public void AddDuration_AddsToExistingTotal()
    {
        Assert.AreEqual("1.02:00:00", Session.AddDuration("1.00:30:00", "01:30:00"));
    }

    // SESSION-1: dates in old saves.
    [TestCase("2025-05-28 10:00:00", "2025-05-28 10:00:00")]
    [TestCase("28/05/2025 10:00:00", "2025-05-28 10:00:00")]
    [TestCase("05/06/2025 10:00:00", "2025-06-05 10:00:00")]
    [TestCase("5/28/2025 9:05:00 AM", "2025-05-28 09:05:00")]
    [TestCase("", null)]
    [TestCase(null, null)]
    [TestCase("yesterday", null)]
    public void TryParseDate_ReadsCurrentAndOldFormats(string saved, string expected)
    {
        bool isReadable = SaveManager.TryParseDate(saved, out System.DateTime date);
        Assert.AreEqual(expected != null, isReadable);
        if (isReadable)
            Assert.AreEqual(SaveManager.InvariantParse(expected), date);
    }

    [TestCase("28/05/2025 10:00:00", "2025-05-28 11:30:00", "01:30:00")]
    [TestCase("2025-05-28 10:00:00", "2025-05-29 11:00:00", "1.01:00:00")]
    [TestCase(null, "2025-05-28 11:30:00", "00:00:00")]
    public void DurationBetween_UnreadableDateCountsAsZero(string start, string end, string expected)
    {
        Assert.AreEqual(expected, SaveManager.DurationBetween(start, end));
    }

    // FIX-2: each SIP gets its own copy of a standard mission, so progress is not shared.
    [Test]
    public void CheckMissions_GivesEachSIPItsOwnMission()
    {
        SIP first = new SIP(new Account("tester"));
        SIP second = new SIP(new Account("tester"));
        SaveManager.currentSession.SIPs = new List<SIP> { first, second };
        LoadingManager.missions = new List<Mission> { new Mission { identifier = "m1", title = "Mission", completionThreshold = 3 } };

        LoadingManager.CheckMissions();

        Mission a = first.activeMissions.Find(m => m.identifier == "m1");
        Mission b = second.activeMissions.Find(m => m.identifier == "m1");
        Assert.IsNotNull(a);
        Assert.IsNotNull(b);
        Assert.AreNotSame(a, b);
        Assert.AreNotSame(LoadingManager.missions[0], a);

        a.currentValue = 2;
        a.completed = true;
        Assert.AreEqual(0, b.currentValue);
        Assert.IsFalse(b.completed);
        Assert.AreEqual(3, b.completionThreshold);
    }

    // FIX-10: the ingredient bubble lists the ingredient's card titles, and only those.
    [Test]
    public void BuildIngredientDescription_ListsTitlesOfMatchingCardsOnly()
    {
        List<Card> cards = new List<Card>
        {
            new Card { ingredient = "People", title = "Local communities " },
            new Card { ingredient = "People", title = "Universities" },
            new Card { ingredient = "Data", title = "Open data" },
            new Card { ingredient = "People", title = "  " },
        };

        string description = LoadingManager.BuildIngredientDescription(cards, "People");

        Assert.AreEqual("• Local communities\n• Universities", description);
    }

    [Test]
    public void BuildIngredientDescription_NoCards_IsEmpty()
    {
        Assert.AreEqual(string.Empty, LoadingManager.BuildIngredientDescription(null, "People"));
        Assert.AreEqual(string.Empty, LoadingManager.BuildIngredientDescription(new List<Card>(), "People"));
    }

    // FIX-15: full names, codes and the old "smartness" name all resolve to the same description key.
    [TestCase("People", "ingdesc_people")]
    [TestCase("Equipment and Physical Infrastructures", "ingdesc_equipment")]
    [TestCase("equipment", "ingdesc_equipment")]
    [TestCase("Smartness assessment", "ingdesc_further")]
    [TestCase("smartness", "ingdesc_further")]
    [TestCase("Further assessments", "ingdesc_further")]
    [TestCase("Environmental sustainability", "ingdesc_sustainability")]
    public void IngredientDescriptionKey_UsesIngredientCode(string ingredientName, string expectedKey)
    {
        Assert.AreEqual(expectedKey, LoadingManager.IngredientDescriptionKey(ingredientName));
    }

    // FIX-15: every ingredient has a non-empty description in every *_ui.tsv.
    [Test]
    public void EveryUiFile_HasADescriptionForEveryIngredient()
    {
        string folder = Path.Combine(Application.streamingAssetsPath, "Translations");
        string[] files = Directory.GetFiles(folder, "*_ui.tsv");
        Assert.AreEqual(7, files.Length, "expected the 7 language files");

        HashSet<string> keys = new HashSet<string>(
            Ingredient.ingcodes.Values.Select(code => LoadingManager.IngredientDescriptionKey(code)));

        foreach (string file in files)
        {
            Dictionary<string, string> entries = File.ReadAllLines(file)
                .Select(line => line.TrimEnd('\r').Split('\t'))
                .Where(parts => parts.Length >= 2)
                .GroupBy(parts => parts[0])
                .ToDictionary(g => g.Key, g => g.First()[1]);
            foreach (string key in keys)
            {
                Assert.IsTrue(entries.TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text),
                    $"{Path.GetFileName(file)} is missing {key}");
            }
        }
    }
}
