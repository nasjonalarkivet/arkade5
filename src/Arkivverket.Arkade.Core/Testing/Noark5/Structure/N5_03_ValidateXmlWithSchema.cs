using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Arkivverket.Arkade.Core.Base;
using Arkivverket.Arkade.Core.Base.Archives;
using Arkivverket.Arkade.Core.Base.Noark5;
using Arkivverket.Arkade.Core.Resources;
using Arkivverket.Arkade.Core.Util;

namespace Arkivverket.Arkade.Core.Testing.Noark5.Structure
{
    public class N5_03_ValidateXmlWithSchema : Noark5StructureBaseTest
    {
        private readonly TestId _id = new TestId(TestId.TestKind.Noark5, 3);

        private static readonly Regex QuotedText = new("'[^']*'");

        private readonly List<TestResult> _testResults = new List<TestResult>();

        // Placed first, so that the report's limit for results shown per test never hides them
        private readonly List<TestResult> _notShownErrorResults = new();

        public override TestId GetId()
        {
            return _id;
        }

        public override TestType GetTestType()
        {
            return TestType.StructureControl;
        }

        protected override TestResultSet GetTestResults()
        {
            return new()
            {
                TestsResults = _notShownErrorResults.Concat(_testResults).ToList()
            };
        }

        public override void Test(Noark5Archive archive)
        {
            foreach (ArchiveXmlUnit xmlUnit in archive.XmlUnits.Get())
            {
                Validate(xmlUnit);
            }
        }

        private void Validate(ArchiveXmlUnit archiveXmlUnit)
        {
            ReportFallbackOnBuiltInSchemas(archiveXmlUnit);

            string fileName = GetFileNameForReport(archiveXmlUnit);

            XmlValidationResult validationResult;

            try
            {
                validationResult = new XmlValidator().Validate(archiveXmlUnit);
            }
            catch (Exception exception)
            {
                throw new ArkadeException(
                    string.Format(Noark5Messages.ExceptionDuringXmlValidation, fileName, exception.Message),
                    exception
                );
            }

            if (validationResult.NumberOfErrorsOfOtherKinds > 0)
                _notShownErrorResults.Add(new TestResult(ResultType.ErrorGroup, new Location(fileName),
                    string.Format(Noark5Messages.XmlValidationErrorsOfOtherKindsNotShown,
                        validationResult.NumberOfErrorsOfOtherKinds),
                    validationResult.NumberOfErrorsOfOtherKinds));

            foreach (XmlValidationErrorGroup errorGroup in OrderByKindOfError(validationResult.ErrorGroups))
                _testResults.Add(new TestResult(ResultType.Error, new Location(fileName, errorGroup.LineNumbers),
                    Describe(errorGroup), errorGroup.NumberOfErrors));
        }

        /// <summary>
        /// Puts error groups of the same kind next to each other, e.g. invalid dates in different elements. The kind
        /// is the message without the quoted names. Kinds, and groups of one kind, keep the order they were found in.
        /// </summary>
        internal static IEnumerable<XmlValidationErrorGroup> OrderByKindOfError(
            IEnumerable<XmlValidationErrorGroup> errorGroups)
        {
            return errorGroups
                .GroupBy(errorGroup => QuotedText.Replace(errorGroup.MessageWithoutValue, string.Empty))
                .SelectMany(errorGroupsOfOneKind => errorGroupsOfOneKind);
        }

        internal static string Describe(XmlValidationErrorGroup errorGroup)
        {
            if (errorGroup.NumberOfErrors == 1)
                return errorGroup.FirstMessage;

            List<string> values = errorGroup.ExampleValues.Select(value => $"'{value}'").ToList();

            string numberOfErrorsAndValues = values.Count switch
            {
                0 => string.Format(Noark5Messages.XmlValidationErrorGroupNoValues, errorGroup.NumberOfErrors),
                1 => string.Format(Noark5Messages.XmlValidationErrorGroupOneValue, errorGroup.NumberOfErrors,
                    values[0]),
                2 => string.Format(Noark5Messages.XmlValidationErrorGroupTwoValues, errorGroup.NumberOfErrors,
                    values[0], values[1]),
                _ => string.Format(Noark5Messages.XmlValidationErrorGroupExampleValues, errorGroup.NumberOfErrors,
                    string.Join(", ", values)),
            };

            return $"{errorGroup.MessageWithoutValue} {numberOfErrorsAndValues}";
        }

        private void ReportFallbackOnBuiltInSchemas(ArchiveXmlUnit archiveXmlUnit)
        {
            foreach (ArchiveXmlSchema schema in archiveXmlUnit.Schemas)
                if (schema is ArkadeBuiltInXmlSchema builtInSchema)
                    _testResults.Add(new TestResult(ResultType.Error, new Location(string.Empty),
                        // TODO: Consider implementing and using ResultType.Warning
                        string.Format(Noark5Messages.InternalSchemaFileIsUsed, builtInSchema.Name, builtInSchema.SchemaVersion.Name)));
        }

        private static string GetFileNameForReport(ArchiveXmlUnit archiveXmlUnit)
        {
            return archiveXmlUnit.File.Name.Equals(ArkadeConstants.AddmlXmlFileName)
                ? ArkadeConstants.ArkivuttrekkXmlFileName
                : archiveXmlUnit.File.Name;
        }
    }
}
