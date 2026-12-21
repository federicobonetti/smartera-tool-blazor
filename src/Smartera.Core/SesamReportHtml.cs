using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

// SESAM-D20: data of the SESAM final report page, already translated, for printing.
public class SesamReportContent
{
    public string pageTitle;
    public string title;
    public string description;
    public string date;
    public string partialNotice; // null or empty when every question and metric was answered

    public string qualitativeTitle;
    public string questionsLabel;
    public string metricsLabel;
    public string overallLabel;
    public List<SesamReportScoreRow> scores = new();

    public string quantitativeTitle;
    public string weightsNote; // SESAM-D24
    public List<SesamReportDimension> dimensions = new();

    public string suggestedTitle;
    public string mustHaveLabel;
    public string niceToHaveLabel;
    public string ifNeededLabel;
    public string notSuggestedLabel;
    public List<SesamReportIngredient> ingredients = new();
    public string noneSuggested; // FIX-37: why no symbol is shown; null when something is suggested

    public string emotionTitle;
    public string emotionDescription;
    public string placeLabel;
    public string emotionLabel;
    public string noteLabel;
    public List<SesamReportEmotionGroup> emotionGroups = new(); // empty = no emotion map section
}

public class SesamReportEmotionGroup
{
    public string dimension;
    public string tally; // e.g. "😢 2 · 😍 1"
    public List<SesamReportEmotionRow> rows = new();
}

public class SesamReportEmotionRow
{
    public string place;
    public string emotion;
    public string note;
}

public class SesamReportScoreRow
{
    public string dimension;
    public string questions;
    public string metrics;
    public string overall;
    public string band; // none, low, medium, high (SESAMHelper.GetScoreBand)
}

public class SesamReportDimension
{
    public string name;
    public float averagePercent; // SESAM-D24: 100 / number of indicators; 0 = no marker
    public string averageLabel;  // SESAM-D24: e.g. "11 indicators, average 9.1%"
    public string notice;        // SESAM-D26: null or empty when the comparisons do not contradict each other
    public List<SesamReportIndicator> indicators = new();
}

public class SesamReportIndicator
{
    public string name;
    public float percent;
    public string band; // high, medium, low (SESAMHelper.GetDynamicWeightBarClass without prefix)
}

public class SesamReportIngredient
{
    public string name;
    public int priority; // 3 must have, 2 nice to have, 1 if needed, 0 not suggested
    public string colorHex; // "RRGGBB"
}

