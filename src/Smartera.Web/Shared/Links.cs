using System.Globalization;

namespace Smartera.Web.Shared;

public static class Links
{
    public static string Board(SIP sip, BoardTile? tile = null) =>
        $"sip/{Uri.EscapeDataString(sip.id)}" + (tile == null ? "" : $"/{tile.Code}");

    public static string Access(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/access";

    public static string Sessions(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/sessions";

    public static string Stakeholders(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/stakeholders";

    public static string Missions(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/missions";

    public static string Timeline(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/timeline";

    public static string Sesam(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/sesam";

    public static string Report(SIP sip) => $"sip/{Uri.EscapeDataString(sip.id)}/report";

    public static string Label(BoardTile tile) =>
        tile.Code == BoardLayout.All ? Localization.CapGet("all_ingredients") : Ingredient.GetTranslationFromCode(tile.Code);

    // Dark or white text, whichever reads better on the colour (#RRGGBB).
    public static string TextOn(string color)
    {
        int Channel(int at) => int.Parse(color.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return 0.299 * Channel(1) + 0.587 * Channel(3) + 0.114 * Channel(5) > 140 ? "#222" : "#fff";
    }
}
