using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Base.Addml;
using Arkivverket.Arkade.Core.Base.Addml.Definitions;
using Arkivverket.Arkade.Core.Base.Addml.Processes;
using Arkivverket.Arkade.Core.Tests.Base.Addml.Builders;
using AwesomeAssertions;
using Xunit;

namespace Arkivverket.Arkade.Core.Tests.Base.Addml.Processes
{
    public class A_33_ControlOrganizationNumberTest : LanguageDependentTest
    {
        [Fact]
        public void ShouldReportErrorWhenInvalidOrganizationNumbersAreFound()
        {
            AddmlFieldDefinition fieldDefinition = new AddmlFieldDefinitionBuilder()
                .Build();
            FlatFile flatFile = new FlatFile(fieldDefinition.GetAddmlFlatFileDefinition());

            A_33_ControlOrganizationNumber test = new A_33_ControlOrganizationNumber();
            test.Run(flatFile);
            test.Run(new Field(fieldDefinition, "914994780"), 1); // ok
            test.Run(new Field(fieldDefinition, "914994781"), 1); // invalid checksum
            test.Run(new Field(fieldDefinition, "91499478"), 1); // invalid length
            test.Run(new Field(fieldDefinition, "91499478A"), 1); // invalid characters
            test.EndOfFile();

            TestRun testRun = test.GetTestRun();
            testRun.IsSuccess().Should().BeFalse();
            testRun.TestResults.GetNumberOfResults().Should().Be(3);
            testRun.TestResults.TestsResults[0].Location.ToString().Should().Be($"{fieldDefinition.GetIndex()} - linje(r): 1");
            testRun.TestResults.TestsResults[0].Message.Should().Be("Ugyldig organisasjonsnummer: 914994781");
            testRun.TestResults.TestsResults[1].Location.ToString().Should().Be($"{fieldDefinition.GetIndex()} - linje(r): 1");
            testRun.TestResults.TestsResults[1].Message.Should().Be("Ugyldig organisasjonsnummer: 91499478");
            testRun.TestResults.TestsResults[2].Location.ToString().Should().Be($"{fieldDefinition.GetIndex()} - linje(r): 1");
            testRun.TestResults.TestsResults[2].Message.Should().Be("Ugyldig organisasjonsnummer: 91499478A");
        }
    }
}