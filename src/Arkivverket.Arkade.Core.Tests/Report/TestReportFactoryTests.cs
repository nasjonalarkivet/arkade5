using System;
using System.Collections.Generic;
using System.IO;
using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Report;
using Arkivverket.Arkade.Core.Testing;
using Arkivverket.Arkade.Core.Tests.Base;
using Arkivverket.Arkade.Core.Util;
using AwesomeAssertions;
using Xunit;
using Location = Arkivverket.Arkade.Core.Testing.Location;

namespace Arkivverket.Arkade.Core.Tests.Report
{
    public class TestReportFactoryTests
    {
        [Fact]
        public void NumberOfErrorsForATestShouldIncludeErrorsCountedByAnErrorGroup()
        {
            TestRun testRun = new TestRunBuilder()
                .WithTestResult(new TestResult(ResultType.Error, new Location("location"), "error 1"))
                .WithTestResult(new TestResult(ResultType.Error, new Location("location"), "error 2"))
                .WithTestResult(new TestResult(ResultType.ErrorGroup, new Location("location"), "5 errors in total", 3))
                .Build();

            Archive archive = new ArchiveBuilder()
                .WithWorkingDirectoryRoot(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestData", "Report", "FilesToBeListed"))
                .WithArchiveType(ArchiveType.Noark5)
                .Build();

            new TestSessionBuilder()
                .WithArchive(archive)
                .WithTestRuns(new List<TestRun> { testRun })
                .WithTestSummary(new TestSummary(0, 0, 0, 0, 0))
                .Build();

            TestReport testReport = TestReportFactory.Create(archive, diasPackage: null);

            testReport.TestsResults[0].NumberOfErrors.Should().Be("5");
            testReport.Summary.NumberOfErrors.Should().Be("5");
        }
    }
}
