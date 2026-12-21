using System.Globalization;
using UnityEngine;

// M2-4: the questionnaire's steps, stored answers and report, with the files the app ships.
public class SesamAssessmentTests
{
    private static readonly string[] Languages = { "en", "it", "es", "bg", "bs", "sl", "fi" };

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
        SaveManager.currentSIP = sip = new SIP(new Account("owner")) { id = "a" };
        sip.SetTitle("Village");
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

    private static SesamContent LoadContent(string language = "en") => SesamContent.Load(
        ReadFile($"Translations/{language}_SESAMQualitative.json"),
        ReadFile($"Translations/{language}_SESAMQuantitative.json"),
        ReadFile("SESAMPairwiseMap.json"),
        ReadFile("sesamScoring.json"),
        ReadFile("dimension-ingredient_mapping.json"));

    private SesamAssessment Open(Role role = Role.sipowner)
    {
        sip.GetCurrentAccountInSIP().SetPrivilegeLevel(role);
        return new SesamAssessment(sip, LoadContent());
    }

    private static void GoTo(SesamAssessment assessment, MacroSection part)
    {
        while (assessment.Part != part) assessment.Next();
    }

    private static void AnswerStep(SesamAssessment a)
    {
        if (a.Part == MacroSection.Qualitative)
        {
            foreach (Question question in a.CurrentSection.questions) a.SetAnswer(question, 2);
            for (int i = 0; i < a.CurrentSection.metrics_to_monitor.Count; i++) a.SetRating(a.CurrentSection, i, 3);
        }
        else if (a.Part == MacroSection.EmotionMapping)
            a.AddEmotion("economy_factor", "Square", "😊", "");
        else if (a.Part == MacroSection.Quantitative)
            foreach (Comparison comparison in a.CurrentDimension.comparisons) a.SetChoice(comparison, 2);
    }

    // ---------- Steps ----------

    [Test]
    public void Steps_SixSectionsEmotionMapSixComparisonsReport()
    {
        SesamAssessment a = Open();
        var parts = new List<MacroSection> { a.Part };
        var texts = new List<string> { a.StepText() };
        Assert.That(a.CanGoBack, Is.False);
        while (a.CanGoNext) { a.Next(); parts.Add(a.Part); texts.Add(a.StepText()); }

        Assert.That(a.StepCount, Is.EqualTo(14)); // the 14 progress dots
        Assert.That(parts, Is.EqualTo(Enumerable.Repeat(MacroSection.Qualitative, 6).Append(MacroSection.EmotionMapping)
            .Concat(Enumerable.Repeat(MacroSection.Quantitative, 6)).Append(MacroSection.FinalReport)));
        Assert.That(texts[0], Is.EqualTo("Section 1 out of 6"));
        Assert.That(texts[12], Is.EqualTo("Dimension 6 Out of 6"));

        while (a.CanGoBack) a.Previous();
        Assert.That(a.CurrentSection, Is.SameAs(a.Content.Questionnaire.sections[0]));
    }

    [Test]
    public void EveryStepChangeSaves_AndUnansweredStepsDoNotBlock()
    {
        SesamAssessment a = Open();
        a.SetAnswer(a.CurrentSection.questions[0], 4);
        Assert.That(saves, Is.Zero, "an answer alone is not saved yet");
        a.Next();
        a.Previous();
        a.Previous(); // already at the start
        Assert.That(saves, Is.EqualTo(2));
    }

    [Test]
    public void StepIsComplete_OnlyWhenEverythingInItIsAnswered()
    {
        SesamAssessment a = Open();
        while (a.CanGoNext)
        {
            Assert.That(a.IsStepComplete(), Is.False, a.StepText());
            AnswerStep(a);
            Assert.That(a.IsStepComplete(), Is.True, a.StepText());
            a.Next();
        }
        Assert.That(SesamReport.Build(a, default).partialNotice, Is.Null);
    }

