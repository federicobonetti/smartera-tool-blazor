using System.Collections.Generic;
using UnityEngine;

public class Dimensions
{
    //"Mobility and Transport"
    //"Governance and Policies"
    //"Enabling Factors"
    //"Economy"
    //"Environment and SDG"
    //"Services"

    //alternative
//    d_enabling_factors Digital infrastructure, digital literacy.
//d_mobility_transport    Transportation and information infrastructure, mobility policies.
//d_economy_factor Agricultural and non-agricultural industries and natural resources.
//d_smart_governance Public governance, civil society organizations, policy development.
//d_services_general Quality of life, accessibility, inclusivity, education.
    public static DimensionAssociatedIngredients GetDimensionDataFromCode(string code, DimensionIngredientMapping mapping)
    {
        return code switch
        {
            "mobility_transport" => mapping.mobilityAndTransport,
            "smart_governance" => mapping.governanceAndPolicies,
            "enabling_factors" => mapping.enablingFactors,
            "economy_factor" => mapping.economy,
            "environmental_climate" => mapping.environmentAndSdg,
            "services_general" => mapping.services,
            _ => null
        };
    }
    [System.Obsolete("Ambiguous: the questionnaires number dimensions differently. Use the Qualitative/Quantitative methods (SESAM-D8).")]
    public static string GetDimensionCodeFromID(string dimensionID)
    {
        return dimensionID switch
        {
            "1" => "mobility_transport",
            "2" => "smart_governance",
            "3" => "enabling_factors",
            "4" => "economy_factor",
            "5" => "environmental_climate",
            "6" => "services_general",
            _ => null
        };
    }

    [System.Obsolete("Ambiguous: the questionnaires number dimensions differently. Use the Qualitative/Quantitative methods (SESAM-D8).")]
    public static DimensionAssociatedIngredients GetDimensionDataFromID(string id, DimensionIngredientMapping mapping)
    {
        return id switch
        {
            "1" => mapping.mobilityAndTransport,
            "2" => mapping.governanceAndPolicies,
            "3" => mapping.enablingFactors,
            "4" => mapping.economy,
            "5" => mapping.environmentAndSdg,
            "6" => mapping.services,
            _ => null
        };
    }
    public static string GetTranslatedDimensionFromCode(string code)
    {
        return Localization.CapGet("d_" + code);
    }
    [System.Obsolete("Ambiguous: the questionnaires number dimensions differently. Use the Qualitative/Quantitative methods (SESAM-D8).")]
    public static string GetTranslatedDimensionFromID(string dimensionID)
    {
        return dimensionID switch
        {
            "1" => Localization.Get("d_mobility_transport"),
            "2" => Localization.Get("d_smart_governance"),
            "3" => Localization.Get("d_enabling_factors"),
            "4" => Localization.Get("d_economy_factor"),
            "5" => Localization.Get("d_environmental_climate"),
            "6" => Localization.Get("d_services_general"),
            _ => null
        };
    }

    // SESAM-D8: the qualitative questionnaire (section_id) and the quantitative/pairwise
    // questionnaire (dimension) number the same six dimensions in different orders.
    // Checked against the questionnaire content by SesamDimensionMappingTests.
    public static string GetQualitativeDimensionCode(string sectionId)
    {
        return sectionId switch
        {
            "1" => "enabling_factors",
            "2" => "mobility_transport",
            "3" => "economy_factor",
            "4" => "smart_governance",
            "5" => "services_general",
            "6" => "environmental_climate",
            _ => null
        };
    }

    public static string GetQuantitativeDimensionCode(string dimensionId)
    {
        return dimensionId switch
        {
            "1" => "enabling_factors",
            "2" => "mobility_transport",
            "3" => "smart_governance",
            "4" => "economy_factor",
            "5" => "services_general",
            "6" => "environmental_climate",
            _ => null
        };
    }

    public static DimensionAssociatedIngredients GetQualitativeDimensionData(string sectionId, DimensionIngredientMapping mapping)
    {
        if (mapping == null)
            return null;
        return GetDimensionDataFromCode(GetQualitativeDimensionCode(sectionId), mapping);
    }

    // SESAM-D4: fills dimensionCode for entries saved before it existed (name -> code).
    public static void MigrateEmotionEntryCode(EmotionMapEntry entry)
    {
        if (entry == null || !string.IsNullOrEmpty(entry.dimensionCode))
            return;
        entry.dimensionCode = DimensionLegacyNames.GetCode(entry.dimension) ?? "";
    }

