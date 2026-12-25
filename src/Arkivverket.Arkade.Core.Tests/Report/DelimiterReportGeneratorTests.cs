using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Report;
using Arkivverket.Arkade.Core.Testing;
using Arkivverket.Arkade.Core.Tests.Base;
using TestId = Arkivverket.Arkade.Core.Util.TestId;
using Xunit;
using Location = Arkivverket.Arkade.Core.Testing.Location;

namespace Arkivverket.Arkade.Core.Tests.Report;

public class DelimiterReportGeneratorTests
{
    private static Archive CreateArchive()
    {
        var archive = new ArchiveBuilder().WithArchiveType(ArchiveType.Noark3)
            .WithWorkingDirectoryExternalContent(Path.Combine("TestData", "noark3")).Build();
        var rows = new List<TestResult>();
        foreach (string file in new[] { "alpha", "beta" })
        {
            for (int n = 1; n <= 80; n++)
                rows.Add(new TestResult(ResultType.Error, new Location(file, n), $"[{file}/{n}]"));
            rows.Add(new TestResult(ResultType.ErrorGroup, new Location(file), $"subtotal/{file}/80"));
        }
        var run = new TestRunBuilder().WithTestId(new TestId(TestId.TestKind.AddmlHardcoded, 3))
            .WithTestResults(rows).Build();
        new TestSessionBuilder().WithArchive(archive).WithTestRun(run).Build();
        return archive;
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(7, 7)]
    [InlineData(80, 80)]
    [InlineData(100, 100)]
    [InlineData(162, 160)]
    [InlineData(-1, 160)]
    public void DisplayLimitCountsOnlyDetailsAcrossBothFiles(int limit, int expected)
    {
        var report = TestReportFactory.Create(CreateArchive(), null);
        var generator = new HtmlReportGenerator(limit);
        // A different dialog/export must not overwrite the first generator's limit.
        _ = new HtmlReportGenerator(1);
        using var ms = new MemoryStream();
        generator.Generate(report, ms);
        string html = Encoding.UTF8.GetString(ms.ToArray());
        Assert.Equal(expected, html.Split("[alpha/").Length + html.Split("[beta/").Length - 2);
        Assert.Contains("subtotal/alpha/80", html);
        Assert.Contains("subtotal/beta/80", html);
        Assert.Equal("160", report.Summary.NumberOfErrors);
        Assert.Equal("160", Assert.Single(report.TestsResults).NumberOfErrors);
    }

    [Fact]
    public void ReexportSmallerReportTruncatesExistingFiles()
    {
        var archive = CreateArchive();
        var output = Directory.CreateTempSubdirectory("arkade-report");
        try
        {
            TestReportGeneratorRunner.RunAllGenerators(archive, output, -1, null, out var first);
            var largest = first.GetFiles("*.html").Single();
            long size = largest.Length;
            TestReportGeneratorRunner.RunAllGenerators(archive, output, 3, null, out var second);
            Assert.Equal(first.FullName, second.FullName);
            var shortest = second.GetFiles("*.html").Single();
            Assert.True(shortest.Length < size);
            string html = File.ReadAllText(shortest.FullName);
            Assert.DoesNotContain("[alpha/4]", html);
            Assert.EndsWith("</html>", html.TrimEnd());
            Assert.Contains("[beta/80]", File.ReadAllText(second.GetFiles("*.json").Single().FullName));
            Assert.Contains("[beta/80]", File.ReadAllText(second.GetFiles("*.xml").Single().FullName));
        }
        finally { output.Delete(true); }
    }
}
