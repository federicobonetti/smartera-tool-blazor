namespace Smartera.Web.Services;

// Sends to the server what the shared logic asks to save (Unity: SaveManager.Save, SaveSIP, SavePrefs), and the
// invite changes made in the save model. Guests save nothing: Unity's guest save writes a file only on desktop.
// Saves run one after another, so two quick saves cannot both create the same SIP. Each save sends the SIP named
// when it was asked for (FIX-21), and logout waits for the saves still queued (FlushAsync).
public sealed class SaveService(ApiClient api, AuthState auth) : IDisposable
{
    private readonly SemaphoreSlim queue = new(1, 1);
    private bool started;

    public void Start()
    {
        if (started) return;
        started = true;
        SaveManager.SipSaveRequested += OnSave;
        API.InvitedUserDeleted += OnInvitedUserDeleted;
        API.InviteCodeChanged += OnInviteCodeChanged;
    }

    private void OnSave(SIP? sip) => Run(() => SaveAsync(sip));
    private void OnInvitedUserDeleted(SIP sip, string username) => Run(() => api.DeleteInvitedUser(sip, username));
    private void OnInviteCodeChanged(SIP sip, string code) => Run(() => api.PutInviteCode(sip, code));

    private async Task SaveAsync(SIP? sip)
    {
        UserPreferences? prefs = SaveManager.currentSession?.userPreferences;
        if (auth.IsGuest || prefs == null || !prefs.privacyTermsAccepted) return;
        await api.PostUserPrefs(prefs);
        if (sip != null) await api.TryPutSIP(sip);
    }

    private async void Run(Func<Task> work) => await RunAsync(work);

    private async Task RunAsync(Func<Task> work)
    {
        await queue.WaitAsync();
        try { await work(); }
        catch (Exception e) { Console.WriteLine($"Save failed: {e.Message}"); }
        finally { queue.Release(); }
    }

    // Waits until every save asked for so far has been sent (the queue is first come, first served).
    public Task FlushAsync() => RunAsync(() => Task.CompletedTask);

    public void Dispose()
    {
        if (!started) return;
        SaveManager.SipSaveRequested -= OnSave;
        API.InvitedUserDeleted -= OnInvitedUserDeleted;
        API.InviteCodeChanged -= OnInviteCodeChanged;
    }
}