    // FIX-37: the board's "not complete" and the report's line when nothing is suggested.
    [TestCase(2, 5, false)] // metrics above 3: categories suggested
    [TestCase(5, 3, true)]  // strong answers, metrics not above 3: nothing suggested
    public void IncompleteUntilAnswered_AndNoneSuggestedSaysWhy(int answer, int rating, bool noneSuggested)
    {
        SesamContent content = LoadContent();
        Assert.That(SesamReport.IsIncomplete(sip, content), Is.True, "never started");
        Assert.That(sip.sesam, Is.Null, "reading does not create it");
        SesamAssessment a = Open();
        while (a.CanGoNext)
        {
            if (a.Part == MacroSection.Qualitative)
            {
                foreach (Question question in a.CurrentSection.questions) a.SetAnswer(question, answer);
                for (int i = 0; i < a.CurrentSection.metrics_to_monitor.Count; i++) a.SetRating(a.CurrentSection, i, rating);
            }
            else AnswerStep(a);
            a.Next();
        }
        Assert.That(SesamReport.IsIncomplete(sip, content), Is.False);
        SesamReportContent report = SesamReport.Build(a, default);
        Assert.That(report.noneSuggested != null, Is.EqualTo(noneSuggested));
        Assert.That(report.ingredients.All(i => i.priority == 0), Is.EqualTo(noneSuggested));
    }

    [TestCase(Role.sipowner, false)]
    [TestCase(Role.admin, false)]
    [TestCase(Role.leadcodesigner, true)]
    [TestCase(Role.codesigner, true)]
    [TestCase(Role.viewer, true)]
    public void BelowTheOwner_TheQuestionnaireIsReadOnly(Role role, bool readOnly)
    {
        SesamAssessment a = Open(role);
        while (a.CanGoNext) { AnswerStep(a); a.Next(); }

        Assert.That(a.ReadOnly, Is.EqualTo(readOnly));
        Assert.That(a.Data.answers.Count == 0 && a.Data.pairwiseScores.Count == 0 && a.Data.emotionEntries.Count == 0,
            Is.EqualTo(readOnly));
        Assert.That(saves == 0, Is.EqualTo(readOnly));
    }

    [Test]
    public void SomeoneOutsideTheSip_CanOnlyRead()
    {
        SaveManager.currentSession.currentAccount.username = "stranger";
        var a = new SesamAssessment(sip, LoadContent());
        a.SetAnswer(a.CurrentSection.questions[0], 1);
        Assert.That((a.ReadOnly, a.Data.answers.Count, a.HasUnsavedAnswers), Is.EqualTo((true, 0, false)));
    }

    [Test]
    public void UnsavedAnswers_AreSavedOnce_AndOnlyWhenSomethingChanged()
    {
        SesamAssessment a = Open();
        a.SaveUnsavedAnswers();
        Assert.That(saves, Is.Zero);
        a.SetAnswer(a.CurrentSection.questions[0], 1);
        a.SaveUnsavedAnswers();
        a.SetAnswer(a.CurrentSection.questions[0], 1); // same answer again
        a.SaveUnsavedAnswers();
        Assert.That(saves, Is.EqualTo(1));
    }

    [Test]
    public void SkippedComparisons_ShowThePartialNotice()
    {
        SesamAssessment a = Open();
        while (a.CanGoNext) { if (a.Part != MacroSection.Quantitative) AnswerStep(a); a.Next(); }
        Assert.That(SesamReport.Build(a, default).partialNotice, Does.Contain("comparisons"));
    }

    [Test]
    public void ContradictingComparisons_ShowANoticeUnderTheirDimension()
    {
        SesamAssessment a = Open();
        while (a.CanGoNext) { AnswerStep(a); a.Next(); }
        Assert.That(SesamReport.Build(a, default).dimensions.Select(d => d.notice), Is.All.Null);

        DimensionComparison smallest = a.Content.Pairwise.dimensions.Single(d => d.comparisons.Count == 3);
        var indicators = smallest.comparisons.SelectMany(c => new[] { c.indicator_a, c.indicator_b }).Distinct().ToList();
        foreach (Comparison c in smallest.comparisons) // each indicator beats the next, and the last beats the first
            a.SetChoice(c, (indicators.IndexOf(c.indicator_a) + 1) % 3 == indicators.IndexOf(c.indicator_b) ? 0 : 4);
        var notices = SesamReport.Build(a, default).dimensions.Where(d => d.notice != null).ToList();
        Assert.That(notices, Has.Count.EqualTo(1));
        Assert.That(notices[0].notice, Does.StartWith("Some comparisons in this dimension contradict"));
    }

    // ---------- Stored answers: the format Unity reads and writes ----------

