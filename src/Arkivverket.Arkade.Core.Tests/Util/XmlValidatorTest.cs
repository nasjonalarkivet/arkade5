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
            var validationErrorMessages = new XmlValidator().Validate(_addml, _addmlXsd);

            validationErrorMessages.Count.Should().Be(0);
        }

        [Fact]
        public void ShouldCreateErrorsIfXmlDoesNotValidateAgainstSchema()
        {
            var invalidAddml = _addml.Replace("dataset", "datasett");

            var validationErrorMessages = new XmlValidator().Validate(invalidAddml, _addmlXsd);

            validationErrorMessages.Keys.First().Should().Contain("datasett");
        }

        [Fact]
        public void ErrorsShouldBeCorrectlyGrouped()
        {
            const string directory = "Noark5\\StructureValidation\\error";
            Stream arkivstrukturXmlWithErrors = TestUtil.ReadFileStreamFromTestDataDir(Path.Combine(directory, ArkadeConstants.ArkivstrukturXmlFileName));
            Stream arkivstrukturXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.ArkivstrukturXsdResource);
            Stream metadatakatalogXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.MetadatakatalogXsdResource);

            Dictionary<string, List<long>> validationErrorMessages =
                new XmlValidator().Validate(arkivstrukturXmlWithErrors, new[] { arkivstrukturXsd, metadatakatalogXsd },
                    ArkadeConstants.ArkivstrukturXmlFileName);

            validationErrorMessages.Count.Should().Be(2);

            KeyValuePair<string, List<long>> firstError = validationErrorMessages.First();
            bool firstErrorIsUnique = firstError.Value.Count == 1;

            firstErrorIsUnique.Should().BeTrue();

            KeyValuePair<string, List<long>> secondError = validationErrorMessages.Last();
            bool secondErrorIsNotUniqueAndShouldThereforeBeGrouped = secondError.Value.Count > 1;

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

            Dictionary<string, List<long>> validationErrorMessages =
                new XmlValidator().Validate(new MemoryStream(Encoding.UTF8.GetBytes(arkivstrukturXml)),
                    new[] { arkivstrukturXsd, metadatakatalogXsd }, ArkadeConstants.ArkivstrukturXmlFileName);

            validationErrorMessages.Should().HaveCount(2);
            validationErrorMessages.Should().ContainSingle(error => error.Key.Contains("'avsluttetAv'"))
                .Which.Value.Should().Equal(6);
            validationErrorMessages.Should().ContainSingle(error => error.Key.Contains("'INVALID-DATE'"))
                .Which.Value.Should().Equal(15);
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

            Dictionary<string, List<long>> validationErrorMessages =
                new XmlValidator().Validate(new MemoryStream(Encoding.UTF8.GetBytes(arkivstrukturXml.ToString())),
                    new[] { arkivstrukturXsd, metadatakatalogXsd }, ArkadeConstants.ArkivstrukturXmlFileName);

            validationErrorMessages.Should().ContainSingle().Which.Value.Should().HaveCount(1001);
        }

        [Fact]
        public void ShouldValidateTheWholeFileWhenTheLimitOfDistinctErrorMessagesIsReached()
        {
            const int folderCount = 150;
            const string dates = "<opprettetDato>2020-01-01T00:00:00</opprettetDato><opprettetAv>Testbruker</opprettetAv>" +
                                 "<avsluttetDato>2020-01-01T00:00:00</avsluttetDato><avsluttetAv>Testbruker</avsluttetAv>";

            var arkivstrukturXml = new StringBuilder(
                "<arkiv xmlns=\"http://www.arkivverket.no/standarder/noark5/arkivstruktur\">" +
                $"<systemID>00000000-0000-0000-0000-000000000001</systemID><tittel>Testarkiv</tittel>{dates}" +
                "<arkivskaper><arkivskaperID>1</arkivskaperID><arkivskaperNavn>Testarkivskaper</arkivskaperNavn></arkivskaper>" +
                "<arkivdel><systemID>00000000-0000-0000-0000-000000000002</systemID><tittel>Testarkivdel</tittel>" +
                $"<arkivdelstatus>Avsluttet periode</arkivdelstatus>{dates}");

            // Each folder lacks mappeID (the same error message every time) and has an invalid date (a different
            // error message every time)
            for (var i = 0; i < folderCount; i++)
                arkivstrukturXml.Append("<mappe><systemID>00000000-0000-0000-0000-000000000003</systemID>" +
                                        $"<tittel>Testmappe</tittel><opprettetDato>INVALID-DATE-{i}</opprettetDato>" +
                                        "<opprettetAv>Testbruker</opprettetAv></mappe>");
            arkivstrukturXml.Append("</arkivdel></arkiv>");

            Stream arkivstrukturXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.ArkivstrukturXsdResource);
            Stream metadatakatalogXsd = ResourceUtil.GetResourceAsStream(ArkadeConstants.MetadatakatalogXsdResource);

            Dictionary<string, List<long>> validationErrorMessages =
                new XmlValidator().Validate(new MemoryStream(Encoding.UTF8.GetBytes(arkivstrukturXml.ToString())),
                    new[] { arkivstrukturXsd, metadatakatalogXsd }, ArkadeConstants.ArkivstrukturXmlFileName);

            validationErrorMessages.Should().HaveCount(100);
            validationErrorMessages.Should().ContainSingle(error => error.Key.Contains("'mappeID'"))
                .Which.Value.Should().HaveCount(folderCount);
        }

    }
}
