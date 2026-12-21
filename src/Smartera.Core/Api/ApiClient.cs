using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

// The server calls of Unity's API.cs with HttpClient: same addresses, query strings, bodies and headers. As in Unity,
// guests send nothing, SIP data leaves only after the privacy terms were accepted, and a failed call is logged and
// gives an empty result instead of an error. Each call returns its own result (Unity shared API.SIPArray between calls).
public class ApiClient
{
    // Unity: API.masterUrl, used only when no login configuration gives an address.
    public const string MasterUrl = "https://www.smartera.eu/";
    // Unity: LoginConfig.apiUrl, the same for every login type.
    public const string DefaultApiUrl = "https://api.smartera.smartcommunitylab.it/api";

    private const string Prefs = "prefs";
    private const string MyPrefs = "prefs/my";
    private const string Sip = "sip";
    private const string MySips = "sip/my";
    private const string PublishedSips = "sip/published";
    private const string MySipsInvited = "sip/invited";
    private const string Invite = "invite";
    private const string InvitedUsers = "invite/my";
    private const string InviteCodePath = "invite-code";
    private const string Like = "like/sip";
    private const string Accept = "invite/accept";
    private const string PublishPath = "publish";

    private readonly HttpClient http;
    private readonly IAuthToken auth;
    private readonly string apiUrl;
    private int pending;

    public ApiClient(HttpClient http, IAuthToken auth, string apiUrl)
    {
        this.http = http;
        this.auth = auth;
        this.apiUrl = string.IsNullOrWhiteSpace(apiUrl) ? MasterUrl : apiUrl.Trim();
    }

    // Unity: UIManager.ShowLoading. True while at least one call is running.
    public event Action<bool> LoadingChanged;
    // Every failed call, for the log (Unity: Debug.Log / Debug.LogError).
    public event Action<string> Failed;

    public bool IsLoading => pending > 0;

    // Unity: SaveManager.CanSendToServer.
    public bool CanSendToServer =>
        !auth.IsGuest && SaveManager.currentSession?.userPreferences != null && SaveManager.currentSession.userPreferences.privacyTermsAccepted;

    // Ids, invite codes and usernames come from data and user input: each stays one path segment or query value.
    private static string Esc(string value) => Uri.EscapeDataString(value ?? string.Empty);

    private string JoinPath(params string[] args) => apiUrl + string.Concat(args.Select(a => "/" + a));

    // ---- SIP lists

    public Task<List<SIP>> GetMySIPs() => GetSIPs(MySips);
    public Task<List<SIP>> GetPublishedSIPs() => GetSIPs(PublishedSips);
    public Task<List<SIP>> GetSIPsInvited() => GetSIPs(MySipsInvited);

    private async Task<List<SIP>> GetSIPs(string endpoint)
    {
        string response = await Get(JoinPath(endpoint));
        if (string.IsNullOrEmpty(response)) return new List<SIP>();
        try
        {
            List<SIP> sips = SaveManager.FromJson<SIPArrayResponse>("{ \"sips\":" + response + "}")?.sips ?? new List<SIP>();
            foreach (SIP sip in sips) sip.reloaded = true;
            return sips;
        }
        catch (Exception e)
        {
            Failed?.Invoke("No readable sips. " + e.Message);
            return new List<SIP>();
        }
    }

    // ---- One SIP

    public async Task<SIP> GetSIP(string id)
    {
        string response = await Get(JoinPath(Sip, Esc(id)));
        return string.IsNullOrEmpty(response) ? null : Parse<SIP>(response, "No readable sip. ");
    }

    // Unity: TryPutSIP. Updates the SIP when the server has it, creates it otherwise.
    public async Task TryPutSIP(SIP sip)
    {
        if (!CanSendToServer) return;
        string existing = await Get(JoinPath(Sip, Esc(sip.id)));
        bool unreadable = false;
        SIP found = string.IsNullOrEmpty(existing) ? null : Parse<SIP>(existing, "No readable sip. ", () => unreadable = true);
        // An answer that cannot be read still means the server has the SIP: update it rather than create a second one.
        if (unreadable || !string.IsNullOrEmpty(found?.id)) await PutSIP(sip);
        else await PostSIP(sip);
    }

    public Task PutSIP(SIP sip) =>
        CanSendToServer ? Send(HttpMethod.Put, JoinPath(Sip, Esc(sip.id)), SaveManager.ToJson(sip)) : Task.CompletedTask;

    public Task PostSIP(SIP sip) =>
        CanSendToServer
            ? Send(HttpMethod.Post, JoinPath(Sip) + $"?id={Esc(sip.id)}&inviteCode={Esc(sip.inviteCode)}", SaveManager.ToJson(sip))
            : Task.CompletedTask;

    public Task DeleteSIP(SIP sip) => Delete(JoinPath(Sip, Esc(sip.id)));

    public Task Publish(string sipId, bool published) =>
        published && !CanSendToServer
            ? Task.CompletedTask
            : Send(HttpMethod.Put, JoinPath(Sip, Esc(sipId), PublishPath) + $"?published={published.ToString().ToLowerInvariant()}", null);