    [Test]
    public void Answers_UseUnitysKeysAndValues()
    {
        SesamAssessment a = Open();
        Section section = a.CurrentSection;
        a.SetAnswer(section.questions[0], 4);
        a.SetNote(section.questions[0], "why");
        a.SetRating(section, 1, 5);
        a.SetMetricNotes(section, "metrics");
        GoTo(a, MacroSection.Quantitative);
        for (int choice = 0; choice < 5; choice++) a.SetChoice(a.CurrentDimension.comparisons[choice], choice);

        Assert.That(a.Data.answers, Is.EqualTo(new Dictionary<string, int> { { "EF_Q1", 4 } }));
        Assert.That(a.Data.notes, Is.EqualTo(new Dictionary<string, string> { { "EF_Q1", "why" }, { "1_metric_notes", "metrics" } }));
        Assert.That(a.Data.metricRatings, Is.EqualTo(new Dictionary<string, int> { { "1_metric_1", 5 } }));
        Assert.That(a.Data.pairwiseScores.Values, Is.EqualTo(new[] { -3, -2, 0, 2, 3 }));
        Assert.That(a.Data.pairwiseScores.Keys.First(), Is.EqualTo("IND_01_1_IND_02_1"));

        var reopened = new SesamAssessment(sip, LoadContent());
        Assert.That(reopened.AnswerOf(section.questions[0]), Is.EqualTo(4));
        Assert.That(reopened.AnswerOf(section.questions[1]), Is.Null);
        Assert.That(reopened.RatingOf(section, 1), Is.EqualTo(5));
        Assert.That(reopened.NoteOf(section.questions[0]), Is.EqualTo("why"));
        Assert.That(reopened.MetricNotesOf(section), Is.EqualTo("metrics"));
        Assert.That(reopened.ChoiceOf(a.CurrentDimension.comparisons[3]), Is.EqualTo(3));
        Assert.That(reopened.ChoiceOf(a.CurrentDimension.comparisons[5]), Is.Null);
    }

    [Test]
    public void Emotion_NeedsDimensionAndPlace_AndSavesAtOnce()
    {
        SesamAssessment a = Open();
        Assert.That(a.AddEmotion(null, "Square", "😊", ""), Is.False);
        Assert.That(a.AddEmotion("economy_factor", "", "😊", ""), Is.False);
        Assert.That(saves, Is.Zero);

        Assert.That(a.AddEmotion("economy_factor", "Square", "😊", null), Is.True);
        EmotionMapEntry entry = a.Data.emotionEntries.Single();
        Assert.That((entry.dimension, entry.dimensionCode, entry.note), Is.EqualTo(("Economy factors", "economy_factor", "")));
        a.RemoveEmotion(entry);
        Assert.That(a.Data.emotionEntries, Is.Empty);
        Assert.That(saves, Is.EqualTo(2));
    }

    [Test]
    public void OldSaveWithoutLists_Opens()
    {
        sip.sesam = SaveManager.FromJson<SESAM>("{\"answers\":null,\"emotionEntries\":null,\"notes\":null}");
        SesamAssessment a = Open();
        GoTo(a, MacroSection.FinalReport);
        Assert.That(a.Data.emotionEntries, Is.Empty);
        Assert.That(a.Data.allDimensionWeights, Has.Count.EqualTo(6));
    }

    [Test]
    public void MissingOrBrokenFiles_CountAsEmpty()
    {
        var a = new SesamAssessment(sip, SesamContent.Load(null, "", "not json", "{}", null));
        GoTo(a, MacroSection.FinalReport);
        SesamReportContent report = SesamReport.Build(a, default);
        Assert.That(report.scores, Is.Empty);
        Assert.That(report.ingredients, Has.Count.EqualTo(13));
    }

    // ---------- Weights and report ----------

    // Weights stored by Unity in the shipped save, from the answers stored next to them.
    [Test]
    public void Weights_MatchTheOnesUnitySaved()
    {
        SESAM saved = SaveManager.FromJson<Save>(ReadFile("save.json")).SIPs[0].sesam;
        Assert.That(saved.pairwiseScores, Has.Count.EqualTo(106));
        foreach (DimensionComparison dimension in LoadContent().Pairwise.dimensions)
        {
            Dictionary<string, float> weights = AHPPowerMethod.CalculateWeightsForDimension(dimension, saved.pairwiseScores);
            foreach (var (indicator, weight) in saved.allDimensionWeights[dimension.dimension])
                Assert.That(weights[indicator], Is.EqualTo(weight).Within(1e-6f), indicator);
        }
    }

    [Test]
    public void Weights_PreferTheIndicatorOnTheChosenSide()
    {
        SesamAssessment a = Open();
        GoTo(a, MacroSection.Quantitative);
        Comparison first = a.CurrentDimension.comparisons[0];
        a.SetChoice(first, 0); // far left
        GoTo(a, MacroSection.FinalReport);
        Dictionary<string, float> weights = a.Data.allDimensionWeights["1"];
        Assert.That(weights[first.indicator_a], Is.GreaterThan(weights[first.indicator_b]));
        Assert.That(weights.Values.Sum(), Is.EqualTo(1f).Within(1e-5f));
    }

