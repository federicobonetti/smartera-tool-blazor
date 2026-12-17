using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The questionnaire files in the current language. A missing or broken file counts as empty (SESAMView.SetUp).
public class SesamContent
{
    public Questionnaire Questionnaire { get; private set; }
    public QuestionnaireScoringGuide Scoring { get; private set; }
    public PairwiseMap Pairwise { get; private set; }
    public DimensionIngredientMapping Ingredients { get; private set; }
    private QuantitativeTranslation indicators;

    public static SesamContent Load(string qualitativeJson, string quantitativeJson, string pairwiseJson,
        string scoringJson, string ingredientMappingJson)
    {
        var content = new SesamContent
        {
            Questionnaire = Parse<Questionnaire>(qualitativeJson),
            indicators = Parse<QuantitativeTranslation>(quantitativeJson),
            Pairwise = Parse<PairwiseMap>(pairwiseJson),
            Scoring = Parse<QuestionnaireScoringGuide>(scoringJson),
            Ingredients = Parse<DimensionIngredientMapping>(ingredientMappingJson)
        };
        content.FillMissingLists();
        return content;
    }

    public string IndicatorName(string key) =>
        indicators.translations.FirstOrDefault(item => item.key == key)?.value ?? Localization.Get("not_found");

    public static int CountIndicators(DimensionComparison dimension) =>
        Math.Max(1, dimension.comparisons.SelectMany(c => new[] { c.indicator_a, c.indicator_b }).Distinct().Count());

    private static T Parse<T>(string json) where T : class, new()
    {
        if (string.IsNullOrWhiteSpace(json)) return new T();
        try
        {
            return SaveManager.FromJson<T>(json) ?? new T();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"SESAM: failed to parse {typeof(T).Name}: {ex.Message}");
            return new T();
        }
    }

    private void FillMissingLists()
    {
        Questionnaire.sections ??= new List<Section>();
        Questionnaire.sections.RemoveAll(section => section == null);
        foreach (Section section in Questionnaire.sections)
        {
            section.questions ??= new List<Question>();
            section.metrics_to_monitor ??= new List<string>();
        }
        indicators.translations ??= new List<TranslationItem>();
        Pairwise.dimensions ??= new List<DimensionComparison>();
        Pairwise.dimensions.RemoveAll(dimension => dimension == null);
        foreach (DimensionComparison dimension in Pairwise.dimensions)
            dimension.comparisons ??= new List<Comparison>();
        Scoring.scoring_configuration ??= new List<QuestionScoringConfig>();

        foreach (DimensionAssociatedIngredients tiers in new[]
        {
            Ingredients.mobilityAndTransport, Ingredients.governanceAndPolicies, Ingredients.enablingFactors,
            Ingredients.economy, Ingredients.environmentAndSdg, Ingredients.services
        })
        {
            if (tiers == null) continue;
            tiers.mustHave ??= new List<string>();
            tiers.niceToHave ??= new List<string>();
            tiers.ifNeeded ??= new List<string>();
        }
    }
}
