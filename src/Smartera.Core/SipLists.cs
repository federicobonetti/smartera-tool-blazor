using System.Collections.Generic;
using System.Linq;

// The two sections of the SIPs page, and moving a SIP between them (SIPView.RefreshSIPs, SIPCardLogic.Publish/Revoke).
public static class SipLists
{
    public static List<SIP> Published(Save save) => Visible(save.publishedSIPs);

    public static List<SIP> Current(Save save) =>
        Visible(save.SIPs).Where(sip => !Contains(save.publishedSIPs, sip)).ToList();

    public static SIP Find(Save save, string id) =>
        All(save).FirstOrDefault(sip => sip != null && sip.id == id);

    public static bool IsPublished(Save save, SIP sip) => sip.IsPublic() || Contains(save.publishedSIPs, sip);

    public static bool CanPublish(SIP sip)
    {
        User account = sip.GetCurrentAccountInSIP();
        return account != null && PrivilegeManager.PrivilegeMatch(ActionMode.Disclosure, account);
    }

    public static void Publish(Save save, SIP sip)
    {
        sip.SetPublic(true);
        save.publishedSIPs ??= new List<SIP>();
        if (!Contains(save.publishedSIPs, sip)) save.publishedSIPs.Add(sip);
    }

    public static void Revoke(Save save, SIP sip)
    {
        sip.SetPublic(false);
        save.publishedSIPs?.RemoveAll(other => Same(other, sip));
        save.SIPs ??= new List<SIP>();
        if (!Contains(save.SIPs, sip)) save.SIPs.Add(sip); // a SIP loaded only as published must not disappear
    }

    private static IEnumerable<SIP> All(Save save) =>
        (save.SIPs ?? new List<SIP>()).Concat(save.publishedSIPs ?? new List<SIP>());

    // Only SIPs the current account belongs to have a card.
    private static List<SIP> Visible(List<SIP> sips) =>
        (sips ?? new List<SIP>()).Where(sip => sip?.GetCurrentAccountInSIP() != null).ToList();

    private static bool Contains(List<SIP> sips, SIP sip) => sips != null && sips.Exists(other => Same(other, sip));

    // By id; the title is only a fallback for data without one.
    private static bool Same(SIP a, SIP b)
    {
        if (a == null || b == null) return false;
        if (!string.IsNullOrEmpty(a.id) && !string.IsNullOrEmpty(b.id)) return a.id == b.id;
        return a.GetTitle() == b.GetTitle();
    }
}