    [Test]
    public void Report_UsesAPointForDecimals_WhateverTheBrowserLanguage()
    {
        CultureInfo.CurrentCulture = new CultureInfo("it-IT");
        SesamAssessment a = Open();
        a.SetAnswer(a.CurrentSection.questions[0], 3);
        a.SetAnswer(a.CurrentSection.questions[1], 2);
        GoTo(a, MacroSection.FinalReport);
        SesamReportContent report = SesamReport.Build(a, new DateTime(2026, 12, 16));

        Assert.That(report.title, Is.EqualTo("Final assessment report: Village"));
        Assert.That(report.date, Is.EqualTo("2026-12-16"));
        Assert.That(report.scores[0].overall, Is.EqualTo("3.50 / 5.0"));
        Assert.That(report.scores[1].band, Is.EqualTo("none"));
        Assert.That(report.partialNotice, Is.Not.Empty);
        Assert.That(report.dimensions[0].averageLabel, Is.EqualTo("5 indicators, average 20.0%"));
        Assert.That(SesamReport.FileName(a), Is.EqualTo("Village SESAM_report.html"));
    }

    [Test]
    public void Report_RoundsHalvesUpLikeUnity()
    {
        SesamAssessment a = Open();
        for (int i = 0; i < 8; i++) a.SetRating(a.CurrentSection, i, i < 5 ? 4 : 3); // 29 / 8 = 3.625
        Assert.That(SesamReport.Build(a, default).scores[0].metrics, Is.EqualTo("3.63 / 5.0"));
    }

    [Test]
    public void Report_SuggestsIngredientsOfWeakDimensions_HighestTierWins()
    {
        SesamAssessment a = Open();
        foreach (Question question in a.Content.Questionnaire.sections[1].questions) a.SetAnswer(question, 1); // mobility
        GoTo(a, MacroSection.FinalReport);
        var byName = SesamReport.Build(a, default).ingredients.ToDictionary(i => i.name);

        Assert.That(byName[Ingredient.GetTranslationFromCode("legal")].priority, Is.EqualTo(3));
        Assert.That(byName[Ingredient.GetTranslationFromCode("digital")].priority, Is.EqualTo(2));
        Assert.That(byName[Ingredient.GetTranslationFromCode("hardware")].priority, Is.EqualTo(1));
        Assert.That(byName[Ingredient.GetTranslationFromCode("further")].colorHex, Is.EqualTo("70C6CA"));
        Assert.That(byName, Has.Count.EqualTo(13));
    }

    [Test]
    public void Report_GroupsEmotionsInQuestionnaireOrder_UnknownNamesLast()
    {
        SesamAssessment a = Open();
        a.Data.emotionEntries.AddRange(new[]
        {
            new EmotionMapEntry { dimension = "Custom", emotion = "😢" },
            new EmotionMapEntry { dimension = "Talous", emotion = "😊" }, // Finnish name, saved before codes existed
            new EmotionMapEntry { dimensionCode = "enabling_factors", emotion = "😡" },
            new EmotionMapEntry { dimensionCode = "economy_factor", emotion = "😊" }
        });
        var groups = SesamReport.Build(a, default).emotionGroups;
        Assert.That(groups.Select(g => g.dimension), Is.EqualTo(new[] { "Enabling factors", "Economy factors", "Custom" }));
        Assert.That(groups[1].tally, Is.EqualTo("😊 2"));
    }

    [TestCaseSource(nameof(Languages))]
    public void Files_HaveFiveOptionsAndEveryNameInEveryLanguage(string language)
    {
        SesamContent content = LoadContent(language);
        SesamContent english = LoadContent();
        Assert.That(content.Questionnaire.sections.SelectMany(s => s.questions).Select(q => q.options.Count), Is.All.EqualTo(5));
        Assert.That(content.Questionnaire.sections.Select(s => (s.section_id, s.metrics_to_monitor.Count)),
            Is.EqualTo(english.Questionnaire.sections.Select(s => (s.section_id, s.metrics_to_monitor.Count))));
        foreach (Comparison c in content.Pairwise.dimensions.SelectMany(d => d.comparisons))
            Assert.That(new[] { content.IndicatorName(c.indicator_a), content.IndicatorName(c.indicator_b) },
                Has.None.EqualTo(Localization.Get("not_found")));
    }
}
