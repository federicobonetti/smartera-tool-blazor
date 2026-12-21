using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;
using NUnit.Framework;

// SESAM-D20: printable SESAM final report.
public class SesamReportHtmlTests
{
    private static SesamReportContent Sample(string notice = null)
    {
        return new SesamReportContent
        {
            pageTitle = "My SIP - Report",
            title = "Report",
            partialNotice = notice,
            qualitativeTitle = "Qualitative",
            questionsLabel = "Questions",
            metricsLabel = "Metrics",
            overallLabel = "Overall",
            scores = new List<SesamReportScoreRow>
            {
                new SesamReportScoreRow { dimension = "Economy <b>", questions = "2.50 / 5.0", metrics = "4.00 / 5.0", overall = "2.50 / 5.0", band = "medium" },
                new SesamReportScoreRow { dimension = "Mobility", questions = "Not answered", metrics = "Not answered", overall = "Not answered", band = "none" },
            },
            quantitativeTitle = "Quantitative",
            dimensions = new List<SesamReportDimension>
            {
                new SesamReportDimension
                {
                    name = "Economy",
                    indicators = new List<SesamReportIndicator> { new SesamReportIndicator { name = "Farming", percent = 42.26f, band = "high" } },
                },
            },
            suggestedTitle = "Suggested",
            ingredients = new List<SesamReportIngredient>
            {
                new SesamReportIngredient { name = "People", priority = 3, colorHex = "2C503F" },
                new SesamReportIngredient { name = "Data", priority = 0, colorHex = "not-a-colour\" onload=\"x" },
            },
        };
    }

    [TestCase(-1f, ExpectedResult = "none")]
    [TestCase(0f, ExpectedResult = "none")]
    [TestCase(1.9f, ExpectedResult = "low")]
    [TestCase(2.0f, ExpectedResult = "medium")]
    [TestCase(2.99f, ExpectedResult = "medium")]
    [TestCase(3.0f, ExpectedResult = "high")]
    public string ScoreBand_MatchesThresholds(float score)
    {
        return SESAMHelper.GetScoreBand(score);
    }

    [Test]
    public void Build_ContainsScoresBarsAndPills()
    {
        string html = SesamReportHtml.Build(Sample(), "it");

        StringAssert.StartsWith("<!DOCTYPE html>", html);
        StringAssert.Contains("<html lang=\"it\">", html);
        StringAssert.Contains("<title>My SIP - Report</title>", html);
        StringAssert.Contains("pill band-medium\">2.50 / 5.0", html);
        StringAssert.Contains("pill band-none\">Not answered", html);
        StringAssert.Contains("bar bar-high\" style=\"width:42.3%\"", html);
        StringAssert.Contains("42.3%</span>", html);
        StringAssert.Contains("background:#2C503F\">People", html);
        StringAssert.Contains("ing-pill strong", html);
        StringAssert.Contains("ing-pill faded", html);
    }

    [Test]
    public void Build_EncodesTextAndRejectsBadColours()
    {
        string html = SesamReportHtml.Build(Sample(), "en");

        StringAssert.Contains("Economy &lt;b&gt;", html);
        StringAssert.DoesNotContain("onload", html);
        StringAssert.Contains("background:#757575\">Data", html);
    }

    [Test]
    public void Build_ShowsNoticeOnlyWhenPartial()
    {
        StringAssert.DoesNotContain("class=\"notice\"", SesamReportHtml.Build(Sample(), "en"));
        StringAssert.Contains("<div class=\"notice\">Partial</div>", SesamReportHtml.Build(Sample("Partial"), "en"));
    }

    [Test]
    public void Build_ShowsDimensionNoticeOnlyWhenSet()
    {
        // SESAM-D26: comparisons that contradict each other.
        SesamReportContent content = Sample();
        content.dimensions[0].notice = "Careful <b>";
        StringAssert.Contains("<div class=\"notice\">Careful &lt;b&gt;</div>", SesamReportHtml.Build(content, "en"));
    }

    // FIX-37
    [Test]
    public void Build_SaysWhyWhenNothingIsSuggested()
    {
        StringAssert.DoesNotContain("none-suggested\">", SesamReportHtml.Build(Sample(), "en"));
        SesamReportContent content = Sample();
        content.noneSuggested = "None <b>";
        StringAssert.Contains("<p class=\"none-suggested\">None &lt;b&gt;</p>", SesamReportHtml.Build(content, "en"));
    }

