using System;
using System.Collections.Generic;
using System.Linq;

// One SIP's questionnaire: its steps, and how answers are stored (Unity's SESAMView without the UI).
// The dictionary keys and values are part of the save format and must not change.
public class SesamAssessment
{
    public static readonly IReadOnlyList<string> Emotions =
        new[] { "😊", "😕", "😢", "😡", "😍", "💜", "⚫", "❤️", "💡", "🌟" };

    // The five choices of a comparison, from "left matters most" to "right matters most".
    public static readonly IReadOnlyList<string> PairwiseLabels = new[] { "3", "2", "1", "2", "3" };
    private static readonly int[] PairwiseValues = { -3, -2, 0, 2, 3 };

    public SIP Sip { get; }
    public SesamContent Content { get; }
    public SESAM Data { get; }
    public bool ReadOnly { get; } // SESAM-D5: browse freely, never save
    public bool HasUnsavedAnswers { get; private set; }
    public int Step { get; private set; }

    public SesamAssessment(SIP sip, SesamContent content)
    {
        Sip = sip;
        Content = content;
        Data = sip.sesam ??= new SESAM();
        Data.emotionEntries ??= new List<EmotionMapEntry>();
        Data.pairwiseScores ??= new Dictionary<string, int>();
        Data.answers ??= new Dictionary<string, int>();
        Data.notes ??= new Dictionary<string, string>();
        Data.metricRatings ??= new Dictionary<string, int>();
        Data.allDimensionWeights ??= new Dictionary<string, Dictionary<string, float>>();

        User account = sip.GetCurrentAccountInSIP();
        ReadOnly = account == null || account.GetPrivilegeLevel() > (int)Role.sipowner;
    }

    // ---------- Steps: sections, emotion map, comparisons per dimension, report ----------

    private int SectionCount => Content.Questionnaire.sections.Count;
    private int DimensionCount => Content.Pairwise.dimensions.Count;

    public int StepCount => SectionCount + 1 + DimensionCount + 1;

    public MacroSection Part =>
        Step < SectionCount ? MacroSection.Qualitative
        : Step == SectionCount ? MacroSection.EmotionMapping
        : Step < StepCount - 1 ? MacroSection.Quantitative
        : MacroSection.FinalReport;

    public Section CurrentSection =>
        Part == MacroSection.Qualitative ? Content.Questionnaire.sections[Step] : null;

    public DimensionComparison CurrentDimension =>
        Part == MacroSection.Quantitative ? Content.Pairwise.dimensions[Step - SectionCount - 1] : null;

    // SESAM-D17: completion is optional, so an incomplete step does not block Next.
    public bool CanGoNext => Part != MacroSection.FinalReport;
    public bool CanGoBack => Step > 0;

    public void Next()
    {
        if (!CanGoNext) return;
        Step++;
        if (Part == MacroSection.FinalReport) UpdateWeights();
        Save();
    }

    public void Previous()
    {
        if (!CanGoBack) return;
        Step--;
        Save();
    }

    public string StepText()
    {
        switch (Part)
        {
            case MacroSection.Qualitative:
                return $"{Localization.CapGet("section")} {Step + 1} {Localization.Get("out_of")} {SectionCount}";
            case MacroSection.EmotionMapping:
                return Localization.CapGet("emotion_mapping");
            case MacroSection.Quantitative:
                return $"{Localization.CapGet("dimension")} {Step - SectionCount} {Localization.CapGet("out_of")} {DimensionCount}";
            default:
                return Localization.CapGet("final_report");
        }
    }

    public bool IsStepComplete()
    {
        switch (Part)
        {
            case MacroSection.Qualitative:
                Section section = CurrentSection;
                return section.questions.All(q => q == null || Data.answers.ContainsKey(q.id))
                    && Enumerable.Range(0, section.metrics_to_monitor.Count)
                        .All(i => Data.metricRatings.ContainsKey(MetricKey(section, i)));
            case MacroSection.EmotionMapping:
                return Data.emotionEntries.Count > 0;
            case MacroSection.Quantitative:
                return CurrentDimension.comparisons.All(c => c == null || Data.pairwiseScores.ContainsKey(PairwiseKey(c)));
            default:
                return true;
        }
    }

