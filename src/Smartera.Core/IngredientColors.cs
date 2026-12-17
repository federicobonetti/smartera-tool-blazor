using System.Collections.Generic;

// Ingredient colours of Unity's UIManager.ingredientInfo (SampleScene). The board tiles have their own, see BoardLayout.
public static class IngredientColors
{
    private const string Unknown = "757575"; // white text needs a dark fill (SESAMView.GetSuggestedPillColor)

    private static readonly Dictionary<string, string> HexByCode = new Dictionary<string, string>
    {
        { "people", "49875C" },
        { "incentives", "6289CF" },
        { "equipment", "DC9621" },
        { "economic", "9DC384" },
        { "data", "C8DA95" },
        { "communication", "7EB5AF" },
        { "digital", "D16D6A" },
        { "hardware", "D179A0" },
        { "legal", "AA82D4" },
        { "knowledge", "DDBB20" },
        { "political", "EC7D5B" },
        { "further", "70C6CA" },
        { "sustainability", "A3B18A" },
    };

    // "RRGGBB", as SesamReportIngredient.colorHex expects.
    public static string HexOf(string ingredient, string unknown = Unknown) =>
        HexByCode.TryGetValue(Ingredient.GetCode(ingredient ?? ""), out string hex) ? hex : unknown;
}
