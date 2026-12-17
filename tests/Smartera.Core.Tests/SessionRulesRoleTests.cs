// M3-2: who may add, switch and edit sessions (SessionRules), from Unity's Inspector values.
public class SessionRulesRoleTests
{
    private Save previousSession;

    [SetUp]
    public void SetUp()
    {
        previousSession = SaveManager.currentSession;
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "me";
    }

    [TearDown]
    public void TearDown() => SaveManager.currentSession = previousSession;

    private static SIP With(Role role) =>
        new SIP(new Account("owner")) { associatedUsers = new List<User> { new User("owner", Role.sipowner), new User("me", role) } };

    [TestCase(Role.admin, true, true, true)]
    [TestCase(Role.sipowner, true, true, true)]
    [TestCase(Role.leadcodesigner, true, true, false)]
    [TestCase(Role.codesigner, true, true, false)]
    [TestCase(Role.participant, false, false, false)]
    [TestCase(Role.guest, false, false, false)]
    [TestCase(Role.viewer, false, false, false)]
    public void RolesMatchUnity(Role role, bool create, bool toggle, bool details)
    {
        SIP sip = With(role);
        Assert.That(SessionRules.CanCreate(sip), Is.EqualTo(create), "create");
        Assert.That(SessionRules.CanToggle(sip), Is.EqualTo(toggle), "activate/deactivate");
        Assert.That(SessionRules.CanEditDetails(sip), Is.EqualTo(details), "details");
    }

    [Test]
    public void NonMembersCanDoNothing()
    {
        var sip = new SIP(new Account("owner"));
        Assert.That(SessionRules.CanCreate(sip) || SessionRules.CanToggle(sip) || SessionRules.CanEditDetails(sip), Is.False);
        Assert.That(SessionRules.CanCreate(null), Is.False);
    }
}
