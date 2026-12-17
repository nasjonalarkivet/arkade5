using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Schema;

namespace Arkivverket.Arkade.Core.Util
{
    /// <summary>
    /// Schema-validates an XML document, including the parts <see cref="XmlSchemaValidator"/> alone leaves
    /// unvalidated. Once a child element violates its parent's content model, <see cref="XmlSchemaValidator"/>
    /// stops validating the rest of the parent's content, descendants included. This class validates each of
    /// those remaining children separately against its declaration in the parent's type.
    /// </summary>
    internal sealed class RecoveringXmlSchemaValidator
    {
        private const XmlSchemaValidationFlags ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints
                                                                 | XmlSchemaValidationFlags.AllowXmlAttributes
                                                                 | XmlSchemaValidationFlags.ReportValidationWarnings;

        private const string XmlNamespaces = "http://www.w3.org/2000/xmlns/";

        // Keeps the recursion well within a 1 MB thread stack. Elements nested deeper are left unvalidated.
        private const int MaxRecoveryDepth = 1000;

        private readonly XmlSchemaSet _schemas;
        private readonly Action<ValidationEventArgs, string> _validationEventHandler;
        private int _errorCount;

        // The attribute value or element text being validated, for the validation event handler
        private string _validatedValue;

        /// <param name="validationEventHandler">
        /// Receives each validation event along with the attribute value or element text being validated, or null.
        /// </param>
        public RecoveringXmlSchemaValidator(XmlSchemaSet schemas, Action<ValidationEventArgs, string> validationEventHandler)
        {
            _schemas = schemas;
            _validationEventHandler = validationEventHandler;
        }

        public void Validate(XmlReader reader)
        {
            if (reader.MoveToContent() == XmlNodeType.Element)
                ValidateElement(reader, null, 0);
        }

        /// <summary>
        /// Validates the element the reader is positioned on, including its content, against
        /// <paramref name="declaration"/>, or against the schema set's global declarations if it is null.
        /// Leaves the reader on the element's end tag, or on the element itself if it is empty.
        /// </summary>
        private void ValidateElement(XmlReader reader, XmlSchemaElement declaration, int recoveryDepth)
        {
            var validator = new XmlSchemaValidator(reader.NameTable, _schemas, (IXmlNamespaceResolver)reader,
                ValidationFlags) { LineInfoProvider = reader as IXmlLineInfo };
            validator.ValidationEventHandler += OnValidationEvent;

            if (declaration == null)
                validator.Initialize();
            else
                validator.Initialize(declaration);

            int startDepth = reader.Depth;
            var openElements = new Stack<OpenElement>();
            var schemaInfo = new XmlSchemaInfo();

            do
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        OpenElement parent = openElements.Count > 0 ? openElements.Peek() : null;
                        bool isEmptyElement = reader.IsEmptyElement;
                        int errorCountBefore = _errorCount;

                        ValidateStartTag(validator, reader, schemaInfo);

                        if (parent != null && schemaInfo.SchemaElement == null && _errorCount > errorCountBefore)
                            parent.IsContentAbandoned = true;

                        XmlSchemaElement childDeclaration =
                            parent is { IsContentAbandoned: true } && recoveryDepth < MaxRecoveryDepth
                                ? FindDeclaration(parent.Type, new XmlQualifiedName(reader.LocalName, reader.NamespaceURI))
                                : null;

                        if (childDeclaration != null)
                        {
                            ValidateElement(reader, childDeclaration, recoveryDepth + 1);
                            validator.SkipToEndElement(null);
                        }
                        else if (isEmptyElement)
                            ValidateEndElement(validator, string.Empty);
                        else
                            openElements.Push(new OpenElement(schemaInfo.SchemaType));
                        break;

                    case XmlNodeType.EndElement:
                        ValidateEndElement(validator, openElements.Pop().Text?.ToString());
                        break;

                    case XmlNodeType.Text:
                    case XmlNodeType.CDATA:
                        openElements.Peek().Text?.Append(reader.Value);
                        validator.ValidateText(reader.Value);
                        break;

                    case XmlNodeType.Whitespace:
                    case XmlNodeType.SignificantWhitespace:
                        openElements.Peek().Text?.Append(reader.Value);
                        validator.ValidateWhitespace(reader.Value);
                        break;
                }
            } while (!(openElements.Count == 0 && reader.Depth == startDepth) && reader.Read());

