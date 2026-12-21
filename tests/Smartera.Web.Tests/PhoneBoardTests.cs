using Smartera.Web.Board;

// MOB-1: the board on phones: the 14 hexagons two wide, "All ingredients" first; a tap opens, the ⓘ shows the
// description; inactive ingredients cannot be opened and the session filter fades as on the board.
public class PhoneBoardTests : ComponentTest
{
    private readonly HashSet<int> selected = new();
    private readonly List<BoardTile> opened = new();

    private IRenderedComponent<PhoneBoard> RenderBoard() => Context.Render<PhoneBoard>(p => p
        .Add(c => c.Sip, Sip)
        .Add(c => c.SelectedSessions, selected)
        .Add(c => c.OnOpen, (BoardTile t) => opened.Add(t)));

    [Test]
    public void AllFourteenHexagonsAllIngredientsFirst()
    {
        var cut = RenderBoard();
        var hexes = cut.FindAll("button.hex");
        Assert.That(hexes, Has.Count.EqualTo(14));
        Assert.That(hexes[0].GetAttribute("aria-label"), Is.EqualTo(Localization.CapGet("all_ingredients")));
        Assert.That(cut.FindAll("button.info"), Has.Count.EqualTo(13), "no ⓘ on All ingredients");
        Assert.That(cut.FindAll("li.left"), Has.Count.EqualTo(7));
        Assert.That(cut.FindAll("li.right"), Has.Count.EqualTo(7));
    }

    [Test]
    public void BoardIsReadTopToBottomLeftToRight() =>
        Assert.That(PhoneBoard.Ordered.Select(t => t.Code).Take(6),
            Is.EqualTo(new[] { BoardLayout.All, "sustainability", "communication", "political", "legal", "people" }));

    [Test]
    public void InfoShowsOneDescriptionAtATime()
    {
        var cut = RenderBoard();
        Assert.That(cut.FindAll(".description:not([hidden])"), Is.Empty);

        cut.FindAll("button.info")[0].Click();
        Assert.That(cut.FindAll(".description:not([hidden])"), Has.Count.EqualTo(1));
        Assert.That(cut.FindAll("button.info")[0].GetAttribute("aria-expanded"), Is.EqualTo("true"));

        cut.FindAll("button.info")[1].Click();
        Assert.That(cut.FindAll(".description:not([hidden])"), Has.Count.EqualTo(1), "the other one closes");
        Assert.That(cut.FindAll("button.info")[0].GetAttribute("aria-expanded"), Is.EqualTo("false"));

        cut.FindAll("button.info")[1].Click();
        Assert.That(cut.FindAll(".description:not([hidden])"), Is.Empty, "the same ⓘ hides it");
    }

    [Test]
    public void TapOpensAnIngredient()
    {
        var cut = RenderBoard();
        cut.FindAll("button.hex")[1].Click();
        Assert.That(opened.Select(t => t.Code), Is.EqualTo(new[] { "sustainability" }));
    }

    [Test]
    public void InactiveIngredientsCannotBeOpenedAndTheFilterFades()
    {
        IngredientOf("legal").active = false;
        AddInstance("people", 1);
        selected.Add(2);
        var cut = RenderBoard();
        var legal = cut.FindAll("button.hex").Single(b => b.GetAttribute("aria-label") == Ingredient.GetTranslationFromCode("legal"));
        Assert.That(legal.HasAttribute("disabled"), Is.True);
        var people = cut.FindAll("button.hex").Single(b => b.GetAttribute("aria-label")!.StartsWith(Ingredient.GetTranslationFromCode("people")));
        Assert.That(people.ClassList, Does.Contain("faded"), "no instance in session 2");
        Assert.That(people.GetAttribute("aria-label"), Does.EndWith(", 1"));
    }
}
