using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class QuotationApiTests
{
    private static async Task<HttpClient> Client(RequestApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password = RequestApiFactory.Password });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            json.RootElement.GetProperty("accessToken").GetString());
        return client;
    }

    [Fact]
    public async Task QuoteApproval_RequiresTwoQuotesFinanceCheckAndFinanceDecision()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var procurement = await Client(factory, "procurementofficer");
        using var approver = await Client(factory, "approver");
        using var finance = await Client(factory, "financeofficer");
        using var admin = await Client(factory, "administrator");

        var created = await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Restock office paper", "STATIONERY"));
        var request = (await created.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.NotFound, (await approver.GetAsync(
            $"/api/requests/{request.Id}/quotations/compare")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await procurement.GetAsync(
            $"/api/requests/{request.Id}/quotations")).StatusCode);
        var added = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("A4 paper", 2, request.Version));
        request = (await added.Content.ReadFromJsonAsync<RequestDetail>())!;
        var submitted = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit", new VersionRequest(request.Version));
        request = (await submitted.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.NotFound, (await finance.GetAsync(
            $"/api/requests/{request.Id}/quotations/compare")).StatusCode);
        var approved = await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need", new VersionRequest(request.Version));
        request = (await approved.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.OK, (await procurement.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await finance.GetAsync($"/api/requests/{request.Id}")).StatusCode);

        var supplier1 = (await (await procurement.PostAsJsonAsync("/api/suppliers", new SupplierInput("S1", "Supplier One", null, "STATIONERY")))
            .Content.ReadFromJsonAsync<Supplier>())!;
        var supplier2 = (await (await procurement.PostAsJsonAsync("/api/suppliers", new SupplierInput("S2", "Supplier Two", null, "STATIONERY")))
            .Content.ReadFromJsonAsync<Supplier>())!;
        var supplierSearch = await procurement.GetFromJsonAsync<List<Supplier>>("/api/suppliers?search=supplier%20one");
        Assert.Single(supplierSearch!);
        Assert.Equal(supplier1.Id, supplierSearch![0].Id);
        async Task<(Guid Id, int Version)> AddQuote(Guid supplierId, decimal price, int leadTimeDays)
        {
            var response = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations",
                new QuotationInput(supplierId, "VND", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                    leadTimeDays, 10, 10, [new QuotationLineInput(request.Lines[0].Id, price)], request.Version));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var id = json.RootElement.GetProperty("id").GetGuid();
            request = request with { Version = json.RootElement.GetProperty("version").GetInt32() };
            return (id, request.Version);
        }
        var first = await AddQuote(supplier1.Id, 100, 2);
        Assert.Equal(HttpStatusCode.NotFound, (await finance.GetAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/export-xml")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/submit", new VersionRequest(request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version))).StatusCode);
        var second = await AddQuote(supplier2.Id, 100, 5);
        Assert.Equal(HttpStatusCode.NotFound, (await finance.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        var beforeSend = await finance.GetFromJsonAsync<JsonElement>("/api/requests?status=NeedApproved");
        Assert.Equal(0, beforeSend.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/financial-check", new FinancialCheckInput(request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/submit", new VersionRequest(request.Version))).StatusCode);
        var sent = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations/submit",
            new VersionRequest(request.Version));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var sentBody = await sent.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("QuotationSubmitted", sentBody.GetProperty("status").GetString());
        request = request with { Version = sentBody.GetProperty("version").GetInt32() };
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/export-xml")).StatusCode);
        var financeQueue = await finance.GetFromJsonAsync<JsonElement>("/api/requests?status=QuotationSubmitted");
        Assert.Equal(1, financeQueue.GetProperty("totalCount").GetInt32());
        var history = await procurement.GetFromJsonAsync<JsonElement>($"/api/requests/{request.Id}/history");
        var submission = history.EnumerateArray().Single(x => x.GetProperty("action").GetString() == "QuotationsSubmitted");
        Assert.Equal("procurementofficer", submission.GetProperty("actorId").GetString());
        Assert.Equal("NeedApproved", submission.GetProperty("fromStatus").GetString());
        Assert.Equal("QuotationSubmitted", submission.GetProperty("toStatus").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/submit", new VersionRequest(request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations",
            new QuotationInput(supplier1.Id, "VND", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                2, 0, 0, [new QuotationLineInput(request.Lines[0].Id, 100)], request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await procurement.DeleteAsync(
            $"/api/requests/{request.Id}/quotations/{second.Id}?version={request.Version}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/config/budgets/{DateTime.UtcNow:yyyyMM}",
            new MoneyInput(1000))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/config/approval-limits/approver",
            new MoneyInput(1000))).StatusCode);
        var confirmed = await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/financial-check", new FinancialCheckInput(request.Version));
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        using (var json = JsonDocument.Parse(await confirmed.Content.ReadAsStringAsync()))
            request = request with { Version = json.RootElement.GetProperty("version").GetInt32() };
        Assert.Equal(HttpStatusCode.Forbidden, (await requester.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await approver.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version))).StatusCode);
        var comparison = await approver.GetFromJsonAsync<JsonElement>($"/api/requests/{request.Id}/quotations/compare");
        Assert.Equal(230, comparison.GetProperty("quotations")[0].GetProperty("grandTotal").GetDecimal());
        Assert.Equal(first.Id, comparison.GetProperty("quotations")[0].GetProperty("id").GetGuid());
        var result = await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version));
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{second.Id}/approve", new VersionRequest(request.Version))).StatusCode);
    }

    [Fact]
    public async Task FinancialCheck_ReturnsQuotationForInsufficientBudgetOrApprovalLimit()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var procurement = await Client(factory, "procurementofficer");
        using var finance = await Client(factory, "financeofficer");
        using var admin = await Client(factory, "administrator");

        var request = (await (await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Paper", "STATIONERY")))
            .Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("A4 paper", 2, request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit",
            new VersionRequest(request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need",
            new VersionRequest(request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;

        async Task<Guid> AddQuote(string code)
        {
            var supplier = (await (await procurement.PostAsJsonAsync("/api/suppliers",
                new SupplierInput(code, code, null, "STATIONERY"))).Content.ReadFromJsonAsync<Supplier>())!;
            var result = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations",
                new QuotationInput(supplier.Id, "VND", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                    2, 0, 0, [new QuotationLineInput(request.Lines[0].Id, 100)], request.Version));
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            var body = await result.Content.ReadFromJsonAsync<JsonElement>();
            request = request with { Version = body.GetProperty("version").GetInt32() };
            return body.GetProperty("id").GetGuid();
        }

        var selected = await AddQuote("BUDGET-A");
        await AddQuote("BUDGET-B");
        var sent = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations/submit",
            new VersionRequest(request.Version));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        request = request with { Version = (await sent.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetInt32() };
        var month = DateTime.UtcNow.ToString("yyyyMM");
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/config/budgets/{month}", new MoneyInput(150))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/config/approval-limits/approver", new MoneyInput(500))).StatusCode);
        var budgetReturn = await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{selected}/financial-check", new FinancialCheckInput(request.Version));
        Assert.Equal(HttpStatusCode.OK, budgetReturn.StatusCode);
        var returned = await budgetReturn.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("QuotationReturned", returned.GetProperty("status").GetString());
        Assert.Equal("Insufficient monthly budget.", returned.GetProperty("reason").GetString());
        request = request with { Version = returned.GetProperty("version").GetInt32() };
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{selected}/approve", new VersionRequest(request.Version))).StatusCode);

        var resubmitted = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations/submit",
            new VersionRequest(request.Version));
        Assert.Equal(HttpStatusCode.OK, resubmitted.StatusCode);
        request = request with { Version = (await resubmitted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetInt32() };
        await admin.PutAsJsonAsync($"/api/config/budgets/{month}", new MoneyInput(500));
        await admin.PutAsJsonAsync("/api/config/approval-limits/approver", new MoneyInput(150));
        var limitReturn = await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{selected}/financial-check", new FinancialCheckInput(request.Version));
        Assert.Equal(HttpStatusCode.OK, limitReturn.StatusCode);
        returned = await limitReturn.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("QuotationReturned", returned.GetProperty("status").GetString());
        Assert.Equal("Approval limit exceeded.", returned.GetProperty("reason").GetString());
    }
}
