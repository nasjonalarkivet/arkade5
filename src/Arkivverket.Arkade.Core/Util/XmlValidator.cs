using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Schema;
using Arkivverket.Arkade.Core.Base;
using Serilog;

namespace Arkivverket.Arkade.Core.Util
{
    public class XmlValidator
    {
        private static readonly ILogger Log = Serilog.Log.ForContext(MethodBase.GetCurrentMethod()?.DeclaringType);

        private const int ErrorGroupLimit = 100;
        private readonly Dictionary<string, XmlValidationErrorGroup> _errorGroups = new();
        private readonly List<XmlValidationErrorGroup> _errorGroupsInOrderFound = new();
        private int _numberOfErrorsOfOtherKinds;

        public XmlValidationResult Validate(string xmlString, string xmlSchemaString)
        {
            var xmlStream = new MemoryStream(Encoding.UTF8.GetBytes(xmlString));
            var xmlSchemaStream = new MemoryStream(Encoding.UTF8.GetBytes(xmlSchemaString));
            return Validate(xmlStream, xmlSchemaStream);
        }

        public XmlValidationResult Validate(Stream xmlStream, Stream xmlSchemaStream)
        {
            XmlSchema xmlSchema = XmlSchema.Read(xmlSchemaStream, ValidationCallBack);
            XmlSchemaSet xmlSchemaSet = SetupXmlValidation(new List<XmlSchema> {xmlSchema});
            Validate(xmlStream, xmlSchemaSet);

            return new XmlValidationResult(_errorGroupsInOrderFound, _numberOfErrorsOfOtherKinds);
        }

        public XmlValidationResult Validate(Stream xmlStream, Stream[] xmlSchemaStreams, string xmlFileName)
        {
            var xmlSchemas = new List<XmlSchema>();

            foreach (Stream xmlSchemaStream in xmlSchemaStreams)
                xmlSchemas.Add(XmlSchema.Read(xmlSchemaStream, ValidationCallBack));

            XmlSchemaSet xmlSchemaSet = SetupXmlValidation(xmlSchemas, xmlFileName);
            Validate(xmlStream, xmlSchemaSet);

            return new XmlValidationResult(_errorGroupsInOrderFound, _numberOfErrorsOfOtherKinds);
        }

        private void Validate(Stream xmlStream, XmlSchemaSet xmlSchemaSet)
        {
            xmlSchemaSet.Compile();

            using (XmlReader xmlReader = XmlReader.Create(xmlStream))
            {
                new RecoveringXmlSchemaValidator(xmlSchemaSet, AddError).Validate(xmlReader);
            }
        }

        public XmlValidationResult Validate(ArchiveXmlUnit xmlUnit)
        {
            Stream xmlStream = xmlUnit.File.AsStream();

            Stream[] xmlSchemaStreams = xmlUnit.Schemas.Select(s => s.AsStream()).ToArray();

            return Validate(xmlStream, xmlSchemaStreams, xmlUnit.File.Name);
        }

        private XmlSchemaSet SetupXmlValidation(IEnumerable<XmlSchema> xmlSchemas, string xmlFileName = null)
        {
            var xmlSchemaSet = new XmlSchemaSet();

            xmlFileName = string.IsNullOrWhiteSpace(xmlFileName) ? " " : $" {xmlFileName} ";

            foreach (XmlSchema xmlSchema in xmlSchemas)
            {
                Log.Information(string.IsNullOrWhiteSpace(xmlSchema.Version)
                    ? $"Validating{xmlFileName}against {xmlSchema.TargetNamespace} with unspecified version."
                    : $"Validating{xmlFileName}against {xmlSchema.TargetNamespace} with version {xmlSchema.Version}.");
                xmlSchemaSet.Add(xmlSchema);
            }

            return xmlSchemaSet;
        }

        private void ValidationCallBack(object sender, ValidationEventArgs args)
        {
            AddError(args, null);
        }

        /// <summary>
        /// Groups the error with errors whose message is the same once the invalid value is removed.
        /// </summary>
        /// <param name="validatedValue">The attribute value or element text being validated, or null</param>
        private void AddError(ValidationEventArgs args, string validatedValue)
        {
            string messageWithoutValue = RemoveValue(args.Message, validatedValue, out bool valueWasRemoved);

            if (!_errorGroups.TryGetValue(messageWithoutValue, out XmlValidationErrorGroup errorGroup))
            {
                if (_errorGroups.Count == ErrorGroupLimit)
                {
                    _numberOfErrorsOfOtherKinds++;
                    return;
                }

                errorGroup = new XmlValidationErrorGroup(messageWithoutValue, args.Message);
                _errorGroups.Add(messageWithoutValue, errorGroup);
                _errorGroupsInOrderFound.Add(errorGroup);
            }

            errorGroup.Add(args.Exception.LineNumber, valueWasRemoved ? CollapseWhiteSpace(validatedValue) : null);
        }

        /// <summary>
        /// Removes the quoted value, and the space before it, wherever the message quotes it. The message can quote
        /// the value both as written and with its white space normalized.
        /// </summary>
        private static string RemoveValue(string message, string value, out bool valueWasRemoved)
        {
            valueWasRemoved = false;

            if (value == null)
                return message;

            foreach (string valueForm in new[] { value, ReplaceWhiteSpace(value), CollapseWhiteSpace(value) }.Distinct())
            {
                string quotedValue = $" '{valueForm}'";

                if (message.Contains(quotedValue))
                {
                    message = message.Replace(quotedValue, string.Empty);
                    valueWasRemoved = true;
                }
            }

            return message;
        }

        // The white space normalizations of XML Schema's whiteSpace facet
        private static string ReplaceWhiteSpace(string value) => Regex.Replace(value, @"[\t\n\r]", " ");
        private static string CollapseWhiteSpace(string value) => Regex.Replace(value, @"[ \t\n\r]+", " ").Trim(' ');
    }
}
