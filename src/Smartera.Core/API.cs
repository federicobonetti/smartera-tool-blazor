using System;

// Server calls the save model triggers; the app's API client subscribes to them.
public static class API
{
    public static event Action<SIP, string> InvitedUserDeleted;
    public static event Action<SIP, string> InviteCodeChanged;
    public static void DeleteInvitedUser(SIP sip, string username) => InvitedUserDeleted?.Invoke(sip, username);
    public static void PutInviteCode(SIP sip, string code) => InviteCodeChanged?.Invoke(sip, code);
}
