using UnityEngine;

// M1-3: board layout, instance grid, session filter and label fitting.
public class BoardTests
{
    private const float Tolerance = 1e-4f;
    private static readonly string[] Languages = { "en", "it", "es", "fi", "bg", "bs", "sl" };

    [TestCase(0.1f, -0.9f, 0f, -0.8660254f)]
    [TestCase(0.75f, -0.8660254f, 0.75f, -0.4330127f)]   // odd columns are half a row higher
    [TestCase(-0.75f, -0.8660254f, -0.75f, -0.4330127f)] // also left of the centre
    [TestCase(-1.4f, -1.8f, -1.5f, -1.7320508f)]
    public void Snap_FollowsUnityGrid(float x, float y, float expectedX, float expectedY)
    {
        Vector2 p = HexGrid.Snap(x, y);
        Assert.That(p.x, Is.EqualTo(expectedX).Within(Tolerance));
        Assert.That(p.y, Is.EqualTo(expectedY).Within(Tolerance));
    }

    [Test]
    public void LayoutRows_FillsNineColumnsThenGoesDown()
    {
        List<Vector2> places = HexGrid.LayoutRows(22, -4, 4);

        Assert.That(places, Has.Count.EqualTo(22));
        Assert.That(places.Distinct().Count(), Is.EqualTo(22));
        Assert.That(places[0].x, Is.EqualTo(-3f).Within(Tolerance));
        Assert.That(places[8].x, Is.EqualTo(3f).Within(Tolerance));
        Assert.That(places[9].x, Is.EqualTo(-3f).Within(Tolerance));
        Assert.That(places[0].y - places[9].y, Is.EqualTo(HexGrid.RowHeight).Within(Tolerance));
    }

    [Test]
    public void StoredInstancePositions_AreOnTheGrid()
    {
        SaveManager.currentSession = new Save();
        string json = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "demo_save.json"));
        List<Instance> instances = SaveManager.FromJson<Save>(json).SIPs.SelectMany(s => s.GetAllInstances()).ToList();

        Assert.That(instances, Is.Not.Empty);
        foreach (Instance i in instances)
        {
            // An odd column's stored y already includes the half row, so take it out before snapping.
            bool odd = (int)MathF.Round(i.pos.x / HexGrid.ColumnWidth) % 2 != 0;
            Vector2 p = HexGrid.Snap(i.pos.x, i.pos.y - (odd ? HexGrid.RowHeight / 2f : 0f));
            Assert.That(p.x, Is.EqualTo(i.pos.x).Within(Tolerance), i.name);
            Assert.That(p.y, Is.EqualTo(i.pos.y).Within(Tolerance), i.name);
        }
    }

    [Test]
    public void Board_HasEveryDefaultIngredientOnItsOwnTile()
    {
        SaveManager.currentSession = new Save();
        SIP sip = new SIP(new Account("tester"));
        var ingredients = BoardLayout.Tiles.Where(t => t.Code != BoardLayout.All).Select(t => BoardLayout.FindIngredient(sip, t)).ToList();

        Assert.That(ingredients, Has.Count.EqualTo(13).And.All.Not.Null);
        Assert.That(ingredients.Distinct().Count(), Is.EqualTo(13));
        Assert.That(BoardLayout.Tiles.Select(t => (t.X, t.Y)).Distinct().Count(), Is.EqualTo(14));
        Assert.That(BoardLayout.Tiles, Is.Ordered.Descending.By(nameof(BoardTile.Y)), "entrance order");
    }

    [TestCase("smartness")]
    [TestCase("further")]
    [TestCase("Smartness assessment")]
    public void ColorOf_AcceptsOldAndNewNames(string name) => Assert.That(BoardLayout.ColorOf(name), Is.EqualTo("#71C6CA"));

    [Test]
    public void SessionFilter_ShowsTheUnionOfSelectedSessions()
    {
        var ingredient = new Ingredient("people") { instances = new() { new Instance { sessionNumber = 2 } } };

        Assert.That(SessionFilter.Shows(new HashSet<int>(), ingredient), Is.True, "nothing selected");
        Assert.That(SessionFilter.Shows(new HashSet<int> { 1 }, ingredient), Is.False);
        Assert.That(SessionFilter.Shows(new HashSet<int> { 1, 2 }, ingredient), Is.True);
        Assert.That(SessionFilter.Shows(new HashSet<int> { 1 }, ingredient.instances[0]), Is.False);
        Assert.That(SessionFilter.Shows(new HashSet<int> { 1, 2 }, ingredient.instances[0]), Is.True);
    }

    [TestCaseSource(nameof(Languages))]
    public void TileLabels_FitInEveryLanguage(string language)
    {
        var texts = Localization.LoadLocalizationData(
            File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Translations", $"{language}_ui.tsv")));
        foreach (BoardTile tile in BoardLayout.Tiles)
        {
            string text = texts[tile.Code == BoardLayout.All ? "all_ingredients" : "ing_" + Ingredient.GetCode(tile.Code)];
            Assert.That(HexLabel.Fit(text, 0.66f, 0.48f).Fits, Is.True, text);
        }
    }
}
