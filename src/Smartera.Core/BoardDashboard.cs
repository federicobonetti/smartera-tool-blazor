// The board's dashboard (Unity: SessionDashboardInfo, InstanceDashboardInfo, StakeholderDashboardInfo).
// Each item reads "<n> <CapGet(key)>". Earned badges are in BadgeRules.
public static class BoardDashboard
{
    public const string SessionsKey = "sessions";
    public const string InstancesKey = "instances"; // en: "ingredients"
    public const string StakeholdersKey = "stakeholders";

    public static int Sessions(SIP sip) => sip?.GetSessionCount() ?? 0;
    public static int Instances(SIP sip) => sip?.GetInstanceCount() ?? 0;
    public static int Stakeholders(SIP sip) => sip?.GetStakeholderCount() ?? 0;

    // Unity: SessionDashboardInfo.UpdateColor. Green (buttonPositive) only with an active session, else red (buttonNegative).
    public static bool SessionsReady(SIP sip) => sip?.GetActiveSession() != null;

    public static string Text(int count, string key) => $"{count} {Localization.CapGet(key)}";
}
