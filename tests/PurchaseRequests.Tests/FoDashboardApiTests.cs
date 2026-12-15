using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PurchaseRequests.Api.Orders;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class FoDashboardApiTests
{
    private static async Task<HttpClient> Client(RequestApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { username, password = RequestApiFactory.Password });
        login.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            json.RootElement.GetProperty("accessToken").GetString());
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Dashboard_RequiresFinanceOfficerRole_AndValidatesFilters()
    {
        using var factory = new RequestApiFactory();
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/dashboard/fo/summary")).StatusCode);

        using var requester = await Client(factory, "requester");
        Assert.Equal(HttpStatusCode.Forbidden, (await requester.GetAsync("/api/dashboard/fo/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await requester.GetAsync("/api/dashboard/fo/details")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await requester.GetAsync("/api/dashboard/fo/export")).StatusCode);

        using var finance = await Client(factory, "financeofficer");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await finance.GetAsync("/api/dashboard/fo/summary?fromDate=2026-12-20&toDate=2026-12-10")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await finance.GetAsync("/api/dashboard/fo/summary?supplierId=not-a-guid")).StatusCode);
    }

    [Fact]
    public async Task Dashboard_ReadsAppRequestsQuotationsOrdersAndReceipts_WithExpectedJsonSchema()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var procurement = await Client(factory, "procurementofficer");
        using var finance = await Client(factory, "financeofficer");
        using var admin = await Client(factory, "administrator");

        // 1. Submitted unquoted request in FURNITURE
        var reqUnquoted = (await (await requester.PostAsJsonAsync("/api/requests",
            new CreateRequest("Chairs", "FURNITURE"))).Content.ReadFromJsonAsync<RequestDetail>())!;
        reqUnquoted = (await (await requester.PostAsJsonAsync($"/api/requests/{reqUnquoted.Id}/lines",
            new LineRequest("Office chair", 2, reqUnquoted.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        reqUnquoted = (await (await requester.PostAsJsonAsync($"/api/requests/{reqUnquoted.Id}/submit",
            new VersionRequest(reqUnquoted.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;

        // 2. Ordered + partially received request in STATIONERY with tax & shipping
        var reqOrdered = (await (await requester.PostAsJsonAsync("/api/requests",
            new CreateRequest("Paper order", "STATIONERY"))).Content.ReadFromJsonAsync<RequestDetail>())!;
        reqOrdered = (await (await requester.PostAsJsonAsync($"/api/requests/{reqOrdered.Id}/lines",
            new LineRequest("A4 paper", 10, reqOrdered.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        reqOrdered = (await (await requester.PostAsJsonAsync($"/api/requests/{reqOrdered.Id}/submit",
            new VersionRequest(reqOrdered.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        reqOrdered = (await (await approver.PostAsJsonAsync($"/api/requests/{reqOrdered.Id}/approve-need",
            new VersionRequest(reqOrdered.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;

        var supplierA = await Json(await procurement.PostAsJsonAsync("/api/suppliers",
            new SupplierInput("FO-SUP-A", "FO Paper A", null, "STATIONERY")));
        var supplierB = await Json(await procurement.PostAsJsonAsync("/api/suppliers",
            new SupplierInput("FO-SUP-B", "FO Paper B", null, "STATIONERY")));
        var supplierAId = supplierA.GetProperty("id").GetGuid();
        var supplierBId = supplierB.GetProperty("id").GetGuid();

        // Quote A: 10 * 100 = 1000, tax 10% = 100, shipping 50 -> grandTotal = 1150
        var q1 = await Json(await procurement.PostAsJsonAsync($"/api/requests/{reqOrdered.Id}/quotations",
            new QuotationInput(supplierAId, "VND", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                2, 50m, 10m, [new QuotationLineInput(reqOrdered.Lines[0].Id, 100m)], reqOrdered.Version)));
        reqOrdered = reqOrdered with { Version = q1.GetProperty("version").GetInt32() };
        var selectedQuoteId = q1.GetProperty("id").GetGuid();

        // Quote B: 10 * 120 = 1200, tax 0%, shipping 0 -> grandTotal = 1200
        var q2 = await Json(await procurement.PostAsJsonAsync($"/api/requests/{reqOrdered.Id}/quotations",
            new QuotationInput(supplierBId, "VND", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                3, 0m, 0m, [new QuotationLineInput(reqOrdered.Lines[0].Id, 120m)], reqOrdered.Version)));
        reqOrdered = reqOrdered with { Version = q2.GetProperty("version").GetInt32() };

        var submittedQuotes = await Json(await procurement.PostAsJsonAsync(
            $"/api/requests/{reqOrdered.Id}/quotations/submit", new VersionRequest(reqOrdered.Version)));
        reqOrdered = reqOrdered with { Version = submittedQuotes.GetProperty("version").GetInt32() };

        await Json(await admin.PutAsJsonAsync($"/api/config/budgets/{DateTime.UtcNow:yyyyMM}", new MoneyInput(10000m)));
        var checkedRes = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{reqOrdered.Id}/quotations/{selectedQuoteId}/financial-check",
            new FinancialCheckInput(reqOrdered.Version)));
        var version = checkedRes.GetProperty("version").GetInt32();

        var approvedRes = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{reqOrdered.Id}/quotations/{selectedQuoteId}/approve",
            new VersionRequest(version)));
        version = approvedRes.GetProperty("version").GetInt32();

        var orderRes = await Json(await procurement.PostAsJsonAsync(
            $"/api/requests/{reqOrdered.Id}/order", new VersionRequest(version)));
        version = orderRes.GetProperty("version").GetInt32();
        var orderId = orderRes.GetProperty("id").GetGuid();
        var orderLineId = orderRes.GetProperty("lines")[0].GetProperty("id").GetGuid();

        // Receive 4 out of 10 -> PartiallyReceived, missingQuantity = 6
        await Json(await finance.PostAsJsonAsync($"/api/requests/{reqOrdered.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLineId, 4)], version)));

        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        var summary = await Json(await finance.GetAsync(
            $"/api/dashboard/fo/summary?fromDate={today}&toDate={today}&categoryId=&supplierId=&status="));

        var kpis = summary.GetProperty("kpis");
        Assert.Equal(2, kpis.GetProperty("requestCount").GetInt32());
        Assert.Equal(1, kpis.GetProperty("unquotedRequestCount").GetInt32());
        Assert.Equal(0, kpis.GetProperty("rejectedOrReturnedCount").GetInt32());
        Assert.Equal(2350m, kpis.GetProperty("totalQuotedRequestAmount").GetDecimal());
        Assert.Equal(1000m, kpis.GetProperty("subtotalOrderAmount").GetDecimal());
        Assert.Equal(100m, kpis.GetProperty("totalTaxAmount").GetDecimal());
        Assert.Equal(50m, kpis.GetProperty("totalShippingFee").GetDecimal());
        Assert.Equal(1150m, kpis.GetProperty("totalOrderAmount").GetDecimal());
        Assert.Equal(1, kpis.GetProperty("awaitingDeliveryCount").GetInt32());
        Assert.Equal(0, kpis.GetProperty("fullyReceivedCount").GetInt32());
        Assert.Equal(6, kpis.GetProperty("missingQuantity").GetInt32());

        var requestsByStatus = summary.GetProperty("charts").GetProperty("requestsByStatus").EnumerateArray().ToList();
        var submittedGroup = requestsByStatus.Single(x => x.GetProperty("status").GetString() == "Submitted");
        Assert.Equal(1, submittedGroup.GetProperty("count").GetInt32());
        Assert.Equal(1, submittedGroup.GetProperty("unquotedCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, submittedGroup.GetProperty("amount").ValueKind);

        var partialGroup = requestsByStatus.Single(x => x.GetProperty("status").GetString() == "PartiallyReceived");
        Assert.Equal(1, partialGroup.GetProperty("count").GetInt32());
        Assert.Equal(0, partialGroup.GetProperty("unquotedCount").GetInt32());
        Assert.Equal(2350m, partialGroup.GetProperty("amount").GetDecimal());

        var orderByDate = summary.GetProperty("charts").GetProperty("orderAmountByDate").EnumerateArray().ToList();
        Assert.Single(orderByDate);
        Assert.Equal(today, orderByDate[0].GetProperty("date").GetString());
        Assert.Equal(1150m, orderByDate[0].GetProperty("amount").GetDecimal());
        Assert.Equal(1, orderByDate[0].GetProperty("orderCount").GetInt32());

        var categories = summary.GetProperty("categorySummary").EnumerateArray().ToList();
        var stationery = categories.Single(x => x.GetProperty("categoryCode").GetString() == "STATIONERY");
        Assert.Equal(1, stationery.GetProperty("requestCount").GetInt32());
        Assert.Equal(1, stationery.GetProperty("awaitingDeliveryOrderCount").GetInt32());
        Assert.Equal(1, stationery.GetProperty("orderCount").GetInt32());
        Assert.Equal(10, stationery.GetProperty("quantity").GetInt32());
        Assert.Equal(6, stationery.GetProperty("missingQuantity").GetInt32());
        Assert.Equal(1150m, stationery.GetProperty("amount").GetDecimal());

        // Details + filtering by categoryCode and supplierId
        var details = await Json(await finance.GetAsync(
            $"/api/dashboard/fo/details?fromDate={today}&toDate={today}&categoryId=STATIONERY&supplierId={supplierAId}"));
        Assert.Equal(1, details.GetProperty("totalRows").GetInt32());
        var item = details.GetProperty("items")[0];
        Assert.Equal(orderId, item.GetProperty("purchaseOrderId").GetGuid());
        Assert.Equal("PartiallyReceived", item.GetProperty("status").GetString());
        Assert.Equal("STATIONERY", item.GetProperty("categoryCode").GetString());
        Assert.Equal("A4 paper", item.GetProperty("itemName").GetString());
        Assert.Equal(10, item.GetProperty("orderedQuantity").GetInt32());
        Assert.Equal(4, item.GetProperty("receivedQuantity").GetInt32());
        Assert.Equal(6, item.GetProperty("remainingQuantity").GetInt32());
        Assert.Equal(1150m, item.GetProperty("lineAmount").GetDecimal());

        // CSV Export
        var exportResponse = await finance.GetAsync($"/api/dashboard/fo/export?fromDate={today}&toDate={today}");
        exportResponse.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", exportResponse.Content.Headers.ContentType?.MediaType);
        var csv = await exportResponse.Content.ReadAsStringAsync();
        Assert.Contains("PoNo,Status,OrderedAtUtc,SupplierName,CategoryCode,CategoryName,ItemName,OrderedQty,ReceivedQty,RemainingQty,UnitPrice,SubtotalAmount,TaxAmount,ShippingFee,LineAmount", csv);
        Assert.Contains("PartiallyReceived", csv);
        Assert.Contains("STATIONERY", csv);
        Assert.Contains("A4 paper", csv);
    }
}
