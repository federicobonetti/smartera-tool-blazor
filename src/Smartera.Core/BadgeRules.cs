using System.Collections.Generic;
using System.IO;
using System.Linq;

// What Unity's BadgePanel and BadgeBubbleBehaviour show. FeedbackManager decides when a badge is earned.
public static class BadgeRules
{
    public static List<Badge> Earned(SIP sip) =>
        sip?.activeBadges?.Where(badge => badge != null && badge.IsComplete()).ToList() ?? new List<Badge>();

    // The picture's file name without extension; null means the default picture.
    public static string PictureName(Badge badge) =>
        string.IsNullOrEmpty(badge.imageKey) ? null : Path.GetFileNameWithoutExtension(badge.imageKey);
}
