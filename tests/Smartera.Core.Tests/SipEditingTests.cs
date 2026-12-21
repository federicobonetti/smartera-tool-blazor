// M3-2: creating, editing and deleting SIPs (SipEditing), as Unity's InputSIPBehaviour and EditSIP do it.
public class SipEditingTests
{
    private Save previousSession;
    private SIP previousSip;
    private Save save;
    private int saves;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        SaveManager.currentSession = save = new Save();
        save.currentAccount.username = "me";
        save.SIPs = new List<SIP>();
        saves = 0;
        SaveManager.SaveRequested += CountSave;
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.SaveRequested -= CountSave;
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
    }

    private void CountSave() => saves++;

    // M5: Unity's LoadingManager.LoadIngredients adds "sustainability" to SIPs saved before it existed.
    [Test]
    public void OldSipsGetSustainabilityOnce()
    {
        var old = new SIP(save.currentAccount) { ingredients = new List<Ingredient> { new Ingredient("people") } };
        Assert.That(LoadingManager.AddMissingSustainability(old), Is.True);
        Ingredient added = old.ingredients.Find(i => i.name == "sustainability");
        Assert.That(added, Is.Not.Null);
        Assert.That(added.active, Is.True);
        Assert.That(LoadingManager.AddMissingSustainability(old), Is.False);
        Assert.That(old.ingredients.Count(i => i.name.Contains("sustainability")), Is.EqualTo(1));

        var named = new SIP(save.currentAccount) { ingredients = new List<Ingredient> { new Ingredient("environmental sustainability") } };
        Assert.That(LoadingManager.AddMissingSustainability(named), Is.False, "the old name counts");
        Assert.That(LoadingManager.AddMissingSustainability(new SIP(save.currentAccount) { ingredients = null }), Is.True);
        Assert.That(LoadingManager.AddMissingSustainability(null), Is.False);
        Assert.That(saves, Is.EqualTo(0), "nothing is saved");
    }

    [Test]
    public void CreateMakesAnOwnedSipWithTheDefaults()
    {
        SIP sip = SipEditing.Create(save, "Forest plan", "Valley", "forest_1");

        Assert.That(save.SIPs, Is.EqualTo(new[] { sip }));
        Assert.That((sip.title, sip.description, sip.picturePath), Is.EqualTo(("Forest plan", "Valley", "forest_1")));
        Assert.That(sip.GetCurrentAccountInSIP().role, Is.EqualTo(Role.sipowner));
        Assert.That(sip.GetIngredients().Count, Is.EqualTo(13));
        Assert.That(sip.phases.Count, Is.EqualTo(3));
        Assert.That(sip.id, Is.Not.Empty);
        Assert.That(sip.GetInviteCode(), Is.Not.Empty);
        Assert.That(SaveManager.TryParseDate(sip.creationDate, out _), Is.True);
        Assert.That(saves, Is.Zero, "the page saves after making it the current SIP, as Unity");
    }

    [Test]
    public void CreateWithoutPictureLeavesNone()
    {
        Assert.That(SipEditing.Create(save, "A", "", null).picturePath, Is.Null.Or.Empty);
    }

    [Test]
    public void EditChangesTextsAndKeepsThePictureWhenNoneIsChosen()
    {
        SIP sip = SipEditing.Create(save, "A", "a", "p1");
        SipEditing.Edit(sip, "B", "b", null);
        Assert.That((sip.title, sip.description, sip.picturePath), Is.EqualTo(("B", "b", "p1")));
        SipEditing.Edit(sip, "B", "b", "p2");
        Assert.That(sip.picturePath, Is.EqualTo("p2"));
    }

    [Test]
    public void DeleteRemovesTheSipAndClearsItIfCurrent()
    {
        SIP a = SipEditing.Create(save, "A", "", null);
        SIP b = SipEditing.Create(save, "B", "", null);
        SaveManager.currentSIP = a;

        SipEditing.Delete(save, b);
        Assert.That(save.SIPs, Is.EqualTo(new[] { a }));
        Assert.That(SaveManager.currentSIP, Is.SameAs(a));

        SipEditing.Delete(save, a);
        Assert.That(save.SIPs, Is.Empty);
        Assert.That(SaveManager.currentSIP, Is.Null);
    }

    [TestCase(Role.admin, true)]
    [TestCase(Role.sipowner, true)]
    [TestCase(Role.leadcodesigner, false)]
    [TestCase(Role.codesigner, false)]
    [TestCase(Role.viewer, false)]
    public void OnlyOwnersAndAboveEditOrDelete(Role role, bool allowed)
    {
        var sip = new SIP(new Account("someone")) { associatedUsers = new List<User> { new User("me", role) } };
        Assert.That(SipEditing.CanEditOrDelete(sip), Is.EqualTo(allowed));
        Assert.That(SipEditing.CanEditOrDelete(new SIP(new Account("someone"))), Is.False, "not a member");
    }

    [Test]
    public void PictureListMatchesUnitysFolder()
    {
        string folder = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../unity-assets/Resources/Pictures"));
        string[] onDisk = Directory.GetFiles(folder, "*.jpg").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n, StringComparer.Ordinal).ToArray()!;
        Assert.That(onDisk, Is.Not.Empty, folder);
        Assert.That(SipEditing.Pictures, Is.EqualTo(onDisk));
    }

    [TestCase("[]", 0)]
    [TestCase("[{\"id\":1},{\"id\":2},{\"id\":3}]", 3)]
    [TestCase("", null)]
    [TestCase("{\"likes\":2}", null)]
    [TestCase("not json", null)]
    public void LikeCountIsTheLengthOfTheList(string response, int? expected) =>
        Assert.That(SipEditing.LikeCount(response), Is.EqualTo(expected));
}
