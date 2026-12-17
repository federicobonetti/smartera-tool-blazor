using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

// M2-5: the web app's theme.css must hold exactly Unity's palette (ColorManagerScriptableObject.asset), and the
// web styles may only use variables that theme.css defines.
public class ThemeTests
{
    private static string Folder([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
    private static readonly string AssetPath = Path.GetFullPath(Path.Combine(Folder(), "../../../Hexagons/Assets/Plugins/ColorManagerScriptableObject.asset"));
    private static readonly string WebFolder = Path.GetFullPath(Path.Combine(Folder(), "../../src/Smartera.Web"));
    private static readonly string ThemePath = Path.Combine(WebFolder, "wwwroot/css/theme.css");

    // Unity's colours as CSS variable name -> #rrggbb or #rrggbbaa, named as theme.css names them.
    private static Dictionary<string, string> UnityColours()
    {
        var colours = new Dictionary<string, string>();
        string section = null, key = null;
        foreach (string line in File.ReadLines(AssetPath))
        {
            if (line.Contains("buttonColorPalette:")) { section = "button"; continue; }
            if (line.Contains("colorPalette:")) { section = "color"; continue; }
            Match k = Regex.Match(line, @"key: (\w+)");
            if (k.Success) { key = k.Groups[1].Value; continue; }
            Match c = Regex.Match(line, @"(?:m_(\w+)Color|color): \{r: ([\d.eE-]+), g: ([\d.eE-]+), b: ([\d.eE-]+), a: ([\d.eE-]+)\}");
            if (!c.Success || section == null) continue;
            string name = section == "color"
                ? $"--color-{Kebab(key)}"
                : $"--{Kebab(key)}-{c.Groups[1].Value.ToLowerInvariant()}";
            colours[name] = Hex(c.Groups[2].Value, c.Groups[3].Value, c.Groups[4].Value, c.Groups[5].Value);
        }
        return colours;
    }

    private static Dictionary<string, string> CssColours() =>
        Regex.Matches(File.ReadAllText(ThemePath), @"(--[\w-]+):\s*(#[0-9a-fA-F]{6,8});")
            .ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.ToLowerInvariant());

    private static string Kebab(string key) => Regex.Replace(key, "[A-Z]", m => "-" + m.Value.ToLowerInvariant());

    private static string Hex(params string[] rgba)
    {
        int[] v = rgba.Select(x => (int)Math.Round(double.Parse(x, CultureInfo.InvariantCulture) * 255, MidpointRounding.AwayFromZero)).ToArray();
        string hex = $"#{v[0]:x2}{v[1]:x2}{v[2]:x2}";
        return v[3] == 255 ? hex : hex + $"{v[3]:x2}";
    }

    [Test]
    public void AssetHasTheExpectedPalette()
    {
        var unity = UnityColours();
        Assert.That(unity.Keys.Count(k => k.StartsWith("--color-")), Is.EqualTo(13));
        Assert.That(unity.Count - 13, Is.EqualTo(11 * 5), "11 button styles with 5 states each");
        Assert.That(unity["--color-active"], Is.EqualTo("#165040"));
    }

    [Test]
    public void ThemeCssMatchesUnity()
    {
        var unity = UnityColours();
        var css = CssColours();
        foreach (var (name, value) in unity)
        {
            Assert.That(css.ContainsKey(name), $"{name} missing from theme.css");
            Assert.That(css[name], Is.EqualTo(value), name);
        }
        Assert.That(css.Keys.Except(unity.Keys), Is.Empty, "theme.css has colours that Unity does not");
    }

    [Test]
    public void WebStylesUseOnlyDefinedThemeVariables()
    {
        var defined = CssColours().Keys.ToHashSet();
        var files = Directory.EnumerateFiles(WebFolder, "*.css", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(WebFolder, "*.razor", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
        foreach (string file in files)
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"var\((--(?:color|button)[\w-]*?)(?:\)|,)"))
            {
                string name = m.Groups[1].Value;
                if (name.EndsWith('-')) continue; // built in a string, e.g. var(--color-@name) on /design
                Assert.That(defined, Does.Contain(name), $"{Path.GetFileName(file)} uses {name}");
            }
    }

    [Test]
    public void EveryButtonStyleHasItsVariables()
    {
        string css = File.ReadAllText(Path.Combine(WebFolder, "Shared/AppButton.razor.css"));
        var defined = CssColours().Keys.ToHashSet();
        foreach (string style in new[] { "button", "negative", "positive", "theme", "light", "theme-light", "theme-alt", "purple", "purple-light", "important", "dark" })
        {
            Assert.That(css, Does.Contain($".app-button.{style} {{"), style);
            string prefix = style == "button" ? "--button" : $"--button-{style}";
            foreach (string state in new[] { "normal", "highlighted", "pressed", "selected", "disabled" })
                Assert.That(defined, Does.Contain($"{prefix}-{state}"), $"{style} {state}");
        }
    }
}
