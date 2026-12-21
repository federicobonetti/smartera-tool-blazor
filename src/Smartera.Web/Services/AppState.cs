using Microsoft.JSInterop;

namespace Smartera.Web.Services;

// What every page shares: the loaded session and where the user is. The language is LocalizationService's.
// The texts load at start, so the login page is translated; the session loads after signing in: signed-in users get
// their SIPs from the server, guests the sample save.
public class AppState(HttpClient http, AuthState auth, ApiClient api, LocalizationService localization,
    IJSRuntime js, AppConfig config, SaveService saves)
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
        // M1-1: every start shows the login page; the app never asks the login library who is signed in, because
        // that starts a hidden check with AAC (prompt=none) which AAC never answers: the app would wait 10 s.
        Ready = true;
        Changed?.Invoke();
    }

    // M1-1: called on the return from AAC, when the library has checked the answer and stored the user.
    // Unity: OIDC.OnWebLoginSuccessToken -> LoadingManager.PostLoginLoadChain(email, AccountType.google).
    public async Task SignInWithAccountAsync()
    {
        if (HasSession) return;
        string? stored;
        try { stored = await js.InvokeAsync<string?>("sessionStorage.getItem", OidcUser.StorageKey(config)); }
        catch (JSException) { return; } // storage blocked: stay signed out
        string? email = OidcUser.Email(stored), idToken = OidcUser.IdToken(stored);
        if (email == null || idToken == null) return;
        auth.SignIn(email, AccountType.google, idToken);
        await LoadSessionAsync();
    }

    // True for a signed-in AAC account (not a guest): logging out then also ends the AAC session.
    public bool IsAccount => HasSession && auth.IsSignedIn && !auth.IsGuest;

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
        SipEditing.ShareCopies(session); // FIX-21: one object per SIP
        return fromServer != null;
    }

    // M1-1: an AAC account also ends its AAC session. The app forgets the user, then the page goes to AAC's end-session
    // address, which sends it back to the login page. Done here rather than by the library, whose logout first asks who
    // is signed in (the same 10 s wait as at start).
    public async Task LogOutAccountAsync(Uri loginPage)
    {
        string? idToken = auth.IdToken;
        try { await js.InvokeVoidAsync("sessionStorage.removeItem", OidcUser.StorageKey(config)); }
        catch (JSException) { } // storage blocked: nothing was stored
        await saves.FlushAsync(); // FIX-21: edits made just before logging out still reach the server
        SignOut();
        try { await js.InvokeVoidAsync("location.assign", OidcUser.EndSessionUrl(config, idToken, loginPage)); }
        catch (JSException) { } // signed out in the app already; the login page shows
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
            // Unity: SaveManager.AssignCurrentSIP, then BoardView adds a missing "sustainability" and turns ingredient names into codes.
            SaveManager.currentSIP = sip;
            LoadingManager.AddMissingSustainability(sip);
            LoadingManager.CheckMissions();
            LoadingManager.CheckBadges();
            SaveManager.UpdateSIPIngredientNamesWithCodes();
        }
        (Sip, Tile) = (sip, tile);
        Changed?.Invoke();
    }
}
