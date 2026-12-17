using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Arkivverket.Arkade.Core.Tests.Testing.Noark5;
using Arkivverket.Arkade.Core.Util;
using Xunit;
using AwesomeAssertions;

namespace Arkivverket.Arkade.Core.Tests.Util
{
    public class XmlValidatorTest
    {

        private readonly string _addmlXsd = ResourceUtil.ReadResource(ArkadeConstants.Addml82XsdResource);
        private readonly string _addml = TestUtil.ReadFromFileInTestDataDir("noark3\\addml.xml");

        [Fact]
        public void ShouldNotCreateErrorsIfXmlDoesValidateAgainstSchema()
        {
            XmlValidationResult validationResult = new XmlValidator().Validate(_addml, _addmlXsd);

            validationResult.ErrorGroups.Should().BeEmpty();
        }

        [Fact]
        public void ShouldCreateErrorsIfXmlDoesNotValidateAgainstSchema()
        {
            var invalidAddml = _addml.Replace("dataset", "datasett");

            XmlValidationResult validationResult = new XmlValidator().Validate(invalidAddml, _addmlXsd);

            validationResult.ErrorGroups.First().MessageWithoutValue.Should().Contain("datasett");
        }

        [Fact]
        public void ErrorsShouldBeCorrectlyGrouped()
        {
            const string directory = "Noark5\\StructureValidation\\error";
            Stream arkivstrukturXmlWithErrors = TestUtil.ReadFileStreamFromTestDataDir(Path.Combine(directory, ArkadeConstants.ArkivstrukturXmlFileName));
            Stream arkivstrukturXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.ArkivstrukturXsdResource);
            Stream metadatakatalogXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.MetadatakatalogXsdResource);

            XmlValidationResult validationResult =
                new XmlValidator().Validate(arkivstrukturXmlWithErrors, new[] { arkivstrukturXsd, metadatakatalogXsd },
                    ArkadeConstants.ArkivstrukturXmlFileName);

            validationResult.ErrorGroups.Count.Should().Be(2);

            XmlValidationErrorGroup firstError = validationResult.ErrorGroups.First();
            bool firstErrorIsUnique = firstError.NumberOfErrors == 1;

            firstErrorIsUnique.Should().BeTrue();

            XmlValidationErrorGroup secondError = validationResult.ErrorGroups.Last();
            bool secondErrorIsNotUniqueAndShouldThereforeBeGrouped = secondError.NumberOfErrors > 1;

