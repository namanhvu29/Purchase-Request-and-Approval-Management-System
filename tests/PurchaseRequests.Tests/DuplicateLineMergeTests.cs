using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

/// <summary>
/// Thêm lại cùng một mặt hàng thì backend gộp thành một dòng và cộng số lượng: mặt hàng có sẵn so theo mã,
/// hàng Other chỉ so với hàng Other theo tên đã bỏ khoảng trắng thừa và không phân biệt hoa/thường.
/// </summary>
public sealed class DuplicateLineMergeTests
{
    private static async Task<HttpClient> Client(RequestApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username, password = RequestApiFactory.Password });
        login.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            json.RootElement.GetProperty("accessToken").GetString());
        return client;
    }

    private static async Task<RequestDetail> Read(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<RequestDetail>())!;
    }

    private static async Task<(RequestDetail Request, int InkId)> PrintingDraft(HttpClient client)
    {
        var catalog = (await client.GetFromJsonAsync<List<CategoryResponse>>("/api/catalog/categories"))!;
        var ink = catalog.Single(x => x.Code == "PRINTING").Items.Single(x => x.Name == "Ink cartridge");
        var request = await Read(await client.PostAsJsonAsync("/api/requests", new CreateRequest("Printer refill", "PRINTING")));
        return (request, ink.Id);
    }

    private static async Task<RequestDetail> AddLine(HttpClient client, RequestDetail request, string? name, int? itemId, int quantity) =>
        await Read(await client.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest(name, quantity, request.Version, itemId)));

    [Fact]
    public async Task Adding_the_same_catalog_item_again_adds_to_its_quantity()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        var (request, inkId) = await PrintingDraft(requester);

        request = await AddLine(requester, request, null, inkId, 5);
        var firstLineId = request.Lines.Single().Id;
        request = await AddLine(requester, request, null, inkId, 3);

        var line = Assert.Single(request.Lines);
        Assert.Equal(firstLineId, line.Id);
        Assert.Equal(("Ink cartridge", inkId, 8), (line.ProductName, line.CatalogItemId, line.Quantity));
        var saved = (await requester.GetFromJsonAsync<RequestDetail>($"/api/requests/{request.Id}"))!;
        Assert.Equal(8, Assert.Single(saved.Lines).Quantity);
    }

    [Fact]
    public async Task Other_items_merge_by_trimmed_case_insensitive_name_but_never_with_catalog_items()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        var (request, inkId) = await PrintingDraft(requester);

        request = await AddLine(requester, request, "  Plant   pot ", null, 2);
        request = await AddLine(requester, request, "plant POT", null, 1);
        request = await AddLine(requester, request, null, inkId, 4);
        request = await AddLine(requester, request, "Ink cartridge", null, 1);

        Assert.Equal(3, request.Lines.Count);
        var plant = request.Lines.Single(x => x.CatalogItemId is null && x.ProductName.Contains("pot", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(("Plant pot", 3), (plant.ProductName, plant.Quantity));
        Assert.Equal(4, request.Lines.Single(x => x.CatalogItemId == inkId).Quantity);
        Assert.Equal(1, request.Lines.Single(x => x.CatalogItemId is null && x.ProductName == "Ink cartridge").Quantity);
    }

    [Fact]
    public async Task Editing_a_line_into_an_existing_item_merges_into_that_line()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        var (request, inkId) = await PrintingDraft(requester);
        request = await AddLine(requester, request, null, inkId, 5);
        var inkLine = request.Lines.Single();
        request = await AddLine(requester, request, "Toner refill", null, 3);
        var otherLine = request.Lines.Single(x => x.Id != inkLine.Id);

        request = await Read(await requester.PatchAsJsonAsync($"/api/requests/{request.Id}/lines/{otherLine.Id}",
            new LineRequest(null, 3, request.Version, inkId)));

        var line = Assert.Single(request.Lines);
        Assert.Equal((inkLine.Id, 8), (line.Id, line.Quantity));
    }

    [Fact]
    public async Task Replacing_all_lines_merges_duplicates_and_records_lines_replaced_when_category_is_unchanged()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        var (request, inkId) = await PrintingDraft(requester);
        request = await AddLine(requester, request, null, inkId, 1);

        request = await Read(await requester.PutAsJsonAsync($"/api/requests/{request.Id}/category",
            new ChangeCategoryRequest("PRINTING",
                [new CategoryLineInput(null, inkId, 5), new CategoryLineInput(null, inkId, 3),
                 new CategoryLineInput("Desk  lamp", null, 1), new CategoryLineInput("desk lamp ", null, 2)],
                request.Version)));

        Assert.Equal(2, request.Lines.Count);
        Assert.Equal(8, request.Lines.Single(x => x.CatalogItemId == inkId).Quantity);
        Assert.Equal(("Desk lamp", 3), request.Lines.Where(x => x.CatalogItemId is null).Select(x => (x.ProductName, x.Quantity)).Single());
        var history = (await requester.GetFromJsonAsync<List<HistoryResponse>>($"/api/requests/{request.Id}/history"))!;
        Assert.Equal("LinesReplaced", history[^1].Action);
        Assert.DoesNotContain(history, x => x.Action == "CategoryChanged");
    }

    [Fact]
    public async Task Combined_quantity_over_the_limit_is_rejected_and_nothing_changes()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        var (request, inkId) = await PrintingDraft(requester);
        request = await AddLine(requester, request, null, inkId, int.MaxValue);

        var tooMany = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest(null, 1, request.Version, inkId));

        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        var saved = (await requester.GetFromJsonAsync<RequestDetail>($"/api/requests/{request.Id}"))!;
        Assert.Equal((request.Version, int.MaxValue), (saved.Version, Assert.Single(saved.Lines).Quantity));
    }

    [Fact]
    public async Task Merged_line_reaches_procurement_as_one_line_that_takes_one_unit_price()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var procurement = await Client(factory, "procurementofficer");
        var (request, inkId) = await PrintingDraft(requester);
        request = await AddLine(requester, request, null, inkId, 5);
        request = await AddLine(requester, request, null, inkId, 3);
        request = await Read(await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit", new VersionRequest(request.Version)));
        request = await Read(await approver.PostAsJsonAsync($"/api/requests/{request.Id}/approve-need", new VersionRequest(request.Version)));

        var seen = (await procurement.GetFromJsonAsync<RequestDetail>($"/api/requests/{request.Id}"))!;
        var line = Assert.Single(seen.Lines);
        Assert.Equal(("Ink cartridge", 8), (line.ProductName, line.Quantity));

        var suppliers = (await procurement.GetFromJsonAsync<JsonElement>("/api/suppliers"));
        var supplierId = suppliers.EnumerateArray().First(x => x.GetProperty("categoryCode").GetString() == "PRINTING")
            .GetProperty("id").GetGuid();
        var quote = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations", new
        {
            supplierId, currency = "VND", validUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            leadTimeDays = 3, shippingFee = 0m, taxRate = 0m,
            lines = new[] { new { requestLineId = line.Id, unitPrice = 120_000m } }, version = seen.Version
        });
        Assert.True(quote.IsSuccessStatusCode, await quote.Content.ReadAsStringAsync());
    }
}
