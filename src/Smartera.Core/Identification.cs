using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public class Identification
{
    static string[] adjectives = {
    "focused", "solid", "open", "precise", "calm", "bright", "direct", "steady", "sharp", "clean",
    "active", "brave", "clear", "confident", "efficient", "equal", "fair", "fast", "firm", "fresh",
    "global", "honest", "linear", "logical", "modest", "modern", "neutral", "quiet", "rapid", "safe",
    "secure", "simple", "smart", "stable", "strong", "swift", "thoughtful", "transparent", "trusted",
    "true", "unified", "valid", "vivid", "wise", "adaptive", "analytic", "balanced", "central",
    "composed", "consistent", "critical", "deep", "essential", "exact", "firm", "integral", "robust",
    "structural", "synthetic", "technical", "verifiable", "agile", "brisk", "careful", "clearcut",
    "coherent", "dependable", "diligent", "dynamic", "earnest", "effective", "elegant", "enduring",
    "intent", "keen", "methodical", "organized", "persistent", "practical", "precise", "proactive",
    "productive", "rational", "reliable", "resolute", "responsive", "sensible", "solid", "steady",
    "strategic", "structured", "systematic", "thoughtful", "transparent", "trustworthy", "vigilant",
    "vigorous", "well-founded", "wise", "zealous", "focused", "functional", "harmonious", "insightful"
};

    static string[] nouns = {
    "signal", "bridge", "system", "orbit", "vector", "matrix", "field", "node", "pillar", "channel",
    "path", "link", "route", "beam", "core", "grid", "curve", "stream", "phase", "point",
    "array", "network", "axis", "motion", "block", "stack", "scope", "domain", "index", "source",
    "origin", "flow", "context", "panel", "cloud", "graph", "unit", "data", "module", "surface",
    "hub", "cluster", "segment", "buffer", "trace", "track", "zone", "entry", "level", "frame",
    "pulse", "mirror", "anchor", "cycle", "state", "process", "metric", "input", "output", "layer",
    "group", "profile", "token", "schema", "logic", "storage", "switch", "protocol", "instance",
    "vector", "circuit", "domain", "platform", "network", "gateway", "channel", "interface",
    "pipeline", "repository", "archive", "node", "cluster", "database", "console", "kernel",
    "signal", "relay", "framework", "algorithm", "sensor", "module", "adapter", "cache",
    "controller", "node", "dashboard", "endpoint", "filter", "gateway", "layer", "listener",
    "logic", "port", "process", "queue", "resolver", "router", "server", "service", "socket",
    "stack", "stream", "subnet", "task", "thread", "token", "transaction", "trigger", "unit",
    "variable", "vector", "zone", "engine", "element", "channel", "system"
};

    static string[] colors = {
    "blue", "green", "gray", "silver", "amber", "gold", "black", "crimson", "white", "slate",
    "charcoal", "steel", "bronze", "navy", "ivory", "graphite", "fog", "storm", "dusk", "cloud",
    "ash", "pearl", "sand", "stone", "dust", "shadow", "echo", "frost", "ice", "smoke",
    "cobalt", "oxide", "titanium", "marble", "rust", "iron", "zinc", "glow", "glint",
    "mica", "linen", "clay", "chalk", "coal", "bark", "wool", "canvas", "pale",
    "plasma", "vapor", "haze", "dew", "drift", "mist", "velvet", "shade", "quartz",
    "sage", "copper", "flint", "mocha", "pewter", "sepia", "taupe", "umber", "vermillion",
    "cerulean", "fawn", "harbor", "jade", "kelp", "lilac", "moss", "ochre", "persimmon",
    "russet", "saffron", "tarnish", "topaz", "walnut", "wisteria", "zephyr", "apricot",
    "basil", "cinder", "ember", "fern", "ginger", "hickory", "iris", "jasper", "kumquat",
    "lichen", "mandarin", "nutmeg", "orchid", "plum", "quince", "rosewood", "sable", "tangelo"
};
    static string glyphs = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
    static string letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
    static string lettersLower = "abcdefghijklmnopqrstuvwxyz";
    public static string RandomIntelligible()
    {
        string adj = adjectives[UnityEngine.Random.Range(0, adjectives.Length)];
        string noun = nouns[UnityEngine.Random.Range(0, nouns.Length)];
        string color = colors[UnityEngine.Random.Range(0, colors.Length)];
        int number = UnityEngine.Random.Range(0, 1000);
        char letter = lettersLower[UnityEngine.Random.Range(0, lettersLower.Length)];

        return $"{color}-{adj}-{noun}-{number:D3}";
    }
    public static string RandomID(int length)
    {
        string id = "";
        for (int i = 0; i < length; i++)
        {
            id = id + glyphs[UnityEngine.Random.Range(0, glyphs.Length)];
        }
        return id;
    }

    public static string RandomIDRobust()
    {
        return System.Guid.NewGuid().ToString();
    }

    public static string Hash(string text)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(text));
            return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
        }
    }
}