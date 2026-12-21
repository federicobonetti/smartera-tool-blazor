using Smartera.Web.Board;

// The board's dashboard (Unity: SessionDashboardInfo, StakeholderDashboardInfo).
public class DashboardTests : ComponentTest
{
    private IRenderedComponent<Dashboard> RenderDashboard() => Context.Render<Dashboard>(p => p.Add(c => c.Sip, Sip));

    [Test]
    public void NewSipShowsZerosAndTheRedSessionsButton()
    {
        var cut = RenderDashboard();
        Assert.That(cut.Find("a.sessions").ClassList.Contains("none"), Is.True);
        Assert.That(cut.Find("a.sessions").TextContent.Trim(), Is.EqualTo("0 Sessions"));
        Assert.That(cut.Find("a.stakeholders").TextContent.Trim(), Is.EqualTo("0 Stakeholders"));
    }

    [Test]
    public void ActiveSessionTurnsTheButtonGreen()
    {
        Sip.AddSession(new Session { id = "s1", sessionNumber = 1 });
        Sip.AddSession(new Session { id = "s2", sessionNumber = 2, active = true });
        Sip.stakeholderTypes = new List<StakeholderType> { new StakeholderType() };
        var cut = RenderDashboard();
        Assert.That(cut.Find("a.sessions").ClassList.Contains("ready"), Is.True);
        Assert.That(cut.Find("a.sessions").TextContent.Trim(), Is.EqualTo("2 Sessions"));
        Assert.That(cut.Find("a.stakeholders").TextContent.Trim(), Is.EqualTo("1 Stakeholders"));
    }

    [Test]
    public void ASaveRefreshesTheSessionsButton()
    {
        var session = new Session { id = "s1", sessionNumber = 1 };
        Sip.AddSession(session);
        var cut = RenderDashboard();
        session.active = true;
        SaveManager.Save();
        cut.WaitForAssertion(() => Assert.That(cut.Find("a.sessions").ClassList.Contains("ready"), Is.True));
    }

    // FIX-35: Unity's guide beside the red button, only while no session is active.
    [Test]
    public void GuideShowsBesideTheRedButtonUntilASessionIsActive()
    {
        var cut = RenderDashboard();
        var guide = cut.Find("p.guide");
        Assert.That(guide.TextContent, Is.EqualTo(Localization.CapGet("g_create_new_session")));
        Assert.That(cut.Find("a.sessions").GetAttribute("aria-describedby"), Is.EqualTo(guide.Id));

        Sip.AddSession(new Session { id = "s1", sessionNumber = 1, active = true });
        SaveManager.Save();
        cut.WaitForAssertion(() => Assert.That(cut.FindAll("p.guide"), Is.Empty));
    }
}
