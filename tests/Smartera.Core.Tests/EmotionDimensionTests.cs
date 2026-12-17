using System.IO;
using NUnit.Framework;
using UnityEngine;

// SESAM-D4: emotion entries store a dimension code; old entries are migrated from their saved name.
public class EmotionDimensionTests
{
    private static readonly string[] Languages = { "en", "it", "es", "bg", "bs", "sl", "fi" };

    // Every dropdown name in every questionnaire maps to the code of the section at the same position.
    [TestCaseSource(nameof(Languages))]
    public void LegacyNames_CoverEveryQuestionnaireDimension(string lang)
    {
        string path = Path.Combine(Application.streamingAssetsPath, "Translations", $"{lang}_SESAMQualitative.json");
        var quest = SaveManager.FromJson<Questionnaire>(File.ReadAllText(path));
        var names = quest.questionnaire_metadata.dimensions;

        for (int i = 0; i < names.Count; i++)
        {
            string expected = Dimensions.GetQualitativeDimensionCode(quest.sections[i].section_id.ToString());
            Assert.AreEqual(expected, DimensionLegacyNames.GetCode(names[i]), $"{lang}: '{names[i]}'");
        }
    }

    [Test]
    public void Migrate_FillsCodeFromName()
    {
        var entry = new EmotionMapEntry { dimension = "Икономика" };
        Dimensions.MigrateEmotionEntryCode(entry);
        Assert.AreEqual("economy_factor", entry.dimensionCode);
    }

    [Test]
    public void Migrate_KeepsExistingCode()
    {
        var entry = new EmotionMapEntry { dimension = "Mobility", dimensionCode = "services_general" };
        Dimensions.MigrateEmotionEntryCode(entry);
        Assert.AreEqual("services_general", entry.dimensionCode);
    }

    [Test]
    public void UnknownName_KeepsItsText()
    {
        var entry = new EmotionMapEntry { dimension = "Custom text" };
        Assert.AreEqual("Custom text", Dimensions.GetEmotionEntryLabel(entry));
        Assert.AreEqual("", entry.dimensionCode);
    }

    [Test]
    public void NullOrEmpty_IsSafe()
    {
        Assert.IsNull(DimensionLegacyNames.GetCode(null));
        Assert.IsNull(DimensionLegacyNames.GetCode(" "));
        Assert.AreEqual("", Dimensions.GetEmotionEntryLabel(null));
        Dimensions.MigrateEmotionEntryCode(null);
    }
}
