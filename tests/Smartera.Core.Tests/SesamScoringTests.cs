using System.Collections.Generic;
using NUnit.Framework;

// TEST-1: SESAM questionnaire scoring (SESAMHelper), including PRI-3.
public class SesamScoringTests
{
    private static QuestionnaireScoringGuide Guide(params string[] reversedIds)
    {
        var guide = new QuestionnaireScoringGuide { scoring_configuration = new List<QuestionScoringConfig>() };
        foreach (string id in reversedIds)
            guide.scoring_configuration.Add(new QuestionScoringConfig { question_id = id, is_reversed = true });
        return guide;
    }

    private static Section MakeSection(int id, int metricCount, params string[] questionIds)
    {
        var section = new Section
        {
            section_id = id,
            questions = new List<Question>(),
            metrics_to_monitor = new List<string>()
        };
        foreach (string q in questionIds)
            section.questions.Add(new Question { id = q });
        for (int i = 0; i < metricCount; i++)
            section.metrics_to_monitor.Add($"metric {i}");
        return section;
    }

    [TestCase(0, false, ExpectedResult = 1f)]
    [TestCase(4, false, ExpectedResult = 5f)]
    [TestCase(0, true, ExpectedResult = 5f)]
    [TestCase(4, true, ExpectedResult = 1f)]
    [TestCase(2, true, ExpectedResult = 3f)]
    public float NormalizeScore_LikertIndexAndReversal(int index, bool reversed)
    {
        return SESAMHelper.NormalizeScore("q", index, reversed ? Guide("q") : Guide());
    }

    [Test]
    public void SectionAverage_UsesNormalizedScores()
    {
        Section s = MakeSection(1, 0, "q1", "q2");
        var answers = new Dictionary<string, int> { { "q1", 4 }, { "q2", 4 } }; // 5 and reversed 1
        Assert.AreEqual(3f, SESAMHelper.CalculateSectionAverage(s, answers, Guide("q2")), 1e-5f);
    }

    [Test]
    public void SectionAverage_MissingAnswer_AveragesAnsweredOnly()
    {
        // SESAM-D17: one skipped question must not zero the whole section.
        Section s = MakeSection(1, 0, "q1", "q2", "q3");
        var answers = new Dictionary<string, int> { { "q1", 4 }, { "q3", 2 } }; // 5 and 3
        Assert.AreEqual(4f, SESAMHelper.CalculateSectionAverage(s, answers, Guide()), 1e-5f);
    }

    [Test]
    public void SectionAverage_NothingAnswered_IsZero()
    {
        Section s = MakeSection(1, 0, "q1", "q2");
        Assert.AreEqual(0f, SESAMHelper.CalculateSectionAverage(s, new Dictionary<string, int>(), Guide()));
    }

    [Test]
    public void MetricsAverage_UsesSectionMetricIds()
    {
        Section s = MakeSection(2, 2);
        var ratings = new Dictionary<string, int> { { "2_metric_0", 2 }, { "2_metric_1", 5 } };
        Assert.AreEqual(3.5f, SESAMHelper.CalculateMetricsAverage(s, ratings), 1e-5f);
    }

    [Test]
    public void MetricsAverage_MissingRating_AveragesRatedOnly()
    {
        // SESAM-D17
        var ratings = new Dictionary<string, int> { { "2_metric_0", 2 }, { "2_metric_2", 5 } };
        Assert.AreEqual(3.5f, SESAMHelper.CalculateMetricsAverage(MakeSection(2, 3), ratings), 1e-5f);
    }

    [Test]
    public void MetricsAverage_NothingRatedOrNoMetrics_IsZero()
    {
        var ratings = new Dictionary<string, int> { { "9_metric_0", 2 } };
        Assert.AreEqual(0f, SESAMHelper.CalculateMetricsAverage(MakeSection(2, 2), ratings));
        Assert.AreEqual(0f, SESAMHelper.CalculateMetricsAverage(MakeSection(2, 0), ratings));
    }

