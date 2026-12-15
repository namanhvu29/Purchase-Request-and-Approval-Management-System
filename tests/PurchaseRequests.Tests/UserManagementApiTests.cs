using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
using PurchaseRequests.Api;
using PurchaseRequests.Api.Requests;
using Xunit;

namespace PurchaseRequests.Tests;

public sealed class UserManagementApiTests
{
    [Fact]
    public void Migrations_MatchCurrentModel()
    {
        using var db = new RequestDbContextFactory().CreateDbContext([]);
        Assert.Contains("20261215120000_AdminUsers", db.Database.GetMigrations());
        Assert.Contains("20261215133000_BudgetOnlyApproval", db.Database.GetMigrations());
        Assert.Contains("20261215140000_AccountLocking", db.Database.GetMigrations());
        var snapshot = db.GetService<IModelRuntimeInitializer>().Initialize(
            db.GetService<IMigrationsAssembly>().ModelSnapshot!.Model, designTime: true);
        var differences = db.GetService<IMigrationsModelDiffer>().GetDifferences(
            snapshot.GetRelationalModel(), db.GetService<IDesignTimeModel>().Model.GetRelationalModel());
        Assert.True(differences.Count == 0, string.Join("; ", differences.Select(x => x.GetType().Name)));
    }

    [Fact]
    public async Task Admin_CreatesUpdatesAndDeletesUser_AndRevokesOldTokens()
    {
        using var factory = new RequestApiFactory();
        using var admin = await Login(factory, "administrator", RequestApiFactory.Password);

        var created = await admin.PostAsJsonAsync("/api/admin/users",
            new CreateUserAccount("New.User", "New User", Roles.Requester, "NewPassword-123!"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var account = (await created.Content.ReadFromJsonAsync<UserAccountResponse>())!;
        Assert.Equal("new.user", account.Username);

        var list = await admin.GetFromJsonAsync<List<UserAccountResponse>>("/api/admin/users");
        Assert.Contains(list!, x => x.Username == "new.user");
        Assert.DoesNotContain("passwordHash", await created.Content.ReadAsStringAsync());
        using (var scope = factory.Services.CreateScope())
        {
            var stored = scope.ServiceProvider.GetRequiredService<RequestDbContext>().Users.Single(x => x.Username == "new.user");
            Assert.NotEqual("NewPassword-123!", stored.PasswordHash);
            Assert.True(PasswordHashes.Verify("NewPassword-123!", stored.PasswordHash));
        }

        using var user = await Login(factory, "new.user", "NewPassword-123!");
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/auth/me")).StatusCode);

        var updated = await admin.PutAsJsonAsync("/api/admin/users/new.user",
            new UpdateUserAccount("New Approver", Roles.Approver, "UpdatedPassword-123!", account.Version));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        account = (await updated.Content.ReadFromJsonAsync<UserAccountResponse>())!;
        Assert.Equal(Roles.Approver, account.Role);
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("new.user", "NewPassword-123!"))).StatusCode);