// SESAM-D20: standalone HTML of the SESAM final report, styled like the on-screen page.
// Printed by the browser (WebGL) or opened as a file (desktop) via HTMLFile.Output.
public static class SesamReportHtml
{
    const string Style =
        "* { -webkit-print-color-adjust: exact; print-color-adjust: exact; box-sizing: border-box; }" +
        "body { font-family: verdana, sans-serif; color: #111111; margin: 0; padding: 0 40px; }" +
        "h1 { font-size: 22px; margin: 24px 0 4px 0; }" +
        "h2 { font-size: 17px; margin: 22px 0 10px 0; break-after: avoid; page-break-after: avoid; }" +
        "h3 { font-size: 15px; margin: 0 0 8px 0; break-after: avoid; page-break-after: avoid; }" +
        ".description { font-size: 14px; opacity: 0.8; margin: 0 0 4px 0; }" +
        ".date { font-size: 12px; opacity: 0.6; margin: 0 0 16px 0; }" +
        ".notice { font-size: 14px; color: #8E1B1B; background: #FDECEA; border-left: 4px solid #C62828; padding: 8px 12px; margin: 0 0 16px 0; }" +
        ".box { border-radius: 8px; padding: 10px 15px; margin: 0 0 12px 0; break-inside: avoid; page-break-inside: avoid; }" +
        ".qual { background: #FFF1E0; }" +
        ".quant { background: #E6F0FA; }" +
        ".row { display: flex; align-items: center; justify-content: space-between; font-size: 13px; margin: 4px 0; }" +
        ".row .value { font-weight: bold; font-size: 14px; white-space: nowrap; margin-left: 12px; }" +
        ".pill { color: #FFFFFF; padding: 2px 10px; border-radius: 11px; }" +
        ".band-low { background: #C62828; } .band-medium { background: #B26A00; } .band-high { background: #2E7D32; } .band-none { background: #8A8A8A; }" +
        ".indicator { display: flex; align-items: center; font-size: 13px; margin: 4px 0; }" +
        ".indicator .name { width: 45%; padding-right: 10px; }" +
        ".indicator .track { display: block; position: relative; flex: 1; height: 14px; background: rgba(0,0,0,0.08); border-radius: 7px; overflow: hidden; }" +
        ".indicator .avg { position: absolute; top: 0; bottom: 0; width: 2px; margin-left: -1px; background: rgba(0,0,0,0.6); }" +
        ".weights-note { font-size: 13px; color: #333333; margin: 0 0 10px 0; }" +
        ".dim-average { font-size: 13px; font-weight: bold; color: #555555; margin: -4px 0 8px 0; }" +
        ".indicator .bar { display: block; height: 100%; border-radius: 7px; }" +
        ".bar-high { background: rgb(51,204,102); } .bar-medium { background: rgb(255,204,51); } .bar-low { background: rgb(204,51,51); }" +
        ".indicator .percent { width: 60px; text-align: right; font-weight: bold; }" +
        ".suggested { background: rgba(0,0,0,0.04); border: 1px solid rgba(0,0,0,0.12); }" +
        ".legend { display: flex; flex-wrap: wrap; font-size: 13px; color: #333333; margin: 0 0 10px 0; }" +
        ".legend span { margin-right: 18px; }" +
        ".none-suggested { margin: 0 0 10px 0; font-size: 13px; font-style: italic; color: #555555; }" +
        ".sample { display: inline-block; width: 26px; height: 12px; border-radius: 6px; background: rgba(117,117,117,0.55); vertical-align: middle; margin-right: 6px; }" +
        ".ingredient { display: flex; align-items: center; margin: 6px 0; }" +
        ".symbol { width: 30px; text-align: center; font-size: 18px; font-weight: bold; }" +
        ".prio-3 { color: #D4A017; } .prio-2 { color: #1E88E5; } .prio-1 { color: #757575; }" +
        ".symbol.prio-2, .symbol.prio-1 { font-size: 24px; } .legend .prio-2, .legend .prio-1 { font-size: 17px; }" +
        ".ing-pill { color: #FFFFFF; font-size: 15px; padding: 3px 12px; border-radius: 13px; }" +
        ".ing-pill.strong { font-weight: bold; } .ing-pill.faded { opacity: 0.55; }" +
        ".emotions { background: #F3EAF7; }" +
        ".emotions table { width: 100%; border-collapse: collapse; font-size: 13px; margin: 0 0 10px 0; }" +
        ".emotions th { text-align: left; font-weight: bold; border-bottom: 1px solid rgba(0,0,0,0.25); padding: 4px 6px; }" +
        ".emotions td { border-bottom: 1px solid rgba(0,0,0,0.1); padding: 4px 6px; vertical-align: top; }" +
        ".emotions td.emo { font-size: 18px; text-align: center; width: 60px; }" +
        ".emotions th.emo { text-align: center; width: 60px; }";

    public static string Build(SesamReportContent c, string languageCode)
    {
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html>\r\n<html lang=\"").Append(Enc(languageCode)).Append("\">\r\n<head>\r\n<meta charset=\"utf-8\">\r\n<title>")
          .Append(Enc(c.pageTitle)).Append("</title>\r\n<style>").Append(Style).Append("</style>\r\n</head>\r\n<body>\r\n");

        sb.Append("<h1>").Append(Enc(c.title)).Append("</h1>");
        AppendIf(sb, "<p class=\"description\">", c.description, "</p>");
        AppendIf(sb, "<p class=\"date\">", c.date, "</p>");
        AppendIf(sb, "<div class=\"notice\">", c.partialNotice, "</div>");

        sb.Append("<h2>").Append(Enc(c.qualitativeTitle)).Append("</h2>");
        foreach (SesamReportScoreRow row in c.scores)
        {
            sb.Append("<div class=\"box qual\"><h3>").Append(Enc(row.dimension)).Append("</h3>");
            AppendScore(sb, c.questionsLabel, row.questions, null);
            AppendScore(sb, c.metricsLabel, row.metrics, null);
            AppendScore(sb, c.overallLabel, row.overall, row.band ?? "none");
            sb.Append("</div>");
        }

        AppendEmotionMap(sb, c);

        sb.Append("<h2>").Append(Enc(c.quantitativeTitle)).Append("</h2>");
        AppendIf(sb, "<p class=\"weights-note\">", c.weightsNote, "</p>");
        foreach (SesamReportDimension dimension in c.dimensions)
        {
            sb.Append("<div class=\"box quant\"><h3>").Append(Enc(dimension.name)).Append("</h3>");
            AppendIf(sb, "<p class=\"dim-average\">", dimension.averageLabel, "</p>");
            AppendIf(sb, "<div class=\"notice\">", dimension.notice, "</div>");
            string marker = dimension.averagePercent > 0f
                ? "<span class=\"avg\" style=\"left:" + Clamp(dimension.averagePercent).ToString("0.#", CultureInfo.InvariantCulture) + "%\"></span>"
                : "";
            foreach (SesamReportIndicator indicator in dimension.indicators)
            {
                string width = Clamp(indicator.percent).ToString("0.#", CultureInfo.InvariantCulture);
                sb.Append("<div class=\"indicator\"><span class=\"name\">").Append(Enc(indicator.name)).Append("</span>")
                  .Append("<span class=\"track\"><span class=\"bar bar-").Append(Enc(indicator.band ?? "low")).Append("\" style=\"width:").Append(width).Append("%\"></span>").Append(marker).Append("</span>")
                  .Append("<span class=\"percent\">").Append(indicator.percent.ToString("0.0", CultureInfo.InvariantCulture)).Append("%</span></div>");
            }
            sb.Append("</div>");
        }

