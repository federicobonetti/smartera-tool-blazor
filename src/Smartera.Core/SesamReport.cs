using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Fills the final report, for the page and for printing (SESAMView.LoadFinalPage, BuildPrintableReport).
// Numbers always use a point; a browser would otherwise follow its own language.
public static class SesamReport
{
    public static string BuildHtml(SesamAssessment assessment, DateTime date) =>
        SesamReportHtml.Build(Build(assessment, date), HTMLFile.GetLanguageCode());

    public static string FileName(SesamAssessment assessment) =>
        HTMLFile.GetReportFileName($"{assessment.Sip.GetTitle()} SESAM");

    public static SesamReportContent Build(SesamAssessment assessment, DateTime date)
    {
        SesamContent content = assessment.Content;
        SESAM data = assessment.Data;
        string sipTitle = assessment.Sip.GetTitle();
        string reportTitle = Localization.CapGet("sesam_assessment_report");
        bool hasTitle = !string.IsNullOrWhiteSpace(sipTitle);
        Dictionary<string, DimensionScores> scores = SESAMHelper.CalculateQualitativeScores(
            content.Questionnaire, data.answers, content.Scoring, data.metricRatings);

        List<SesamReportIngredient> ingredients = SuggestedIngredients(SESAMHelper.GetSuggestedIngredientCodes(content.Ingredients, scores));
        return new SesamReportContent
        {
            pageTitle = hasTitle ? $"{sipTitle} - {reportTitle}" : reportTitle,
            title = hasTitle ? $"{reportTitle}: {sipTitle}" : reportTitle,
            description = Localization.CapGet("sesam_report_description"),
            date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            partialNotice = SESAMHelper.IsPartiallyAnswered(content.Questionnaire, content.Pairwise, data)
                ? Localization.CapGet("partial_results_notice") : null,
            qualitativeTitle = Localization.CapGet("qualitative_assessment_scores"),
            questionsLabel = Localization.CapGet("questions_average"),
            metricsLabel = Localization.CapGet("metrics_average"),
            overallLabel = Localization.CapGet("overall_average") + " " + Localization.CapGet("dimension_avg_explanation"),
            scores = scores.Select(score => ScoreRow(score.Key, score.Value)).ToList(),
            quantitativeTitle = Localization.CapGet("quantitative_assessment_scores"),
            weightsNote = Localization.Get("weights_note"),
            dimensions = content.Pairwise.dimensions.Select(d => WeightsOf(d, content, data)).ToList(),
            suggestedTitle = Localization.CapGet("suggested_ingredient_categories"),
            mustHaveLabel = Localization.CapGet("must_have"),
            niceToHaveLabel = Localization.CapGet("nice_to_have"),
            ifNeededLabel = Localization.CapGet("if_needed"),
            notSuggestedLabel = Localization.CapGet("not_suggested"),
            ingredients = ingredients,
            noneSuggested = ingredients.All(i => i.priority == 0) ? Localization.CapGet("web_sesam_none_suggested") : null,
            emotionTitle = Localization.CapGet("emotion_map"),
            emotionDescription = Localization.CapGet("emotion_map_report_description"),
            placeLabel = Localization.CapGet("place/area"),
            emotionLabel = Localization.CapGet("emotion"),
            noteLabel = Localization.CapGet("note"),
            emotionGroups = EmotionGroups(data.emotionEntries, content.Questionnaire.sections)
        };
    }

    private static SesamReportScoreRow ScoreRow(string sectionId, DimensionScores scores) => new SesamReportScoreRow
    {
        dimension = Dimensions.GetTranslatedQualitativeDimension(sectionId),
        questions = ScoreText(scores.questionsAverage),
        metrics = ScoreText(scores.metricsAverage),
        overall = ScoreText(scores.overallAverage),
        band = SESAMHelper.GetScoreBand(scores.overallAverage)
    };

