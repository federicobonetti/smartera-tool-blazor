using System.Collections.Generic;
using System.Linq;

// Where a mission card's arrow leads.
public enum MissionDestination { None, Board, Stakeholders, CoDesigners, Ingredient, Sessions, Report }

// The rules of Unity's missions page (MissionCard, MissionItem, InputMissionBehaviour, CustomMissionCheckbox).
// Progress itself is counted by FeedbackManager.
public static class MissionRules
{
    // Rights. Adding needs Creation, as Unity's AddElementButton; ticking and deleting a custom mission need
    // Interaction (FIX-19, human decision 2026-12-17; Unity had no check). Both are co-designer or above.
    public static bool CanAdd(SIP sip) => Allowed(sip, ActionMode.Creation);
    public static bool CanChange(SIP sip) => Allowed(sip, ActionMode.Interaction);

    private static bool Allowed(SIP sip, ActionMode action)
    {
        User user = sip?.GetCurrentAccountInSIP();
        return user != null && PrivilegeManager.PrivilegeMatch(action, user);
    }

    public static List<Mission> Standard(SIP sip) => sip?.activeMissions?.Where(m => m != null).ToList() ?? new List<Mission>();

    // Unity: MissionItem.Move puts ticked items under "Completed", the others under "To do".
    public static List<Mission> Custom(SIP sip, bool completed) =>
        sip?.customMissions?.Where(m => m != null && m.completed == completed).ToList() ?? new List<Mission>();

    public static bool ShowsCompleted(Mission mission) =>
        mission.IsComplete() || mission.completionThreshold != 0 && mission.currentValue >= mission.completionThreshold;

    public static string ProgressText(Mission mission)
    {
        if (ShowsCompleted(mission)) return Localization.CapGet("Completed");
        string inProgress = Localization.CapGet("mission_progress_info");
        return mission.completionThreshold == 0
            ? inProgress
            : $"{inProgress} ({mission.currentValue}/{mission.completionThreshold})";
    }

    public static MissionDestination DestinationOf(Mission mission)
    {
        switch (mission.completionType)
        {
            case "None":
            case "Ingredient":
                return MissionDestination.Board;
            case "Stakeholder":
                return MissionDestination.Stakeholders;
            case "Codesigner":
                return MissionDestination.CoDesigners;
            case "Instance":
            case "IngredientCard":
            case "ReflectionCard":
            case "Card":
                return MissionDestination.Ingredient;
            case "Session":
                return MissionDestination.Sessions;
            case "Report":
                return MissionDestination.Report;
            default:
                return MissionDestination.None;
        }
    }

    // The ingredient opened for MissionDestination.Ingredient: the one with most instances, the first if equal.
    public static Ingredient DestinationIngredient(SIP sip) =>
        sip.ingredients.OrderByDescending(ingredient => ingredient.instances.Count).FirstOrDefault();

    // Custom missions belong to the current SIP.
    public static Mission AddCustom(string title, string description, string deadline)
    {
        var mission = new Mission(title)
        {
            identifier = Identification.RandomIDRobust(),
            description = description,
            deadline = deadline,
            creationDate = SaveManager.InvariantDateNow()
        };
        SaveManager.currentSIP.AddCustomMission(mission);
        SaveManager.Save();
        return mission;
    }

    public static void SetCustomCompleted(string identifier, bool completed)
    {
        Mission mission = SaveManager.currentSIP.GetCustomMission(identifier);
        if (mission != null)
        {
            mission.SetComplete(completed);
            FeedbackManager.UpdateTotalMissionBadges();
        }
        SaveManager.Save();
    }

    public static void DeleteCustom(Mission mission)
    {
        SaveManager.currentSIP?.RemoveCustomMission(mission);
        SaveManager.Save();
    }
}