    [Test]
    public void IsPartiallyAnswered_DetectsMissingQuestionOrMetric()
    {
        // SESAM-D17: drives the partial-results notice in the report.
        var quest = new Questionnaire { sections = new List<Section> { MakeSection(1, 1, "a", "b") } };
        var allAnswers = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } };
        var allRatings = new Dictionary<string, int> { { "1_metric_0", 3 } };

        Assert.IsFalse(SESAMHelper.IsPartiallyAnswered(quest, allAnswers, allRatings));
        Assert.IsTrue(SESAMHelper.IsPartiallyAnswered(quest, new Dictionary<string, int> { { "a", 1 } }, allRatings));
        Assert.IsTrue(SESAMHelper.IsPartiallyAnswered(quest, allAnswers, new Dictionary<string, int>()));
        Assert.IsFalse(SESAMHelper.IsPartiallyAnswered(null, allAnswers, allRatings));
    }

    // ---------- SESAM-D26: comparisons ----------

    private static DimensionComparison ThreeIndicators() => new DimensionComparison
    {
        dimension = "1",
        comparisons = new List<Comparison>
        {
            new Comparison { indicator_a = "A", indicator_b = "B" },
            new Comparison { indicator_a = "B", indicator_b = "C" },
            new Comparison { indicator_a = "A", indicator_b = "C" },
        }
    };

    // -2 = the left one matters twice as much, 2 = the right one does.
    private static Dictionary<string, int> Scores(int ab, int bc, int ac) =>
        new Dictionary<string, int> { { "A_B", ab }, { "B_C", bc }, { "A_C", ac } };

    [TestCase(0, 0, 0, 0f, false)]      // all equal
    [TestCase(-2, 0, -2, 0f, false)]    // A = 2B, B = C, A = 2C
    [TestCase(-2, -2, -3, 0.008f, false)] // should be 4, but the scale stops at 3
    [TestCase(-2, -2, 2, 0.431f, true)] // A over B, B over C, C over A
    public void ConsistencyRatio_FlagsAnswersThatContradictEachOther(int ab, int bc, int ac, float ratio, bool contradicts)
    {
        Assert.AreEqual(ratio, AHPPowerMethod.CalculateConsistencyRatio(ThreeIndicators(), Scores(ab, bc, ac)), 0.002f);
        Assert.AreEqual(contradicts, SESAMHelper.HasContradictions(ThreeIndicators(), Scores(ab, bc, ac)));
    }

    [Test]
    public void HasContradictions_NotWhenAComparisonWasSkipped()
    {
        var scores = Scores(-2, -2, 2);
        scores.Remove("A_B");
        Assert.IsFalse(SESAMHelper.HasContradictions(ThreeIndicators(), scores));
        Assert.IsFalse(SESAMHelper.HasContradictions(ThreeIndicators(), null));
    }

    [Test]
    public void IsPartiallyAnswered_DetectsSkippedComparison()
    {
        var quest = new Questionnaire { sections = new List<Section> { MakeSection(1, 0, "a") } };
        var map = new PairwiseMap { dimensions = new List<DimensionComparison> { ThreeIndicators() } };
        var sesam = new SESAM { answers = new Dictionary<string, int> { { "a", 1 } }, pairwiseScores = Scores(0, 0, 0) };

        Assert.IsFalse(SESAMHelper.IsPartiallyAnswered(quest, map, sesam));
        sesam.pairwiseScores.Remove("B_C");
        Assert.IsTrue(SESAMHelper.IsPartiallyAnswered(quest, map, sesam));
        Assert.IsTrue(SESAMHelper.IsPartiallyAnswered(quest, map, new SESAM()));
        Assert.IsFalse(SESAMHelper.IsPartiallyAnswered(quest, null, sesam));
    }

    [Test]
    public void SectionScores_WithoutMetrics_OverallIsQuestionsAverage()
    {
        // PRI-3: a section with no metrics must not be halved by an empty metrics average.
        Section s = MakeSection(3, 0, "q1", "q2");
        var answers = new Dictionary<string, int> { { "q1", 3 }, { "q2", 3 } };

        DimensionScores scores = SESAMHelper.CalculateSectionScores(s, answers, Guide(), new Dictionary<string, int>());

        Assert.AreEqual(4f, scores.questionsAverage, 1e-5f);
        Assert.AreEqual(0f, scores.metricsAverage, 1e-5f);
        Assert.AreEqual(4f, scores.overallAverage, 1e-5f);
    }

    [Test]
    public void SectionScores_WithMetrics_OverallIsQuestionsAverageOnly()
    {
        // SESAM-D10: metrics measure importance to monitor, not current state.
        Section s = MakeSection(4, 2, "q1");
        var answers = new Dictionary<string, int> { { "q1", 3 } }; // 4
        var ratings = new Dictionary<string, int> { { "4_metric_0", 5 }, { "4_metric_1", 5 } }; // 5

        DimensionScores scores = SESAMHelper.CalculateSectionScores(s, answers, Guide(), ratings);

        Assert.AreEqual(4f, scores.questionsAverage, 1e-5f);
        Assert.AreEqual(5f, scores.metricsAverage, 1e-5f);
        Assert.AreEqual(4f, scores.overallAverage, 1e-5f);
    }

    [Test]
    public void QualitativeScores_NullQuestionnaire_ReturnsEmpty()
    {
        var empty = new Dictionary<string, int>();
        CollectionAssert.IsEmpty(SESAMHelper.CalculateQualitativeScores(null, empty, Guide(), empty));
        CollectionAssert.IsEmpty(SESAMHelper.CalculateQualitativeScores(new Questionnaire(), empty, Guide(), empty));
    }

    [Test]
    public void QualitativeScores_KeyedBySectionId()
    {
        var quest = new Questionnaire { sections = new List<Section> { MakeSection(1, 0, "a"), MakeSection(6, 0, "b") } };
        var answers = new Dictionary<string, int> { { "a", 0 }, { "b", 4 } };

        var result = SESAMHelper.CalculateQualitativeScores(quest, answers, Guide(), new Dictionary<string, int>());

        CollectionAssert.AreEquivalent(new[] { "1", "6" }, result.Keys);
        Assert.AreEqual(1f, result["1"].overallAverage, 1e-5f);
        Assert.AreEqual(5f, result["6"].overallAverage, 1e-5f);
    }
}
