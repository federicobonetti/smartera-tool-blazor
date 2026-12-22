using System.Runtime.CompilerServices;
using Smartera.Web.Sesam;

// FIX-44: each metric row is its name plus five radios in order (the grid is an inner row, so radio 1 sits under 1).
public class QualitativeStepTests : ComponentTest
{
    private static string Assets([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../unity-assets/StreamingAssets"));

    private static SesamContent Content() => SesamContent.Load(
        File.ReadAllText(Path.Combine(Assets(), "Translations/en_SESAMQualitative.json")),
        File.ReadAllText(Path.Combine(Assets(), "Translations/en_SESAMQuantitative.json")),
        File.ReadAllText(Path.Combine(Assets(), "SESAMPairwiseMap.json")),
        File.ReadAllText(Path.Combine(Assets(), "sesamScoring.json")),
        File.ReadAllText(Path.Combine(Assets(), "dimension-ingredient_mapping.json")));

    [Test]
    public void MetricRowsAreTheNameThenFiveRadiosInOrder()
    {
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        var assessment = new SesamAssessment(Sip, Content());
        Section section = assessment.CurrentSection;
        Assert.That(section.metrics_to_monitor, Is.Not.Empty);
        var cut = Context.Render<QualitativeStep>(p => p.Add(c => c.Assessment, assessment).Add(c => c.Section, section));

        var rows = cut.FindAll(".metric-row");
        Assert.That(rows, Has.Count.EqualTo(section.metrics_to_monitor.Count));
        var first = rows[0];
        Assert.That(first.Children[0].ClassList, Does.Contain("metric-name"));
        Assert.That(first.Children[0].TextContent, Is.EqualTo(section.metrics_to_monitor[0]));
        Assert.That(first.Children.Skip(1).Select(c => c.GetAttribute("aria-label")), Is.EqualTo(new[] { "1", "2", "3", "4", "5" }));
        Assert.That(cut.FindAll("fieldset.metric")[0].QuerySelector("legend")!.TextContent, Is.EqualTo(section.metrics_to_monitor[0]));

        first.Children[3].Change(true);
        Assert.That(assessment.RatingOf(section, 0), Is.EqualTo(3));
    }
}
