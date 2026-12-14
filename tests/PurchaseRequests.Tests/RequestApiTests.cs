using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using PurchaseRequests.Api;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class RequestApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "TestOnly-Request-Password-123!";
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"ssi03-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Auth:Issuer", "ssi03-test-api");
        builder.UseSetting("Auth:Audience", "ssi03-test-web");
        builder.UseSetting("Auth:SigningKey", "test-only-signing-key-at-least-32-bytes-long");
        builder.UseSetting("Auth:DemoPassword", Password);
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:PurchaseRequests", $"Data Source={_databasePath}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        SqliteConnection.ClearAllPools();
        if (File.Exists(_databasePath))
        {
            try { File.Delete(_databasePath); } catch (IOException) { }
        }
    }
}

public sealed class RequestApiTests
{
    [Fact]
    public async Task ReturnedRequest_CanBeEditedResubmittedAndApproved_WithHistory()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");

        var created = await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Bổ sung giấy", "STATIONERY"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var request = (await created.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal("Draft", request.Status);
        Assert.Empty(request.Lines);

        var lineAdded = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("Giấy A4", 5, request.Version));
        Assert.Equal(HttpStatusCode.Created, lineAdded.StatusCode);
        request = (await lineAdded.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Single(request.Lines);

        request = await PostVersion(requester, request, "submit");
        Assert.Equal("Submitted", request.Status);
        var returned = await approver.PostAsJsonAsync($"/api/requests/{request.Id}/return",
            new DecisionRequest("Sửa số lượng", request.Version));
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        request = (await returned.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal("Returned", request.Status);

        var edited = await requester.PatchAsJsonAsync($"/api/requests/{request.Id}/lines/{request.Lines[0].Id}",
            new LineRequest("Giấy A4", 6, request.Version));
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        request = (await edited.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(6, request.Lines[0].Quantity);

        request = await PostVersion(requester, request, "submit");
        request = await PostVersion(approver, request, "approve-need");
        Assert.Equal("NeedApproved", request.Status);

        var history = await requester.GetFromJsonAsync<List<HistoryResponse>>($"/api/requests/{request.Id}/history");
        Assert.NotNull(history);
        Assert.Equal(new[] { "Created", "LineAdded", "Submitted", "Returned", "LineEdited", "Submitted", "NeedApproved" },
            history.Select(x => x.Action));
        Assert.Equal("Sửa số lượng", history[3].Reason);
        Assert.Contains("\"Quantity\":6", history[4].SnapshotJson);
    }

    [Fact]
    public async Task InvalidOwnershipStatesAndSelfApproval_AreBlocked()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var procurement = await Client(factory, "procurementofficer");
        using var admin = await Client(factory, "administrator");

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.PostAsJsonAsync("/api/requests", new CreateRequest("Admin request", "STATIONERY"))).StatusCode);
        var created = await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Văn phòng phẩm", "STATIONERY"));
        var request = (await created.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.Conflict,
            (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit", new VersionRequest(request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines", new LineRequest("Giấy", 0, request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await approver.PatchAsJsonAsync($"/api/requests/{request.Id}", new EditRequest("Sửa", request.Version))).StatusCode);

        var added = await requester.PostAsJsonAsync($"/api/requests/{request.Id}/lines",
            new LineRequest("Giấy", 1, request.Version));
        request = (await added.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal(HttpStatusCode.Conflict,
            (await requester.PatchAsJsonAsync($"/api/requests/{request.Id}", new EditRequest("Sửa", 1))).StatusCode);
        request = await PostVersion(requester, request, "submit");
        Assert.Equal(HttpStatusCode.Conflict,
            (await requester.PatchAsJsonAsync($"/api/requests/{request.Id}", new EditRequest("Sửa", request.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await approver.PostAsJsonAsync($"/api/requests/{request.Id}/reject", new DecisionRequest("", request.Version))).StatusCode);

        var rejected = await approver.PostAsJsonAsync($"/api/requests/{request.Id}/reject",
            new DecisionRequest("Không cần mua", request.Version));
        request = (await rejected.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal("Rejected", request.Status);
        Assert.Equal(HttpStatusCode.NotFound, (await procurement.GetAsync($"/api/requests/{request.Id}")).StatusCode);
        var poRejectedList = await procurement.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/requests?status=Rejected");
        Assert.Equal(0, poRejectedList.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,
            (await requester.PostAsJsonAsync($"/api/requests/{request.Id}/submit", new VersionRequest(request.Version))).StatusCode);

        var own = await approver.PostAsJsonAsync("/api/requests", new CreateRequest("Tự lập", "STATIONERY"));
        var ownRequest = (await own.Content.ReadFromJsonAsync<RequestDetail>())!;
        var ownLine = await approver.PostAsJsonAsync($"/api/requests/{ownRequest.Id}/lines",
            new LineRequest("Bút", 2, ownRequest.Version));
        ownRequest = (await ownLine.Content.ReadFromJsonAsync<RequestDetail>())!;
        ownRequest = await PostVersion(approver, ownRequest, "submit");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await approver.PostAsJsonAsync($"/api/requests/{ownRequest.Id}/approve-need",
                new VersionRequest(ownRequest.Version))).StatusCode);
    }

    [Fact]
    public async Task ListVisibilityAndSoftDelete_PreserveOwnershipAndHideDrafts()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        using var finance = await Client(factory, "financeofficer");

        var draftResponse = await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Bút cho phòng", "STATIONERY"));
        var draft = (await draftResponse.Content.ReadFromJsonAsync<RequestDetail>())!;
        var hidden = await approver.GetAsync($"/api/requests/{draft.Id}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.Equal("application/problem+json", hidden.Content.Headers.ContentType?.MediaType);
        var missingProblem = await hidden.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal("Resource not found.", missingProblem.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await finance.GetAsync($"/api/requests/{draft.Id}")).StatusCode);

        var list = await approver.GetFromJsonAsync<PagedRequests>("/api/requests?page=1&pageSize=20");
        Assert.NotNull(list);
        Assert.Equal(0, list.TotalCount);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.GetAsync("/api/requests?page=0")).StatusCode);

        var deleted = await requester.DeleteAsync($"/api/requests/{draft.Id}?version={draft.Version}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await requester.GetAsync($"/api/requests/{draft.Id}")).StatusCode);

        var newResponse = await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Giấy cho phòng", "STATIONERY"));
        var current = (await newResponse.Content.ReadFromJsonAsync<RequestDetail>())!;
        var lineResponse = await requester.PostAsJsonAsync($"/api/requests/{current.Id}/lines",
            new LineRequest("Giấy A4", 2, current.Version));
        current = (await lineResponse.Content.ReadFromJsonAsync<RequestDetail>())!;
        current = await PostVersion(requester, current, "submit");

        list = await approver.GetFromJsonAsync<PagedRequests>("/api/requests?status=Submitted");
        Assert.NotNull(list);
        Assert.Equal(1, list.TotalCount);
        Assert.Equal(current.Id, list.Items[0].Id);
        Assert.Equal(HttpStatusCode.OK, (await approver.GetAsync($"/api/requests/{current.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await finance.GetAsync($"/api/requests/{current.Id}")).StatusCode);
    }

    [Fact]
    public async Task RequestList_SearchSortAndPage_StayWithinVisibleRequests()
    {
        using var factory = new RequestApiFactory();
        using var requester = await Client(factory, "requester");
        using var approver = await Client(factory, "approver");
        var first = (await (await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Paper restock", "STATIONERY")))
            .Content.ReadFromJsonAsync<RequestDetail>())!;
        var second = (await (await requester.PostAsJsonAsync("/api/requests", new CreateRequest("Pen restock", "STATIONERY")))
            .Content.ReadFromJsonAsync<RequestDetail>())!;
        var listed = await requester.GetFromJsonAsync<PagedRequests>("/api/requests?search=paper&pageSize=1&sortBy=reason&sortDirection=asc");
        Assert.Equal(1, listed!.TotalCount);
        Assert.Equal(first.Id, listed.Items[0].Id);
        Assert.Empty((await approver.GetFromJsonAsync<PagedRequests>("/api/requests?search=paper"))!.Items);
        listed = await requester.GetFromJsonAsync<PagedRequests>("/api/requests?page=2&pageSize=1&sortBy=reason&sortDirection=asc");
        Assert.Equal(2, listed!.TotalCount);
        Assert.Equal(second.Id, listed.Items[0].Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.GetAsync("/api/requests?sortBy=unknown")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.GetAsync("/api/requests?pageSize=101")).StatusCode);
        var malformedPage = await requester.GetAsync("/api/requests?page=abc");
        Assert.Equal(HttpStatusCode.BadRequest, malformedPage.StatusCode);
        Assert.Equal("application/problem+json", malformedPage.Content.Headers.ContentType?.MediaType);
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

    private static async Task<RequestDetail> PostVersion(HttpClient client, RequestDetail request, string action)
    {
        var response = await client.PostAsJsonAsync($"/api/requests/{request.Id}/{action}", new VersionRequest(request.Version));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RequestDetail>())!;
    }
}

public sealed record PagedRequests(List<RequestSummary> Items, int Page, int PageSize, int TotalCount);