        sb.Append("<div class=\"box suggested\"><h3>").Append(Enc(c.suggestedTitle)).Append("</h3>");
        sb.Append("<div class=\"legend\">")
          .Append("<span><b class=\"prio-3\">&#9733;</b> ").Append(Enc(c.mustHaveLabel)).Append("</span>")
          .Append("<span><b class=\"prio-2\">&#9670;</b> ").Append(Enc(c.niceToHaveLabel)).Append("</span>")
          .Append("<span><b class=\"prio-1\">&#9675;</b> ").Append(Enc(c.ifNeededLabel)).Append("</span>")
          .Append("<span><i class=\"sample\"></i>").Append(Enc(c.notSuggestedLabel)).Append("</span>")
          .Append("</div>");
        if (!string.IsNullOrEmpty(c.noneSuggested))
            sb.Append("<p class=\"none-suggested\">").Append(Enc(c.noneSuggested)).Append("</p>");
        foreach (SesamReportIngredient ingredient in c.ingredients)
        {
            string modifier = ingredient.priority >= 2 ? " strong" : ingredient.priority == 0 ? " faded" : "";
            sb.Append("<div class=\"ingredient\"><span class=\"symbol prio-").Append(ingredient.priority).Append("\">").Append(Symbol(ingredient.priority)).Append("</span>")
              .Append("<span class=\"ing-pill").Append(modifier).Append("\" style=\"background:#").Append(SafeHex(ingredient.colorHex)).Append("\">")
              .Append(Enc(ingredient.name)).Append("</span></div>");
        }
        sb.Append("</div>");

        sb.Append("\r\n</body>\r\n</html>");
        return sb.ToString();
    }

    static void AppendEmotionMap(StringBuilder sb, SesamReportContent c)
    {
        if (c.emotionGroups == null || c.emotionGroups.Count == 0)
            return;

        sb.Append("<div class=\"box emotions\"><h3>").Append(Enc(c.emotionTitle)).Append("</h3>");
        AppendIf(sb, "<p class=\"weights-note\">", c.emotionDescription, "</p>");
        foreach (SesamReportEmotionGroup group in c.emotionGroups)
        {
            sb.Append("<p class=\"dim-average\">").Append(Enc(group.dimension));
            if (!string.IsNullOrWhiteSpace(group.tally))
                sb.Append(": ").Append(Enc(group.tally));
            sb.Append("</p>");
            sb.Append("<table><tr><th>").Append(Enc(c.placeLabel)).Append("</th><th class=\"emo\">").Append(Enc(c.emotionLabel))
              .Append("</th><th>").Append(Enc(c.noteLabel)).Append("</th></tr>");
            foreach (SesamReportEmotionRow row in group.rows ?? new List<SesamReportEmotionRow>())
            {
                sb.Append("<tr><td>").Append(Enc(row.place)).Append("</td><td class=\"emo\">").Append(Enc(row.emotion))
                  .Append("</td><td>").Append(Enc(row.note)).Append("</td></tr>");
            }
            sb.Append("</table>");
        }
        sb.Append("</div>");
    }

    static void AppendScore(StringBuilder sb, string label, string value, string band)
    {
        sb.Append("<div class=\"row\"><span>").Append(Enc(label)).Append("</span><span class=\"value");
        if (band != null)
            sb.Append(" pill band-").Append(Enc(band));
        sb.Append("\">").Append(Enc(value)).Append("</span></div>");
    }

    static void AppendIf(StringBuilder sb, string open, string text, string close)
    {
        if (!string.IsNullOrWhiteSpace(text))
            sb.Append(open).Append(Enc(text)).Append(close);
    }

    static string Symbol(int priority)
    {
        switch (priority)
        {
            case 3: return "&#9733;";
            case 2: return "&#9670;";
            case 1: return "&#9675;";
            default: return "";
        }
    }

    static float Clamp(float percent) => percent < 0 ? 0 : percent > 100 ? 100 : percent;

    // Only hex digits reach the style attribute; anything else falls back to grey.
    static string SafeHex(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length != 6)
            return "757575";
        foreach (char ch in hex)
        {
            if (!Uri.IsHexDigit(ch))
                return "757575";
        }
        return hex;
    }

    static string Enc(string text) => WebUtility.HtmlEncode(text ?? string.Empty);
}
