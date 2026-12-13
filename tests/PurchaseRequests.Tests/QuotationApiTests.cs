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
    public async Task QuoteApproval_RequiresTwoQuotesFinanceAndOriginalApprover()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var procurement = await Client(factory, "procurementofficer");
        using var approver = await Client(factory, "approver");
        using var finance = await Client(factory, "financeofficer");
        using var admin = await Client(factory, "administrator");

        var created = await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Restock office paper"));
        var request = (await created.Content.ReadFromJsonAsync<RequestDetail>())!;
        var added = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("A4 paper", 2, request.Version));
        request = (await added.Content.ReadFromJsonAsync<RequestDetail>())!;
        var submitted = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit", new VersionRequest(request.Version));
        request = (await submitted.Content.ReadFromJsonAsync<RequestDetail>())!;
        var approved = await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need", new VersionRequest(request.Version));
        request = (await approved.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.OK, (await procurement.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/requests/{request.Id}")).StatusCode);

        var supplier1 = (await (await procurement.PostAsJsonAsync("/api/suppliers", new SupplierInput("S1", "Supplier One", null)))
            .Content.ReadFromJsonAsync<Supplier>())!;
        var supplier2 = (await (await procurement.PostAsJsonAsync("/api/suppliers", new SupplierInput("S2", "Supplier Two", null)))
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
        Assert.Equal(HttpStatusCode.Conflict, (await approver.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version))).StatusCode);
        var second = await AddQuote(supplier2.Id, 100, 5);
        Assert.Equal(HttpStatusCode.Conflict, (await approver.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version))).StatusCode);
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
        var comparison = await approver.GetFromJsonAsync<JsonElement>($"/api/requests/{request.Id}/quotations/compare");
        Assert.Equal(230, comparison.GetProperty("quotations")[0].GetProperty("grandTotal").GetDecimal());
        Assert.Equal(first.Id, comparison.GetProperty("quotations")[0].GetProperty("id").GetGuid());
        var result = await approver.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{first.Id}/approve", new VersionRequest(request.Version));
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await approver.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{second.Id}/approve", new VersionRequest(request.Version))).StatusCode);
    }
}
