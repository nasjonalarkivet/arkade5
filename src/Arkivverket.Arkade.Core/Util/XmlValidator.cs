using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using Arkivverket.Arkade.Core.Base;
using Serilog;

namespace Arkivverket.Arkade.Core.Util
{
    public class XmlValidator
    {
        private static readonly ILogger Log = Serilog.Log.ForContext(MethodBase.GetCurrentMethod()?.DeclaringType);

        private const int ValidationErrorCountLimit = 100;
        private readonly Dictionary<string, List<long>> _validationErrorMessages = new();

        public Dictionary<string, List<long>> Validate(string xmlString, string xmlSchemaString)
        {
            var xmlStream = new MemoryStream(Encoding.UTF8.GetBytes(xmlString));
            var xmlSchemaStream = new MemoryStream(Encoding.UTF8.GetBytes(xmlSchemaString));
            return Validate(xmlStream, xmlSchemaStream);
        }

        public Dictionary<string, List<long>> Validate(Stream xmlStream, Stream xmlSchemaStream)
        {
            XmlSchema xmlSchema = XmlSchema.Read(xmlSchemaStream, ValidationCallBack);
            XmlSchemaSet xmlSchemaSet = SetupXmlValidation(new List<XmlSchema> {xmlSchema});
            Validate(xmlStream, xmlSchemaSet);

            return _validationErrorMessages;
        }

        public Dictionary<string, List<long>> Validate(Stream xmlStream, Stream[] xmlSchemaStreams, string xmlFileName)
        {
            var xmlSchemas = new List<XmlSchema>();

            foreach (Stream xmlSchemaStream in xmlSchemaStreams)
                xmlSchemas.Add(XmlSchema.Read(xmlSchemaStream, ValidationCallBack));

            XmlSchemaSet xmlSchemaSet = SetupXmlValidation(xmlSchemas, xmlFileName);
            Validate(xmlStream, xmlSchemaSet);

            return _validationErrorMessages;
        }

        private void Validate(Stream xmlStream, XmlSchemaSet xmlSchemaSet)
        {
            xmlSchemaSet.Compile();

            using (XmlReader xmlReader = XmlReader.Create(xmlStream))
            {
                new RecoveringXmlSchemaValidator(xmlSchemaSet, ValidationCallBack,
                    () => _validationErrorMessages.Count >= ValidationErrorCountLimit).Validate(xmlReader);
            }
        }

        public Dictionary<string, List<long>> Validate(ArchiveXmlUnit xmlUnit)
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
            if (_validationErrorMessages.ContainsKey(args.Message))
                _validationErrorMessages[args.Message].Add(args.Exception.LineNumber);
            else
                _validationErrorMessages.Add(args.Message, new List<long>{args.Exception.LineNumber});
        }
    }
}
