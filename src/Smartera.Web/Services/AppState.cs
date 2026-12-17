namespace Smartera.Web.Services;

// What every page shares: the loaded session and where the user is. The language is LocalizationService's.
// The texts load at start, so the login page is translated; the session loads after signing in: signed-in users get
// their SIPs from the server, guests (the only way in until the real login of M1-1) the sample save.
public class AppState(HttpClient http, AuthState auth, ApiClient api, LocalizationService localization)
{
    public event Action? Changed;

    // Texts loaded: pages can show.
    public bool Ready { get; private set; }
    // A session is loaded: the user is signed in.
    public bool HasSession { get; private set; }
    public Save Session => SaveManager.currentSession;
    public SIP? Sip { get; private set; }
    public BoardTile? Tile { get; private set; }

    // language: the ?lang= of the address, if any.
    public async Task StartAsync(string? language)
    {
        SaveManager.currentSession = new Save();
        await localization.LoadAsync(await localization.StartLanguageAsync(language, false));
        Ready = true;
        Changed?.Invoke();
    }

    // Unity: LoginManager.GuestLogin, then the load chain.
    public async Task SignInAsGuestAsync()
    {
        auth.SignInAsGuest();
        await LoadSessionAsync();
    }

    // Unity: LoadingManager.PostLoginLoadChain. Missing preferences keep the current language.
    private async Task LoadSessionAsync()
    {
        SaveManager.currentSession = new Save(); // SIPs read it while they are deserialized
        bool serverPreferences = false;
        if (auth.IsGuest)
            SaveManager.currentSession = SaveManager.FromJson<Save>(await http.GetStringAsync("demo/sample-save.json"));
        else
            serverPreferences = await LoadFromServerAsync();

        Save session = SaveManager.currentSession;
        if (serverPreferences && Enum.TryParse(session.userPreferences.language, out Localization.Language saved)
            && Enum.IsDefined(saved) && saved != localization.Current)
            await localization.LoadAsync(saved);
        else
        {
            session.userPreferences.language = localization.Current.ToString();
            LoadingManager.CheckMissions(); // the new SIPs get the current language's missions and badges
            LoadingManager.CheckBadges();
        }
        HasSession = true;
        Changed?.Invoke();
    }

    // True when the server had preferences.
    private async Task<bool> LoadFromServerAsync()
    {
        Save session = SaveManager.currentSession;
        session.currentAccount = auth.Account;
        Task<UserPreferences> prefs = api.GetUserPrefs();
        Task<List<SIP>> mine = api.GetMySIPs();
        Task<List<SIP>> invited = api.GetSIPsInvited();
        Task<List<SIP>> published = api.GetPublishedSIPs();
        UserPreferences fromServer = await prefs;
        session.userPreferences = fromServer ?? session.userPreferences;
        session.SIPs = await mine;
        session.AddInvitedSIPRange(await invited);
        session.publishedSIPs = await published;
        return fromServer != null;
    }

    // Unity: SaveManager.RevokeSession.
    public void SignOut()
    {
        auth.SignOut();
        SaveManager.currentSession = new Save();
        SaveManager.currentSIP = null;
        (Sip, Tile) = (null, null);
        HasSession = false;
        Changed?.Invoke();
    }

    public void Show(SIP? sip, BoardTile? tile)
    {
        if (sip == Sip && tile == Tile) return;
        if (sip != null && sip != Sip)
        {
            // Unity: SaveManager.AssignCurrentSIP, then BoardView turns ingredient names into codes.
            SaveManager.currentSIP = sip;
            LoadingManager.CheckMissions();
            LoadingManager.CheckBadges();
            SaveManager.UpdateSIPIngredientNamesWithCodes();
        }
        (Sip, Tile) = (sip, tile);
        Changed?.Invoke();
    }
}
