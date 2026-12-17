namespace Smartera.Web.Services;

// The files Unity reads from StreamingAssets, served from wwwroot/unity (copied there by the build from the Unity
// project). Per language: missions, badges, cards and the SESAM questionnaire; shared: SESAM maps and scoring.
public class StaticData(HttpClient http)
{
    private readonly Dictionary<Localization.Language, SesamContent> sesam = [];

    private Task<string> Translation(Localization.Language language, string name) =>
        http.GetStringAsync($"unity/translations/{language}_{name}");

    private Task<string> Shared(string name) => http.GetStringAsync($"unity/data/{name}");

    // Unity: LoadingManager.LoadAllFiles, the missions, badges and cards part.
    public async Task LoadDefinitionsAsync(Localization.Language language)
    {
        Task<string> missions = Translation(language, "missions.tsv");
        Task<string> badges = Translation(language, "badges.tsv");
        Task<string> cards = Translation(language, "cards.tsv");
        LoadingManager.missions = LoadingManager.ParseMissionsTSV(await missions);
        LoadingManager.badges = LoadingManager.ParseBadgesTSV(await badges);
        LoadingManager.cards = LoadingManager.ParseIngredientCardTSV(await cards);
    }

    // Loaded when a SESAM page first needs it, then kept.
    public async Task<SesamContent> SesamAsync(Localization.Language language)
    {
        if (sesam.TryGetValue(language, out SesamContent? cached)) return cached;
        Task<string> qualitative = Translation(language, "SESAMQualitative.json");
        Task<string> quantitative = Translation(language, "SESAMQuantitative.json");
        Task<string> pairwise = Shared("SESAMPairwiseMap.json");
        Task<string> scoring = Shared("sesamScoring.json");
        Task<string> mapping = Shared("dimension-ingredient_mapping.json");
        SesamContent content = SesamContent.Load(await qualitative, await quantitative, await pairwise, await scoring, await mapping);
        sesam[language] = content;
        return content;
    }
}
