using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Testing;
using Arkivverket.Arkade.Core.Testing.Noark5;
using Arkivverket.Arkade.Core.Util;
using AwesomeAssertions;
using Xunit;

namespace Arkivverket.Arkade.Core.Tests.Testing.Noark5
{
    public class Noark5TestProviderTests
    {
        private static readonly List<TestId> AllTestIds = Noark5TestProvider.GetAllTestIds();

        private static readonly List<TestId> StructureTestIds = new List<TestId>
        {
            new TestId(TestId.TestKind.Noark5, 1),
            new TestId(TestId.TestKind.Noark5, 2),
            new TestId(TestId.TestKind.Noark5, 3),
            new TestId(TestId.TestKind.Noark5, 28)
        };

        private static readonly IEnumerable<TestId> ContentTestIds = AllTestIds.Except(StructureTestIds);

        private readonly Noark5TestProvider _noark5TestProvider = new Noark5TestProvider();

        private static Noark5Archive CreateArchiveWithTestsToRun(List<TestId> testsToRun)
        {
            Noark5Archive archive = TestUtil.CreateArchiveExtraction(Path.Combine("TestData", "Noark5", "Noark5Archive"));

            archive.TestSession = new TestSession(archive.ProcessingDirectory.CreateSubdirectory("tmp-testresults"))
            {
                TestsToRun = testsToRun
            };

            return archive;
        }


        [Fact]
        public void GetStructureTestsTest()
        {
            Noark5Archive archive = CreateArchiveWithTestsToRun(AllTestIds);

            List<IArkadeStructureTest> returnedTests = _noark5TestProvider.GetStructureTests(archive);

            IEnumerable<TestId> testIdsFromReturnedTests = returnedTests.Select(t => t.GetId());

            testIdsFromReturnedTests.Should().BeEquivalentTo(StructureTestIds);
        }

        [Fact]
        public void GetContentTestsTest()
        {
            Noark5Archive archive = CreateArchiveWithTestsToRun(AllTestIds);

            List<INoark5Test> returnedTests = _noark5TestProvider.GetContentTests(archive);

            IEnumerable<TestId> testIdsFromReturnedTests = returnedTests.Select(t => t.GetId());

            testIdsFromReturnedTests.Should().BeEquivalentTo(ContentTestIds);
        }

        [Fact]
        public void AllTestsAreReturned()
        {
            Noark5Archive archive = CreateArchiveWithTestsToRun(AllTestIds);

            List<IArkadeStructureTest> returnedStructureTests = _noark5TestProvider.GetStructureTests(archive);
            List<INoark5Test> returnedContentTests = _noark5TestProvider.GetContentTests(archive);

            List<TestId> testIdsFromReturnedTests = returnedStructureTests.Select(t => t.GetId()).ToList();
            testIdsFromReturnedTests.AddRange(returnedContentTests.Select(t => t.GetId()));

            testIdsFromReturnedTests.Should().BeEquivalentTo(AllTestIds);
        }

        [Fact]
        public void ExactlySelectedTestsAreReturned()
        {
            var selectedTestsIds = new List<TestId>
            {
                new TestId(TestId.TestKind.Noark5, 1), // Structure test
                new TestId(TestId.TestKind.Noark5, 2), // Structure test
                new TestId(TestId.TestKind.Noark5, 15), // Content test
                new TestId(TestId.TestKind.Noark5, 22) // Content test
            };

            Noark5Archive archive = CreateArchiveWithTestsToRun(selectedTestsIds);

            List<IArkadeStructureTest> returnedStructureTests = _noark5TestProvider.GetStructureTests(archive);
            List<INoark5Test> returnedContentTests = _noark5TestProvider.GetContentTests(archive);

            List<TestId> testIdsFromReturnedTests = returnedStructureTests.Select(t => t.GetId()).ToList();
            testIdsFromReturnedTests.AddRange(returnedContentTests.Select(t => t.GetId()));

            testIdsFromReturnedTests.Should().BeEquivalentTo(selectedTestsIds);
        }
    }
}
