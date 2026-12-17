using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

// REPORT-1: HTML built for the SIP report (printed to PDF by the browser).
public class ReportHtmlTests
{
    private static int Count(string text, string pattern) => Regex.Matches(text, pattern).Count;

    [Test]
    public void Header_HasNoTrailingColon_AndEmptyHeaderIsSkipped()
    {
        var file = new HTMLFile();
        file.AddHeader("People", 3);
        file.AddHeader("", 3);
        file.AddHeader(null, 3);

        Assert.AreEqual("<h3><b>People</b></h3>", file.FileContent);
    }

    [Test]
    public void Paragraph_KeepsLineBreaks_AndStillEncodes()
    {
        var file = new HTMLFile();
        file.AddParagraph("Title", "line 1\nline 2\r\n<script>x</script>");

        StringAssert.Contains("line 1<br>line 2<br>&lt;script&gt;", file.FileContent);
        StringAssert.DoesNotContain("<script>", file.FileContent);
    }

    [Test]
    public void Paragraph_WithoutText_ShowsOnlyItsHeading()
    {
        var file = new HTMLFile();
        file.AddParagraph("Instance", "  ");

        StringAssert.Contains("<h3><b>Instance</b></h3>", file.FileContent);
        StringAssert.DoesNotContain("<p>", file.FileContent);
    }

    // REPORT-6: a checked dimension has only a name.
    [Test]
    public void Paragraph_WithNullText_ShowsOnlyItsHeading()
    {
        var file = new HTMLFile();
        file.AddParagraph("Services", null);

        Assert.AreEqual("<div class=\"info-box\"><h3><b>Services</b></h3></div>", file.FileContent);
    }

    [Test]
    public void Group_NestsItsParagraphs_AndClosesBalanced()
    {
        var file = new HTMLFile();
        file.OpenGroup("People", new Color32(0x2C, 0x50, 0x3F, 0xFF));
        file.AddParagraph("Instance A", "a");
        file.AddParagraph("Instance B", "b");
        file.CloseGroup();
        file.AddParagraph("Country", "Italy");

        string html = file.FileContent;
        StringAssert.StartsWith("<div class=\"info-box group\" style=\"border-left-color: #2C503F;\">", html);
        Assert.AreEqual(2, Count(html, "class=\"info-item\""), "instances inside the group");
        // REPORT-5: the ingredient is h3, its instances one level below.
        StringAssert.Contains("<h3><b>People</b></h3>", html);
        StringAssert.Contains("<div class=\"info-item\"><h4><b>Instance A</b></h4>", html);
        Assert.Less(html.IndexOf("Instance B"), html.IndexOf("</div></div>"), "group closes after its instances");
        Assert.AreEqual(Count(html, "<div"), Count(html, "</div>"), "balanced divs");
        Assert.IsFalse(file.groupOpen);
        Assert.IsFalse(file.boxOpen);
    }

    [Test]
    public void SessionBox_HoldsItsStakeholderChips()
    {
        // REPORT-3
        var file = new HTMLFile();
        file.OpenParagraphBox("Session 1", "kick-off");
        file.AddChip("Citizens");
        file.AddChip("Municipality");
        file.CloseBox();
        file.AddChip("Outside");

        string html = file.FileContent;
        // The box closes right after the session's last chip; later chips are outside it.
        StringAssert.Contains("Municipality</div></div><div class=\"chip\">Outside</div>", html);
        StringAssert.StartsWith("<div class=\"info-box\"><h3><b>Session 1</b></h3><p>kick-off</p><div class=\"chip\">Citizens</div>", html);
        Assert.AreEqual(Count(html, "<div"), Count(html, "</div>"), "balanced divs");
        Assert.IsFalse(file.boxOpen);
    }

    [Test]
    public void Image_IsCentredAndNotFullWidth()
    {
        var file = new HTMLFile();
        file.AddImage("HIVE_IMAGE_URL");

        StringAssert.Contains("max-width:40%", file.FileContent);
        StringAssert.DoesNotContain("width:100%", file.FileContent);
    }

    [Test]
    public void CloseBox_AlsoClosesAnOpenGroup()
    {
        var file = new HTMLFile();
        file.OpenGroup("People", null);
        file.CloseBox();

        Assert.IsFalse(file.groupOpen);
        Assert.AreEqual(Count(file.FileContent, "<div"), Count(file.FileContent, "</div>"));
        StringAssert.DoesNotContain("style=", file.FileContent);
    }
}
