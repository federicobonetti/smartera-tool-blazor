// M3: the Access page's rules (AccessRules), as Unity's AccessView, AccessToggle and FIX-8 have them.
public class AccessRulesTests
{
    private Save previousSession;
    private SIP previousSip;
    private SIP sip;
    private readonly List<(SIP sip, string user)> deleted = new();
    private readonly List<(SIP sip, string code)> codes = new();

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        deleted.Clear();
        codes.Clear();
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "me";
        SaveManager.currentSIP = sip = new SIP(new Account("owner")) { id = "s" };
        sip.AddUser(new User("ann", Role.codesigner));
        sip.AddUser(new User("bob", Role.codesigner));
        sip.AddUser(new User("viewer", Role.viewer));
        API.InvitedUserDeleted += OnDeleted;
        API.InviteCodeChanged += OnCode;
    }

    [TearDown]
    public void TearDown()
    {
        API.InvitedUserDeleted -= OnDeleted;
        API.InviteCodeChanged -= OnCode;
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
    }

    private void OnDeleted(SIP s, string user) => deleted.Add((s, user));
    private void OnCode(SIP s, string code) => codes.Add((s, code));

    private void Me(Role role) => sip.AddUser(new User("me", role));

    [TestCase(Role.admin, true)]
    [TestCase(Role.sipmanager, true)]
    [TestCase(Role.sipowner, true)]
    [TestCase(Role.leadcodesigner, false)]
    [TestCase(Role.codesigner, false)]
    [TestCase(Role.viewer, false)]
    public void OnlyOwnersAndAboveOpenAndBlock(Role role, bool allowed)
    {
        Me(role);
        Assert.That(AccessRules.CanOpen(sip), Is.EqualTo(allowed));
        Assert.That(AccessRules.CanBlock(sip), Is.EqualTo(allowed));
    }

    [Test]
    public void PeopleOutsideTheSipCannotOpen()
    {
        Assert.That(AccessRules.CanOpen(sip), Is.False);
        Assert.That(AccessRules.CanOpen(null), Is.False);
    }

    [Test]
    public void ListsCodesignersOnly()
    {
        Me(Role.sipowner);
        Assert.That(AccessRules.People(sip).Select(u => u.username), Is.EqualTo(new[] { "ann", "bob" }));
        Assert.That(AccessRules.People(new SIP(new Account("x")) { associatedUsers = null }), Is.Empty);
    }

    [Test]
    public void BlockingRemovesThePersonAndReplacesTheCode()
    {
        string before = sip.GetInviteCode();
        AccessRules.Block(sip, AccessRules.People(sip)[0]);

        Assert.That(AccessRules.People(sip).Select(u => u.username), Is.EqualTo(new[] { "bob" }));
        Assert.That(sip.GetInviteCode(), Is.Not.EqualTo(before));
        Assert.That(deleted, Is.EqualTo(new[] { (sip, "ann") }));
        Assert.That(codes, Is.EqualTo(new[] { (sip, sip.GetInviteCode()) }));
    }

    [Test]
    public void NewCodeIsKeptAndSent()
    {
        string before = sip.GetInviteCode();
        string code = AccessRules.NewInviteCode(sip);

        Assert.That(code, Is.Not.EqualTo(before));
        Assert.That(sip.GetInviteCode(), Is.EqualTo(code));
        Assert.That(codes, Is.EqualTo(new[] { (sip, code) }));
        Assert.That(code, Does.Match(@"^[a-z]+-[a-z]+-[a-z]+-\d{3}$"), "Unity's color-adjective-noun-NNN");
    }
}
