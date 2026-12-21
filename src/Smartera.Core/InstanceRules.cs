using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The instances of one ingredient on its hexagon grid (Unity: InstanceView, InputInstanceBehaviour, Placement,
// GridSnap, EditInstance, SortInstances). Positions stay Unity's world floats (z = -3) so saves stay compatible;
// cells are compared as whole numbers instead of Unity's exact float equality.
public static class InstanceRules
{
    public const float Depth = -3f; // ViewManager.InstanceViewDepth
    public const int SortLeft = -5, SortRight = 4; // InstanceView.Resort: rows of 10 columns

    // Rights, as Unity's Inspector values: add (Creation) and move (Interaction) co-designer or above; edit and delete
    // (Deletion) owner or above. Sort: Interaction too (FIX-18, human decision 2026-12-17; Unity had no check).
    public static bool CanCreate(SIP sip) => Allowed(sip, ActionMode.Creation);
    public static bool CanMove(SIP sip) => Allowed(sip, ActionMode.Interaction);
    public static bool CanEditOrDelete(SIP sip) => Allowed(sip, ActionMode.Deletion);
    public static bool CanSort(SIP sip) => Allowed(sip, ActionMode.Interaction);

    private static bool Allowed(SIP sip, ActionMode action)
    {
        User user = sip?.GetCurrentAccountInSIP();
        return user != null && PrivilegeManager.PrivilegeMatch(action, user);
    }

    // Unity's CheckInstances: without an active session, "active_session_not_found".
    public static bool NeedsActiveSession(SIP sip) => sip?.GetActiveSession() == null;

    // The nearest cell. Not through HexGrid.Snap: Unity's snap rounds the row before adding the odd-column shift, so a
    // saved odd-column position (row + 0.433) snapped again can land a row higher. Unity never re-snaps saved positions.
    public static (int column, int row) CellOf(float x, float y)
    {
        int column = (int)System.MathF.Round(x / HexGrid.ColumnWidth);
        float shift = column % 2 == 0 ? 0f : HexGrid.RowHeight / 2f;
        return (column, (int)System.MathF.Round((y - shift) / HexGrid.RowHeight));
    }

    public static Vector2 PlaceOf((int column, int row) cell)
    {
        float shift = cell.column % 2 == 0 ? 0f : HexGrid.RowHeight / 2f;
        return new Vector2(cell.column * HexGrid.ColumnWidth, cell.row * HexGrid.RowHeight + shift);
    }

    public static HashSet<(int, int)> Occupied(Ingredient ingredient, Instance except = null) =>
        new((ingredient?.instances ?? new List<Instance>())
            .Where(i => i != null && i != except && i.pos != null)
            .Select(i => CellOf(i.pos.x, i.pos.y)));

    public static bool IsFree(Ingredient ingredient, float x, float y, Instance except = null) =>
        !Occupied(ingredient, except).Contains(CellOf(x, y));

    // The free cell for a new hexagon: the one nearest to the camera's home (0, -1), as a start for the keyboard.
    public static (int, int) FirstFreeCell(Ingredient ingredient)
    {
        var taken = Occupied(ingredient);
        (int, int) home = CellOf(0, -1);
        for (int ring = 0; ring < 50; ring++)
            foreach (var cell in Ring(home, ring).OrderBy(c => c.Item2 != home.Item2).ThenBy(c => c.Item1))
                if (!taken.Contains(cell)) return cell;
        return home;
    }

    private static IEnumerable<(int, int)> Ring((int column, int row) centre, int radius)
    {
        for (int c = -radius; c <= radius; c++)
            for (int r = -radius; r <= radius; r++)
                if (System.Math.Max(System.Math.Abs(c), System.Math.Abs(r)) == radius)
                    yield return (centre.column + c, centre.row + r);
    }

    // Unity: InputInstanceBehaviour.Add + TileLogic.CreateInstanceData, then the click that places it.
    // Unity adds the instance before it is placed; here it is added when placed, so Escape leaves nothing behind.
    public static Instance Create(SIP sip, Ingredient ingredient, string name, string description, (int, int) cell)
    {
        Vector2 place = PlaceOf(cell);
        var instance = new Instance
        {
            id = Identification.RandomIDRobust(),
            name = name,
            description = description,
            active = true,
            sessionNumber = sip.GetActiveSession()?.sessionNumber ?? 0,
            ingredientCategory = ingredient.name,
            pos = new Pos(place.x, place.y, Depth),
            creationDate = SaveManager.InvariantDateNow()
        };
        sip.SetLastActivity(SaveManager.Now());
        ingredient.AddInstance(instance);
        return instance;
    }

    // Unity: Placement.TryPlace. False when the cell is taken; the hexagon then stays lifted.
    public static bool Move(Ingredient ingredient, Instance instance, (int, int) cell)
    {
        if (Occupied(ingredient, instance).Contains(cell)) return false;
        Vector2 place = PlaceOf(cell);
        instance.pos = new Pos(place.x, place.y, Depth);
        return true;
    }

    // Unity: InputInstanceBehaviour.Edit.
    public static void Edit(Instance instance, string name, string description)
    {
        instance.name = name;
        instance.description = description;
    }

    // FIX-36 (not in Unity): an instance moves to another session of its SIP. Only the session number changes.
    public static bool CanChangeSession(SIP sip) => sip?.GetSessions()?.Count >= 2;

    public static bool ChangeSession(SIP sip, Instance instance, Session session)
    {
        if (instance == null || session == null || sip?.GetSessions()?.Contains(session) != true) return false;
        instance.sessionNumber = session.sessionNumber;
        return true;
    }

    // Unity: EditInstance.DeleteEffect (by id).
    public static void Delete(Ingredient ingredient, Instance instance) => ingredient.RemoveInstance(instance);

    // The ingredient's card deck (Unity: IngredientCardDeck.InstantiateCards), in file order, and each card's picture
    // in StreamingAssets/CardImages (AssignImagesC: "<code>_<identifier>.png").
    public static List<Card> Cards(Ingredient ingredient)
    {
        if (ingredient == null || LoadingManager.cards == null) return new List<Card>();
        string code = Ingredient.GetCode(ingredient.name);
        return LoadingManager.cards.Where(c => c != null && !string.IsNullOrEmpty(c.ingredient) && Ingredient.GetCode(c.ingredient) == code).ToList();
    }

    public static string CardImage(Card card) => $"{Ingredient.GetCode(card.ingredient)}_{card.identifier}.png";

    // The reflection-question deck (Unity: RQDeck.InstantiateRQsC): StreamingAssets/RQ/<language>/<name><i>.png for
    // i = 2, 1, 0, each on top of the previous, so the top card, shown first, is 0. Unity uses the stored name, which is
    // already a code (the board renames ingredients to codes); by the code here too, in case it is not.
    // GetCode turns smartness into "further"; its pictures are smartness0..2.
    public static List<string> QuestionImages(Ingredient ingredient)
    {
        if (ingredient == null) return new List<string>();
        string code = Ingredient.GetCode(ingredient.name);
        if (code == "further") code = "smartness";
        return Enumerable.Range(0, 3).Select(i => $"{code}{i}.png").ToList();
    }

    // MOB-1: the phone list follows the grid in reading order: the top row first, left to right; unplaced ones last.
    // Rows are the grid's cell rows, so an odd column's half-row shift does not split a row.
    public static List<Instance> ReadingOrder(IEnumerable<Instance> instances) =>
        (instances ?? Enumerable.Empty<Instance>())
            .Where(i => i != null)
            .OrderBy(i => i.pos == null)
            .ThenByDescending(i => i.pos == null ? 0 : CellOf(i.pos.x, i.pos.y).row)
            .ThenBy(i => i.pos == null ? 0 : CellOf(i.pos.x, i.pos.y).column)
            .ToList();

    // Unity: InstanceView.Resort, in list order, rows of 10 from the row below the centre.
    public static void Sort(Ingredient ingredient)
    {
        List<Instance> instances = ingredient?.instances ?? new List<Instance>();
        List<Vector2> places = HexGrid.LayoutRows(instances.Count, SortLeft, SortRight);
        for (int i = 0; i < instances.Count; i++)
            instances[i].pos = new Pos(places[i].x, places[i].y, Depth);
    }
}
