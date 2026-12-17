using System.Linq;
using UnityEngine;

public static class FeedbackManager
{
    // BADGE-6: completion type of badges that count standard and custom missions ("Superhero").
    public const string AnyMissionType = "AnyMission";
    // Completion type of badges that count the SIP's stakeholders.
    public const string StakeholderCountType = "StakeholderCount";
    private const string IntroductionTutorial = "splash";

    public static void ActionPerformed(ElementType elementType, ActionMode actionMode)
    {
        if (elementType == ElementType.SIP || SaveManager.currentSIP == null)
            return;

        bool shouldSave = ProcessMissions(elementType, actionMode);
        shouldSave |= ProcessBadges(elementType, actionMode);
        shouldSave |= UpdateCountedProgress();

        if (shouldSave)
            SaveManager.Save();
    }

    // Records that an ingredient was opened, for badges that count explored categories.
    public static void IngredientOpened(Ingredient ingredient)
    {
        if (SaveManager.currentSIP == null || ingredient == null)
            return;

        bool shouldSave = SaveManager.currentSIP.MarkExplored(ingredient);
        shouldSave |= UpdateCountedProgress();
        if (shouldSave)
            SaveManager.Save();
    }

    // Progress that follows the SIP's content. A click (e.g. opening a form and then cancelling it) must not
    // move it, so it is always recounted. Null = moved by matching actions instead.
    public static int? GetCountedProgress(SIP sip, Mission mission)
    {
        switch (mission.completionType)
        {
            case "Tutorial":
                return SaveManager.currentSession?.userPreferences?.completedTutorials?.Contains(IntroductionTutorial) == true ? 1 : 0;
            case "Codesigner":
                return sip.GetCodesigners()?.Count ?? 0;
            case "Stakeholder" when mission.completionMode == "Creation":
                return sip.GetStakeholderCount();
            default:
                return null;
        }
    }

    public static int? GetCountedProgress(SIP sip, Badge badge)
    {
        switch (badge.completionType)
        {
            case "Instance" when badge.completionMode == "Creation":
                return sip.GetInstanceCount();
            case "Ingredient" when badge.completionMode == "View":
                return sip.GetExploredCategoryCount();
            case "Category":
                return sip.GetCreatedCategoryCount();
            case "Mission":
                return sip.GetCompletedMissionCount(false);
            case AnyMissionType:
                return sip.GetCompletedMissionCount(true);
            case StakeholderCountType:
                return sip.GetStakeholderCount();
            default:
                return null;
        }
    }

    // Recounts unfinished missions, then badges (some count missions), of the current SIP. True if something changed.
    // Progress can go down; completed missions and earned badges stay.
    public static bool UpdateCountedProgress()
    {
        SIP sip = SaveManager.currentSIP;
        if (sip == null)
            return false;

        bool changed = UpdateCountedMissions(sip, true);
        if (sip.activeBadges == null)
            return changed;

        foreach (Badge b in sip.activeBadges)
        {
            if (b == null || b.IsComplete())
                continue;
            int? progress = GetCountedProgress(sip, b);
            if (progress == null)
                continue;

            if (b.currentValue != progress.Value)
            {
                b.currentValue = progress.Value;
                changed = true;
            }
            if (b.currentValue >= b.completionThreshold)
            {
                b.SetComplete(true);
                NotifyBadgeEarned(b);
                changed = true;
            }
        }
        return changed;
    }

    public static bool UpdateCountedMissions(SIP sip, bool notify)
    {
        if (sip?.activeMissions == null)
            return false;

        bool changed = false;
        foreach (Mission m in sip.activeMissions)
        {
            if (m == null || m.IsComplete())
                continue;
            int? progress = GetCountedProgress(sip, m);
            if (progress == null)
                continue;

            if (m.currentValue != progress.Value)
            {
                m.currentValue = progress.Value;
                changed = true;
            }
            // A threshold of 0 means "once", not "already done".
            if (m.currentValue >= System.Math.Max(1, m.completionThreshold))
            {
                m.SetComplete(true);
                if (notify)
                    UIManager.ShowNotification(Localization.CapGet("n_mission_completed"));
                changed = true;
            }
        }
        return changed;
    }

    private static bool ProcessMissions(ElementType elementType, ActionMode actionMode)
    {
        if (SaveManager.currentSIP.activeMissions == null)
            return false;

        var compatibleMissions = SaveManager.currentSIP.activeMissions
            .Where(m => IsCompatible(m.completionType, m.completionMode, elementType, actionMode))
            .ToList();

        int newlyCompleted = 0;
        foreach (Mission m in compatibleMissions)
        {
            if (!m.IsComplete() && GetCountedProgress(SaveManager.currentSIP, m) == null)
            {
                m.currentValue++;
                if (m.currentValue >= m.completionThreshold)
                {
                    m.SetComplete(true);
                    UIManager.ShowNotification(Localization.CapGet("n_mission_completed"));
                    newlyCompleted++;
                }
            }
        }

        if (newlyCompleted > 0)
            ProcessMissionBadges(newlyCompleted);

        return compatibleMissions.Count > 0;
    }

    private static void ProcessMissionBadges(int newlyCompleted)
    {
        if (SaveManager.currentSIP.activeBadges == null)
            return;

        foreach (Badge b in SaveManager.currentSIP.activeBadges)
        {
            if (b.IsComplete() || GetCountedProgress(SaveManager.currentSIP, b) != null ||
                !IsCompatible(b.completionType, b.completionMode, ElementType.Mission, ActionMode.View))
                continue;

            b.currentValue += newlyCompleted;
            if (b.currentValue >= b.completionThreshold)
            {
                b.SetComplete(true);
                NotifyBadgeEarned(b);
            }
        }
    }

    // Called after a custom mission is ticked or unticked.
    public static bool UpdateTotalMissionBadges()
    {
        return UpdateCountedProgress();
    }

    private static bool ProcessBadges(ElementType elementType, ActionMode actionMode)
    {
        if (SaveManager.currentSIP.activeBadges == null)
            return false;

        var compatibleBadges = SaveManager.currentSIP.activeBadges
            .Where(b => IsCompatible(b.completionType, b.completionMode, elementType, actionMode))
            .ToList();

        foreach (Badge b in compatibleBadges)
        {
            if (!b.IsComplete() && GetCountedProgress(SaveManager.currentSIP, b) == null)
            {
                b.currentValue++;
                if (b.currentValue >= b.completionThreshold)
                {
                    b.SetComplete(true);
                    NotifyBadgeEarned(b);
                }
            }
        }

        return compatibleBadges.Count > 0;
    }

    // Called after a stakeholder is added.
    public static bool UpdateStakeholderBadges()
    {
        return UpdateCountedProgress();
    }

    // Badges have their own notification ("New badge: <name>!"), distinct from completed missions.
    private static void NotifyBadgeEarned(Badge badge)
    {
        UIManager.ShowNotification(string.Format(Localization.CapGet("n_badge_earned"), badge.name));
    }

    private static bool IsCompatible(string completionType, string completionMode, ElementType elementType, ActionMode actionMode)
    {
        bool typeMatches = completionType == elementType.ToString() ||
                           string.IsNullOrEmpty(completionType) ||
                           completionType == "None" ||
                           completionType == "Any";
        bool modeMatches = completionMode == actionMode.ToString();

        return (typeMatches && modeMatches) ||
               (completionType == elementType.ToString() && completionMode == "Any") ||
               (completionType == "Any" && completionMode == actionMode.ToString()) ||
               (completionType == "Any" && completionMode == "Any");
    }
}
