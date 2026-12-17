using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// SESAM-D8: dimension IDs in the questionnaires must map to the dimension their content is about.
public class SesamDimensionMappingTests
{
    private static readonly string[] Languages = { "en", "it", "es", "bg", "bs", "sl", "fi" };

    private static readonly string[] AllCodes =
    {
        "enabling_factors", "mobility_transport", "economy_factor",
        "smart_governance", "services_general", "environmental_climate"
    };

    // Question id prefix -> dimension code (the content anchor for qualitative sections).
    private static readonly Dictionary<string, string> QuestionPrefixToCode = new Dictionary<string, string>
    {
        { "EF", "enabling_factors" },
        { "MT", "mobility_transport" },
        { "EC", "economy_factor" },
        { "GP", "smart_governance" },
        { "SGI", "services_general" },
        { "ENV", "environmental_climate" },
    };

    // First indicator of each pairwise dimension -> dimension code (content anchor for quantitative IDs):
    // IND_01 digital connectivity, IND_06 public transport, IND_12 ICT/governance policy,
    // IND_18 precision agriculture, IND_29 digital healthcare, IND_32 environmental monitoring.
    private static readonly Dictionary<string, string> FirstIndicatorToCode = new Dictionary<string, string>
    {
        { "IND_01", "enabling_factors" },
        { "IND_06", "mobility_transport" },
        { "IND_12", "smart_governance" },
        { "IND_18", "economy_factor" },
        { "IND_29", "services_general" },
        { "IND_32", "environmental_climate" },
    };

    private static T Load<T>(params string[] relativePath)
    {
        string path = Path.Combine(new[] { Application.streamingAssetsPath }.Concat(relativePath).ToArray());
        return SaveManager.FromJson<T>(File.ReadAllText(path));
    }

    [TestCaseSource(nameof(Languages))]
    public void QualitativeSections_MapToTheirQuestionsDimension(string lang)
    {
        var quest = Load<Questionnaire>("Translations", $"{lang}_SESAMQualitative.json");
        Assert.AreEqual(6, quest.sections.Count);

        foreach (Section section in quest.sections)
        {
            string prefix = section.questions[0].id.Split('_')[0];
            Assert.IsTrue(QuestionPrefixToCode.TryGetValue(prefix, out string expected), $"unknown prefix {prefix}");
            Assert.IsTrue(section.questions.All(q => q.id.StartsWith(prefix + "_")), $"section {section.section_id} mixes dimensions");
            Assert.AreEqual(expected, Dimensions.GetQualitativeDimensionCode(section.section_id.ToString()),
                $"section {section.section_id} ({section.title})");
        }
    }

    [Test]
    public void PairwiseDimensions_MapToTheirIndicatorsDimension()
    {
        var map = Load<PairwiseMap>("SESAMPairwiseMap.json");
        Assert.AreEqual(6, map.dimensions.Count);

        foreach (DimensionComparison dimension in map.dimensions)
        {
            string first = dimension.comparisons[0].indicator_a;
            string firstKey = string.Join("_", first.Split('_').Take(2));
            Assert.IsTrue(FirstIndicatorToCode.TryGetValue(firstKey, out string expected),
                $"dimension {dimension.dimension} starts with unexpected indicator {first}");
            Assert.AreEqual(expected, Dimensions.GetQuantitativeDimensionCode(dimension.dimension),
                $"pairwise dimension {dimension.dimension}");
            Assert.IsTrue(dimension.comparisons.All(c =>
                    c.indicator_a.EndsWith("_" + dimension.dimension) && c.indicator_b.EndsWith("_" + dimension.dimension)),
                $"dimension {dimension.dimension} has indicators of another dimension");
        }
    }

    // SESAM-D26: a pair that is never asked would silently count as "equally important".
    [Test]
    public void PairwiseDimensions_AskEveryPairOnce()
    {
        foreach (DimensionComparison dimension in Load<PairwiseMap>("SESAMPairwiseMap.json").dimensions)
        {
            int indicators = dimension.comparisons.SelectMany(c => new[] { c.indicator_a, c.indicator_b }).Distinct().Count();
            var pairs = dimension.comparisons.Select(c => string.CompareOrdinal(c.indicator_a, c.indicator_b) < 0
                ? c.indicator_a + c.indicator_b : c.indicator_b + c.indicator_a).ToList();
            CollectionAssert.AllItemsAreUnique(pairs, $"dimension {dimension.dimension}");
            Assert.AreEqual(indicators * (indicators - 1) / 2, pairs.Count, $"dimension {dimension.dimension}");
        }
    }

