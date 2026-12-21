using Smartera.Web.Sips;

// A SIP card (Unity: SIPCardLogic): counts, the activity dot on the SIP opened last, Edit/Delete for owners only.
public class SipCardTests : ComponentTest
{
    private IRenderedComponent<SipCard> RenderCard() => Context.Render<SipCard>(p => p.Add(c => c.Sip, Sip));

    // The "instances" text reads "ingredients" in the app, as in Unity.
    [Test]
    public void CountsInstancesAndSessions()
    {
        AddInstance("people", 1);
        AddInstance("legal", 1);
        Sip.AddSession(new Session { id = "s1", sessionNumber = 1 });
        var texts = RenderCard().FindAll(".counts li").Select(l => l.TextContent.Trim()).ToArray();
        Assert.That(texts, Is.EqualTo(new[] { "2 ingredients", "1 session" }));
    }

    [Test]
    public void ActivityDotOnlyOnTheSipOpenedLast()
    {
        var cut = RenderCard();
        Assert.That((cut.FindAll(".activity").Count, cut.Find("article").HasAttribute("aria-current")), Is.EqualTo((0, false)));
        SaveManager.currentSIP = Sip;
        cut.Render();
        Assert.That((cut.FindAll(".activity").Count, cut.Find("article").GetAttribute("aria-current")), Is.EqualTo((1, "true")));
    }

    [Test]
    public void OnlyTheOwnerGetsEditAndDelete()
    {
        Assert.That(RenderCard().FindAll(".more-toggle"), Has.Count.EqualTo(1));
        SaveManager.currentSession.currentAccount.username = "someone else";
        Assert.That(RenderCard().FindAll(".more-toggle"), Is.Empty);
    }
}