    [Test]
    public void Build_HasBalancedElements()
    {
        string html = SesamReportHtml.Build(Sample("Partial"), "en");
        Assert.AreEqual(Regex.Matches(html, "<div").Count, Regex.Matches(html, "</div>").Count, "div");
        Assert.AreEqual(Regex.Matches(html, "<span").Count, Regex.Matches(html, "</span>").Count, "span");
    }

    [Test]
    public void AverageMarker_NoteAndLabel_AppearPerDimension()
    {
        // SESAM-D24: the dimension's average weight is a line on every bar, explained once and per dimension.
        SesamReportContent c = Sample();
        c.weightsNote = "Weights add up to 100% <per dimension>";
        c.dimensions[0].averagePercent = 100f / 11;
        c.dimensions[0].averageLabel = "11 indicators, average 9.1%";
        c.dimensions[0].indicators.Add(new SesamReportIndicator { name = "Tourism", percent = 5f, band = "low" });
        string html = SesamReportHtml.Build(c, "en");

        StringAssert.Contains("<p class=\"weights-note\">Weights add up to 100% &lt;per dimension&gt;</p>", html);
        StringAssert.Contains("<p class=\"dim-average\">11 indicators, average 9.1%</p>", html);
        Assert.AreEqual(2, Regex.Matches(html, "<span class=\"avg\" style=\"left:9.1%\"></span>").Count, "one marker per bar");
        Assert.AreEqual(Regex.Matches(html, "<span").Count, Regex.Matches(html, "</span>").Count, "span");
    }

    [Test]
    public void EmotionMap_IsRenderedAndEncoded()
    {
        SesamReportContent c = Sample();
        c.emotionTitle = "Emotion map";
        c.emotionDescription = "How participants feel";
        c.placeLabel = "Place";
        c.emotionLabel = "Emotion";
        c.noteLabel = "Note";
        c.emotionGroups.Add(new SesamReportEmotionGroup
        {
            dimension = "Environment",
            tally = "😢 1",
            rows = new List<SesamReportEmotionRow> { new SesamReportEmotionRow { place = "Spruce <stands>", emotion = "😢", note = "Bark beetle" } },
        });
        string html = SesamReportHtml.Build(c, "en");

        StringAssert.Contains("<div class=\"box emotions\"><h3>Emotion map</h3>", html);
        StringAssert.Contains("<td>Spruce &lt;stands&gt;</td><td class=\"emo\">", html);
        // HtmlEncode may write emoji as numeric entities (Unity's Mono does: &#128546;); browsers show both alike.
        string text = WebUtility.HtmlDecode(html);
        StringAssert.Contains("<p class=\"dim-average\">Environment: 😢 1</p>", text);
        StringAssert.Contains("<td class=\"emo\">😢</td><td>Bark beetle</td>", text);
        Assert.AreEqual(Regex.Matches(html, "<div").Count, Regex.Matches(html, "</div>").Count, "div");
        Assert.AreEqual(Regex.Matches(html, "<table").Count, Regex.Matches(html, "</table>").Count, "table");
    }

    [Test]
    public void EmotionMap_IsOmittedWithoutEntries()
    {
        StringAssert.DoesNotContain("class=\"box emotions\"", SesamReportHtml.Build(Sample(), "en"));
    }

    [Test]
    public void EmotionTally_CountsInOrderOfFirstAppearance()
    {
        Assert.AreEqual("😢 2 · 😍 1", SESAMHelper.BuildEmotionTally(new[] { "😢", "😍", null, "😢" }));
        Assert.AreEqual("", SESAMHelper.BuildEmotionTally(null));
    }

    [Test]
    public void AverageMarker_IsOmittedWithoutAverage()
    {
        string html = SesamReportHtml.Build(Sample(), "en");
        StringAssert.DoesNotContain("class=\"avg\"", html);
        // The stylesheet always defines these classes; only the elements must be missing.
        StringAssert.DoesNotContain("class=\"dim-average\"", html);
        StringAssert.DoesNotContain("class=\"weights-note\"", html);
    }
}
