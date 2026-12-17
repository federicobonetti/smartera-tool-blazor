// What ApiClient needs from the login (Unity: LoginManager). Guests never call the API.
public interface IAuthToken
{
    // Sent as "Authorization: Bearer <IdToken>" when not empty (Unity: LoginInfo.GetEncodedIDToken).
    string IdToken { get; }
    bool IsGuest { get; }
}
