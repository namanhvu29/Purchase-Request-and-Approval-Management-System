using System.Xml;
using System.Xml.Schema;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class QuotationXsdValidationTests
{
    private static readonly string XmlSamplesDir = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "xml-samples"));

    private static List<string> ValidateXmlAgainstXsd(string xmlFilePath)
    {
        var xsdPath = Path.Combine(XmlSamplesDir, "quotation.xsd");
        var errors = new List<string>();

        var schemas = new XmlSchemaSet();
        schemas.Add("urn:ssi03:quotation:v1", xsdPath);

        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = schemas,
            // Chặn tấn công XXE và DTD expansion
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };
        settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        settings.ValidationEventHandler += (_, args) =>
        {
            errors.Add($"[{args.Severity}] Line {args.Exception?.LineNumber}, Pos {args.Exception?.LinePosition}: {args.Message}");
        };

        using var reader = XmlReader.Create(xmlFilePath, settings);
        while (reader.Read()) { }

        return errors;
    }

    [Fact]
    public void ValidQuotationXml_PassesXsdValidation()
    {
        var validPath = Path.Combine(XmlSamplesDir, "quotation-valid.xml");
        var errors = ValidateXmlAgainstXsd(validPath);

        Assert.Empty(errors);
    }

    [Fact]
    public void InvalidMissingFieldsXml_FailsXsdValidationWithSpecificErrors()
    {
        var invalidPath = Path.Combine(XmlSamplesDir, "quotation-invalid-missing-fields.xml");
        var errors = ValidateXmlAgainstXsd(invalidPath);

        Assert.NotEmpty(errors);
    }

    [Fact]
    public void InvalidConstraintsXml_FailsXsdValidationWithSpecificErrors()
    {
        var invalidPath = Path.Combine(XmlSamplesDir, "quotation-invalid-constraints.xml");
        var errors = ValidateXmlAgainstXsd(invalidPath);

        Assert.NotEmpty(errors);
    }

    [Fact]
    public void XmlWithDoctype_IsRejectedToPreventXxe()
    {
        var xsdPath = Path.Combine(XmlSamplesDir, "quotation.xsd");
        var schemas = new XmlSchemaSet();
        schemas.Add("urn:ssi03:quotation:v1", xsdPath);

        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = schemas,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        const string xxePayload = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE quotation [ <!ENTITY test "xxe"> ]>
            <quotation xmlns="urn:ssi03:quotation:v1"><quotationCode>&test;</quotationCode></quotation>
            """;

        using var stringReader = new StringReader(xxePayload);
        using var xmlReader = XmlReader.Create(stringReader, settings);

        Assert.Throws<XmlException>(() =>
        {
            while (xmlReader.Read()) { }
        });
    }
}
