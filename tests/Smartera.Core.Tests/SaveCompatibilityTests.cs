using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

// TEST-1: save files must keep loading (P0L-1/P0L-2) and new saves must round-trip.
public class SaveCompatibilityTests
{
    private Save previousSession;
    private SIP previousSIP;

    [SetUp]
    public void SetUp()
    {
        // SIP has only SIP(Account); when JSON is deserialized the creator is null and the
        // constructor falls back to SaveManager.currentSession, as it does in the app.
        previousSession = SaveManager.currentSession;
        previousSIP = SaveManager.currentSIP;
        SaveManager.currentSession = new Save();
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.currentSession = previousSession;
        SaveManager.currentSIP = previousSIP;
    }

    private static string[] SaveFixtures()
    {
        string dir = Application.streamingAssetsPath;
        if (!Directory.Exists(dir))
            return new string[0];
        return Directory.GetFiles(dir, "*save*.json")
            .Select(Path.GetFileName)
            .OrderBy(f => f)
            .ToArray();
    }

    private static string ReadFixture(string fileName)
    {
        return File.ReadAllText(Path.Combine(Application.streamingAssetsPath, fileName));
    }

    [Test]
    public void FixturesArePresent()
    {
        Assert.That(SaveFixtures(), Does.Contain("save.json"));
    }

    [TestCaseSource(nameof(SaveFixtures))]
    public void Fixture_DeserializesAndAccessorsAreSafe(string fileName)
    {
        string json = ReadFixture(fileName);

        Save save = null;
        Assert.DoesNotThrow(() => save = SaveManager.FromJson<Save>(json));
        Assert.IsNotNull(save);
        Assert.IsNotNull(save.SIPs);

        int expectedSips = ((JArray)JObject.Parse(json)["SIPs"])?.Count ?? 0;
        Assert.AreEqual(expectedSips, save.SIPs.Count, "SIP count");

        foreach (SIP sip in save.SIPs)
        {
            Assert.IsNotNull(sip);
            Assert.IsNotNull(sip.GetIngredients(), "GetIngredients");
            Assert.IsNotNull(sip.GetSessions(), "GetSessions");
            Assert.IsNotNull(sip.GetAllInstances(), "GetAllInstances");
            Assert.IsNotNull(sip.GetCustomMissions(), "GetCustomMissions");
            Assert.IsNotNull(sip.GetStakeholderTypes(), "GetStakeholderTypes");
            Assert.DoesNotThrow(() => sip.GetCreatedCategoryCount(), "GetCreatedCategoryCount");
        }
    }

    [TestCaseSource(nameof(SaveFixtures))]
    public void Fixture_SavedListsReplaceConstructorDefaults(string fileName)
    {
        // The SIP constructor fills 13 default ingredients and one owner. Saved lists must
        // replace those defaults, not be appended to them.
        string json = ReadFixture(fileName);
        JArray jsonSips = (JArray)JObject.Parse(json)["SIPs"];
        Save save = SaveManager.FromJson<Save>(json);

        for (int i = 0; i < jsonSips.Count; i++)
        {
            if (jsonSips[i]["ingredients"] is JArray ingredients)
                Assert.AreEqual(ingredients.Count, save.SIPs[i].GetIngredients().Count, $"SIP {i} ingredients");
            if (jsonSips[i]["associatedUsers"] is JArray users)
                Assert.AreEqual(users.Count, save.SIPs[i].associatedUsers.Count, $"SIP {i} users");
        }
    }

    [Test]
    public void NullCollections_AccessorsReturnEmptyLists()
    {
        const string json =
            "{\"SIPs\":[{\"id\":\"x\",\"ingredients\":null,\"sessions\":null,\"phases\":null," +
            "\"activeMissions\":null,\"customMissions\":null,\"stakeholderTypes\":null," +
            "\"associatedUsers\":null,\"activeBadges\":null,\"sesam\":null}]}";

        Save save = SaveManager.FromJson<Save>(json);
        SIP sip = save.GetSIP("x");

        Assert.IsNotNull(sip);
        CollectionAssert.IsEmpty(sip.GetIngredients());
        CollectionAssert.IsEmpty(sip.GetSessions());
        CollectionAssert.IsEmpty(sip.GetAllInstances());
        CollectionAssert.IsEmpty(sip.GetCustomMissions());
        CollectionAssert.IsEmpty(sip.GetStakeholderTypes());
        Assert.AreEqual(0, sip.GetCreatedCategoryCount());
    }

    [Test]
    public void NullSipList_GetSIPReturnsNull()
    {
        Save save = SaveManager.FromJson<Save>("{\"SIPs\":null}");
        Assert.IsNull(save.GetSIP("missing"));
        Assert.IsNotNull(save.SIPs);
    }

