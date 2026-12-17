using Newtonsoft.Json;
using Smartera.Web.SaveCheck;
using UnityEngine;

// M1-2: runs the browser save check under .NET; with SAVE_CHECK_OUT set it writes the expected results.
public class SaveProbeTests
{
    private Save previousSession;
    private SIP previousSIP;
    private List<Mission> previousMissions;
    private List<Badge> previousBadges;

    [SetUp]
    public void SetUp() => (previousSession, previousSIP, previousMissions, previousBadges) =
        (SaveManager.currentSession, SaveManager.currentSIP, LoadingManager.missions, LoadingManager.badges);

    [TearDown]
    public void TearDown() => (SaveManager.currentSession, SaveManager.currentSIP, LoadingManager.missions, LoadingManager.badges) =
        (previousSession, previousSIP, previousMissions, previousBadges);

    [Test]
    public void EverySave_LoadsMigratesAndSavesTheSameContent()
    {
        string folder = Application.streamingAssetsPath;
        string missions = File.ReadAllText(Path.Combine(folder, "Translations", "en_missions.tsv"));
        string badges = File.ReadAllText(Path.Combine(folder, "Translations", "en_badges.tsv"));
        var expected = new List<object>();

        foreach (string path in Directory.GetFiles(folder, "*save*.json").OrderBy(p => p))
        {
            string json = File.ReadAllText(path);
            string saved = SaveProbe.Run(json, missions, badges);
            string serverList = SaveProbe.RunServerList(json);
            Thread.Sleep(1100); // so that values made from the clock differ in the second run
            List<string> savedGenerated = SaveProbe.GeneratedPaths(saved, SaveProbe.Run(json, missions, badges));
            List<string> listGenerated = SaveProbe.GeneratedPaths(serverList, SaveProbe.RunServerList(json));
            TestContext.Progress.WriteLine($"{Path.GetFileName(path)}: generated {string.Join(", ", savedGenerated)}");
            expected.Add(new
            {
                File = Path.GetFileName(path),
                Saved = SaveProbe.Mask(saved, savedGenerated),
                SavedGenerated = savedGenerated,
                ServerList = SaveProbe.Mask(serverList, listGenerated),
                ServerListGenerated = listGenerated
            });
        }

        Assert.That(expected, Is.Not.Empty);
        string output = Environment.GetEnvironmentVariable("SAVE_CHECK_OUT");
        if (!string.IsNullOrEmpty(output))
            File.WriteAllText(output, JsonConvert.SerializeObject(expected));
    }
}