    // SESAM-D11: pairwise pages, report boxes and the emotion dropdown follow the qualitative section order.
    [TestCaseSource(nameof(Languages))]
    public void DimensionOrder_IsTheSameEverywhere(string lang)
    {
        var quest = Load<Questionnaire>("Translations", $"{lang}_SESAMQualitative.json");
        var map = Load<PairwiseMap>("SESAMPairwiseMap.json");

        var sectionOrder = quest.sections.Select(s => Dimensions.GetQualitativeDimensionCode(s.section_id.ToString())).ToList();
        var pairwiseOrder = map.dimensions.Select(d => Dimensions.GetQuantitativeDimensionCode(d.dimension)).ToList();
        CollectionAssert.AreEqual(sectionOrder, pairwiseOrder, "pairwise dimensions order");

        // The dropdown names are free text; check the swap-prone pair by position against the section titles.
        var dropdown = quest.questionnaire_metadata.dimensions;
        Assert.AreEqual(quest.sections.Count, dropdown.Count, "dropdown entries");
        for (int i = 0; i < dropdown.Count; i++)
        {
            string title = quest.sections[i].title;
            string firstWord = dropdown[i].Split(' ')[0];
            StringAssert.StartsWith(firstWord.Substring(0, System.Math.Min(4, firstWord.Length)), title,
                $"dropdown entry {i} '{dropdown[i]}' vs section '{title}'");
        }
    }

    [Test]
    public void BothLookups_CoverEverySixCodesOnce()
    {
        var ids = new[] { "1", "2", "3", "4", "5", "6" };
        CollectionAssert.AreEquivalent(AllCodes, ids.Select(Dimensions.GetQualitativeDimensionCode));
        CollectionAssert.AreEquivalent(AllCodes, ids.Select(Dimensions.GetQuantitativeDimensionCode));
        Assert.IsNull(Dimensions.GetQualitativeDimensionCode("7"));
        Assert.IsNull(Dimensions.GetQuantitativeDimensionCode(null));
    }

    [Test]
    public void IngredientMapping_HasEveryDimensionAndKnownIngredientCodes()
    {
        var mapping = Load<DimensionIngredientMapping>("dimension-ingredient_mapping.json");
        var knownCodes = Ingredient.GetIngredientCodesFullList();

        foreach (string code in AllCodes)
        {
            DimensionAssociatedIngredients data = Dimensions.GetDimensionDataFromCode(code, mapping);
            Assert.IsNotNull(data, $"no mapping for {code}");
            foreach (string ingredient in data.mustHave.Concat(data.niceToHave).Concat(data.ifNeeded))
                CollectionAssert.Contains(knownCodes, ingredient, $"{code}: unknown ingredient code '{ingredient}'");
        }
    }

    [Test]
    public void SuggestedIngredients_ComeFromTheLowScoringDimension()
    {
        // One marker ingredient per dimension, so a wrong lookup is visible.
        var mapping = new DimensionIngredientMapping
        {
            enablingFactors = Marker("m_enabling"),
            mobilityAndTransport = Marker("m_mobility"),
            economy = Marker("m_economy"),
            governanceAndPolicies = Marker("m_governance"),
            services = Marker("m_services"),
            environmentAndSdg = Marker("m_environment"),
        };
        var scores = new Dictionary<string, DimensionScores>();
        for (int i = 1; i <= 6; i++)
            scores[i.ToString()] = new DimensionScores { overallAverage = 4f };
        scores["6"] = new DimensionScores { overallAverage = 1.5f }; // Environment section (ENV_Q*)
        scores["3"] = new DimensionScores { overallAverage = 2f };   // Economy section (EC_Q*)

        DimensionAssociatedIngredients suggested = SESAMHelper.GetSuggestedIngredientCodes(mapping, scores);

        CollectionAssert.AreEquivalent(new[] { "m_environment", "m_economy" }, suggested.mustHave);
    }

    // SESAM-D10: state below the threshold OR monitoring priority above it triggers suggestions.
    [TestCase(2.9f, 0f, ExpectedResult = true)]   // weak state
    [TestCase(3.0f, 0f, ExpectedResult = false)]  // state at threshold
    [TestCase(4.0f, 3.1f, ExpectedResult = true)] // good state, high priority
    [TestCase(4.0f, 3.0f, ExpectedResult = false)] // priority at threshold
    [TestCase(1.0f, 5.0f, ExpectedResult = true)] // both
    [TestCase(0f, 0f, ExpectedResult = false)]    // SESAM-D17: section not answered
    [TestCase(0f, 4.0f, ExpectedResult = true)]   // SESAM-D17: unanswered questions, metrics rated high
    public bool SuggestedIngredients_StateOrPriorityTrigger(float state, float priority)
    {
        Assert.AreEqual(3.0f, SESAMHelper.SuggestionThreshold);
        var mapping = new DimensionIngredientMapping { environmentAndSdg = Marker("m_environment") };
        var scores = new Dictionary<string, DimensionScores>
        {
            { "6", new DimensionScores { overallAverage = state, metricsAverage = priority } }
        };

        return SESAMHelper.GetSuggestedIngredientCodes(mapping, scores).mustHave.Contains("m_environment");
    }

    private static DimensionAssociatedIngredients Marker(string code)
    {
        return new DimensionAssociatedIngredients { mustHave = new List<string> { code } };
    }
}
