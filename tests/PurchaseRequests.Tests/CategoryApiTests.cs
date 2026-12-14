using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PurchaseRequests.Api;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class CategoryApiTests
{
    [Fact]
    public async Task Catalog_lists_categories_with_their_items_and_other_last()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");

        var categories = (await requester.GetFromJsonAsync<List<CategoryResponse>>("/api/catalog/categories"))!;

        Assert.Equal(7, categories.Count);
        var other = categories[^1];
        Assert.Equal(ProductCatalog.OtherCode, other.Code);
        Assert.True(other.IsOther);
        Assert.Empty(other.Items);
        var computer = categories.Single(x => x.Code == "COMPUTER");
        Assert.Contains(computer.Items, x => x.Name == "Keyboard");
        Assert.DoesNotContain(computer.Items, x => x.Name == "Laptop stand");
    }

    [Fact]
    public async Task Request_category_is_required_and_items_must_belong_to_it()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        var catalog = (await requester.GetFromJsonAsync<List<CategoryResponse>>("/api/catalog/categories"))!;
        var keyboard = catalog.Single(x => x.Code == "COMPUTER").Items.Single(x => x.Name == "Keyboard");
        var paper = catalog.Single(x => x.Code == "STATIONERY").Items.Single(x => x.Name == "A4 paper");

        Assert.Equal(HttpStatusCode.BadRequest,
            (await requester.PostAsJsonAsync("/api/requests", new CreateRequest("No category", null))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Bad category", "TOYS"))).StatusCode);

        var request = await Create(requester, "Laptop gear", "COMPUTER");
        Assert.Equal("Computer Accessories", request.CategoryName);

        // Mặt hàng có sẵn: tên lấy từ danh mục, không lấy từ ô nhập.
        request = await AddLine(requester, request, new LineRequest("ignored", 2, request.Version, keyboard.Id));
        var keyboardLine = request.Lines.Single();
        Assert.Equal("Keyboard", keyboardLine.ProductName);
        Assert.Equal(keyboard.Id, keyboardLine.CatalogItemId);

        // Mặt hàng của danh mục khác bị từ chối.
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest(null, 1, request.Version, paper.Id))).StatusCode);

        // Hàng Other trong danh mục cụ thể: tự nhập tên, đề xuất vẫn thuộc Computer Accessories.
        request = await AddLine(requester, request, new LineRequest("Laptop stand", 1, request.Version));
        Assert.Equal("COMPUTER", request.CategoryCode);
        Assert.Contains(request.Lines, x => x.ProductName == "Laptop stand" && x.CatalogItemId == null);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("  ", 1, request.Version))).StatusCode);

        // Đổi danh mục khi còn mặt hàng có sẵn của danh mục cũ bị chặn; bỏ dòng đó rồi mới đổi được.
        Assert.Equal(HttpStatusCode.Conflict, (await requester.PatchAsJsonAsync($"/api/requests/{request.Id}",
            new EditRequest(request.Reason, request.Version, "STATIONERY"))).StatusCode);
        var deleted = await requester.DeleteAsync(
            $"/api/requests/{request.Id}/lines/{keyboardLine.Id}?version={request.Version}");
        request = (await deleted.Content.ReadFromJsonAsync<RequestDetail>())!;
        var changed = await requester.PatchAsJsonAsync($"/api/requests/{request.Id}",
            new EditRequest(request.Reason, request.Version, "STATIONERY"));
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal("STATIONERY", (await changed.Content.ReadFromJsonAsync<RequestDetail>())!.CategoryCode);

        // Danh mục Other: chỉ có hàng tự nhập.
        var other = await Create(requester, "Odd items", ProductCatalog.OtherCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.PostAsJsonAsync($"/api/requests/{other.Id}/lines",
            new LineRequest(null, 1, other.Version, keyboard.Id))).StatusCode);
        other = await AddLine(requester, other, new LineRequest("Plant pot", 3, other.Version));
        Assert.Equal("Plant pot", other.Lines.Single().ProductName);

        var listed = (await requester.GetFromJsonAsync<PagedRequests>("/api/requests"))!;
        Assert.Contains(listed.Items, x => x.Id == other.Id && x.CategoryName == "Other");
    }

    [Fact]
    public async Task Suppliers_are_filtered_by_category_and_quotes_must_match_it()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var procurement = await Client(factory, "procurementofficer");

        foreach (var category in ProductCatalog.Categories)
        {
            var suppliers = (await procurement.GetFromJsonAsync<List<Supplier>>(
                $"/api/suppliers?category={category.Code}"))!;
            Assert.InRange(suppliers.Count, 3, 5);
            Assert.All(suppliers, x => Assert.Equal(category.Code, x.CategoryCode));
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await procurement.GetAsync("/api/suppliers?category=TOYS")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await procurement.PostAsJsonAsync("/api/suppliers",
            new SupplierInput("NO-CAT", "No category", null, null))).StatusCode);

        var request = await Create(requester, "Ink for printers", "PRINTING");
        request = await AddLine(requester, request, new LineRequest("Toner", 2, request.Version));
        request = await Post(requester, request, "submit");
        request = await Post(approver, request, "approve-need");

        var printing = (await procurement.GetFromJsonAsync<List<Supplier>>("/api/suppliers?category=PRINTING"))!;
        var furniture = (await procurement.GetFromJsonAsync<List<Supplier>>("/api/suppliers?category=FURNITURE"))!;
        QuotationInput Quote(Guid supplierId) => new(supplierId, "VND",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), 3, 0, 10,
            [new QuotationLineInput(request.Lines[0].Id, 250_000)], request.Version);

        var wrong = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations", Quote(furniture[0].Id));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        var right = await procurement.PostAsJsonAsync($"/api/requests/{request.Id}/quotations", Quote(printing[0].Id));
        Assert.Equal(HttpStatusCode.Created, right.StatusCode);
    }

    private static async Task<RequestDetail> Create(HttpClient client, string reason, string category)
    {
        var response = await client.PostAsJsonAsync("/api/requests", new CreateRequest(reason, category));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RequestDetail>())!;
    }

    private static async Task<RequestDetail> AddLine(HttpClient client, RequestDetail request, LineRequest line)
    {
        var response = await client.PostAsJsonAsync($"/api/requests/{request.Id}/lines", line);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RequestDetail>())!;
    }

    private static async Task<RequestDetail> Post(HttpClient client, RequestDetail request, string action)
    {
        var response = await client.PostAsJsonAsync($"/api/requests/{request.Id}/{action}", new VersionRequest(request.Version));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RequestDetail>())!;
    }

    private static async Task<HttpClient> Client(RequestApiFactory factory, string username)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, RequestApiFactory.Password));
        login.EnsureSuccessStatusCode();
        var result = (await login.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.AccessToken);
        return client;
    }
}
