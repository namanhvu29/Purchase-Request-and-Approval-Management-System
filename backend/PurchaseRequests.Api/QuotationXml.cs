using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Requests;

namespace PurchaseRequests.Api.Quotations;

public static class QuotationXmlEndpoints
{
    private const string XmlNamespace = "urn:ssi03:quotation:v1";
    private const string SchemaResourceName = "PurchaseRequests.Api.XmlSchemas.quotation.xsd";
    private const int MaxXmlBytes = 1024 * 1024; // 1 MB
    private static readonly Lazy<XmlSchemaSet> CachedSchemaSet = new(LoadSchemaSet);

    public static void MapQuotationXmlEndpoints(this RouteGroupBuilder quotes)
    {
        quotes.MapPost("/quotations/import-xml", ImportXml)
            .RequireAuthorization(Policies.ProcurementOfficer);
        quotes.MapGet("/quotations/{quoteId:guid}/export-xml", ExportXml);
    }

    static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    static string Role(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role)!;

    static IResult ValidationProblem(string title, IReadOnlyList<string> errors) =>
        Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: title,
            extensions: new Dictionary<string, object?> { ["errors"] = errors });

    static async Task<IResult> ImportXml(Guid requestId, int version, HttpRequest httpRequest,
        RequestDbContext db, ClaimsPrincipal user)
    {
        var (xmlText, readError) = await ReadBodyLimitedAsync(httpRequest);
        if (readError is not null)
            return ValidationProblem(readError, [readError]);

        // 1. Validate XML syntax + XSD 1.0 BEFORE touching the database.
        var (parsed, xsdErrors) = ValidateAndParse(xmlText);
        if (xsdErrors.Count > 0 || parsed is null)
            return ValidationProblem("Quotation XML failed XSD validation.", xsdErrors);

        // 2. Business-level validation (cross-field math, request/supplier/lines consistency).
        if (!Guid.TryParse(parsed.RequestId, out var xmlRequestId) || xmlRequestId != requestId)
            return ValidationProblem("XML requestId does not match the target request.",
                [$"Expected requestId '{requestId}', but XML contained '{parsed.RequestId}'."]);

        if (parsed.Currency != "VND")
            return ValidationProblem("Unsupported currency.", [$"Only VND is supported; got '{parsed.Currency}'."]);

        if (parsed.ValidUntil < parsed.IssuedDate)
            return ValidationProblem("Invalid quotation validity dates.",
                ["validUntil must be on or after issuedDate."]);

        if (parsed.ValidUntil < DateOnly.FromDateTime(DateTime.UtcNow))
            return ValidationProblem("Quotation has expired.", ["validUntil cannot be in the past."]);

        var distinctTaxRates = parsed.Lines.Select(l => l.TaxRate).Distinct().ToList();
        if (distinctTaxRates.Count != 1)
            return ValidationProblem("Inconsistent tax rate across lines.",
                ["All quotation lines must share a single taxRate value."]);

        var taxRate = distinctTaxRates[0];
        var mathErrors = ValidateArithmetic(parsed, taxRate);
        if (mathErrors.Count > 0)
            return ValidationProblem("Quotation XML totals do not match line calculations.", mathErrors);

        // 3. Load DB state and enforce workflow & concurrency rules.
        var request = await db.Requests.Include(x => x.Lines).Include(x => x.Quotations)
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Results.NotFound();

        if (request.Status is not (RequestStatus.NeedApproved or RequestStatus.QuotationReturned))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Needs must be approved before quotations can be added.");

        if (request.Version != version)
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Request version has changed.");

        if (request.Quotations.Count >= 3)
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "At most three quotations are allowed.");

        var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Code == parsed.SupplierCode);
        if (supplier is null)
            return ValidationProblem("Unknown supplier.", [$"Supplier code '{parsed.SupplierCode}' does not exist."]);

        if (request.Quotations.Any(x => x.SupplierId == supplier.Id))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Supplier already quoted.");

        var lineMappingError = MapRequestLines(parsed.Lines, request.Lines, out var quotationLines);
        if (lineMappingError is not null)
            return ValidationProblem("Quotation lines do not match the purchase request.", [lineMappingError]);

        // 4. Persist atomically in a single SaveChangesAsync transaction.
        var quote = new Quotation
        {
            RequestId = requestId,
            SupplierId = supplier.Id,
            Currency = parsed.Currency,
            ValidUntil = parsed.ValidUntil,
            LeadTimeDays = parsed.LeadTimeDays,
            ShippingFee = parsed.ShippingFee,
            TaxRate = taxRate,
            Lines = quotationLines
        };

        db.Quotations.Add(quote);
        request.Version++;
        request.UpdatedAtUtc = DateTime.UtcNow;
        db.RequestHistory.Add(new RequestHistory
        {
            RequestId = requestId,
            ActorId = Actor(user),
            Action = "QuotationImportedXml",
            FromStatus = request.Status,
            ToStatus = request.Status,
            Version = request.Version,
            SnapshotJson = JsonSerializer.Serialize(new { quote.Id, quote.SupplierId, parsed.QuotationCode })
        });

        await db.SaveChangesAsync();
        return Results.Created($"/api/requests/{requestId}/quotations/{quote.Id}",
            new { quote.Id, quote.SupplierId, supplierCode = supplier.Code, request.Version });
    }

    static async Task<IResult> ExportXml(Guid requestId, Guid quoteId, RequestDbContext db, ClaimsPrincipal user)
    {
        var request = await db.Requests.AsNoTracking().Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);
        if (request is null) return Results.NotFound();

        if (Role(user) is not (Roles.ProcurementOfficer or Roles.FinanceOfficer or Roles.Approver) &&
            request.RequesterId != Actor(user))
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                title: "Not authorized for this request.");

        var quote = await db.Quotations.AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == quoteId && x.RequestId == requestId);
        if (quote is null) return Results.NotFound();

        var xmlBytes = SerializeQuotationXml(quote, request);
        return Results.File(xmlBytes, "application/xml; charset=utf-8", $"quotation-{quote.Id:N}.xml");
    }

    private static byte[] SerializeQuotationXml(Quotation quote, PurchaseRequest request)
    {
        XNamespace ns = XmlNamespace;
        var requestLineMap = request.Lines.ToDictionary(x => x.Id);
        var orderedLines = quote.Lines
            .Select(line => (Line: line, RequestLine: requestLineMap[line.RequestLineId]))
            .OrderBy(pair => pair.RequestLine.ProductName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        decimal subtotal = 0m;
        var lineElements = new List<XElement>(orderedLines.Count);
        for (var i = 0; i < orderedLines.Count; i++)
        {
            var (line, reqLine) = orderedLines[i];
            var lineSubtotal = decimal.Round(reqLine.Quantity * line.UnitPrice, 2, MidpointRounding.AwayFromZero);
            var lineTax = decimal.Round(lineSubtotal * quote.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
            subtotal += lineSubtotal;

            lineElements.Add(new XElement(ns + "line",
                new XElement(ns + "lineNumber", i + 1),
                new XElement(ns + "productName", reqLine.ProductName),
                new XElement(ns + "unit", "Đơn vị"),
                new XElement(ns + "quantity", reqLine.Quantity),
                new XElement(ns + "unitPrice", FormatDecimal(line.UnitPrice)),
                new XElement(ns + "taxRate", FormatDecimal(quote.TaxRate)),
                new XElement(ns + "lineSubtotal", FormatDecimal(lineSubtotal)),
                new XElement(ns + "lineTaxAmount", FormatDecimal(lineTax))));
        }

        var totalTax = decimal.Round(subtotal * quote.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
        var grandTotal = subtotal + totalTax + quote.ShippingFee;
        var issuedDate = DateOnly.FromDateTime(quote.CreatedAtUtc);

        var supplierElement = new XElement(ns + "supplier",
            new XElement(ns + "code", quote.Supplier.Code),
            new XElement(ns + "name", quote.Supplier.Name));
        if (!string.IsNullOrWhiteSpace(quote.Supplier.ContactEmail))
            supplierElement.Add(new XElement(ns + "contactEmail", quote.Supplier.ContactEmail));

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(ns + "quotation",
                new XElement(ns + "quotationCode", $"QT-{quote.Id:N}"[..11].ToUpperInvariant()),
                new XElement(ns + "requestId", request.Id.ToString()),
                new XElement(ns + "issuedDate", issuedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new XElement(ns + "validUntil", quote.ValidUntil.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new XElement(ns + "currency", quote.Currency),
                supplierElement,
                new XElement(ns + "delivery",
                    new XElement(ns + "leadTimeDays", quote.LeadTimeDays),
                    new XElement(ns + "shippingFee", FormatDecimal(quote.ShippingFee))),
                new XElement(ns + "lines", lineElements),
                new XElement(ns + "summary",
                    new XElement(ns + "subtotal", FormatDecimal(subtotal)),
                    new XElement(ns + "taxAmount", FormatDecimal(totalTax)),
                    new XElement(ns + "shippingFee", FormatDecimal(quote.ShippingFee)),
                    new XElement(ns + "grandTotal", FormatDecimal(grandTotal)))));

        using var ms = new MemoryStream();
        using (var writer = XmlWriter.Create(ms, new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = true
        }))
        {
            doc.Save(writer);
        }
        return ms.ToArray();
    }

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private static async Task<(string Xml, string? Error)> ReadBodyLimitedAsync(HttpRequest httpRequest)
    {
        if (httpRequest.ContentLength is > MaxXmlBytes)
            return ("", $"XML payload exceeds the {MaxXmlBytes / 1024} KB limit.");

        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        int totalRead = 0;
        int bytesRead;
        while ((bytesRead = await httpRequest.Body.ReadAsync(buffer)) > 0)
        {
            totalRead += bytesRead;
            if (totalRead > MaxXmlBytes)
                return ("", $"XML payload exceeds the {MaxXmlBytes / 1024} KB limit.");
            ms.Write(buffer, 0, bytesRead);
        }

        if (totalRead == 0)
            return ("", "XML request body is required.");

        return (Encoding.UTF8.GetString(ms.ToArray()), null);
    }

    private static XmlSchemaSet LoadSchemaSet()
    {
        var assembly = typeof(QuotationXmlEndpoints).Assembly;
        using var stream = assembly.GetManifestResourceStream(SchemaResourceName)
            ?? throw new InvalidOperationException($"Embedded schema '{SchemaResourceName}' was not found.");
        using var schemaReader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        var schemas = new XmlSchemaSet();
        schemas.Add(XmlNamespace, schemaReader);
        schemas.Compile();
        return schemas;
    }

    private static (ParsedQuotationXml? Parsed, List<string> Errors) ValidateAndParse(string xmlText)
    {
        var errors = new List<string>();
        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = CachedSchemaSet.Value,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxXmlBytes
        };
        settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        settings.ValidationEventHandler += (_, args) =>
        {
            errors.Add($"[{args.Severity}] Line {args.Exception?.LineNumber}, Pos {args.Exception?.LinePosition}: {args.Message}");
        };

        XDocument doc;
        try
        {
            using var stringReader = new StringReader(xmlText);
            using var xmlReader = XmlReader.Create(stringReader, settings);
            doc = XDocument.Load(xmlReader, LoadOptions.SetLineInfo);
        }
        catch (XmlException ex)
        {
            errors.Add($"[Error] Line {ex.LineNumber}, Pos {ex.LinePosition}: {ex.Message}");
            return (null, errors);
        }

        if (errors.Count > 0 || doc.Root is null)
            return (null, errors);

        XNamespace ns = XmlNamespace;
        var root = doc.Root;
        if (root.Name != ns + "quotation")
        {
            errors.Add($"Root element must be '{XmlNamespace}:quotation'.");
            return (null, errors);
        }

        var supplierEl = root.Element(ns + "supplier")!;
        var deliveryEl = root.Element(ns + "delivery")!;
        var summaryEl = root.Element(ns + "summary")!;
        var lineElements = root.Element(ns + "lines")!.Elements(ns + "line");

        var parsed = new ParsedQuotationXml(
            QuotationCode: root.Element(ns + "quotationCode")!.Value.Trim(),
            RequestId: root.Element(ns + "requestId")!.Value.Trim(),
            IssuedDate: DateOnly.ParseExact(root.Element(ns + "issuedDate")!.Value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            ValidUntil: DateOnly.ParseExact(root.Element(ns + "validUntil")!.Value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture),
            Currency: root.Element(ns + "currency")!.Value.Trim(),
            SupplierCode: supplierEl.Element(ns + "code")!.Value.Trim(),
            LeadTimeDays: int.Parse(deliveryEl.Element(ns + "leadTimeDays")!.Value.Trim(), CultureInfo.InvariantCulture),
            ShippingFee: decimal.Parse(deliveryEl.Element(ns + "shippingFee")!.Value.Trim(), CultureInfo.InvariantCulture),
            Subtotal: decimal.Parse(summaryEl.Element(ns + "subtotal")!.Value.Trim(), CultureInfo.InvariantCulture),
            TaxAmount: decimal.Parse(summaryEl.Element(ns + "taxAmount")!.Value.Trim(), CultureInfo.InvariantCulture),
            SummaryShippingFee: decimal.Parse(summaryEl.Element(ns + "shippingFee")!.Value.Trim(), CultureInfo.InvariantCulture),
            GrandTotal: decimal.Parse(summaryEl.Element(ns + "grandTotal")!.Value.Trim(), CultureInfo.InvariantCulture),
            Lines: lineElements.Select(line => new ParsedQuotationLineXml(
                ProductName: line.Element(ns + "productName")!.Value.Trim(),
                Quantity: int.Parse(line.Element(ns + "quantity")!.Value.Trim(), CultureInfo.InvariantCulture),
                UnitPrice: decimal.Parse(line.Element(ns + "unitPrice")!.Value.Trim(), CultureInfo.InvariantCulture),
                TaxRate: decimal.Parse(line.Element(ns + "taxRate")!.Value.Trim(), CultureInfo.InvariantCulture),
                LineSubtotal: decimal.Parse(line.Element(ns + "lineSubtotal")!.Value.Trim(), CultureInfo.InvariantCulture),
                LineTaxAmount: decimal.Parse(line.Element(ns + "lineTaxAmount")!.Value.Trim(), CultureInfo.InvariantCulture)
            )).ToList());

        return (parsed, errors);
    }

    private static List<string> ValidateArithmetic(ParsedQuotationXml parsed, decimal taxRate)
    {
        var errors = new List<string>();
        foreach (var line in parsed.Lines)
        {
            var expectedSubtotal = decimal.Round(line.Quantity * line.UnitPrice, 2, MidpointRounding.AwayFromZero);
            if (line.LineSubtotal != expectedSubtotal)
                errors.Add($"Line '{line.ProductName}' lineSubtotal {line.LineSubtotal} != expected {expectedSubtotal}.");

            var expectedTax = decimal.Round(line.LineSubtotal * line.TaxRate / 100m, 2, MidpointRounding.AwayFromZero);
            if (line.LineTaxAmount != expectedTax)
                errors.Add($"Line '{line.ProductName}' lineTaxAmount {line.LineTaxAmount} != expected {expectedTax}.");
        }

        var sumSubtotal = parsed.Lines.Sum(x => x.LineSubtotal);
        if (parsed.Subtotal != sumSubtotal)
            errors.Add($"summary.subtotal {parsed.Subtotal} != sum of lineSubtotal {sumSubtotal}.");

        var expectedTotalTax = decimal.Round(sumSubtotal * taxRate / 100m, 2, MidpointRounding.AwayFromZero);
        if (parsed.TaxAmount != expectedTotalTax)
            errors.Add($"summary.taxAmount {parsed.TaxAmount} != expected {expectedTotalTax}.");

        if (parsed.SummaryShippingFee != parsed.ShippingFee)
            errors.Add($"summary.shippingFee {parsed.SummaryShippingFee} != delivery.shippingFee {parsed.ShippingFee}.");

        var expectedGrandTotal = parsed.Subtotal + parsed.TaxAmount + parsed.ShippingFee;
        if (parsed.GrandTotal != expectedGrandTotal)
            errors.Add($"summary.grandTotal {parsed.GrandTotal} != expected {expectedGrandTotal}.");

        return errors;
    }

    private static string? MapRequestLines(List<ParsedQuotationLineXml> xmlLines,
        List<RequestLine> requestLines, out List<QuotationLine> mapped)
    {
        mapped = [];
        if (xmlLines.Count != requestLines.Count)
            return $"Expected {requestLines.Count} quotation lines, got {xmlLines.Count}.";

        var byName = requestLines.ToDictionary(x => x.ProductName.Trim(), StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<Guid>();

        foreach (var line in xmlLines)
        {
            if (!byName.TryGetValue(line.ProductName, out var reqLine))
                return $"Product '{line.ProductName}' does not belong to this purchase request.";
            if (!seen.Add(reqLine.Id))
                return $"Duplicate quotation line for product '{line.ProductName}'.";
            if (line.Quantity != reqLine.Quantity)
                return $"Quantity for '{line.ProductName}' ({line.Quantity}) must match approved request quantity ({reqLine.Quantity}).";

            mapped.Add(new QuotationLine
            {
                RequestLineId = reqLine.Id,
                UnitPrice = line.UnitPrice
            });
        }

        return null;
    }

    private sealed record ParsedQuotationXml(
        string QuotationCode,
        string RequestId,
        DateOnly IssuedDate,
        DateOnly ValidUntil,
        string Currency,
        string SupplierCode,
        int LeadTimeDays,
        decimal ShippingFee,
        decimal Subtotal,
        decimal TaxAmount,
        decimal SummaryShippingFee,
        decimal GrandTotal,
        List<ParsedQuotationLineXml> Lines);

    private sealed record ParsedQuotationLineXml(
        string ProductName,
        int Quantity,
        decimal UnitPrice,
        decimal TaxRate,
        decimal LineSubtotal,
        decimal LineTaxAmount);
}
