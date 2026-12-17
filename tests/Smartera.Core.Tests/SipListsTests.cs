// M1-5: which SIPs the two sections show, and publishing.
public class SipListsTests
{
    private Save previousSession;
    private Save save;
    private SIP sip;

    [SetUp]
    public void SetUp()
    {
        previousSession = SaveManager.currentSession;
        save = SaveManager.currentSession = new Save();
        save.currentAccount.username = "owner";
        sip = new SIP(new Account("owner")) { id = "a", title = "A" };
        save.SIPs = new List<SIP> { sip };
        save.publishedSIPs = null;
    }

    [TearDown]
    public void TearDown() => SaveManager.currentSession = previousSession;

    [Test]
    public void PublishAndRevoke_MoveTheSipBetweenSections()
    {
        Assert.That(SipLists.Current(save), Is.EqualTo(new[] { sip }));

        SipLists.Publish(save, sip);
        SipLists.Publish(save, sip); // twice does not list it twice
        Assert.That(SipLists.Current(save), Is.Empty);
        Assert.That(SipLists.Published(save), Is.EqualTo(new[] { sip }));
        Assert.That(SipLists.IsPublished(save, sip), Is.True);

        SipLists.Revoke(save, sip);
        Assert.That(SipLists.Current(save), Is.EqualTo(new[] { sip }));
        Assert.That(SipLists.Published(save), Is.Empty);
        Assert.That(SipLists.IsPublished(save, sip), Is.False);
    }

    [Test]
    public void Revoke_KeepsASipThatWasLoadedOnlyAsPublished()
    {
        save.SIPs.Clear();
        save.publishedSIPs = new List<SIP> { sip };
        SipLists.Revoke(save, sip);
        Assert.That(SipLists.Current(save), Is.EqualTo(new[] { sip }));
    }

    [Test]
    public void Sections_MatchById_NotByTitle()
    {
        var sameTitle = new SIP(new Account("owner")) { id = "b", title = "A" };
        save.publishedSIPs = new List<SIP> { sameTitle };
        Assert.That(SipLists.Current(save), Is.EqualTo(new[] { sip }));
        Assert.That(SipLists.Find(save, "b"), Is.SameAs(sameTitle));
    }

    [Test]
    public void OtherPeoplesSips_HaveNoCard()
    {
        save.SIPs.Add(new SIP(new Account("someone else")) { id = "c" });
        Assert.That(SipLists.Current(save), Is.EqualTo(new[] { sip }));
    }

    [TestCase(Role.sipowner, ExpectedResult = true)]
    [TestCase(Role.codesigner, ExpectedResult = false)]
    [TestCase(Role.viewer, ExpectedResult = false)]
    public bool OnlyOwnersCanPublish(Role role)
    {
        sip.associatedUsers = new List<User> { new User("owner", role) };
        return SipLists.CanPublish(sip);
    }
}
