using Smartera.Web.Board;

// The board (Unity: BoardView + IngredientTileLogic): inactive and session-filtered tiles fade, only active ones open.
public class IngredientBoardTests : ComponentTest
{
    private readonly HashSet<int> selected = new();
    private readonly List<string> opened = new();

    [SetUp]
    public void SetUpBoard()
    {
        // New ingredients start active; keep three, as a SIP whose other ingredients were switched off.
        var kept = new[] { "people", "legal", "data" }.Select(IngredientOf).ToList();
        foreach (Ingredient i in Sip.GetIngredients()) i.active = kept.Contains(i);
        AddInstance("people", 1);
        AddInstance("legal", 2);
    }

    private IRenderedComponent<IngredientBoard> RenderBoard() => Context.Render<IngredientBoard>(p => p
        .Add(c => c.Sip, Sip)
        .Add(c => c.SelectedSessions, selected)
        .Add(c => c.OnOpen, (BoardTile t) => opened.Add(t.Code)));

    private static AngleSharp.Dom.IElement Tile(IRenderedComponent<IngredientBoard> cut, string label) =>
        cut.FindAll("g.tile").Single(t => t.GetAttribute("aria-label")!.Split(',')[0] == label);

    private static bool Faded(IRenderedComponent<IngredientBoard> cut, string label) => Tile(cut, label).ClassList.Contains("faded");

    [Test]
    public void FourteenTilesWithInstanceCounts()
    {
        var cut = RenderBoard();
        Assert.That(cut.FindAll("g.tile"), Has.Count.EqualTo(14));
        Assert.That(Tile(cut, "People").GetAttribute("aria-label"), Is.EqualTo("People, 1"));
        Assert.That(Tile(cut, "Data").GetAttribute("aria-label"), Is.EqualTo("Data"));
    }

    [Test]
    public void NoFilterFadesOnlyInactiveTiles()
    {
        var cut = RenderBoard();
        Assert.That(cut.FindAll("g.tile.faded"), Has.Count.EqualTo(10), "13 ingredients, 3 active; All is never faded");
        Assert.That(Faded(cut, "People") || Faded(cut, "Data"), Is.False);
    }

    [Test]
    public void SessionFilterFadesActiveTilesWithoutInstancesInIt()
    {
        selected.Add(1);
        var cut = RenderBoard();
        Assert.That((Faded(cut, "People"), Faded(cut, "Legal Aspects"), Faded(cut, "Data")), Is.EqualTo((false, true, true)));
        selected.Add(2);
        cut.Render(p => p.Add(c => c.SelectedSessions, selected)); // the board page re-renders with the same set
        Assert.That((Faded(cut, "People"), Faded(cut, "Legal Aspects"), Faded(cut, "Data")), Is.EqualTo((false, false, true)));
    }

    [Test]
    public void OnlyActiveTilesOpen()
    {
        var cut = RenderBoard();
        Tile(cut, "Incentives").Click();
        Tile(cut, "People").Click();
        Tile(cut, "Data").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        cut.FindAll("g.tile").Last().Click(); // All ingredients
        Assert.That(opened, Is.EqualTo(new[] { "people", "data", BoardLayout.All }));
        Assert.That(Tile(cut, "Incentives").GetAttribute("tabindex"), Is.EqualTo("-1"));
    }
}