    [Test]
    public void NewSave_RoundTripsKeyFields()
    {
        Save save = new Save();
        SIP sip = new SIP(new Account("tester")) { title = "Round trip" };
        sip.activeBadges.Add(new Badge { identifier = "b1", currentValue = 2, completionThreshold = 5 });
        sip.activeMissions.Add(new Mission { identifier = "m1", currentValue = 1, completionThreshold = 3 });
        sip.sesam = new SESAM();
        sip.sesam.answers["q1"] = 3;
        sip.sesam.metricRatings["1_metric_0"] = 4;
        sip.sesam.emotionEntries.Add(new EmotionMapEntry { dimension = "Economy", dimensionCode = "economy_factor", place = "square", emotion = "joy", note = "n" });
        save.AddSIP(sip);

        string json = SaveManager.ToJson(save);
        Save back = SaveManager.FromJson<Save>(json);
        SIP b = back.GetSIP(sip.id);

        Assert.IsNotNull(b, "SIP found by id");
        Assert.AreEqual(sip.inviteCode, b.inviteCode);
        Assert.AreEqual("Round trip", b.title);
        CollectionAssert.AreEqual(sip.ingredients.Select(i => i.name).ToList(),
                                  b.GetIngredients().Select(i => i.name).ToList(), "ingredients");
        Assert.AreEqual(sip.phases.Count, b.phases.Count, "phases");
        Assert.IsTrue(b.phases[0].active, "first phase active");
        Assert.AreEqual(1, b.associatedUsers.Count, "users");
        Assert.AreEqual("tester", b.associatedUsers[0].username);
        Assert.AreEqual(Role.sipowner, b.associatedUsers[0].role);

        Assert.AreEqual(1, b.activeBadges.Count, "badges");
        Assert.AreEqual("b1", b.activeBadges[0].identifier);
        Assert.AreEqual(2, b.activeBadges[0].currentValue);
        Assert.AreEqual(1, b.activeMissions.Count, "missions");
        Assert.AreEqual("m1", b.activeMissions[0].identifier);

        Assert.IsNotNull(b.sesam);
        Assert.AreEqual(3, b.sesam.answers["q1"]);
        Assert.AreEqual(4, b.sesam.metricRatings["1_metric_0"]);
        Assert.AreEqual(1, b.sesam.emotionEntries.Count, "emotion entries");
        Assert.AreEqual("joy", b.sesam.emotionEntries[0].emotion);
        Assert.AreEqual("square", b.sesam.emotionEntries[0].place);
        Assert.AreEqual("economy_factor", b.sesam.emotionEntries[0].dimensionCode, "SESAM-D4 code");
        Assert.AreEqual("Economy", b.sesam.emotionEntries[0].dimension);
    }

    [Test]
    public void OldEmotionEntry_WithoutCode_LoadsWithEmptyCode()
    {
        // SESAM-D4: entries saved before dimensionCode existed must load; the code is filled in on display.
        EmotionMapEntry entry = SaveManager.FromJson<EmotionMapEntry>(
            "{\"dimension\":\"Economia\",\"place\":\"piazza\",\"emotion\":\"x\",\"note\":\"\"}");

        Assert.AreEqual("Economia", entry.dimension);
        Assert.AreEqual("", entry.dimensionCode);
    }

    // ING-1: old saves store "Smartness assessment"; it must migrate to the code new saves use.
    [Test]
    public void OldSmartnessName_MigratesToCode()
    {
        const string json =
            "{\"SIPs\":[{\"id\":\"old\",\"ingredients\":[" +
            "{\"name\":\"People\",\"instances\":[]}," +
            "{\"name\":\"Smartness assessment\",\"instances\":[{\"ingredientCategory\":\"Smartness assessment\"}]}]}]}";
        SaveManager.currentSIP = SaveManager.FromJson<Save>(json).GetSIP("old");

        SaveManager.UpdateSIPIngredientNamesWithCodes();

        CollectionAssert.AreEqual(new[] { "people", "smartness" },
                                  SaveManager.currentSIP.GetIngredients().Select(i => i.name).ToList());
        Assert.AreEqual("smartness", SaveManager.currentSIP.GetAllInstances()[0].ingredientCategory);
    }

    [Test]
    public void SmartnessNames_ShareOneTranslation()
    {
        string expected = Ingredient.GetTranslationFromCode("further");
        Assert.AreEqual(expected, Ingredient.GetTranslationFromCode("smartness"));
        Assert.AreEqual(expected, Ingredient.GetTranslationFromCode("Smartness assessment"));
        Assert.AreEqual(Ingredient.GetTranslationFromCode("people"), Ingredient.GetTranslationFromCode("People"));
    }

    [Test]
    public void IngredientCodes_AreDistinct()
    {
        var codes = Ingredient.GetIngredientCodesFullList();
        CollectionAssert.AllItemsAreUnique(codes);
        CollectionAssert.Contains(codes, "smartness");
    }
}
