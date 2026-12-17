using System.Net;
using System.Net.Http;

// M2-2: ApiClient must send exactly what Unity's API.cs sends. A fake handler records each request and answers
// from a table; nothing reaches the network.
public class ApiClientTests
{
    private const string Base = "https://api.example.test/api";

    private sealed class Token : IAuthToken
    {
        public string IdToken { get; set; } = "id-token";
        public bool IsGuest { get; set; }
    }

    private sealed record Sent(string Method, string Url, string Body, string ContentType, string Authorization, string Accept);

    private sealed class FakeServer : HttpMessageHandler
    {
        public readonly List<Sent> Requests = new();
        public readonly Dictionary<string, (HttpStatusCode code, string body)> Answers = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new Sent(request.Method.Method, request.RequestUri!.AbsoluteUri, body,
                request.Content?.Headers.ContentType?.ToString(), request.Headers.Authorization?.ToString(),
                string.Join(",", request.Headers.GetValues("accept"))));
            string key = $"{request.Method.Method} {request.RequestUri.AbsoluteUri}";
            var (code, text) = Answers.TryGetValue(key, out var answer) ? answer : (HttpStatusCode.OK, "");
            return new HttpResponseMessage(code) { Content = new StringContent(text) };
        }
    }

    private Save previousSession;
    private SIP previousSip;
    private FakeServer server;
    private Token token;
    private ApiClient api;
    private SIP sip;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner@example.test";
        SaveManager.currentSession.userPreferences.privacyTermsAccepted = true;
        SaveManager.currentSIP = sip = new SIP(new Account("owner@example.test")) { id = "sip 1/ä", inviteCode = "AB+CD" };
        server = new FakeServer();
        token = new Token();
        api = new ApiClient(new HttpClient(server), token, Base);
    }

    [TearDown]
    public void TearDown()
    {
        server.Dispose();
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
    }

    private Sent Only() => server.Requests.Single();

    [Test]
    public void EmptyAddressFallsBackToUnitysMasterUrl()
    {
        var fallback = new ApiClient(new HttpClient(server), token, " ");
        fallback.GetMySIPs().Wait();
        Assert.That(Only().Url, Is.EqualTo("https://www.smartera.eu//sip/my"), "Unity joins with '/' even after the trailing one");
    }

    [Test]
    public void HeadersMatchUnity()
    {
        api.PutLike("x").Wait();
        Sent put = Only();
        Assert.That(put.Authorization, Is.EqualTo("Bearer id-token"));
        Assert.That(put.Accept, Is.EqualTo("*/*"));
        Assert.That(put.ContentType, Is.EqualTo("application/json"));
        Assert.That(put.Body, Is.EqualTo(""));

        server.Requests.Clear();
        token.IdToken = "";
        api.GetMySIPs().Wait();
        Assert.That(Only().Authorization, Is.Null, "no token, no header");
        Assert.That(Only().ContentType, Is.Null, "a browser sends Content-Type only with a body");
    }

    // Each call's method and address, with the ids, codes and names escaped as Unity escapes them.
    private static IEnumerable<TestCaseData> Calls()
    {
        TestCaseData Case(string name, Func<ApiClient, SIP, Task> call, string method, string path) =>
            new TestCaseData(call, method, path).SetName(name);
        const string id = "sip%201%2F%C3%A4";
        yield return Case("GetMySIPs", (a, s) => a.GetMySIPs(), "GET", "/sip/my");
        yield return Case("GetPublishedSIPs", (a, s) => a.GetPublishedSIPs(), "GET", "/sip/published");
        yield return Case("GetSIPsInvited", (a, s) => a.GetSIPsInvited(), "GET", "/sip/invited");
        yield return Case("GetSIP", (a, s) => a.GetSIP(s.id), "GET", $"/sip/{id}");
        yield return Case("PutSIP", (a, s) => a.PutSIP(s), "PUT", $"/sip/{id}");
        yield return Case("PostSIP", (a, s) => a.PostSIP(s), "POST", $"/sip?id={id}&inviteCode=AB%2BCD");
        yield return Case("DeleteSIP", (a, s) => a.DeleteSIP(s), "DELETE", $"/sip/{id}");
        yield return Case("Publish", (a, s) => a.Publish(s.id, true), "PUT", $"/sip/{id}/publish?published=true");
        yield return Case("Unpublish", (a, s) => a.Publish(s.id, false), "PUT", $"/sip/{id}/publish?published=false");
        yield return Case("GetSIPLikes", (a, s) => a.GetSIPLikes(false, s.id), "GET", $"/like/sip/{id}");
        yield return Case("GetSIPLikesOwner", (a, s) => a.GetSIPLikes(true, s.id), "GET", $"/like/sip/{id}/owner");
        yield return Case("PutLike", (a, s) => a.PutLike(s.id), "PUT", $"/like/sip/{id}");
        yield return Case("AcceptInvite", (a, s) => a.AcceptInvite("AB+CD"), "PUT", "/invite/accept?inviteCode=AB%2BCD");
        yield return Case("GetInvitedUsersOfSip", (a, s) => a.GetInvitedUsers(s), "GET", $"/invite/sip/{id}");
        yield return Case("GetInvitedUsersAll", (a, s) => a.GetInvitedUsers(null), "GET", "/invite/my");
        yield return Case("DeleteInvitedUser", (a, s) => a.DeleteInvitedUser(s, "a b@x"), "DELETE", $"/invite?sipId={id}&invitedUser=a%20b%40x");
        yield return Case("PutInviteCode", (a, s) => a.PutInviteCode(s, "AB+CD"), "PUT", $"/sip/{id}/invite-code?inviteCode=AB%2BCD");
        yield return Case("GetUserPrefs", (a, s) => a.GetUserPrefs(), "GET", "/prefs/my");
        yield return Case("PostUserPrefs", (a, s) => a.PostUserPrefs(new UserPreferences()), "POST", "/prefs");
        yield return Case("PutUserPrefs", (a, s) => a.PutUserPrefs(new UserPreferences()), "PUT", "/prefs");
    }

    [TestCaseSource(nameof(Calls))]
    public async Task SendsUnitysRequest(Func<ApiClient, SIP, Task> call, string method, string path)
    {
        await call(api, sip);
        Assert.That(server.Requests.Select(r => $"{r.Method} {r.Url}"), Is.EqualTo(new[] { $"{method} {Base}{path}" }));
    }

    [TestCaseSource(nameof(Calls))]
    public async Task GuestsSendNothing(Func<ApiClient, SIP, Task> call, string method, string path)
    {
        token.IsGuest = true;
        await call(api, sip);
        Assert.That(server.Requests, Is.Empty);
    }

    [Test]
    public async Task SipDataWaitsForThePrivacyTerms()
    {
        SaveManager.currentSession.userPreferences.privacyTermsAccepted = false;
        await api.PutSIP(sip);
        await api.PostSIP(sip);
        await api.TryPutSIP(sip);
        await api.PutInviteCode(sip, "X");
        await api.Publish(sip.id, true);
        Assert.That(server.Requests, Is.Empty);

        await api.Publish(sip.id, false); // Unity lets a SIP be withdrawn without the terms
        await api.PostUserPrefs(new UserPreferences()); // and sends the preferences that say "declined"
        Assert.That(server.Requests.Select(r => r.Method), Is.EqualTo(new[] { "PUT", "POST" }));
    }

    [Test]
    public async Task BodiesAreTheSaveJson()
    {
        await api.PutSIP(sip);
        Assert.That(Only().Body, Is.EqualTo(SaveManager.ToJson(sip)));
        server.Requests.Clear();
        var prefs = new UserPreferences { language = "fi", privacyTermsAccepted = true };
        await api.PostUserPrefs(prefs);
        Assert.That(Only().Body, Is.EqualTo(SaveManager.ToJson(prefs)));
    }

    [Test]
    public async Task TryPutSipUpdatesAnExistingSip()
    {
        string url = $"{Base}/sip/sip%201%2F%C3%A4";
        server.Answers[$"GET {url}"] = (HttpStatusCode.OK, "{\"id\":\"sip 1/ä\"}");
        await api.TryPutSIP(sip);
        Assert.That(server.Requests.Select(r => r.Method), Is.EqualTo(new[] { "GET", "PUT" }));
    }

    [Test]
    public async Task TryPutSipCreatesAMissingSip()
    {
        string url = $"{Base}/sip/sip%201%2F%C3%A4";
        server.Answers[$"GET {url}"] = (HttpStatusCode.NotFound, "");
        await api.TryPutSIP(sip);
        Assert.That(server.Requests.Select(r => r.Method), Is.EqualTo(new[] { "GET", "POST" }));
    }

    [Test]
    public async Task SipListsAreReadAndMarkedReloaded()
    {
        server.Answers[$"GET {Base}/sip/my"] = (HttpStatusCode.OK, "[{\"id\":\"a\",\"title\":\"A\"},{\"id\":\"b\",\"title\":\"B\"}]");
        List<SIP> sips = await api.GetMySIPs();
        Assert.That(sips.Select(s => (s.id, s.reloaded)), Is.EqualTo(new[] { ("a", true), ("b", true) }));
    }

    [TestCase(HttpStatusCode.OK, "")]
    [TestCase(HttpStatusCode.OK, "null")]
    [TestCase(HttpStatusCode.OK, "not json")]
    [TestCase(HttpStatusCode.InternalServerError, "[{\"id\":\"a\"}]")]
    public async Task BadSipListsGiveAnEmptyList(HttpStatusCode code, string body)
    {
        server.Answers[$"GET {Base}/sip/my"] = (code, body);
        var failures = new List<string>();
        api.Failed += failures.Add;
        Assert.That(await api.GetMySIPs(), Is.Empty);
        Assert.That(failures, code == HttpStatusCode.OK && body != "not json" ? Is.Empty : Is.Not.Empty);
    }

    [Test]
    public async Task UserPrefsAreReadOrNull()
    {
        server.Answers[$"GET {Base}/prefs/my"] = (HttpStatusCode.OK, "{\"language\":\"sl\",\"privacyTermsAccepted\":true}");
        UserPreferences prefs = await api.GetUserPrefs();
        Assert.That((prefs.language, prefs.privacyTermsAccepted), Is.EqualTo(("sl", true)));

        server.Answers[$"GET {Base}/prefs/my"] = (HttpStatusCode.NotFound, "");
        Assert.That(await api.GetUserPrefs(), Is.Null);
    }

    [Test]
    public async Task AcceptInviteTellsWhetherTheCodeWorked()
    {
        Assert.That(await api.AcceptInvite("GOOD"), Is.True);
        server.Answers[$"PUT {Base}/invite/accept?inviteCode=BAD"] = (HttpStatusCode.BadRequest, "");
        Assert.That(await api.AcceptInvite("BAD"), Is.False);
    }

    [Test]
    public async Task InvitedUsersOfAllSipsAreKeptOnlyForTheCurrentSip()
    {
        server.Answers[$"GET {Base}/invite/my"] = (HttpStatusCode.OK,
            "[{\"sipId\":\"sip 1/ä\",\"invitedUser\":\"ann\"},{\"sipId\":\"other\",\"invitedUser\":\"bob\"}]");
        List<APIUser> users = await api.GetInvitedUsers(null);
        Assert.That(users.Select(u => u.invitedUser), Is.EqualTo(new[] { "ann" }));

        int before = sip.associatedUsers.Count;
        ApiClient.AddInvitedUsers(sip, users);
        Assert.That(sip.associatedUsers.Count, Is.EqualTo(before + 1));
    }

    [Test]
    public async Task RegenerateInviteChangesTheCodeAndSendsIt()
    {
        string old = sip.GetInviteCode();
        await api.RegenerateSIPInvite(sip);
        Assert.That(sip.GetInviteCode(), Is.Not.EqualTo(old));
        Assert.That(Only().Url, Does.EndWith("invite-code?inviteCode=" + Uri.EscapeDataString(sip.GetInviteCode())));
    }

    [Test]
    public async Task LoadingIsReportedOncePerBusyPeriod()
    {
        var changes = new List<bool>();
        api.LoadingChanged += changes.Add;
        await Task.WhenAll(api.GetMySIPs(), api.GetPublishedSIPs());
        Assert.That(changes.First(), Is.True);
        Assert.That(changes.Last(), Is.False);
        Assert.That(api.IsLoading, Is.False);
    }

    [Test]
    public async Task NetworkFailureIsReportedNotThrown()
    {
        var failing = new ApiClient(new HttpClient(new Unreachable()), token, Base);
        var failures = new List<string>();
        failing.Failed += failures.Add;
        Assert.That(await failing.GetMySIPs(), Is.Empty);
        Assert.That(failures.Single(), Does.Contain("GET"));
    }

    private sealed class Unreachable : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("unreachable");
    }
}