    // SESAM-D17: averages are 0 only when nothing was answered (answered scores are 1..5).
    private static string ScoreText(float average)
    {
        if (average <= 0f) return Localization.CapGet("not_answered");
        // Unity shows 3.625 as 3.63; .NET's own "F2" gives 3.62.
        decimal rounded = Math.Round((decimal)average, 2, MidpointRounding.AwayFromZero);
        return rounded.ToString("F2", CultureInfo.InvariantCulture) + " / 5.0";
    }

    private static SesamReportDimension WeightsOf(DimensionComparison dimension, SesamContent content, SESAM data)
    {
        int indicatorCount = SesamContent.CountIndicators(dimension);
        float average = 100f / indicatorCount;
        data.allDimensionWeights.TryGetValue(dimension.dimension, out Dictionary<string, float> weights);

        return new SesamReportDimension
        {
            name = Dimensions.GetTranslatedQuantitativeDimension(dimension.dimension),
            averagePercent = average,
            averageLabel = string.Format(Localization.Get("dimension_average"), indicatorCount,
                average.ToString("0.0", CultureInfo.InvariantCulture)),
            notice = SESAMHelper.HasContradictions(dimension, data.pairwiseScores)
                ? Localization.CapGet("inconsistent_comparisons_notice") : null,
            indicators = (weights ?? new Dictionary<string, float>())
                .OrderByDescending(weight => weight.Value)
                .Select(weight => new SesamReportIndicator
                {
                    name = content.IndicatorName(weight.Key),
                    percent = weight.Value * 100,
                    band = SESAMHelper.GetDynamicWeightBarClass(weight.Value * 100, indicatorCount).Replace("report-bar-", "")
                })
                .ToList()
        };
    }

    // FIX-37: the board's "SESAM not complete": some question, metric or comparison unanswered (as the report's partial
    // notice), or never started. Reads the SIP's SESAM without creating it.
    public static bool IsIncomplete(SIP sip, SesamContent content) =>
        sip != null && content != null && SESAMHelper.IsPartiallyAnswered(content.Questionnaire, content.Pairwise, sip.sesam ?? new SESAM());

    // SESAM-D20: every category except "smartness" (shown as "further"); the highest tier wins.
    private static List<SesamReportIngredient> SuggestedIngredients(DimensionAssociatedIngredients suggested)
    {
        var priorities = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string code in suggested.ifNeeded) priorities[code.Trim()] = 1;
        foreach (string code in suggested.niceToHave) priorities[code.Trim()] = 2;
        foreach (string code in suggested.mustHave) priorities[code.Trim()] = 3;

        return Ingredient.GetIngredientCodesFullList()
            .Where(code => code != "smartness")
            .Select(code => new SesamReportIngredient
            {
                name = Ingredient.GetTranslationFromCode(code),
                priority = priorities.TryGetValue(code, out int priority) ? priority : 0,
                colorHex = IngredientColors.HexOf(code)
            })
            .ToList();
    }

    // One group per dimension in questionnaire order; names that match no dimension come last.
    private static List<SesamReportEmotionGroup> EmotionGroups(List<EmotionMapEntry> entries, List<Section> sections)
    {
        List<string> order = sections.Select(s => Dimensions.GetQualitativeDimensionCode(s.section_id.ToString())).ToList();
        return entries
            .Where(entry => entry != null)
            .Select(entry => (label: Dimensions.GetEmotionEntryLabel(entry), entry)) // also fills the code of old entries
            .GroupBy(item => string.IsNullOrEmpty(item.entry.dimensionCode) ? "label:" + item.label : item.entry.dimensionCode)
            .OrderBy(group => order.Contains(group.Key) ? order.IndexOf(group.Key) : order.Count)
            .Select(group => new SesamReportEmotionGroup
            {
                dimension = group.First().label,
                tally = SESAMHelper.BuildEmotionTally(group.Select(item => item.entry.emotion)),
                rows = group.Select(item => new SesamReportEmotionRow
                {
                    place = item.entry.place,
                    emotion = item.entry.emotion,
                    note = item.entry.note
                }).ToList()
            })
            .ToList();
    }
}
