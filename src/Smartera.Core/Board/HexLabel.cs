using System.Collections.Generic;
using System.Linq;

// SVG text does not wrap: picks the largest font size at which the words fit the hexagon, and the lines.
public class HexLabel
{
    private const float LineHeight = 1.15f;
    private const float SizeStep = 0.005f;

    public float FontSize { get; private set; }
    public float LineSpacing => FontSize * LineHeight;
    public IReadOnlyList<string> Lines { get; private set; }
    public bool Fits { get; private set; }

    public static HexLabel Fit(string text, float width, float height, float maxSize = 0.125f, float minSize = 0.07f)
    {
        string[] words = (text ?? "").Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        HexLabel label = null;
        for (float size = maxSize; size >= minSize - SizeStep / 2f; size -= SizeStep)
        {
            label = Wrap(words, size, width, height);
            if (label.Fits) break;
        }
        return label;
    }

    public static float TextWidth(string text, float size) => text.Sum(CharacterWidth) * size;

    private static HexLabel Wrap(string[] words, float size, float width, float height)
    {
        var lines = new List<string>();
        foreach (string word in words)
        {
            string joined = lines.Count == 0 ? word : lines[lines.Count - 1] + " " + word;
            if (lines.Count > 0 && TextWidth(joined, size) <= width) lines[lines.Count - 1] = joined;
            else lines.Add(word);
        }
        bool fits = lines.Count * size * LineHeight <= height && lines.All(l => TextWidth(l, size) <= width);
        return new HexLabel { FontSize = size, Lines = lines, Fits = fits };
    }

    // Approximate Arial widths in em; good enough to wrap without asking the browser to measure.
    private static float CharacterWidth(char c)
    {
        if (" iljtfI.,;:'|!()-".IndexOf(c) >= 0) return 0.28f;
        if ("rJ".IndexOf(c) >= 0) return 0.35f;
        if ("mwMWшщжюмфШЩЖЮМФ".IndexOf(c) >= 0) return 0.84f;
        return char.IsUpper(c) ? 0.69f : 0.55f;
    }
}
