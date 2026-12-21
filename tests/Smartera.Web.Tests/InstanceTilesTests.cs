using Smartera.Web.Board;

// The instance hexagons (Unity: InstanceTileLogic.SetFiltered): instances outside the selected sessions fade.
public class InstanceTilesTests : ComponentTest
{
    private readonly HashSet<int> selected = new();

    [SetUp]
    public void SetUpInstances()
    {
        AddInstance("people", 1);
        AddInstance("people", 2);
        AddInstance("legal", 2);
    }

    private IRenderedComponent<InstanceTiles> RenderTiles(Ingredient? ingredient) => Context.Render<InstanceTiles>(p => p
        .Add(c => c.Sip, Sip)
        .Add(c => c.SelectedSessions, selected)
        .Add(c => c.Ingredient, ingredient));

    private static string[] FadedNames(IRenderedComponent<InstanceTiles> cut) =>
        cut.FindAll(".tile.faded .hex").Select(h => h.GetAttribute("aria-label")!).Order().ToArray();

    [Test]
    public void OneIngredientShowsItsOwnInstances()
    {
        var cut = RenderTiles(IngredientOf("people"));
        Assert.That(cut.FindAll(".tile"), Has.Count.EqualTo(2));
        Assert.That(FadedNames(cut), Is.Empty, "no filter");
    }

    [Test]
    public void AllIngredientsShowsEveryInstance() => Assert.That(RenderTiles(null).FindAll(".tile"), Has.Count.EqualTo(3));

    [Test]
    public void SessionFilterFadesTheOtherSessions()
    {
        var cut = RenderTiles(null);
        selected.Add(1);
        // The page changes the same set and re-renders: ShouldRender must notice the new selection.
        cut.Render(p => p.Add(c => c.SelectedSessions, selected));
        Assert.That(cut.FindAll(".tile.faded"), Has.Count.EqualTo(2));
        selected.Clear();
        cut.Render(p => p.Add(c => c.SelectedSessions, selected));
        Assert.That(cut.FindAll(".tile.faded"), Is.Empty);
    }
}
