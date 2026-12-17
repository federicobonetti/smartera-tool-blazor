namespace Smartera.Web.Services;

// The app's language (Unity: LoadingManager.ChangeLanguage and LoadAllFiles). Loads the interface texts (Unity's and the
// web app's own), missions, badges and cards of a language; a switch also renames missions and badges in the SIPs,
// remembers the choice in local storage and in the user preferences, and sends those to the server as Unity does.
public class LocalizationService(HttpClient http, StaticData data, LocalStore store, ApiClient api, AuthState auth)
{
    public static readonly IReadOnlyList<(Localization.Language Code, string Name)> Languages =
    [
        (Localization.Language.en, "English"), (Localization.Language.it, "Italiano"), (Localization.Language.es, "Español"),
        (Localization.Language.fi, "Suomi"), (Localization.Language.bg, "Български"), (Localization.Language.bs, "BHS"),
        (Localization.Language.sl, "Slovenščina")
    ];

    public event Action? Changed;
    public Localization.Language Current { get; private set; } = Localization.Language.en;

    // Unity's order: the preferences (from the server for signed-in users), then the stored choice, then English.
    // A ?lang= in the address comes first; it is a link for one visit and is not stored.
    public async Task<Localization.Language> StartLanguageAsync(string? fromAddress, bool preferencesFromServer)
    {
        if (TryParse(fromAddress, out var chosen)) return chosen;
        if (preferencesFromServer && TryParse(SaveManager.currentSession?.userPreferences?.language, out chosen)) return chosen;
        if (TryParse(await store.GetAsync(LocalStore.LanguageKey), out chosen)) return chosen;
        return Localization.Language.en;
    }

    // Loads a language without remembering it (start of the app).
    public async Task LoadAsync(Localization.Language language)
    {
        Task<string> ui = http.GetStringAsync($"unity/translations/{language}_ui.tsv");
        Task<string> web = http.GetStringAsync($"translations/{language}_web.tsv");
        Task definitions = data.LoadDefinitionsAsync(language);
        Localization.SetLocalizedStrings(Localization.LoadLocalizationData(await ui));
        Localization.AddLocalizedStrings(Localization.LoadLocalizationData(await web));
        await definitions;
        // Unity: CheckMissions and CheckBadges after the files; they also give the SIPs' missions the new titles.
        LoadingManager.CheckMissions();
        LoadingManager.CheckBadges();
        Current = language;
        if (SaveManager.currentSession?.userPreferences != null)
            SaveManager.currentSession.userPreferences.language = language.ToString();
        Changed?.Invoke();
    }

    // The user's choice (Unity: ChangeLanguage).
    public async Task ChooseAsync(Localization.Language language)
    {
        await store.SetAsync(LocalStore.LanguageKey, language.ToString());
        await LoadAsync(language);
        // Unity: SavePrefs, only the preferences, and only once the privacy terms were accepted. Guests: nothing on the web.
        UserPreferences? prefs = SaveManager.currentSession?.userPreferences;
        if (!auth.IsGuest && prefs is { privacyTermsAccepted: true })
            await api.PostUserPrefs(prefs);
    }

    private static bool TryParse(string? code, out Localization.Language language) =>
        Enum.TryParse(code?.Trim().ToLowerInvariant(), out language) && Enum.IsDefined(language);
}