            validator.EndValidation();
        }

        private void ValidateEndElement(XmlSchemaValidator validator, string text)
        {
            _validatedValue = text;
            validator.ValidateEndElement(null);
            _validatedValue = null;
        }

        private void ValidateStartTag(XmlSchemaValidator validator, XmlReader reader, XmlSchemaInfo schemaInfo)
        {
            validator.ValidateElement(reader.LocalName, reader.NamespaceURI, schemaInfo,
                reader.GetAttribute("type", XmlSchema.InstanceNamespace),
                reader.GetAttribute("nil", XmlSchema.InstanceNamespace),
                null, null);

            if (reader.MoveToFirstAttribute())
            {
                do
                {
                    if (reader.NamespaceURI != XmlNamespaces)
                    {
                        _validatedValue = reader.Value;
                        validator.ValidateAttribute(reader.LocalName, reader.NamespaceURI, reader.Value, null);
                        _validatedValue = null;
                    }
                } while (reader.MoveToNextAttribute());

                reader.MoveToElement();
            }

            validator.ValidateEndOfAttributes(null);
        }

        private XmlSchemaElement FindDeclaration(XmlSchemaType parentType, XmlQualifiedName elementName)
        {
            XmlSchemaParticle contentParticle = (parentType as XmlSchemaComplexType)?.ContentTypeParticle;

            // XSD's Element Declarations Consistent constraint guarantees that same-named elements within one
            // content model share a type, so the first match is the declaration
            XmlSchemaElement localDeclaration = FindInParticle(contentParticle, elementName);
            if (localDeclaration != null)
                return localDeclaration;

            // Content the schema leaves unvalidated stays unvalidated
            if (parentType == null || HasSkipWildcard(contentParticle))
                return null;

            // A substitution group member, or an element allowed by a wildcard
            return _schemas.GlobalElements[elementName] as XmlSchemaElement;
        }

        private static XmlSchemaElement FindInParticle(XmlSchemaParticle particle, XmlQualifiedName elementName)
        {
            return particle switch
            {
                XmlSchemaElement element when element.QualifiedName == elementName => element,
                XmlSchemaGroupBase group => group.Items.OfType<XmlSchemaParticle>()
                    .Select(item => FindInParticle(item, elementName))
                    .FirstOrDefault(element => element != null),
                _ => null,
            };
        }

        private static bool HasSkipWildcard(XmlSchemaParticle particle)
        {
            return particle switch
            {
                XmlSchemaAny wildcard => wildcard.ProcessContents == XmlSchemaContentProcessing.Skip,
                XmlSchemaGroupBase group => group.Items.OfType<XmlSchemaParticle>().Any(HasSkipWildcard),
                _ => false,
            };
        }

        private void OnValidationEvent(object sender, ValidationEventArgs args)
        {
            if (args.Severity == XmlSeverityType.Error)
                _errorCount++;

            _validationEventHandler(args, _validatedValue);
        }

        private sealed class OpenElement
        {
            public XmlSchemaType Type { get; }
            public bool IsContentAbandoned { get; set; }

            // Collected only for text-only content, the content a value error can concern
            public StringBuilder Text { get; }

            public OpenElement(XmlSchemaType type)
            {
                Type = type;

                if (type is XmlSchemaSimpleType or XmlSchemaComplexType { ContentType: XmlSchemaContentType.TextOnly })
                    Text = new StringBuilder();
            }
        }
    }
}