    // ---------- Answers: kept in the SIP, saved at the next step change or by SaveUnsavedAnswers ----------

    // The page calls this 2 seconds after the last change and when it closes, as Unity does.
    public void SaveUnsavedAnswers()
    {
        if (HasUnsavedAnswers) Save();
    }

    public int? AnswerOf(Question question) => Find(Data.answers, question.id);
    public void SetAnswer(Question question, int optionIndex) => Store(Data.answers, question.id, optionIndex);

    public string NoteOf(Question question) => Data.notes.TryGetValue(question.id, out string note) ? note : "";
    public void SetNote(Question question, string note) => Store(Data.notes, question.id, note);

    public int? RatingOf(Section section, int metric) => Find(Data.metricRatings, MetricKey(section, metric));
    public void SetRating(Section section, int metric, int rating) => Store(Data.metricRatings, MetricKey(section, metric), rating); // 1-5

    public string MetricNotesOf(Section section) =>
        Data.notes.TryGetValue(MetricNotesKey(section), out string note) ? note : "";
    public void SetMetricNotes(Section section, string note) => Store(Data.notes, MetricNotesKey(section), note);

    // The index in PairwiseLabels, or null when not answered.
    public int? ChoiceOf(Comparison comparison)
    {
        int? value = Find(Data.pairwiseScores, PairwiseKey(comparison));
        int choice = value == null ? -1 : Array.IndexOf(PairwiseValues, value.Value);
        return choice < 0 ? (int?)null : choice;
    }

    public void SetChoice(Comparison comparison, int choice)
    {
        if (choice >= 0 && choice < PairwiseValues.Length)
            Store(Data.pairwiseScores, PairwiseKey(comparison), PairwiseValues[choice]);
    }

    // ---------- Emotion map: saved at once ----------

    // SESAM-D4: the code is stored; the name in the current language is kept for old clients.
    public List<(string code, string name)> EmotionDimensions() =>
        Content.Questionnaire.sections
            .Select(section => section.section_id.ToString())
            .Where(id => Dimensions.GetQualitativeDimensionCode(id) != null)
            .Select(id => (Dimensions.GetQualitativeDimensionCode(id), Dimensions.GetTranslatedQualitativeDimension(id)))
            .ToList();

    // False when the dimension or the place is missing.
    public bool AddEmotion(string dimensionCode, string place, string emotion, string note)
    {
        var (code, name) = EmotionDimensions().Find(d => d.code == dimensionCode);
        if (ReadOnly || code == null || string.IsNullOrEmpty(place)) return false;
        Data.emotionEntries.Add(new EmotionMapEntry
        {
            dimension = name,
            dimensionCode = code,
            place = place,
            emotion = emotion,
            note = note ?? ""
        });
        Save();
        return true;
    }

    public void RemoveEmotion(EmotionMapEntry entry)
    {
        if (ReadOnly) return;
        Data.emotionEntries.Remove(entry);
        Save();
    }

    // ---------- Keys and storage ----------

    private static string MetricKey(Section section, int metric) => $"{section.section_id}_metric_{metric}";
    private static string MetricNotesKey(Section section) => $"{section.section_id}_metric_notes";
    private static string PairwiseKey(Comparison comparison) => $"{comparison.indicator_a}_{comparison.indicator_b}";

    private static int? Find(Dictionary<string, int> values, string key) =>
        values.TryGetValue(key, out int value) ? value : (int?)null;

    private void Store<T>(Dictionary<string, T> values, string key, T value)
    {
        if (ReadOnly || values.TryGetValue(key, out T saved) && Equals(saved, value)) return;
        values[key] = value;
        HasUnsavedAnswers = true;
    }

    private void UpdateWeights()
    {
        foreach (DimensionComparison dimension in Content.Pairwise.dimensions)
            Data.allDimensionWeights[dimension.dimension] =
                AHPPowerMethod.CalculateWeightsForDimension(dimension, Data.pairwiseScores);
    }

    private void Save()
    {
        if (ReadOnly) return;
        HasUnsavedAnswers = false;
        SaveManager.Save();
    }
}
