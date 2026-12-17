using System;
using System.Collections.Generic;
using System.Linq;

public class TimelineItem
{
    public ElementType Type { get; set; } // Instance, Session or Stakeholder
    public string Title { get; set; }
    public string Description { get; set; }
    public DateTime Date { get; set; }
    public double Position { get; set; } // 0 = the SIP was created, 1 = now
    public int Lane { get; set; }        // in the "multi" view, from the top
    public string Ingredient { get; set; } // code, only for instances: a click opens it
}

// What Unity's TimelineView shows between the SIP's creation and now.
public static class Timeline
{
    public const string Single = "single"; // everything on one line
    public const string Multi = "multi";   // one lane per kind and ingredient

    public const int SessionLane = 0;
    public const int StakeholderLane = 1;

    // Lanes 2 to 14, in the order of UIManager.ingredientInfo.timelineAnchor (SampleScene).
    public static readonly IReadOnlyList<string> IngredientLanes = new[]
    {
        "people", "incentives", "equipment", "economic", "data", "communication", "digital",
        "hardware", "legal", "knowledge", "political", "further", "sustainability"
    };

    public static int LaneOf(string ingredient)
    {
        int index = IngredientLanes.ToList().IndexOf(Ingredient.GetCode(ingredient));
        if (index < 0) throw new ArgumentException($"Unknown ingredient: {ingredient}");
        return StakeholderLane + 1 + index;
    }

    // Kept in the SIP and stored with its next save.
    public static string ViewOf(SIP sip) =>
        string.IsNullOrEmpty(sip.favTimelineView) ? Single : sip.favTimelineView;

    public static void ToggleView(SIP sip) => sip.favTimelineView = ViewOf(sip) == Single ? Multi : Single;

    // The SIP's creation date, or its earliest item when that cannot be read.
    public static DateTime StartOf(SIP sip, DateTime now)
    {
        if (SaveManager.TryParseDate(sip.creationDate, out DateTime start)) return start;
        return sip.GetAllInstances().Concat<DatableEntity>(sip.GetSessions()).Concat(sip.GetStakeholderTypes())
            .Where(HasDate).Select(DateOf).Append(now).Min();
    }

    // Items without a readable date are left out.
    public static List<TimelineItem> ItemsOf(SIP sip, DateTime now)
    {
        DateTime start = StartOf(sip, now);
        var items = new List<TimelineItem>();
        foreach (Instance instance in sip.GetAllInstances().Where(HasDate))
        {
            TimelineItem item = Item(ElementType.Instance, instance.name, instance.description, instance,
                LaneOf(instance.ingredientCategory));
            item.Ingredient = Ingredient.GetCode(instance.ingredientCategory);
            items.Add(item);
        }
        foreach (Session session in sip.GetSessions().Where(HasDate))
            items.Add(Item(ElementType.Session, session.title, session.description, session, SessionLane));
        foreach (StakeholderType stakeholder in sip.GetStakeholderTypes().Where(HasDate))
            items.Add(Item(ElementType.Stakeholder, stakeholder.type, stakeholder.description, stakeholder, StakeholderLane));

        foreach (TimelineItem item in items) item.Position = now > start ? (item.Date - start) / (now - start) : 1;
        return items;
    }

    private static TimelineItem Item(ElementType type, string title, string description, DatableEntity source, int lane) =>
        new TimelineItem { Type = type, Title = title, Description = description, Date = DateOf(source), Lane = lane };

    private static bool HasDate(DatableEntity item) => SaveManager.TryParseDate(item.creationDate, out _);

    private static DateTime DateOf(DatableEntity item) =>
        SaveManager.TryParseDate(item.creationDate, out DateTime date) ? date : default;
}
