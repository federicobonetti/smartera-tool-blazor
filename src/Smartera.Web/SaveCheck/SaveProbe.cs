using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Smartera.Web.SaveCheck;

// M1-2: loads a save the way the app does, migrates it and saves it again.
// Compiled into both the web app and the tests, so both runtimes run the same steps.
public static class SaveProbe
{
    public static string Run(string json, string missionsTsv, string badgesTsv)
    {
        SaveManager.currentSession = new Save();
        Save save = SaveManager.FromJson<Save>(json) ?? throw new InvalidOperationException("The save loaded as null.");
        SaveManager.currentSession = save;
        LoadingManager.missions = LoadingManager.ParseMissionsTSV(missionsTsv);
        LoadingManager.badges = LoadingManager.ParseBadgesTSV(badgesTsv);

        foreach (SIP sip in save.SIPs)
        {
            SaveManager.currentSIP = sip;
            SaveManager.UpdateSIPIngredientNamesWithCodes();
        }
        LoadingManager.CheckMissions();
        LoadingManager.CheckBadges();

        string saved = SaveManager.ToJson(save);
        if (SaveManager.ToJson(SaveManager.FromJson<Save>(saved)) != saved)
            throw new InvalidOperationException("The save changes when it is loaded and saved again.");
        return saved;
    }

    // Paths whose values differ between two runs: ids, codes and dates generated for fields the save lacks.
    public static List<string> GeneratedPaths(string first, string second)
    {
        var a = Leaves(first);
        var b = Leaves(second);
        if (a.Count != b.Count) throw new InvalidOperationException("Two runs gave different structures.");
        return a.Zip(b).Where(p => p.First.ToString(Formatting.None) != p.Second.ToString(Formatting.None))
            .Select(p => p.First.Path).ToList();
    }

    public static string Mask(string json, IEnumerable<string> paths)
    {
        JToken root = Parse(json);
        foreach (string path in paths)
            root.SelectToken(path, errorWhenNoMatch: true)!.Replace("(generated)");
        return root.ToString(Formatting.None);
    }

    private static List<JValue> Leaves(string json) => ((JContainer)Parse(json)).Descendants().OfType<JValue>().ToList();

    // Dates stay text, so the comparison sees exactly what was saved.
    private static JToken Parse(string json) =>
        JsonConvert.DeserializeObject<JToken>(json, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None })!;

    // The server path: SIPs arrive as a list and are read with the settings of LoadingManager.FromJsonTolerant.
    public static string RunServerList(string json)
    {
        SaveManager.currentSession = new Save();
        var settings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };
        List<SIP> sips = SaveManager.FromJson<Save>(json).SIPs;
        return SaveManager.ToJson(JsonConvert.DeserializeObject<List<SIP>>(SaveManager.ToJson(sips), settings));
    }
}
