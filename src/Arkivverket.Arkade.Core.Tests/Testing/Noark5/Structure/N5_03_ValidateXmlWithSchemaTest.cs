using System;
using System.IO;
using System.Linq;
using System.Text;
using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Resources;
using Arkivverket.Arkade.Core.Testing;
using Arkivverket.Arkade.Core.Testing.Noark5.Structure;
using Arkivverket.Arkade.Core.Tests.Base;
using Arkivverket.Arkade.Core.Util;
using AwesomeAssertions;
using Xunit;

namespace Arkivverket.Arkade.Core.Tests.Testing.Noark5.Structure
{
    public class N5_03_ValidateXmlWithSchemaTest
    {
        [Fact]
        public void XmlFilesAreValidAccordingToSchema()
        {
            string workingDirectory =
                $"{AppDomain.CurrentDomain.BaseDirectory}\\TestData\\Noark5\\StructureValidation\\correct";

            TestRun testRun = CreateTestRun(workingDirectory);

            testRun.IsSuccess().Should().BeTrue();
        }

        [Fact]
        public void XmlFilesAreNotValidAccordingToSchema()
        {
            string workingDirectory =
                $"{AppDomain.CurrentDomain.BaseDirectory}\\TestData\\Noark5\\StructureValidation\\error";

            TestRun testRun = CreateTestRun(workingDirectory);

            testRun.TestResults.TestsResults.Should().Contain(r => r.IsError());
        }

        [Fact]
        public void XmlFilesAreValidAccordingToCustomSchema()
        {
            string workingDirectory =
                $"{AppDomain.CurrentDomain.BaseDirectory}\\TestData\\Noark5\\StructureValidation\\custom";

            TestRun testRun = CreateTestRun(workingDirectory);

            testRun.IsSuccess().Should().BeTrue();
        }

        [Fact]
        public void PresentButUndocumentedStandardSchemaFileIsDisregarded()
        {
            // The fixture contains loependeJournal.xsd but does not document it in arkivuttrekk.xml:
            // the built-in schema must be used, and its use must be visible in the test results.
            string workingDirectory =
                $"{AppDomain.CurrentDomain.BaseDirectory}\\TestData\\Noark5\\StructureValidation\\undocumented";

            TestRun testRun = CreateTestRun(workingDirectory);

            testRun.TestResults.TestsResults.Should().Contain(r => r.Message.Contains("loependeJournal.xsd"));
        }

        [Fact]
        public void XmlFilesAreNotValidAccordingToCustomSchema()
        {
            string workingDirectory =
                $"{AppDomain.CurrentDomain.BaseDirectory}\\TestData\\Noark5\\StructureValidation\\customError";

            TestRun testRun = CreateTestRun(workingDirectory);

            testRun.TestResults.TestsResults.Should().Contain(r => r.IsError());
        }

        [Fact]
        public void ErrorsOfOtherKindsThanTheGroupsShownAreReportedFirst()
        {
            string workingDirectory = Path.Combine(Path.GetTempPath(), "N5_03_" + Guid.NewGuid());
            string fixture = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestData", "Noark5",
                "StructureValidation", "correct");

            try
            {
                Directory.CreateDirectory(workingDirectory);
                foreach (string file in Directory.GetFiles(fixture))
                    File.Copy(file, Path.Combine(workingDirectory, Path.GetFileName(file)));

                // Each folder has an element of its own unknown name, a new kind of error every time
                File.WriteAllText(Path.Combine(workingDirectory, "arkivstruktur.xml"), ArkivstrukturWithUnknownElements(150));

                TestRun testRun = CreateTestRun(workingDirectory);

                TestResult firstResult = testRun.TestResults.TestsResults.First();
                firstResult.Message.Should().Be(string.Format(Noark5Messages.XmlValidationErrorsOfOtherKindsNotShown, 50));
                firstResult.Location.ToString().Should().Be("arkivstruktur.xml");
                testRun.TestResults.TestsResults.Should().HaveCount(101);
                testRun.FindNumberOfErrors().Should().Be(150);
            }
            finally
            {
                Directory.Delete(workingDirectory, true);
            }
        }

        [Fact]
        public void ASingleErrorIsDescribedByItsOwnMessage()
        {
            var errorGroup = new XmlValidationErrorGroup("The value is invalid.", "The value 'a' is invalid.");
            errorGroup.Add(1, "a");

            N5_03_ValidateXmlWithSchema.Describe(errorGroup).Should().Be("The value 'a' is invalid.");
        }

