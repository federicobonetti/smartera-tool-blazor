using System.Collections.Generic;
using UnityEngine;
using System;


[Serializable]
public class DimensionAssociatedIngredients
{
    public List<string> mustHave = new List<string>();
    public List<string> niceToHave = new List<string>();
    public List<string> ifNeeded = new List<string>();
}

[Serializable]
public class DimensionIngredientMapping
{
    public DimensionAssociatedIngredients mobilityAndTransport;
    public DimensionAssociatedIngredients governanceAndPolicies;
    public DimensionAssociatedIngredients enablingFactors;
    public DimensionAssociatedIngredients economy;
    public DimensionAssociatedIngredients environmentAndSdg;
    public DimensionAssociatedIngredients services;
}
public enum MacroSection
{
    Qualitative,
    EmotionMapping,
    Quantitative,
    FinalReport
}
[System.Serializable]
public class EmotionMapEntry
{
    public string dimension; // localized name at save time; kept for old clients and as a fallback
    public string dimensionCode = ""; // SESAM-D4: e.g. "economy_factor"; shown via d_<code> in the current language
    public string place;
    public string emotion;
    public string note;
}
[System.Serializable]
public class Questionnaire
{
    public QuestionnaireMeta questionnaire_metadata;
    public GeneralInformation general_information;
    public List<Section> sections;
}

[System.Serializable]
public class QuestionnaireMeta //this class contains general information about the questionnaire, such as its title, the project it belongs to, a description, the dimensions it covers, and instructions for participants.
{
    public string title;
    public string project;
    public string description;
    public List<string> dimensions;
    public Instructions instructions;
}

[System.Serializable]
public class Instructions //this class contains specific instructions for participants, such as how to answer the questions, how to rate the metrics, and any additional qualitative input they should provide.
{
    public string participation;
    public string rating_scale;
    public string qualitative_input;
}

[System.Serializable]
public class GeneralInformation //this class contains specific information about the village and the participants, such as the village's name, region, and country, as well as details about the participants, including the number of stakeholders involved, the institutions they represent, and their fields of work.
{
    public VillageDetails village_details;
    public ParticipantDetails participant_details;
}

[System.Serializable]
public class VillageDetails
{
    public string name;
    public string region;
    public string country;
}

[System.Serializable]
public class ParticipantDetails
{
    public int stakeholders_count;
    public List<string> institutions_involved;
    public string fields_of_work;
}

[System.Serializable]
public class Section //this class represents a section of the questionnaire, which includes a unique identifier, a title, a description, a list of questions, a specific question for monitoring purposes, and a list of metrics that participants are asked to monitor and rate.
{
    public int section_id;
    public string title;
    public string description;
    public List<Question> questions;
    public string monitor_question;
    public List<string> metrics_to_monitor;
}

[System.Serializable]
public class Question
{
    public string id;
    public string text;
    public List<string> options;
}
[System.Serializable]
public class QuantitativeTranslation
{
    public List<TranslationItem> translations;
}
[Serializable]
public class PairwiseMap
{
    public List<DimensionComparison> dimensions;
}
[System.Serializable]
public class TranslationItem
{
    public string key;
    public string value;
}

[System.Serializable]
public class DimensionComparison
{
    public string dimension;
    public List<Comparison> comparisons;
}

[System.Serializable]
public class Comparison
{
    public string indicator_a;
    public string indicator_b;
}
[System.Serializable]
public class QuestionScoringConfig
{
    public string question_id;
    public bool is_reversed;
}
[System.Serializable]
public class QuestionnaireScoringGuide
{
    public List<QuestionScoringConfig> scoring_configuration;
}
[System.Serializable]
public class DimensionScores
{
    public float questionsAverage;
    public float metricsAverage;
    public float overallAverage;
}

