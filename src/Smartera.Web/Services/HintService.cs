namespace Smartera.Web.Services;

// ONB-1: first-use hints. A page lists its hints in order; each one shows once, next to its target, until the user
// reads it ("Next" / "Got it"). Read hints are kept as "hint:<id>" in the user preferences' completedTutorials (where
// the welcome pages keep "splash"), so they follow the account; guests save nothing, so they see them again on each
// visit, as the welcome pages. Unity ignores the extra entries.
public sealed class HintService
{
    public const string Prefix = "hint:";

    // Side: where the callout sits next to its target (right, left, bottom).
    public sealed record Hint(string Id, string Target, string TextKey, string Side);

    public static readonly IReadOnlyList<Hint> Board =
    [
        new("board_category", "[data-hint=category]", "web_hint_category", "right"),
        new("board_sessions", "[data-hint=sessions]", "web_hint_sessions", "bottom"),
        new("board_all", "[data-hint=all]", "web_hint_all", "right"),
    ];

    public static readonly IReadOnlyList<Hint> PhoneBoard =
    [
        new("board_category", "[data-hint=category]", "web_hint_category", "bottom"),
        new("board_sessions", "[data-hint=sessions]", "web_hint_sessions", "bottom"),
        new("board_all", "[data-hint=all]", "web_hint_all", "bottom"),
    ];

    public static readonly IReadOnlyList<Hint> Instances =
    [
        new("instances_add", "[data-hint=add]", "web_hint_add", "left"),
        new("instances_move", "[data-hint=instances] .tile", "web_hint_move", "right"),
        new("instances_cards", "[data-hint=cards]", "web_hint_cards", "left"),
    ];

    public static readonly IReadOnlyList<Hint> PhoneInstances =
    [
        new("instances_add", "[data-hint=add]", "web_hint_add", "left"),
        new("instances_move", "[data-hint=instances] li", "web_hint_move_phone", "bottom"),
        new("instances_cards", "[data-hint=cards]", "web_hint_cards", "bottom"),
    ];

    // ONB-2: the other pages.
    public static readonly IReadOnlyList<Hint> Sips =
    [
        new("sips_create", "[data-hint=create]", "web_hint_sips_create", "bottom"),
        new("sips_join", "[data-hint=join]", "web_hint_sips_join", "bottom"),
        new("sips_open", ".card .action.view", "web_hint_sips_open", "bottom"), // once a SIP exists
    ];

    public static readonly IReadOnlyList<Hint> Sessions =
        [new("sessions_add", "[data-hint=add-session]", "web_hint_sessions_add", "left")];

    public static readonly IReadOnlyList<Hint> Stakeholders =
        [new("stakeholders_add", "[data-hint=add-stakeholder]", "web_hint_stakeholders_add", "top")];

    public static readonly IReadOnlyList<Hint> Missions =
    [
        new("missions_go", "[data-hint=mission-go]", "web_hint_missions_go", "left"),
        new("missions_add", "[data-hint=add-mission]", "web_hint_missions_add", "left"),
    ];

    public static readonly IReadOnlyList<Hint> Timeline =
        [new("timeline_switch", "[data-hint=timeline-switch]", "web_hint_timeline_switch", "left")];

    public static readonly IReadOnlyList<Hint> Sesam =
    [
        new("sesam_about", "[data-hint=sesam-title]", "web_sesam_explained", "bottom"), // FIX-38: what SESAM is
        new("sesam_next", "[data-hint=sesam-next]", "web_hint_sesam_next", "top"),
    ];

    public static readonly IReadOnlyList<Hint> Report =
        [new("report_print", "[data-hint=print]", "web_hint_report_print", "bottom")];

    public static readonly IReadOnlyList<Hint> Access =
        [new("access_code", "[data-hint=invite-code]", "web_hint_access_code", "bottom")];

    private static readonly IReadOnlyList<Hint>[] Pages =
        [Board, PhoneBoard, Instances, PhoneInstances, Sips, Sessions, Stakeholders, Missions, Timeline, Sesam, Report, Access];

    public static IEnumerable<string> AllIds => Pages.SelectMany(p => p).Select(h => h.Id).Distinct();

    // ONB-2: the hints of the page on screen (set by its HintHost), for the top bar's "?" button.
    public IReadOnlyList<Hint>? Page { get; private set; }

    public void Show(IReadOnlyList<Hint> hints)
    {
        if (Page == hints) return;
        Page = hints;
        Changed?.Invoke();
    }

    public void Hide(IReadOnlyList<Hint> hints)
    {
        if (Page != hints) return;
        Page = null;
        Changed?.Invoke();
    }

    // The first active ingredient category of a board, in the given order: the target of the category hint.
    public static string? FirstCategory(SIP sip, IEnumerable<BoardTile> tiles) =>
        tiles.FirstOrDefault(t => t.Code != BoardLayout.All && BoardLayout.FindIngredient(sip, t)?.active == true)?.Code;

    // A page's hint list or the account menu changed what has been read.
    public event Action? Changed;

    // Before the preferences are loaded, read hints are kept here for the visit only.
    private readonly List<string> visit = new();

    // Counts "Show tips again", so a page also retries hints it skipped for a missing target.
    public int Resets { get; private set; }

    private List<string> Done
    {
        get
        {
            UserPreferences? prefs = SaveManager.currentSession?.userPreferences;
            return prefs == null ? visit : prefs.completedTutorials ??= new();
        }
    }

    public bool IsDone(string id) => Done.Contains(Prefix + id) || visit.Contains(Prefix + id);

    public void MarkDone(string id)
    {
        List<string> done = Done;
        if (done.Contains(Prefix + id)) return;
        done.Add(Prefix + id);
        SaveManager.Save();
        Changed?.Invoke();
    }

    // "Skip tips": every hint of every page is read.
    public void SkipAll()
    {
        List<string> done = Done;
        foreach (string id in AllIds)
            if (!done.Contains(Prefix + id)) done.Add(Prefix + id);
        SaveManager.Save();
        Changed?.Invoke();
    }

    // "Show tips again" in the account menu: every hint; the "?" button: the given ones (ONB-2).
    public void Reset(IEnumerable<Hint>? only = null)
    {
        HashSet<string>? ids = only?.Select(h => Prefix + h.Id).ToHashSet();
        bool Cleared(string entry) => ids?.Contains(entry) ?? entry.StartsWith(Prefix, StringComparison.Ordinal);
        Done.RemoveAll(Cleared);
        visit.RemoveAll(Cleared);
        Resets++;
        SaveManager.Save();
        Changed?.Invoke();
    }
}