        using var updatedUser = await Login(factory, "new.user", "UpdatedPassword-123!");
        Assert.Equal(HttpStatusCode.OK, (await updatedUser.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/admin/users/new.user",
            new UpdateUserAccount("Stale", Roles.Approver, null, account.Version - 1))).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.DeleteAsync($"/api/admin/users/new.user?version={account.Version}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await updatedUser.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/admin/users/new.user")).StatusCode);
        Assert.DoesNotContain((await admin.GetFromJsonAsync<List<UserAccountResponse>>("/api/admin/users"))!,
            x => x.Username == "new.user");
    }

    [Fact]
    public async Task AdminUsers_RejectsInvalidInputDuplicateSelfDeletionAndNonAdmin()
    {
        using var factory = new RequestApiFactory();
        using var admin = await Login(factory, "administrator", RequestApiFactory.Password);
        using var requester = await Login(factory, "requester", RequestApiFactory.Password);

        Assert.Equal(HttpStatusCode.Forbidden, (await requester.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await requester.PostAsJsonAsync("/api/admin/users",
            new CreateUserAccount("someone", "Someone", Roles.Requester, "Password-123!"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/users",
            new CreateUserAccount("invalid space", "Someone", Roles.Requester, "Password-123!"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/users",
            new CreateUserAccount("someone", "Someone", "SuperAdmin", "Password-123!"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/admin/users",
            new CreateUserAccount("REQUESTER", "Duplicate", Roles.Requester, "Password-123!"))).StatusCode);

        var self = await admin.GetFromJsonAsync<UserAccountResponse>("/api/admin/users/administrator");
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.DeleteAsync($"/api/admin/users/administrator?version={self!.Version}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/admin/users/administrator",
            new UpdateUserAccount("No Admin", Roles.Requester, null, self.Version))).StatusCode);
    }

    [Fact]
    public async Task Lock_RevokesSessionAndLogin_UnlockRequiresNewLoginAndCurrentVersion()
    {
        using var factory = new RequestApiFactory();
        using var admin = await Login(factory, "administrator", RequestApiFactory.Password);
        using var requester = await Login(factory, "requester", RequestApiFactory.Password);
        var account = (await admin.GetFromJsonAsync<UserAccountResponse>("/api/admin/users/requester"))!;
        Assert.False(account.IsLocked);

        Assert.Equal(HttpStatusCode.Forbidden, (await requester.PutAsJsonAsync(
            "/api/admin/users/requester/lock", new ChangeAccountLock(account.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            "/api/admin/users/requester/lock", new ChangeAccountLock(account.Version - 1))).StatusCode);
        var locked = await admin.PutAsJsonAsync("/api/admin/users/requester/lock", new ChangeAccountLock(account.Version));
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        account = (await locked.Content.ReadFromJsonAsync<UserAccountResponse>())!;
        Assert.True(account.IsLocked);
        Assert.Equal(HttpStatusCode.Unauthorized, (await requester.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("requester", RequestApiFactory.Password))).StatusCode);
        Assert.True((await admin.GetFromJsonAsync<UserAccountResponse>("/api/admin/users/requester"))!.IsLocked);
        Assert.Contains((await admin.GetFromJsonAsync<List<UserAccountResponse>>("/api/admin/users"))!,
            x => x.Username == "requester" && x.IsLocked);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            "/api/admin/users/requester/lock", new ChangeAccountLock(account.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            "/api/admin/users/requester/unlock", new ChangeAccountLock(account.Version - 1))).StatusCode);

        var unlocked = await admin.PutAsJsonAsync("/api/admin/users/requester/unlock", new ChangeAccountLock(account.Version));
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
        account = (await unlocked.Content.ReadFromJsonAsync<UserAccountResponse>())!;
        Assert.False(account.IsLocked);
        Assert.Equal(HttpStatusCode.Unauthorized, (await requester.GetAsync("/api/auth/me")).StatusCode);
        using var newSession = await Login(factory, "requester", RequestApiFactory.Password);
        Assert.Equal(HttpStatusCode.OK, (await newSession.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task LastAvailableAdministrator_CannotBeLockedDemotedOrDeleted()
    {
        using var factory = new RequestApiFactory();
        using var admin = await Login(factory, "administrator", RequestApiFactory.Password);
        var first = (await admin.GetFromJsonAsync<UserAccountResponse>("/api/admin/users/administrator"))!;
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            "/api/admin/users/administrator/lock", new ChangeAccountLock(first.Version))).StatusCode);

        var created = await admin.PostAsJsonAsync("/api/admin/users",
            new CreateUserAccount("second.admin", "Second Admin", Roles.Administrator, "SecondPassword-123!"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var second = (await created.Content.ReadFromJsonAsync<UserAccountResponse>())!;
        using var secondSession = await Login(factory, "second.admin", "SecondPassword-123!");
        Assert.Equal(HttpStatusCode.Conflict, (await secondSession.PutAsJsonAsync(
            "/api/admin/users/second.admin/lock", new ChangeAccountLock(second.Version))).StatusCode);

        var locked = await admin.PutAsJsonAsync("/api/admin/users/second.admin/lock", new ChangeAccountLock(second.Version));
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        second = (await locked.Content.ReadFromJsonAsync<UserAccountResponse>())!;
        Assert.Equal(HttpStatusCode.Unauthorized, (await secondSession.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/admin/users/administrator",
            new UpdateUserAccount("Admin", Roles.Requester, null, first.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(
            "/api/admin/users/administrator/lock", new ChangeAccountLock(first.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync(
            $"/api/admin/users/administrator?version={first.Version}")).StatusCode);

        var unlocked = await admin.PutAsJsonAsync("/api/admin/users/second.admin/unlock", new ChangeAccountLock(second.Version));
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
        using var newSecondSession = await Login(factory, "second.admin", "SecondPassword-123!");
        Assert.Equal(HttpStatusCode.OK, (await newSecondSession.GetAsync("/api/admin/users")).StatusCode);
    }

    private static async Task<HttpClient> Login(RequestApiFactory factory, string username, string password)
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
