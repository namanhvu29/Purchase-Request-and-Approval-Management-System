using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using PurchaseRequests.Api;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

/// <summary>
/// Ném lỗi ngay sau khi lệnh ghi vào request_lines đã chạy trong giao dịch, để giả lập lỗi giữa chừng
/// khi lưu: dòng cũ đã bị xóa, dòng mới đã được chèn, nhưng giao dịch chưa commit.
/// </summary>
public sealed class FailOnRequestLinesWrite : DbCommandInterceptor
{
    public bool Enabled { get; set; }

    private void ThrowIfLinesWrite(DbCommand command)
    {
        if (Enabled && command.CommandText.Contains("INSERT INTO \"request_lines\"", StringComparison.Ordinal))
            throw new InvalidOperationException("Simulated failure while saving request lines.");
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        DbDataReader result, CancellationToken cancellationToken = default)
    {
        ThrowIfLinesWrite(command);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        int result, CancellationToken cancellationToken = default)
    {
        ThrowIfLinesWrite(command);
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }
}

public sealed class FailingSaveApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "TestOnly-Category-Password-123!";
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"ssi03-{Guid.NewGuid():N}.db");
    public FailOnRequestLinesWrite Interceptor { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Auth:Issuer", "ssi03-test-api");
        builder.UseSetting("Auth:Audience", "ssi03-test-web");
        builder.UseSetting("Auth:SigningKey", "test-only-signing-key-at-least-32-bytes-long");
        builder.UseSetting("Auth:DemoPassword", Password);
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:PurchaseRequests", $"Data Source={_databasePath}");
        builder.ConfigureServices(services =>
            services.ConfigureDbContext<RequestDbContext>(options => options.AddInterceptors(Interceptor)));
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

public sealed class CategoryChangeTests
{
    [Fact]
    public async Task Changing_category_saves_category_and_all_lines_together()
    {
        using var factory = new FailingSaveApiFactory();
        using var requester = await Client(factory);
        var (request, catalog) = await StationeryDraft(requester);
        var mouse = catalog.Single(x => x.Code == "COMPUTER").Items.Single(x => x.Name == "Mouse");

        var response = await requester.PutAsJsonAsync($"/api/requests/{request.Id}/category",
            new ChangeCategoryRequest("COMPUTER",
                [new CategoryLineInput(null, mouse.Id, 4), new CategoryLineInput("Laptop stand", null, 2)],
                request.Version));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = (await response.Content.ReadFromJsonAsync<RequestDetail>())!;
        Assert.Equal("COMPUTER", changed.CategoryCode);
        Assert.Equal(request.Version + 1, changed.Version);
        Assert.Equal(["Laptop stand", "Mouse"], changed.Lines.Select(x => x.ProductName));
        var history = (await requester.GetFromJsonAsync<List<HistoryResponse>>($"/api/requests/{request.Id}/history"))!;
        Assert.Contains(history, x => x.Action == "CategoryChanged" && x.Reason == "Stationery → Computer Accessories");
    }

    [Fact]
    public async Task Failed_category_change_keeps_previous_category_and_items()
    {
        using var factory = new FailingSaveApiFactory();
        using var requester = await Client(factory);
        var (request, catalog) = await StationeryDraft(requester);
        var mouse = catalog.Single(x => x.Code == "COMPUTER").Items.Single(x => x.Name == "Mouse");
        var paper = catalog.Single(x => x.Code == "STATIONERY").Items.Single(x => x.Name == "A4 paper");
        var change = new ChangeCategoryRequest("COMPUTER",
            [new CategoryLineInput(null, mouse.Id, 4), new CategoryLineInput("Laptop stand", null, 2)], request.Version);

        // 1. Lỗi giữa chừng khi ghi: dòng cũ đã xóa, dòng mới đã chèn trong giao dịch rồi mới lỗi.
        factory.Interceptor.Enabled = true;
        var failed = await requester.PutAsJsonAsync($"/api/requests/{request.Id}/category", change);
        factory.Interceptor.Enabled = false;
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        await AssertUnchanged(requester, request);

        // 2. Dòng thứ hai không hợp lệ (mặt hàng của danh mục cũ): bị từ chối trước khi ghi gì.
        var invalid = await requester.PutAsJsonAsync($"/api/requests/{request.Id}/category",
            change with { Lines = [new CategoryLineInput(null, mouse.Id, 4), new CategoryLineInput(null, paper.Id, 1)] });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        await AssertUnchanged(requester, request);

        // 3. Phiên bản cũ: bị từ chối, không đổi gì.
        var stale = await requester.PutAsJsonAsync($"/api/requests/{request.Id}/category",
            change with { Version = request.Version - 1 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await AssertUnchanged(requester, request);

        // Thử lại với cùng dữ liệu thì thành công.
        var retried = await requester.PutAsJsonAsync($"/api/requests/{request.Id}/category", change);
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
        Assert.Equal("COMPUTER", (await retried.Content.ReadFromJsonAsync<RequestDetail>())!.CategoryCode);
    }

    private static async Task AssertUnchanged(HttpClient client, RequestDetail expected)
    {
        var current = (await client.GetFromJsonAsync<RequestDetail>($"/api/requests/{expected.Id}"))!;
        Assert.Equal(expected.CategoryCode, current.CategoryCode);
        Assert.Equal(expected.Version, current.Version);
        Assert.Equal(expected.Lines, current.Lines);
        var history = (await client.GetFromJsonAsync<List<HistoryResponse>>($"/api/requests/{expected.Id}/history"))!;
        Assert.DoesNotContain(history, x => x.Action == "CategoryChanged");
    }

    /// <summary>Bản nháp Stationery có hai mặt hàng có sẵn và một hàng Other.</summary>
    private static async Task<(RequestDetail Request, List<CategoryResponse> Catalog)> StationeryDraft(HttpClient client)
    {
        var catalog = (await client.GetFromJsonAsync<List<CategoryResponse>>("/api/catalog/categories"))!;
        var stationery = catalog.Single(x => x.Code == "STATIONERY").Items;
        var request = (await (await client.PostAsJsonAsync("/api/requests", new CreateRequest("Desk supplies", "STATIONERY")))
            .Content.ReadFromJsonAsync<RequestDetail>())!;
        foreach (var line in new[]
        {
            new LineRequest(null, 5, 0, stationery.Single(x => x.Name == "A4 paper").Id),
            new LineRequest(null, 10, 0, stationery.Single(x => x.Name == "Ballpoint pen").Id),
            new LineRequest("Desk organizer", 2, 0),
        })
        {
            var added = await client.PostAsJsonAsync($"/api/requests/{request.Id}/lines", line with { Version = request.Version });
            Assert.Equal(HttpStatusCode.Created, added.StatusCode);
            request = (await added.Content.ReadFromJsonAsync<RequestDetail>())!;
        }
        Assert.Equal(3, request.Lines.Count);
        return (request, catalog);
    }

    private static async Task<HttpClient> Client(FailingSaveApiFactory factory)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("requester", FailingSaveApiFactory.Password));
        login.EnsureSuccessStatusCode();
        var result = (await login.Content.ReadFromJsonAsync<LoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.AccessToken);
        return client;
    }
}