    // ---- Likes

    public Task<string> GetSIPLikes(bool owner, string sipId) =>
        Get(owner ? JoinPath(Like, Esc(sipId), "owner") : JoinPath(Like, Esc(sipId)));

    public Task PutLike(string sipId) => Send(HttpMethod.Put, JoinPath(Like, Esc(sipId)), null);

    // ---- Invites

    // False when the server refuses the code; Unity then shows "wrong_invite_code".
    public async Task<bool> AcceptInvite(string inviteCode) =>
        await Send(HttpMethod.Put, JoinPath(Accept) + $"?inviteCode={Esc(inviteCode)}", null) != null;

    // With a SIP: the people invited to it. Without: all of the user's invitations, kept only for currentSIP.
    public async Task<List<APIUser>> GetInvitedUsers(SIP sip)
    {
        string response = await Get(sip != null ? JoinPath(Invite, Sip, Esc(sip.id)) : JoinPath(InvitedUsers));
        if (string.IsNullOrEmpty(response)) return new List<APIUser>();
        List<APIUser> users = Parse<InvitedUsersArrayResponse>("{ \"users\":" + response + "}", "No readable invited users. ")?.users
            ?? new List<APIUser>();
        return sip != null ? users : users.Where(u => u.sipId == SaveManager.currentSIP?.id).ToList();
    }

    // Unity adds the invited people to the SIP's users as they arrive.
    public static void AddInvitedUsers(SIP sip, IEnumerable<APIUser> users)
    {
        sip.associatedUsers ??= new List<User>();
        foreach (APIUser user in users) sip.AddUser(new User(user));
    }

    public Task DeleteInvitedUser(SIP sip, string username) =>
        Delete(JoinPath(Invite) + $"?sipId={Esc(sip.id)}&invitedUser={Esc(username)}");

    public Task RegenerateSIPInvite(SIP sip)
    {
        sip.UpdateInviteCode(Identification.RandomIntelligible());
        return PutInviteCode(sip, sip.GetInviteCode());
    }

    public Task PutInviteCode(SIP sip, string inviteCode) =>
        CanSendToServer
            ? Send(HttpMethod.Put, JoinPath(Sip, Esc(sip.id), InviteCodePath) + $"?inviteCode={Esc(inviteCode)}", null)
            : Task.CompletedTask;

    // ---- User preferences

    // Null when the server has none or they cannot be read; the caller keeps its own then.
    public async Task<UserPreferences> GetUserPrefs()
    {
        string response = await Get(JoinPath(MyPrefs));
        if (string.IsNullOrEmpty(response)) return null;
        try { return SaveManager.FromJson<UserPreferences>(response); }
        catch (Exception e) { Failed?.Invoke("No readable prefs saved. " + e.Message); return null; }
    }

    // Unity: TryPutUserPrefs sends a POST.
    public Task PostUserPrefs(UserPreferences prefs) => Send(HttpMethod.Post, JoinPath(Prefs), SaveManager.ToJson(prefs));
    public Task PutUserPrefs(UserPreferences prefs) => Send(HttpMethod.Put, JoinPath(Prefs), SaveManager.ToJson(prefs));

    // ---- Requests (Unity: GetRequestC, SendRequestC, DeleteRequestC)

    // The response text; null when the call failed or was not made.
    private Task<string> Get(string url) => Request(HttpMethod.Get, url, null);
    private Task<string> Send(HttpMethod method, string url, string body) => Request(method, url, body ?? "");
    private Task<string> Delete(string url) => Request(HttpMethod.Delete, url, null);

    private async Task<string> Request(HttpMethod method, string url, string body)
    {
        if (auth.IsGuest) return null;
        SetLoading(+1);
        try
        {
            using var request = new HttpRequestMessage(method, url);
            request.Headers.TryAddWithoutValidation("accept", "*/*");
            if (!string.IsNullOrEmpty(auth.IdToken))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.IdToken);
            // Unity sets Content-Type on every call; a browser can send it only with a body (PUT and POST here).
            if (body != null)
            {
                request.Content = new StringContent(body, Encoding.UTF8);
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json"); // no charset, as Unity
            }
            using HttpResponseMessage response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                Failed?.Invoke($"Error: {(int)response.StatusCode} {response.ReasonPhrase} with type {method.Method} {url}");
                return null;
            }
            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException) // FIX-21: timeouts too
        {
            Failed?.Invoke($"Error: {e.Message} with type {method.Method} {url}");
            return null;
        }
        finally
        {
            SetLoading(-1);
        }
    }

    // FIX-21: a reply that is not the expected JSON is reported and read as no answer, instead of stopping the page.
    private T Parse<T>(string json, string what, Action onFailure = null) where T : class
    {
        try { return SaveManager.FromJson<T>(json); }
        catch (Exception e)
        {
            Failed?.Invoke(what + e.Message);
            onFailure?.Invoke();
            return null;
        }
    }

    private void SetLoading(int change)
    {
        bool before = IsLoading;
        pending += change;
        if (before != IsLoading) LoadingChanged?.Invoke(IsLoading);
    }
}
