namespace Smartera.Web.Services;

// Who is using the app (Unity: LoginManager). Nobody is signed in at start, and a reload starts again from the login
// page, as in Unity WebGL. Until the real login exists (M1-1) the only way in is as the guest of the sample save, so no
// call reaches the server. The real login will call SignIn with the account and its token.
public class AuthState : IAuthToken
{
    public event Action? Changed;

    public bool IsSignedIn { get; private set; }
    public Account Account { get; private set; } = Guest();
    public string? IdToken { get; private set; }
    public bool IsGuest => Account.accountType == AccountType.guest;

    string IAuthToken.IdToken => IdToken ?? "";

    public void SignIn(string username, AccountType type, string idToken)
    {
        Account = new Account(username) { accountType = type };
        IdToken = idToken;
        IsSignedIn = true;
        Changed?.Invoke();
    }

    public void SignInAsGuest()
    {
        Account = Guest();
        IdToken = null;
        IsSignedIn = true;
        Changed?.Invoke();
    }

    public void SignOut()
    {
        Account = Guest();
        IdToken = null;
        IsSignedIn = false;
        Changed?.Invoke();
    }

    private static Account Guest() => new("Guest") { accountType = AccountType.guest };
}
