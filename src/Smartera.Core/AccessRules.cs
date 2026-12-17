using System.Collections.Generic;

// The Access page's rules (Unity: AccessView, AccessToggle and FIX-8).
public static class AccessRules
{
    // FIX-8: opening the page needs Disclosure: SIP owner, sipmanager or admin.
    public static bool CanOpen(SIP sip) => Allowed(sip, ActionMode.Disclosure);

    // AccessToggle: blocking someone is a deletion.
    public static bool CanBlock(SIP sip) => Allowed(sip, ActionMode.Deletion);

    // The co-designers; the owner is not listed (SIP.GetCodesigners).
    public static List<User> People(SIP sip) => sip?.GetCodesigners() ?? new List<User>();

    // AccessToggle.DeletionAction: the person leaves the SIP and a new invite code replaces the one they knew.
    // Both changes reach the server through API.DeleteInvitedUser and API.PutInviteCode.
    public static void Block(SIP sip, User user)
    {
        sip.RemoveUser(user);
        sip.UpdateInviteCode(Identification.RandomIntelligible());
    }

    // "Generate link". Web decision 2026-12-17: the new code is kept and sent to the server, so the old one stops
    // working. Unity only showed a new code in the field, which then did not work for anyone.
    public static string NewInviteCode(SIP sip)
    {
        string code = Identification.RandomIntelligible();
        sip.UpdateInviteCode(code);
        return code;
    }

    private static bool Allowed(SIP sip, ActionMode action)
    {
        User user = sip?.GetCurrentAccountInSIP();
        return user != null && PrivilegeManager.PrivilegeMatch(action, user);
    }
}
