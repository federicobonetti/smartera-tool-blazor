using NUnit.Framework;

// REPORT-2: the HTML report saved outside WebGL is self-contained and gets a safe file name.
public class ReportHtmlFileTests
{
    [Test]
    public void EmbedImage_ReplacesPlaceholderWithDataUri()
    {
        string html = "<img src=\"HIVE_IMAGE_URL\" />";
        string result = HTMLFile.EmbedImage(html, "HIVE_IMAGE_URL", new byte[] { 1, 2, 3 });

        Assert.AreEqual("<img src=\"data:image/jpeg;base64,AQID\" />", result);
    }

    [Test]
    public void EmbedImage_WithoutImage_LeavesHtmlUnchanged()
    {
        string html = "<p>no image</p>";
        Assert.AreEqual(html, HTMLFile.EmbedImage(html, null, null));
        Assert.AreEqual(html, HTMLFile.EmbedImage(html, "HIVE_IMAGE_URL", new byte[0]));
    }

    [TestCase("My SIP", ExpectedResult = "My SIP_report.html")]
    [TestCase("a/b", ExpectedResult = "a_b_report.html")]
    [TestCase("  ", ExpectedResult = "report.html")]
    [TestCase(null, ExpectedResult = "report.html")]
    public string ReportFileName_IsSafe(string title)
    {
        return HTMLFile.GetReportFileName(title);
    }
}