        [Theory]
        [InlineData(new string[0], 0)]
        [InlineData(new[] { "a", "a" }, 1)]
        [InlineData(new[] { "a", "b", "a" }, 2)]
        [InlineData(new[] { "a", "b", "c", "d" }, 3)]
        public void AGroupOfErrorsIsDescribedByItsNumberOfErrorsAndItsValues(string[] values, int numberOfDistinctValues)
        {
            var errorGroup = new XmlValidationErrorGroup("The value is invalid.", "The value 'a' is invalid.");
            foreach (string value in values)
                errorGroup.Add(1, value);
            if (values.Length == 0)
            {
                errorGroup.Add(1, null);
                errorGroup.Add(2, null);
            }

            int numberOfErrors = errorGroup.NumberOfErrors;
            string expectedSummary = numberOfDistinctValues switch
            {
                0 => string.Format(Noark5Messages.XmlValidationErrorGroupNoValues, numberOfErrors),
                1 => string.Format(Noark5Messages.XmlValidationErrorGroupOneValue, numberOfErrors, "'a'"),
                2 => string.Format(Noark5Messages.XmlValidationErrorGroupTwoValues, numberOfErrors, "'a'", "'b'"),
                _ => string.Format(Noark5Messages.XmlValidationErrorGroupExampleValues, numberOfErrors, "'a', 'b', 'c'"),
            };

            N5_03_ValidateXmlWithSchema.Describe(errorGroup).Should().Be($"The value is invalid. {expectedSummary}");
        }

        [Fact]
        public void GroupsOfErrorsOfTheSameKindAreOrderedNextToEachOther()
        {
            XmlValidationErrorGroup[] errorGroups =
            {
                new("The 'a' element is invalid - The value is not a valid date.", ""),
                new("The element 'b' has invalid child element 'c'.", ""),
                new("The 'd' element is invalid - The value is not a valid date.", ""),
                new("The element 'e' has invalid child element 'f'.", ""),
            };

            N5_03_ValidateXmlWithSchema.OrderByKindOfError(errorGroups).Should()
                .Equal(errorGroups[0], errorGroups[2], errorGroups[1], errorGroups[3]);
        }

        private static string ArkivstrukturWithUnknownElements(int folderCount)
        {
            const string dates = "<opprettetDato>2020-01-01T00:00:00</opprettetDato><opprettetAv>Testbruker</opprettetAv>" +
                                 "<avsluttetDato>2020-01-01T00:00:00</avsluttetDato><avsluttetAv>Testbruker</avsluttetAv>";

            var arkivstrukturXml = new StringBuilder(
                "<arkiv xmlns=\"http://www.arkivverket.no/standarder/noark5/arkivstruktur\">" +
                $"<systemID>00000000-0000-0000-0000-000000000001</systemID><tittel>Testarkiv</tittel>{dates}" +
                "<arkivskaper><arkivskaperID>1</arkivskaperID><arkivskaperNavn>Testarkivskaper</arkivskaperNavn></arkivskaper>" +
                "<arkivdel><systemID>00000000-0000-0000-0000-000000000002</systemID><tittel>Testarkivdel</tittel>" +
                $"<arkivdelstatus>Avsluttet periode</arkivdelstatus>{dates}");

            for (var i = 0; i < folderCount; i++)
                arkivstrukturXml.Append("<mappe><systemID>00000000-0000-0000-0000-000000000003</systemID>" +
                                        $"<mappeID>{i}</mappeID><ukjent{i}/><tittel>Testmappe</tittel>{dates}</mappe>");
            arkivstrukturXml.Append("</arkivdel></arkiv>");

            return arkivstrukturXml.ToString();
        }

        private static TestRun CreateTestRun(string workingDirectory)
        {
            Noark5Archive archive = new ArchiveBuilder()
                .WithArchiveType(ArchiveType.Noark5)
                .WithWorkingDirectoryRoot(workingDirectory)
                .WithWorkingDirectoryExternalContent(workingDirectory)
                .Build<Noark5Archive>();

            var validateXmlWithSchema = new N5_03_ValidateXmlWithSchema();

            validateXmlWithSchema.Test(archive);

            return validateXmlWithSchema.GetTestRun();
        }


    }
}