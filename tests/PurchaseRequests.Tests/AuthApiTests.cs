using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.Sqlite;
using PurchaseRequests.Api;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    public const string TestPassword = "TestOnly-Password-123!";
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"ssi03-auth-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Auth:Issuer", "ssi03-test-api");
        builder.UseSetting("Auth:Audience", "ssi03-test-web");
        builder.UseSetting("Auth:SigningKey", "test-only-signing-key-at-least-32-bytes-long");
        builder.UseSetting("Auth:TokenLifetimeMinutes", "30");
        builder.UseSetting("Auth:DemoPassword", TestPassword);
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:PurchaseRequests", $"Data Source={_databasePath}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        SqliteConnection.ClearAllPools();
        if (File.Exists(_databasePath)) File.Delete(_databasePath);
    }
}

public sealed class AuthApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_ReturnsOkWithoutAuth()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerUiAndOpenApi_DescribeBearerProtectedOperations()
    {
        var ui = await _client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
        Assert.Contains("text/html", ui.Content.Headers.ContentType?.ToString());
        var document = await _client.GetFromJsonAsync<System.Text.Json.JsonElement>("/openapi/v1.json");
        Assert.True(document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
        Assert.True(document.GetProperty("paths").GetProperty("/api/auth/me").GetProperty("get")
            .TryGetProperty("security", out _));
        Assert.False(document.GetProperty("paths").GetProperty("/api/auth/login").GetProperty("post")
            .TryGetProperty("security", out _));
        var paths = document.GetProperty("paths");
        var create = paths.GetProperty("/api/requests").GetProperty("post");
        Assert.True(create.GetProperty("requestBody").GetProperty("content").TryGetProperty("application/json", out _));
        Assert.True(create.GetProperty("responses").TryGetProperty("201", out _));
        Assert.False(create.GetProperty("responses").TryGetProperty("200", out _));
        foreach (var status in new[] { "400", "401", "403", "409" })
            Assert.True(create.GetProperty("responses").TryGetProperty(status, out _));
        Assert.True(create.GetProperty("responses").GetProperty("409").GetProperty("content")
            .TryGetProperty("application/problem+json", out _));
        Assert.True(create.GetProperty("responses").GetProperty("201").GetProperty("content")
            .TryGetProperty("application/json", out _));
        var listParameters = paths.GetProperty("/api/requests").GetProperty("get")
            .GetProperty("parameters").EnumerateArray().ToArray();
        Assert.Contains(listParameters, parameter => parameter.GetProperty("name").GetString() == "pageSize" &&
            parameter.GetProperty("description").GetString()!.Contains("1–100"));
        Assert.True(paths.GetProperty("/api/requests/{id}").GetProperty("delete")
            .GetProperty("responses").TryGetProperty("204", out _));
        Assert.True(paths.GetProperty("/api/requests/{requestId}/order").GetProperty("post")
            .GetProperty("responses").TryGetProperty("201", out _));
        Assert.True(paths.GetProperty("/api/auth/login").GetProperty("post")
            .GetProperty("responses").TryGetProperty("401", out _));
        foreach (var path in paths.EnumerateObject())
        foreach (var method in path.Value.EnumerateObject())
        {
            if (method.Name is not ("get" or "post" or "put" or "patch" or "delete")) continue;
            var responses = method.Value.GetProperty("responses");
            Assert.False(responses.TryGetProperty("default", out _));
            foreach (var response in responses.EnumerateObject())
                Assert.NotEqual("OK", response.Value.GetProperty("description").GetString());
        }
    }

    [Theory]
    [InlineData("requester", "Requester")]
    [InlineData("approver", "Approver")]
    [InlineData("procurementofficer", "ProcurementOfficer")]
    [InlineData("financeofficer", "FinanceOfficer")]
    [InlineData("administrator", "Administrator")]
    public async Task Login_WithValidDemoRole_ReturnsJwtAndUserProfile(string username, string expectedRole)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(username, AuthApiFactory.TestPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.AccessToken));
        Assert.Equal("Bearer", payload.TokenType);
        Assert.Equal(expectedRole, payload.User.Role);
    }

    [Theory]
    [InlineData("requester", "wrong-password")]
    [InlineData("unknown-user", AuthApiFactory.TestPassword)]
    [InlineData("", "")]
    public async Task Login_WithInvalidCredentials_Returns401ProblemDetails(string username, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(username, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_WithMalformedJson_Returns400ProblemDetails()
    {
        var response = await _client.PostAsync("/api/auth/login",
            new StringContent("{", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsCurrentUser()
    {
        var token = await LoginAndGetTokenAsync("requester");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.Equal("requester", user.Username);
        Assert.Equal("Requester", user.Role);
    }

    [Fact]
    public async Task AdminAccessCheck_AllowsAdministrator_AndForbidsOtherRoles()
    {
        var adminToken = await LoginAndGetTokenAsync("administrator");
        using var adminReq = new HttpRequestMessage(HttpMethod.Get, "/api/admin/access-check");
        adminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminResp = await _client.SendAsync(adminReq);
        Assert.Equal(HttpStatusCode.OK, adminResp.StatusCode);

        foreach (var roleUser in new[] { "requester", "approver", "procurementofficer", "financeofficer" })
        {
            var token = await LoginAndGetTokenAsync(roleUser);
            using var req = new HttpRequestMessage(HttpMethod.Get, "/api/admin/access-check");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var resp = await _client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }
    }

    private async Task<string> LoginAndGetTokenAsync(string username)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(username, AuthApiFactory.TestPassword));
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }
}
