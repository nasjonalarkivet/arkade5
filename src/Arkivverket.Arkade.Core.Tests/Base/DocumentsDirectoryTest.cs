using System.IO;
using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Tests.UnitTestUtilities;
using AwesomeAssertions;
using Xunit;

namespace Arkivverket.Arkade.Core.Tests.Base
{
    public class DocumentsDirectoryTest
    {
        private static DirectoryInfo _workingDirectory;
        private readonly TestSessionLifeTimeFilesFixture _testSessionLifeTimeFilesFixture;

        public DocumentsDirectoryTest(TestSessionLifeTimeFilesFixture testSessionLifeTimeFilesFixture)
        {
            _testSessionLifeTimeFilesFixture = testSessionLifeTimeFilesFixture;
            _workingDirectory = new DirectoryInfo(Path.Combine("TestData", "DocumentDirectoryTest"));
        }

        [Fact]
        [Trait("Category", "Integration")]
        public void ArhiveDetectsDocumentsDirectoriesWithSupportedNames()
        {
            // Plural, lowercase documents directory name:
            DirectoryInfo documentsDirectoryA = SetupArchiveWithPhysicalDocumentsDirectory("dokumenter");
            documentsDirectoryA.Name.Should().Be("dokumenter");
            documentsDirectoryA.Exists.Should().BeTrue();

            // Plural, uppercase documents directory name:
            DirectoryInfo documentsDirectoryB = SetupArchiveWithPhysicalDocumentsDirectory("DOKUMENTER");
            documentsDirectoryB.Name.Should().Be("DOKUMENTER");
            documentsDirectoryB.Exists.Should().BeTrue();

            // Singular, lowercase documents directory name:
            DirectoryInfo documentsDirectoryC = SetupArchiveWithPhysicalDocumentsDirectory("dokument");
            documentsDirectoryC.Name.Should().Be("dokument");
            documentsDirectoryC.Exists.Should().BeTrue();

            // Singular, uppercase documents directory name:
            DirectoryInfo documentsDirectoryD = SetupArchiveWithPhysicalDocumentsDirectory("DOKUMENT");
            documentsDirectoryD.Name.Should().Be("DOKUMENT");
            documentsDirectoryD.Exists.Should().BeTrue();

            // Singular, uppercase documents directory name - IP is tar-file:
            Noark5Archive archive = SetupArchive(Path.Combine(_workingDirectory.FullName, "some_IP.tar"));

            /*
            some_IP.tar contains:
             
            some_IP/
              content/
                someFile.txt
                DOKUMENT/
                  someDocumentFile.txt
            */

            archive.GetDocumentsDirectoryName().Should().Be("DOKUMENT");
            archive.GetDocumentsDirectory().Should().BeNull();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public void DocumentsDirectoriesWithUnsupportedNamesResultsInFallback()
        {
            // Mixed case documents directory name:
            DirectoryInfo documentsDirectoryA = SetupArchiveWithPhysicalDocumentsDirectory("Dokumenter");
            documentsDirectoryA.Name.Should().Be("dokumenter");

            // English documents directory name:
            DirectoryInfo documentsDirectoryB = SetupArchiveWithPhysicalDocumentsDirectory("documenter");
            documentsDirectoryB.Name.Should().Be("dokumenter");

            // English documents directory name - IP is tar-file:
            Noark5Archive archive = SetupArchive(
                Path.Combine(_workingDirectory.FullName, "some_IP_invalid_documents-directory-name.tar"));

            /*
            some_IP_invalid_documents-directory-name.tar contains:
             
            some_IP_invalid_documents-directory-name/
              content/
                someFile.txt
                DOCUMENT/ (invalid name)
                  someDocumentFile.txt
            */

            archive.GetDocumentsDirectoryName().Should().Be("dokumenter"); // default name
            archive.GetDocumentsDirectory().Should().BeNull();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public void DocumentsDirectoryIsFoundInTarRootedInADirectoryNamedLikeTheContentDirectory()
        {
            DirectoryInfo isolatedDirectory = _testSessionLifeTimeFilesFixture.CreateIsolatedDirectory();

            // The tar's root directory name is taken from its file name:
            string tarFileFullName = DiasTarArchiveUtility.CreateTarArchive(isolatedDirectory, "content.tar", [
                "content/content/arkivstruktur.xml",
                "content/content/dokumenter/5000000.pdf"
            ]);

            Noark5Archive archive = SetupArchive(tarFileFullName);

            archive.GetDocumentsDirectoryName().Should().Be("dokumenter");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public void MissingDocumentsDirectoryResultsInFallback()
        {
            // Missing documents directory:
            DirectoryInfo documentsDirectoryA = SetupArchiveWithPhysicalDocumentsDirectory(string.Empty);
            documentsDirectoryA.Name.Should().Be("dokumenter");
            documentsDirectoryA.Exists.Should().BeFalse();
        }

        private static DirectoryInfo SetupArchiveWithPhysicalDocumentsDirectory(string documentsDirectoryName)
        {
            // Remove any existing document directories:
            RemoveDirectoriesWithinContentsDirectory();

            // Make new archive to reset any existing documentsdirectory reference:
            Noark5Archive archive = SetupArchive();

            // Create an actual documentsdirectory for the archive to look for:
            CreatePhysicalDocumentsDirectory(documentsDirectoryName);

            // Return what the archive has defined as its documentsdirectory:
            return archive.GetDocumentsDirectory();
        }
        private static void RemoveDirectoriesWithinContentsDirectory()
        {
            var contentDirectory = new DirectoryInfo(Path.Combine(_workingDirectory.FullName, "content"));

            foreach (DirectoryInfo directory in contentDirectory.EnumerateDirectories())
                    directory.Delete(true);
        }

        private static Noark5Archive SetupArchive(string archiveFileFullName = null)
        {
            return new ArchiveBuilder()
                .WithArchiveType(ArchiveType.Noark5)
                .WithWorkingDirectoryRoot(_workingDirectory.FullName)
                .WithArchiveFileFullName(archiveFileFullName)
                .Build<Noark5Archive>();
        }

        private static void CreatePhysicalDocumentsDirectory(string documentsDirectoryName)
        {
            Directory.CreateDirectory(
                Path.Combine(_workingDirectory.FullName, "content", documentsDirectoryName)
            );
        }
    }
}
