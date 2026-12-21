using Smartera.Web.Board;

// The session filter chips (Unity: SessionBadge): one per session, several can be on at once.
public class SessionChipsTests : ComponentTest
{
    private readonly HashSet<int> selected = new();
    private int changes;

    private IRenderedComponent<SessionChips> RenderChips(params int[] sessions) => Context.Render<SessionChips>(p => p
        .Add(c => c.Sessions, sessions)
        .Add(c => c.Selected, selected)
        .Add(c => c.OnChanged, () => changes++));

    private static string[] Pressed(IRenderedComponent<SessionChips> cut) =>
        cut.FindAll(".chip").Select(c => c.GetAttribute("aria-pressed")!).ToArray();

    [Test]
    public void OneChipPerSessionAllOff()
    {
        var cut = RenderChips(1, 2, 3);
        Assert.That(cut.FindAll(".chip").Select(c => c.TextContent.Trim()), Is.EqualTo(new[] { "Session 1", "Session 2", "Session 3" }));
        Assert.That(Pressed(cut), Is.All.EqualTo("false"));
    }

    [Test]
    public void ClickTurnsAChipOnAndOff()
    {
        var cut = RenderChips(1, 2);
        cut.FindAll(".chip")[1].Click();
        Assert.That((Pressed(cut), selected), Is.EqualTo((new[] { "false", "true" }, new HashSet<int> { 2 })));
        cut.FindAll(".chip")[1].Click();
        Assert.That((Pressed(cut), selected.Count, changes), Is.EqualTo((new[] { "false", "false" }, 0, 2)));
    }

    [Test]
    public void SeveralChipsCanBeOn()
    {
        var cut = RenderChips(1, 2, 3);
        cut.FindAll(".chip")[0].Click();
        cut.FindAll(".chip")[2].Click();
        Assert.That(Pressed(cut), Is.EqualTo(new[] { "true", "false", "true" }));
        Assert.That(selected, Is.EquivalentTo(new[] { 1, 3 }));
    }

    [Test]
    public void NoSessionsNoChips() => Assert.That(RenderChips().FindAll(".chip"), Is.Empty);
}
