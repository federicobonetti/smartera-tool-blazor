using System.Runtime.CompilerServices;

// Shared set-up for the component tests: a bUnit context, the English texts the app loads (Unity's, then the web's),
// and a signed-in owner with an empty SIP. SaveManager is static, so its state is put back after each test.
public abstract class ComponentTest
{
    protected BunitContext Context = default!;
    protected SIP Sip = default!;
    private Save? previousSession;
    private SIP? previousSip;

    private static string Repo([CallerFilePath] string file = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../.."));

    [SetUp]
    public void SetUpComponentTest()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        Localization.SetLocalizedStrings(Localization.LoadLocalizationData(
            File.ReadAllText(Path.Combine(Repo(), "unity-assets/StreamingAssets/Translations/en_ui.tsv"))));
        Localization.AddLocalizedStrings(Localization.LoadLocalizationData(
            File.ReadAllText(Path.Combine(Repo(), "src/Smartera.Web/wwwroot/translations/en_web.tsv"))));
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner";
        Sip = new SIP(new Account("owner")) { id = "a" };
        Context = new BunitContext();
    }

    [TearDown]
    public void TearDownComponentTest()
    {
        Context.Dispose();
        (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);
    }

    protected Ingredient IngredientOf(string code) => BoardLayout.FindIngredient(Sip, BoardLayout.Tiles.First(t => t.Code == code));

    protected Instance AddInstance(string code, int session)
    {
        var instance = new Instance { name = $"{code} {session}", sessionNumber = session, ingredientCategory = IngredientOf(code).name };
        IngredientOf(code).AddInstance(instance);
        return instance;
    }
}
