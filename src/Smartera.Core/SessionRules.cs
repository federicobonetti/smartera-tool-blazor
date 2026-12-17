using System.Linq;

// Working sessions of a SIP (Unity's SessionsManager, SessionItem, SessionButton, CheckSessions, CheckInstances).
// At most one session is active; the time it stays active adds up in cumulativeDuration.
public static class SessionRules
{
    // Ask "warning_active_session" before opening the form for Create, or before Activate on another session.
    public static bool NeedsClosingFirst(SIP sip, Session toActivate = null)
    {
        Session active = sip.GetActiveSession();
        return active != null && active.id != toActivate?.id;
    }

    // Roles, as Unity's Inspector values give them: add (AddElementButton, Creation) and activate or deactivate
    // (SessionButton, Interaction) need co-designer or above; details (SessionItem, Deletion) owner or above.
    public static bool CanCreate(SIP sip) => Allowed(sip, ActionMode.Creation);
    public static bool CanToggle(SIP sip) => Allowed(sip, ActionMode.Interaction);
    public static bool CanEditDetails(SIP sip) => Allowed(sip, ActionMode.Deletion);

    private static bool Allowed(SIP sip, ActionMode action)
    {
        User user = sip?.GetCurrentAccountInSIP();
        return user != null && PrivilegeManager.PrivilegeMatch(action, user);
    }

    // Without an active session, adding an entry to an ingredient shows "active_session_not_found".
    public static bool CanAddInstance(SIP sip) => sip.GetActiveSession() != null;

    public static Session Create(SIP sip, string title, string description)
    {
        CloseActive(sip);
        var session = new Session
        {
            id = Identification.RandomIDRobust(),
            sessionNumber = sip.GetSessions().Select(s => s.sessionNumber).DefaultIfEmpty(0).Max() + 1,
            title = title,
            description = description,
            active = true
        };
        sip.AddSession(session);
        SaveManager.Save();
        return session;
    }

    public static void Activate(SIP sip, Session session)
    {
        CloseActive(sip);
        session.active = true;
        session.restartDate = SaveManager.InvariantDateNow();
        SaveManager.Save();
    }

    public static void Deactivate(Session session)
    {
        Close(session);
        SaveManager.Save();
    }

    public static void Edit(Session session, string title, string description)
    {
        session.UpdateData(title.Trim(), description.Trim());
        SaveManager.Save();
    }

    // Shown after "Active • " when the session is active.
    public static string TitleText(Session session) =>
        $"{Localization.CapGet("session")} {session.sessionNumber} - {session.title}";

    public static string DetailsText(Session session)
    {
        string description = string.IsNullOrEmpty(session.description)
            ? Localization.CapGet("no_description") : session.description;
        return $"{session.startDate} - {Localization.CapGet("duration")}: {session.cumulativeDuration} - {description}";
    }

    private static void CloseActive(SIP sip)
    {
        foreach (Session session in sip.GetSessions().Where(s => s.active)) Close(session);
    }

    private static void Close(Session session)
    {
        string start = string.IsNullOrEmpty(session.restartDate) ? session.startDate : session.restartDate;
        session.active = false;
        session.endDate = SaveManager.InvariantDateNow();
        session.duration = SaveManager.DurationBetween(start, session.endDate);
        session.cumulativeDuration = Session.AddDuration(session.cumulativeDuration, session.duration);
    }
}
