using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PurchaseRequests.Api.Orders;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class OrderFlowTests
{
    static async Task<HttpClient> Client(RequestApiFactory factory, string username)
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

    static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task QuotationRejection_IsTerminalAndRequiresFinance()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var finance = await Client(factory, "financeofficer");
        using var procurement = await Client(factory, "procurementofficer");
        var request = (await (await requester.PostAsJsonAsync("/api/requests",
            new CreateRequest("Pens", "STATIONERY"))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("Pen", 2, request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit",
            new VersionRequest(request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need",
            new VersionRequest(request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/reject",
            new DecisionRequest("No longer needed", request.Version))).StatusCode);
        foreach (var code in new[] { "REJECT-A", "REJECT-B" })
        {
            var supplier = await Json(await procurement.PostAsJsonAsync("/api/suppliers",
                new SupplierInput(code, code, null, "STATIONERY")));
            var quotation = await Json(await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations",
                new QuotationInput(supplier.GetProperty("id").GetGuid(), "VND",
                    DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), 2, 0, 0,
                    [new QuotationLineInput(request.Lines[0].Id, 100)], request.Version)));
            request = request with { Version = quotation.GetProperty("version").GetInt32() };
        }
        var sent = await Json(await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations/submit",
            new VersionRequest(request.Version)));
        request = request with { Version = sent.GetProperty("version").GetInt32() };
        Assert.Equal(HttpStatusCode.Forbidden, (await requester.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/reject",
            new DecisionRequest("No longer needed", request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await approver.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/reject",
            new DecisionRequest("No longer needed", request.Version))).StatusCode);
        var rejected = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/reject",
            new DecisionRequest("No longer needed", request.Version)));
        Assert.Equal("Rejected", rejected.GetProperty("status").GetString());
        var poList = await procurement.GetFromJsonAsync<JsonElement>("/api/requests?status=Rejected");
        Assert.Equal(1, poList.GetProperty("totalCount").GetInt32());
        Assert.Equal(request.Id, poList.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await procurement.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await procurement.GetAsync($"/api/requests/{request.Id}/quotations")).StatusCode);
        var poHistory = await procurement.GetFromJsonAsync<List<HistoryResponse>>($"/api/requests/{request.Id}/history");
        Assert.Contains(poHistory!, x => x.Action == "QuotationsRejected" &&
            x.ActorId == "financeofficer" && x.Reason == "No longer needed");
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/submit",
            new VersionRequest(rejected.GetProperty("version").GetInt32()))).StatusCode);
    }

    [Fact]
    public async Task FullFlow_RejectsWrongAndExcessItems_ClosesOnlyAfterHandoverAndTransfer()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var procurement = await Client(factory, "procurementofficer");
        using var finance = await Client(factory, "financeofficer");
        using var admin = await Client(factory, "administrator");

        var request = (await (await requester.PostAsJsonAsync("/api/requests",
            new CreateRequest("Office paper", "STATIONERY"))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("A4 paper", 5, request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit",
            new VersionRequest(request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;
        request = (await (await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need",
            new VersionRequest(request.Version))).Content.ReadFromJsonAsync<RequestDetail>())!;

        var supplier1 = await Json(await procurement.PostAsJsonAsync("/api/suppliers", new SupplierInput("ORDER-A", "Paper A", null, "STATIONERY")));
        var supplier2 = await Json(await procurement.PostAsJsonAsync("/api/suppliers", new SupplierInput("ORDER-B", "Paper B", null, "STATIONERY")));
        async Task<Guid> AddQuote(Guid supplierId, decimal price)
        {
            var result = await Json(await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations",
                new QuotationInput(supplierId, "VND", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
                    2, 0, 0, [new QuotationLineInput(request.Lines[0].Id, price)], request.Version)));
            request = request with { Version = result.GetProperty("version").GetInt32() };
            return result.GetProperty("id").GetGuid();
        }
        var selected = await AddQuote(supplier1.GetProperty("id").GetGuid(), 100);
        await AddQuote(supplier2.GetProperty("id").GetGuid(), 120);
        var sent = await Json(await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/submit", new VersionRequest(request.Version)));
        Assert.Equal("QuotationSubmitted", sent.GetProperty("status").GetString());
        request = request with { Version = sent.GetProperty("version").GetInt32() };
        var returned = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/return",
            new DecisionRequest("Revise delivery terms", request.Version)));
        Assert.Equal("QuotationReturned", returned.GetProperty("status").GetString());
        request = request with { Version = returned.GetProperty("version").GetInt32() };
        // Finance vẫn xem được đề xuất mình đã trả lại (chỉ đọc) để theo dõi.
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync($"/api/requests/{request.Id}/quotations")).StatusCode);
        var financeReturned = await finance.GetFromJsonAsync<JsonElement>("/api/requests?status=QuotationReturned");
        Assert.Equal(1, financeReturned.GetProperty("totalCount").GetInt32());
        var financeHistory = await finance.GetFromJsonAsync<List<HistoryResponse>>($"/api/requests/{request.Id}/history");
        Assert.Contains(financeHistory!, x => x.Action == "QuotationsReturned" && x.Reason == "Revise delivery terms");
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{selected}/approve",
            new VersionRequest(request.Version))).StatusCode);
        var resubmitted = await Json(await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/submit", new VersionRequest(request.Version)));
        Assert.Equal("QuotationSubmitted", resubmitted.GetProperty("status").GetString());
        request = request with { Version = resubmitted.GetProperty("version").GetInt32() };
        await Json(await admin.PutAsJsonAsync($"/api/config/budgets/{DateTime.UtcNow:yyyyMM}", new MoneyInput(1000)));
        await Json(await admin.PutAsJsonAsync("/api/config/approval-limits/approver", new MoneyInput(1000)));
        var confirmed = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{selected}/financial-check", new FinancialCheckInput(request.Version)));
        var version = confirmed.GetProperty("version").GetInt32();
        var quoteApproved = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/quotations/{selected}/approve", new VersionRequest(version)));
        version = quoteApproved.GetProperty("version").GetInt32();

        Assert.Equal(HttpStatusCode.Forbidden, (await requester.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order", new VersionRequest(version))).StatusCode);
        var order = await Json(await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order", new VersionRequest(version)));
        version = order.GetProperty("version").GetInt32();
        var orderLine = order.GetProperty("lines")[0].GetProperty("id").GetGuid();
        Assert.Equal(500, order.GetProperty("grandTotal").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, (await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order", new VersionRequest(version))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(Guid.NewGuid(), 1)], version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 6)], version))).StatusCode);

        var partial = await Json(await finance.PostAsJsonAsync($"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 2)], version)));
        Assert.Equal("PartiallyReceived", partial.GetProperty("status").GetString());
        var previousVersion = version;
        version = partial.GetProperty("version").GetInt32();
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 4)], version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 1)], previousVersion))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await procurement.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 1)], version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/handover", new NoteInput("Too early", version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/close", new VersionRequest(version))).StatusCode);
        var complete = await Json(await finance.PostAsJsonAsync($"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 3)], version)));
        Assert.Equal("Received", complete.GetProperty("status").GetString());
        version = complete.GetProperty("version").GetInt32();
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/close", new VersionRequest(version))).StatusCode);
        var handover = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/handover", new NoteInput("Signed", version)));
        version = handover.GetProperty("version").GetInt32();
        var transferred = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/document-transfer", new NoteInput("Sent to finance", version)));
        version = transferred.GetProperty("version").GetInt32();
        var closed = await Json(await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/close", new VersionRequest(version)));
        Assert.Equal("Closed", closed.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await finance.PostAsJsonAsync(
            $"/api/requests/{request.Id}/order/receipts",
            new ReceiptInput([new ReceiptLineInput(orderLine, 1)], closed.GetProperty("version").GetInt32()))).StatusCode);
    }
}