    // SESAM-D4: the entry's dimension in the current language; the saved text when the code is unknown.
    public static string GetEmotionEntryLabel(EmotionMapEntry entry)
    {
        if (entry == null)
            return "";
        MigrateEmotionEntryCode(entry);
        return string.IsNullOrEmpty(entry.dimensionCode) ? entry.dimension : TranslateDimensionCode(entry.dimensionCode);
    }

    public static string GetTranslatedQualitativeDimension(string sectionId)
    {
        return TranslateDimensionCode(GetQualitativeDimensionCode(sectionId));
    }

    public static string GetTranslatedQuantitativeDimension(string dimensionId)
    {
        return TranslateDimensionCode(GetQuantitativeDimensionCode(dimensionId));
    }

    static string TranslateDimensionCode(string code)
    {
        return code == null ? null : Localization.Get("d_" + code);
    }
}

public class SESAMHelper
{
    // SESAM-D10: one threshold on the 1-5 scale for both signals. A dimension gets suggestions when its
    // current state (questions average) is below it or its monitoring priority (metrics average) is above it.
    public const float SuggestionThreshold = 3.0f;

    public static float NormalizeScore(string questionId, int likeertIndex, QuestionnaireScoringGuide scoringGuide)
    {   
        float score = likeertIndex + 1;
        var config = scoringGuide.scoring_configuration.Find(c => c.question_id == questionId);
        if (config != null && config.is_reversed) score = 6 - score;
        return score;
    }

    public static float CalculateSectionAverage(Section section, Dictionary<string, int> answers, QuestionnaireScoringGuide scoringGuide)
    {
        // SESAM-D17: average the answered questions only; 0 means nothing answered.
        float totalScore = 0;
        int answered = 0;
        foreach (var question in section.questions)
        {
            if (answers.TryGetValue(question.id, out int index))
            {
                totalScore += NormalizeScore(question.id, index, scoringGuide);
                answered++;
            }
        }
        return answered == 0 ? 0 : totalScore / answered;
    }
    public static float CalculateMetricsAverage(Section section, Dictionary<string, int> metricRatings) //move
    {
        // SESAM-D17: average the rated metrics only; 0 means nothing rated.
        float totalScore = 0;
        int rated = 0;
        int metricCount = section.metrics_to_monitor?.Count ?? 0;

        for (int i = 0; i < metricCount; i++)
        {
            var metricId = $"{section.section_id}_metric_{i}";
            if (metricRatings.TryGetValue(metricId, out int score))
            {
                totalScore += score;
                rated++;
            }
        }

        return rated == 0 ? 0 : totalScore / rated;
    }
    // SESAM-D20: colour band of a qualitative score, shared by the report page and its printable version.
    // none = not answered (SESAM-D17), low < 2.0, medium < SuggestionThreshold (triggers suggestions), else high.
    public static string GetScoreBand(float score)
    {
        if (score <= 0f)
            return "none";
        if (score < 2.0f)
            return "low";
        if (score < SuggestionThreshold)
            return "medium";
        return "high";
    }

    // Emotion map summary for the report: "😢 2 · 😍 1", emotions in order of first appearance.
    public static string BuildEmotionTally(IEnumerable<string> emotions)
    {
        var order = new List<string>();
        var counts = new Dictionary<string, int>();
        foreach (string emotion in emotions ?? new List<string>())
        {
            if (string.IsNullOrEmpty(emotion)) continue;
            if (!counts.ContainsKey(emotion))
            {
                order.Add(emotion);
                counts[emotion] = 0;
            }
            counts[emotion]++;
        }
        var parts = new List<string>();
        foreach (string emotion in order)
            parts.Add($"{emotion} {counts[emotion]}");
        return string.Join(" · ", parts);
    }

    public static string GetDynamicWeightBarClass(double weightPercentage, int totalItems)
    {
        float mean = 100.0f / totalItems;

        return weightPercentage > mean + (mean / 4) ? "report-bar-high" : weightPercentage > mean - (mean / 4) ? "report-bar-medium" : "report-bar-low";
    }

    public static Dictionary<string, DimensionScores> CalculateQualitativeScores(
        Questionnaire qualQuest,
        Dictionary<string, int> answers,
        QuestionnaireScoringGuide scoringGuide,
        Dictionary<string, int> metricRatings)
    {
        var scoresResult = new Dictionary<string, DimensionScores>();

        if (qualQuest == null || qualQuest.sections == null)
        {
            return scoresResult;
        }

        foreach (var section in qualQuest.sections)
        {
            scoresResult[section.section_id.ToString()] = CalculateSectionScores(section, answers, scoringGuide, metricRatings);
        }

        return scoresResult;
    }

