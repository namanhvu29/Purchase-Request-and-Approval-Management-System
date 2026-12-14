using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Schema;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class XmlTestApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "DevOnly-Xml-Password-123!";
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"ssi03-xml-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Auth:Issuer", "ssi03-api");
        builder.UseSetting("Auth:Audience", "ssi03-web");
        builder.UseSetting("Auth:SigningKey", "xml-test-only-signing-key-at-least-32-bytes");
        builder.UseSetting("Auth:DemoPassword", Password);
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:PurchaseRequests", $"Data Source={_dbPath}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        SqliteConnection.ClearAllPools();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch (IOException) { }
        }
    }
}

public sealed class QuotationXmlApiTests
{
    private static readonly string XmlSamplesDir = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "xml-samples"));

    private static async Task<HttpClient> CreateAuthedClient(XmlTestApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { username, password = XmlTestApiFactory.Password });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            json.RootElement.GetProperty("accessToken").GetString());
        return client;
    }

    private static async Task<RequestDetail> CreateApprovedRequestAsync(HttpClient requester, HttpClient approver)
    {
        var created = await requester.PostAsJsonAsync("/api/requests",
            new CreateRequest("Bổ sung vật tư văn phòng phẩm tháng 12", "STATIONERY"));
        created.EnsureSuccessStatusCode();
        var request = (await created.Content.ReadFromJsonAsync<RequestDetail>())!;

        var line1 = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("Giấy A4 Double A 80gsm", 10, request.Version));
        line1.EnsureSuccessStatusCode();
        request = (await line1.Content.ReadFromJsonAsync<RequestDetail>())!;

        var line2 = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("Bút bi Thiên Long TL-027 xanh", 50, request.Version));
        line2.EnsureSuccessStatusCode();
        request = (await line2.Content.ReadFromJsonAsync<RequestDetail>())!;

        var submitted = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit",
            new VersionRequest(request.Version));
        submitted.EnsureSuccessStatusCode();
        request = (await submitted.Content.ReadFromJsonAsync<RequestDetail>())!;

        var approved = await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need",
            new VersionRequest(request.Version));
        approved.EnsureSuccessStatusCode();
        return (await approved.Content.ReadFromJsonAsync<RequestDetail>())!;
    }

    private static List<string> ValidateXmlStreamWithXsd(string xmlContent)
    {
        var xsdPath = Path.Combine(XmlSamplesDir, "quotation.xsd");
        var errors = new List<string>();
        var schemas = new XmlSchemaSet();
        schemas.Add("urn:ssi03:quotation:v1", xsdPath);

        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = schemas,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };
        settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        settings.ValidationEventHandler += (_, args) => errors.Add(args.Message);

        using var sr = new StringReader(xmlContent);
        using var reader = XmlReader.Create(sr, settings);
        while (reader.Read()) { }
        return errors;
    }

    [Fact]
    public async Task ImportAndExportXml_ValidPayload_PersistsAndRoundTripsThroughXsd()
    {
        using var factory = new XmlTestApiFactory();
        using var requester = await CreateAuthedClient(factory, "requester");
        using var approver = await CreateAuthedClient(factory, "approver");
        using var procurement = await CreateAuthedClient(factory, "procurementofficer");

        var request = await CreateApprovedRequestAsync(requester, approver);
        var supplierResp = await procurement.PostAsJsonAsync("/api/suppliers",
            new SupplierInput("NCC-VP01", "Công ty TNHH Văn phòng phẩm Minh Anh", "baogia@minhanhvpp.vn", "STATIONERY"));
        Assert.Equal(HttpStatusCode.Created, supplierResp.StatusCode);

        var validXml = await File.ReadAllTextAsync(Path.Combine(XmlSamplesDir, "quotation-valid.xml"));
        validXml = validXml
            .Replace("b75e6bf5-e8f4-4cbe-ac44-8debc631aef9", request.Id.ToString())
            .Replace("2026-12-25", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)).ToString("yyyy-MM-dd"));

        using var content = new StringContent(validXml, Encoding.UTF8, "application/xml");
        var importResp = await procurement.PostAsync(
            $"/api/requests/{request.Id}/quotations/import-xml?version={request.Version}", content);

        Assert.Equal(HttpStatusCode.Created, importResp.StatusCode);
        using var importJson = JsonDocument.Parse(await importResp.Content.ReadAsStringAsync());
        var quoteId = importJson.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("NCC-VP01", importJson.RootElement.GetProperty("supplierCode").GetString());
        Assert.Equal(request.Version + 1, importJson.RootElement.GetProperty("version").GetInt32());

        var exportResp = await procurement.GetAsync($"/api/requests/{request.Id}/quotations/{quoteId}/export-xml");
        Assert.Equal(HttpStatusCode.OK, exportResp.StatusCode);
        Assert.Equal("application/xml", exportResp.Content.Headers.ContentType?.MediaType);

        var exportedXml = await exportResp.Content.ReadAsStringAsync();
        var xsdErrors = ValidateXmlStreamWithXsd(exportedXml);
        Assert.Empty(xsdErrors);
    }

    [Fact]
    public async Task ImportXml_InvalidXsdXxeOrArithmetic_Returns400AndWritesNothingToDatabase()
    {
        using var factory = new XmlTestApiFactory();
        using var requester = await CreateAuthedClient(factory, "requester");
        using var approver = await CreateAuthedClient(factory, "approver");
        using var procurement = await CreateAuthedClient(factory, "procurementofficer");

        var request = await CreateApprovedRequestAsync(requester, approver);
        await procurement.PostAsJsonAsync("/api/suppliers",
            new SupplierInput("NCC-VP01", "Công ty TNHH Văn phòng phẩm Minh Anh", null, "STATIONERY"));

        var invalidMissing = await File.ReadAllTextAsync(
            Path.Combine(XmlSamplesDir, "quotation-invalid-missing-fields.xml"));
        var invalidConstraints = await File.ReadAllTextAsync(
            Path.Combine(XmlSamplesDir, "quotation-invalid-constraints.xml"));
        const string xxePayload = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE quotation [ <!ENTITY test "xxe"> ]>
            <quotation xmlns="urn:ssi03:quotation:v1"><quotationCode>&test;</quotationCode></quotation>
            """;

        var badArithmetic = (await File.ReadAllTextAsync(Path.Combine(XmlSamplesDir, "quotation-valid.xml")))
            .Replace("b75e6bf5-e8f4-4cbe-ac44-8debc631aef9", request.Id.ToString())
            .Replace("2026-12-25", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)).ToString("yyyy-MM-dd"))
            .Replace("<grandTotal>1083000.00</grandTotal>", "<grandTotal>999999.00</grandTotal>");

        foreach (var payload in new[] { invalidMissing, invalidConstraints, xxePayload, badArithmetic })
        {
            using var body = new StringContent(payload, Encoding.UTF8, "application/xml");
            var resp = await procurement.PostAsync(
                $"/api/requests/{request.Id}/quotations/import-xml?version={request.Version}", body);
            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
            Assert.Equal("application/problem+json", resp.Content.Headers.ContentType?.MediaType);
            using var problem = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.True(problem.RootElement.TryGetProperty("errors", out var errors));
            Assert.True(errors.GetArrayLength() > 0);
        }

        // Verify zero partial writes occurred in DB.
        var listResp = await procurement.GetAsync($"/api/requests/{request.Id}/quotations");
        listResp.EnsureSuccessStatusCode();
        var quotes = await listResp.Content.ReadFromJsonAsync<List<QuoteSummary>>();
        Assert.NotNull(quotes);
        Assert.Empty(quotes);

        var reqAfter = await (await procurement.GetAsync($"/api/requests/{request.Id}"))
            .Content.ReadFromJsonAsync<RequestDetail>();
        Assert.Equal(request.Version, reqAfter!.Version);
    }

    [Fact]
    public async Task ImportXml_UnauthorizedRole_Returns403()
    {
        using var factory = new XmlTestApiFactory();
        using var requester = await CreateAuthedClient(factory, "requester");
        using var body = new StringContent("<quotation/>", Encoding.UTF8, "application/xml");

        var resp = await requester.PostAsync(
            $"/api/requests/{Guid.NewGuid()}/quotations/import-xml?version=1", body);

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }
}