            secondErrorIsNotUniqueAndShouldThereforeBeGrouped.Should().BeTrue();
        }

        [Fact]
        public void ShouldReportErrorsBelowAnElementWithInvalidContent()
        {
            const string arkivstrukturXml =
                """
                <arkiv xmlns="http://www.arkivverket.no/standarder/noark5/arkivstruktur">
                  <systemID>00000000-0000-0000-0000-000000000001</systemID>
                  <tittel>Testarkiv</tittel>
                  <opprettetDato>2020-01-01T00:00:00</opprettetDato>
                  <opprettetAv>Testbruker</opprettetAv>
                  <avsluttetAv>Testbruker</avsluttetAv>
                  <arkivskaper>
                    <arkivskaperID>1</arkivskaperID>
                    <arkivskaperNavn>Testarkivskaper</arkivskaperNavn>
                  </arkivskaper>
                  <arkivdel>
                    <systemID>00000000-0000-0000-0000-000000000002</systemID>
                    <tittel>Testarkivdel</tittel>
                    <arkivdelstatus>Avsluttet periode</arkivdelstatus>
                    <opprettetDato>INVALID-DATE</opprettetDato>
                    <opprettetAv>Testbruker</opprettetAv>
                    <avsluttetDato>2020-01-01T00:00:00</avsluttetDato>
                    <avsluttetAv>Testbruker</avsluttetAv>
                  </arkivdel>
                </arkiv>
                """;
            Stream arkivstrukturXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.ArkivstrukturXsdResource);
            Stream metadatakatalogXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.MetadatakatalogXsdResource);

            XmlValidationResult validationResult =
                new XmlValidator().Validate(new MemoryStream(Encoding.UTF8.GetBytes(arkivstrukturXml)),
                    new[] { arkivstrukturXsd, metadatakatalogXsd }, ArkadeConstants.ArkivstrukturXmlFileName);

            validationResult.ErrorGroups.Should().HaveCount(2);
            validationResult.ErrorGroups.Should().ContainSingle(error => error.FirstMessage.Contains("'avsluttetAv'"))
                .Which.LineNumbers.Should().Equal(6);
            validationResult.ErrorGroups.Should().ContainSingle(error => error.FirstMessage.Contains("'INVALID-DATE'"))
                .Which.LineNumbers.Should().Equal(15);
        }

        [Fact]
        public void ShouldStopValidatingBelowTheMaximumDepthOfNestedInvalidContent()
        {
            const int folderDepth = 5000;
            const string dates = "<opprettetDato>2020-01-01T00:00:00</opprettetDato><opprettetAv>Testbruker</opprettetAv>" +
                                 "<avsluttetDato>2020-01-01T00:00:00</avsluttetDato><avsluttetAv>Testbruker</avsluttetAv>";

            var arkivstrukturXml = new StringBuilder(
                "<arkiv xmlns=\"http://www.arkivverket.no/standarder/noark5/arkivstruktur\">" +
                $"<systemID>00000000-0000-0000-0000-000000000001</systemID><tittel>Testarkiv</tittel>{dates}" +
                "<arkivskaper><arkivskaperID>1</arkivskaperID><arkivskaperNavn>Testarkivskaper</arkivskaperNavn></arkivskaper>" +
                "<arkivdel><systemID>00000000-0000-0000-0000-000000000002</systemID><tittel>Testarkivdel</tittel>" +
                $"<arkivdelstatus>Avsluttet periode</arkivdelstatus>{dates}");

            // Each folder lacks mappeID, nesting a content-model error at every level
            for (var i = 0; i < folderDepth; i++)
                arkivstrukturXml.Append("<mappe><systemID>00000000-0000-0000-0000-000000000003</systemID><tittel>Testmappe</tittel>");
            for (var i = 0; i < folderDepth; i++)
                arkivstrukturXml.Append("</mappe>");
            arkivstrukturXml.Append("</arkivdel></arkiv>");

            Stream arkivstrukturXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.ArkivstrukturXsdResource);
            Stream metadatakatalogXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.MetadatakatalogXsdResource);

            XmlValidationResult validationResult =
                new XmlValidator().Validate(new MemoryStream(Encoding.UTF8.GetBytes(arkivstrukturXml.ToString())),
                    new[] { arkivstrukturXsd, metadatakatalogXsd }, ArkadeConstants.ArkivstrukturXmlFileName);

            validationResult.ErrorGroups.Should().ContainSingle().Which.LineNumbers.Should().HaveCount(1001);
        }

        [Fact]
        public void ShouldGroupErrorsThatDifferOnlyInTheInvalidValue()
        {
            XmlValidationResult validationResult = ValidateArkivstrukturWithFolders(
                "INVALID-DATE-1", "INVALID-DATE-2", "INVALID-DATE-1", "INVALID-DATE-3", "INVALID-DATE-4");

            XmlValidationErrorGroup errorGroup = validationResult.ErrorGroups.Should().ContainSingle().Which;
            errorGroup.NumberOfErrors.Should().Be(5);
            errorGroup.MessageWithoutValue.Should().NotContain("INVALID-DATE");
            errorGroup.FirstMessage.Should().Contain("'INVALID-DATE-1'");
            errorGroup.ExampleValues.Should().Equal("INVALID-DATE-1", "INVALID-DATE-2", "INVALID-DATE-3");
        }

        [Fact]
        public void ShouldGroupErrorsWhoseInvalidValuesDifferOnlyInWhiteSpace()
        {
            XmlValidationResult validationResult = ValidateArkivstrukturWithFolders(
                "INVALID-DATE", "  INVALID-DATE  ", "INVALID-\n  DATE");

            XmlValidationErrorGroup errorGroup = validationResult.ErrorGroups.Should().ContainSingle().Which;
            errorGroup.NumberOfErrors.Should().Be(3);
            errorGroup.MessageWithoutValue.Should().NotContain("INVALID");
            errorGroup.ExampleValues.Should().Equal("INVALID-DATE", "INVALID- DATE");
        }

        [Fact]
        public void ShouldValidateTheWholeFileWhenTheLimitOfErrorGroupsIsReached()
        {
            const int folderCount = 150;

            // Each folder has an element of its own unknown name (a new kind of error every time) and an invalid date
            // (the same kind of error every time)
            XmlValidationResult validationResult = ValidateArkivstrukturWithFolders(Enumerable.Range(0, folderCount)
                .Select(i => $"INVALID-DATE-{i}").ToArray(), i => $"<ukjent{i}/>");

            validationResult.ErrorGroups.Should().HaveCount(100);
            validationResult.ErrorGroups.Should().ContainSingle(error => error.MessageWithoutValue.Contains("DateTime"))
                .Which.NumberOfErrors.Should().Be(folderCount);
            validationResult.NumberOfErrorsOfOtherKinds.Should().Be(folderCount - 99);
        }

        private static XmlValidationResult ValidateArkivstrukturWithFolders(string[] folderCreationDates,
            Func<int, string> extraFolderContent)
        {
            const string dates = "<opprettetDato>2020-01-01T00:00:00</opprettetDato><opprettetAv>Testbruker</opprettetAv>" +
                                 "<avsluttetDato>2020-01-01T00:00:00</avsluttetDato><avsluttetAv>Testbruker</avsluttetAv>";

            var arkivstrukturXml = new StringBuilder(
                "<arkiv xmlns=\"http://www.arkivverket.no/standarder/noark5/arkivstruktur\">" +
                $"<systemID>00000000-0000-0000-0000-000000000001</systemID><tittel>Testarkiv</tittel>{dates}" +
                "<arkivskaper><arkivskaperID>1</arkivskaperID><arkivskaperNavn>Testarkivskaper</arkivskaperNavn></arkivskaper>" +
                "<arkivdel><systemID>00000000-0000-0000-0000-000000000002</systemID><tittel>Testarkivdel</tittel>" +
                $"<arkivdelstatus>Avsluttet periode</arkivdelstatus>{dates}");

            for (var i = 0; i < folderCreationDates.Length; i++)
                arkivstrukturXml.Append("<mappe><systemID>00000000-0000-0000-0000-000000000003</systemID>" +
                                        $"<mappeID>{i}</mappeID>{extraFolderContent?.Invoke(i)}<tittel>Testmappe</tittel>" +
                                        $"<opprettetDato>{folderCreationDates[i]}</opprettetDato>" +
                                        "<opprettetAv>Testbruker</opprettetAv><avsluttetDato>2020-01-01T00:00:00</avsluttetDato>" +
                                        "<avsluttetAv>Testbruker</avsluttetAv></mappe>");
            arkivstrukturXml.Append("</arkivdel></arkiv>");

            Stream arkivstrukturXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.ArkivstrukturXsdResource);
            Stream metadatakatalogXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.MetadatakatalogXsdResource);

            return new XmlValidator().Validate(new MemoryStream(Encoding.UTF8.GetBytes(arkivstrukturXml.ToString())),
                new[] { arkivstrukturXsd, metadatakatalogXsd }, ArkadeConstants.ArkivstrukturXmlFileName);
        }

        private static XmlValidationResult ValidateArkivstrukturWithFolders(params string[] folderCreationDates)
        {
            return ValidateArkivstrukturWithFolders(folderCreationDates, null);
        }

    }
}