    // SESAM-D17: true when any question or metric of the questionnaire has no answer.
    public static bool IsPartiallyAnswered(Questionnaire qualQuest, Dictionary<string, int> answers, Dictionary<string, int> metricRatings)
    {
        if (qualQuest?.sections == null)
            return false;

        foreach (var section in qualQuest.sections)
        {
            if (section.questions != null)
            {
                foreach (var question in section.questions)
                {
                    if (answers == null || !answers.ContainsKey(question.id))
                        return true;
                }
            }

            int metricCount = section.metrics_to_monitor?.Count ?? 0;
            for (int i = 0; i < metricCount; i++)
            {
                if (metricRatings == null || !metricRatings.ContainsKey($"{section.section_id}_metric_{i}"))
                    return true;
            }
        }
        return false;
    }

    // SESAM-D26: also true when a comparison has no answer (the weights count it as "equal").
    public static bool IsPartiallyAnswered(Questionnaire qualQuest, PairwiseMap pairwiseMap, SESAM sesam)
    {
        if (IsPartiallyAnswered(qualQuest, sesam.answers, sesam.metricRatings))
            return true;
        foreach (DimensionComparison dimension in pairwiseMap?.dimensions ?? new List<DimensionComparison>())
            if (!AreComparisonsAnswered(dimension, sesam.pairwiseScores))
                return true;
        return false;
    }

    // SESAM-D26: AHP accepts answers up to this consistency ratio.
    public const float MaxConsistencyRatio = 0.10f;

    // SESAM-D26: only for a fully answered dimension; skipped comparisons have their own notice.
    public static bool HasContradictions(DimensionComparison dimension, Dictionary<string, int> pairwiseScores)
    {
        return AreComparisonsAnswered(dimension, pairwiseScores)
            && AHPPowerMethod.CalculateConsistencyRatio(dimension, pairwiseScores) > MaxConsistencyRatio;
    }

    static bool AreComparisonsAnswered(DimensionComparison dimension, Dictionary<string, int> pairwiseScores)
    {
        foreach (Comparison comparison in dimension?.comparisons ?? new List<Comparison>())
            if (comparison != null && (pairwiseScores == null || !pairwiseScores.ContainsKey($"{comparison.indicator_a}_{comparison.indicator_b}")))
                return false;
        return true;
    }

    public static DimensionScores CalculateSectionScores(
    Section section,
    Dictionary<string, int> answers,
    QuestionnaireScoringGuide scoringGuide,
    Dictionary<string, int> metricRatings)
    {
        float questionsAvg = CalculateSectionAverage(section, answers, scoringGuide);
        float metricsAvg = CalculateMetricsAverage(section, metricRatings);
        // SESAM-D10: metrics are rated by importance to monitor, not by current state, so they must not
        // be averaged into the state score (high importance would make a dimension look less urgent).
        float overallAvg = questionsAvg;

        return new DimensionScores
        {
            questionsAverage = questionsAvg,
            metricsAverage = metricsAvg,
            overallAverage = overallAvg
        };
    }

    public static DimensionAssociatedIngredients GetSuggestedIngredientCodes(DimensionIngredientMapping mappingFromDimensionToIngredient, Dictionary<string, DimensionScores> dimensionScores)
    {
        DimensionAssociatedIngredients suggestedIngredientCodes = new();
        foreach (var dimensionPair in dimensionScores)
        {
            DimensionAssociatedIngredients associatedIngredients = Dimensions.GetQualitativeDimensionData(dimensionPair.Key, mappingFromDimensionToIngredient);
            if (associatedIngredients == null) continue;

            // SESAM-D17: answered scores are 1..5, so 0 means the section was not answered.
            bool weakState = dimensionPair.Value.overallAverage > 0 && dimensionPair.Value.overallAverage < SuggestionThreshold;
            bool highPriority = dimensionPair.Value.metricsAverage > SuggestionThreshold;
            if (weakState || highPriority)
            {
                foreach (string s in associatedIngredients.mustHave)
                {
                    if (!suggestedIngredientCodes.mustHave.Contains(s))
                    {
                        suggestedIngredientCodes.mustHave.Add(s);
                    }
                }
                foreach (string s in associatedIngredients.niceToHave)
                {
                    if (!suggestedIngredientCodes.niceToHave.Contains(s))
                    {
                        suggestedIngredientCodes.niceToHave.Add(s);
                    }
                }
                foreach (string s in associatedIngredients.ifNeeded)
                {
                    if (!suggestedIngredientCodes.ifNeeded.Contains(s))
                    {
                        suggestedIngredientCodes.ifNeeded.Add(s);
                    }
                }
            }

        }
        return suggestedIngredientCodes;
    }
}
