using Smartera.Web.Board;

// FIX-25: the card files' <br> (Unity shows it as a new line) becomes a line break; any other markup stays text.
public class CardDeckTests : ComponentTest
{
    [SetUp]
    public void AllowDialogScript() => Context.JSInterop.Mode = JSRuntimeMode.Loose; // the dialog loads js/dialog.js

    private IRenderedComponent<CardDeck> RenderCard(Card card) => Context.Render<CardDeck>(p => p
        .Add(c => c.Title, "Cards")
        .Add(c => c.Cards, new List<Card> { card }));

    [Test]
    public void LineBreakTagsBecomeLineBreaks()
    {
        var card = new Card
        {
            ingredient = "people", identifier = "1", title = "Title",
            description = "A campaign must have:<br>1. Clear goals.<BR/>2. An audience.<br />3. Messages.",
            paragraphs = new List<Paragraph>()
        };
        string lead = RenderCard(card).Find("p.lead").TextContent;
        Assert.That(lead, Does.Not.Contain("<"));
        Assert.That(lead, Is.EqualTo("A campaign must have:\n1. Clear goals.\n2. An audience.\n3. Messages."));
    }

    [Test]
    public void OtherMarkupStaysText()
    {
        var card = new Card { ingredient = "people", identifier = "1", title = "<b>Bold</b>", paragraphs = new List<Paragraph>() };
        var cut = RenderCard(card);
        Assert.That(cut.Find("h3").TextContent, Is.EqualTo("<b>Bold</b>"));
        Assert.That(cut.FindAll("h3 b"), Is.Empty, "not turned into an element");
    }

    [Test]
    public void BreaksHandlesMissingText() => Assert.That(CardDeck.Breaks(null), Is.EqualTo(""));
}
