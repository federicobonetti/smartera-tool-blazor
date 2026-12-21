// FIX-21: a save names its SIP when it is asked for. The web app sends saves one after another, so reading
// SaveManager.currentSIP only when a save was sent could send another SIP than the one just changed.
public class SaveTargetTests
{
    private Save previousSession;
    private SIP previousSip;
    private List<SIP> named;
    private int saves;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        (named, saves) = (new List<SIP>(), 0);
        SaveManager.SipSaveRequested += Named;
        SaveManager.SaveRequested += CountSave;
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.SipSaveRequested -= Named;
        SaveManager.SaveRequested -= CountSave;
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
    }

    private void Named(SIP sip) => named.Add(sip);
    private void CountSave() => saves++;

    [Test]
    public void SaveNamesTheCurrentSipWhenAskedFor()
    {
        SIP a = new SIP(new Account("me")) { id = "a" }, b = new SIP(new Account("me")) { id = "b" };
        SaveManager.currentSIP = a;
        SaveManager.Save();
        SaveManager.currentSIP = b; // the user opens another SIP before the first save is sent
        Assert.That(named, Is.EqualTo(new[] { a }));
        Assert.That(saves, Is.EqualTo(1), "pages that refresh on a save still hear of it");
    }

    [Test]
    public void SaveSipNamesTheGivenSip()
    {
        SIP a = new SIP(new Account("me")) { id = "a" }, card = new SIP(new Account("me")) { id = "card" };
        SaveManager.currentSIP = a;
        SaveManager.SaveSIP(card);
        Assert.That(named, Is.EqualTo(new[] { card }));
        Assert.That(saves, Is.EqualTo(1));
    }

    [Test]
    public void SaveWithoutCurrentSipNamesNone()
    {
        SaveManager.currentSIP = null;
        SaveManager.Save();
        Assert.That(named, Is.EqualTo(new SIP[] { null }), "preferences only");
    }
}
