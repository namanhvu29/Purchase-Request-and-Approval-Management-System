using System.Security.Claims;
using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PurchaseRequests.Api.Requests;

namespace PurchaseRequests.Api;

public static partial class UserManagementEndpoints
{
    private static readonly Regex UsernamePattern = new("^[a-z0-9._-]{3,100}$", RegexOptions.Compiled);

    public static void MapUserManagementEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/admin/users").RequireAuthorization(Policies.Administrator);
        users.MapGet("", List);
        users.MapGet("/{username}", Get);
        users.MapPost("", Create);
        users.MapPut("/{username}", Update);
        users.MapPut("/{username}/lock", (string username, ChangeAccountLock input, RequestDbContext db,
            ClaimsPrincipal principal) => SetLock(username, input, db, principal, true));
        users.MapPut("/{username}/unlock", (string username, ChangeAccountLock input, RequestDbContext db,
            ClaimsPrincipal principal) => SetLock(username, input, db, principal, false));
        users.MapDelete("/{username}", Delete);
    }

    private static UserAccountResponse Response(AppUser user) => new(user.Username, user.DisplayName,
        user.Role, user.IsLocked, user.AuthVersion, user.CreatedAtUtc, user.UpdatedAtUtc);
    private static IResult Bad(string title) => Results.Problem(statusCode: 400, title: title);
    private static IResult Conflict(string title) => Results.Problem(statusCode: 409, title: title);
    private static IResult Missing() => Results.Problem(statusCode: 404, title: "User not found.");
    private static string Normalize(string username) => username.Trim().ToLowerInvariant();
    private static bool ValidPassword(string? password) => password is { Length: >= 8 and <= 128 };
    private static bool IsTransactionConflict(PostgresException ex) =>
        ex.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected;
    private static Task<bool> HasOtherAvailableAdmin(RequestDbContext db, string username) =>
        db.Users.AnyAsync(x => x.Username != username && !x.IsDeleted && !x.IsLocked && x.Role == Roles.Administrator);

    private static async Task<IResult> List(RequestDbContext db)
    {
        var users = await db.Users.AsNoTracking().Where(x => !x.IsDeleted)
            .OrderBy(x => x.Username).ToListAsync();
        return Results.Ok(users.Select(Response));
    }

    private static async Task<IResult> Get(string username, RequestDbContext db)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Username == Normalize(username) && !x.IsDeleted);
        return user is null ? Missing() : Results.Ok(Response(user));
    }

    private static async Task<IResult> Create(CreateUserAccount input, RequestDbContext db)
    {
        var username = Normalize(input.Username ?? "");
        if (!UsernamePattern.IsMatch(username) || string.IsNullOrWhiteSpace(input.DisplayName) ||
            input.DisplayName.Trim().Length > 200 || !Roles.All.Contains(input.Role ?? "") ||
            !ValidPassword(input.Password))
            return Bad("Username, display name, role, or password is invalid.");
        if (await db.Users.AnyAsync(x => x.Username == username))
            return Conflict("Username is already in use.");
        var user = new AppUser
        {
            Username = username, DisplayName = input.DisplayName.Trim(), Role = input.Role!,
            PasswordHash = PasswordHashes.Hash(input.Password!)
        };
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Conflict("Username is already in use."); }
        return Results.Created($"/api/admin/users/{user.Username}", Response(user));
    }

    private static async Task<IResult> Update(string username, UpdateUserAccount input,
        RequestDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Username == Normalize(username) && !x.IsDeleted);
        if (user is null) return Missing();
        if (input.Version != user.AuthVersion) return Conflict("User version has changed.");
        if (string.IsNullOrWhiteSpace(input.DisplayName) || input.DisplayName.Trim().Length > 200 ||
            !Roles.All.Contains(input.Role ?? "") ||
            input.Password is not null && !ValidPassword(input.Password))
            return Bad("Display name, role, or password is invalid.");
        if (user.Role == Roles.Administrator && !user.IsLocked && input.Role != Roles.Administrator &&
            !await HasOtherAvailableAdmin(db, user.Username))
            return Conflict("The last administrator cannot be demoted.");
        user.DisplayName = input.DisplayName.Trim();
        user.Role = input.Role!;
        if (input.Password is not null) user.PasswordHash = PasswordHashes.Hash(input.Password);
        user.AuthVersion++;
        user.UpdatedAtUtc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); await transaction.CommitAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("User version has changed."); }
        catch (PostgresException ex) when (IsTransactionConflict(ex))
        { return Conflict("Administrator state changed; retry with the latest version."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && IsTransactionConflict(pg))
        { return Conflict("Administrator state changed; retry with the latest version."); }
        return Results.Ok(Response(user));
    }

    private static async Task<IResult> SetLock(string username, ChangeAccountLock input,
        RequestDbContext db, ClaimsPrincipal principal, bool locked)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Username == Normalize(username) && !x.IsDeleted);
        if (user is null) return Missing();
        if (locked && user.Username == principal.FindFirstValue(ClaimTypes.NameIdentifier))
            return Conflict("You cannot lock your own account.");
        if (input.Version != user.AuthVersion) return Conflict("User version has changed.");
        if (user.IsLocked == locked) return Conflict(locked ? "Account is already locked." : "Account is already unlocked.");
        if (locked && user.Role == Roles.Administrator && !await HasOtherAvailableAdmin(db, user.Username))
            return Conflict("The last available administrator cannot be locked.");
        user.IsLocked = locked;
        user.AuthVersion++;
        user.UpdatedAtUtc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); await transaction.CommitAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("User version has changed."); }
        catch (PostgresException ex) when (IsTransactionConflict(ex))
        { return Conflict("Administrator state changed; retry with the latest version."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && IsTransactionConflict(pg))
        { return Conflict("Administrator state changed; retry with the latest version."); }
        return Results.Ok(Response(user));
    }

    private static async Task<IResult> Delete(string username, int version, RequestDbContext db, ClaimsPrincipal principal)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Username == Normalize(username) && !x.IsDeleted);
        if (user is null) return Missing();
        if (user.Username == principal.FindFirstValue(ClaimTypes.NameIdentifier))
            return Conflict("You cannot delete your own account.");
        if (version != user.AuthVersion) return Conflict("User version has changed.");
        if (user.Role == Roles.Administrator && !user.IsLocked &&
            !await HasOtherAvailableAdmin(db, user.Username))
            return Conflict("The last administrator cannot be deleted.");
        user.IsDeleted = true;
        user.AuthVersion++;
        user.UpdatedAtUtc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); await transaction.CommitAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("User version has changed."); }
        catch (PostgresException ex) when (IsTransactionConflict(ex))
        { return Conflict("Administrator state changed; retry with the latest version."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && IsTransactionConflict(pg))
        { return Conflict("Administrator state changed; retry with the latest version."); }
        return Results.NoContent();
    }
}

public sealed record UserAccountResponse(string Username, string DisplayName, string Role, bool IsLocked, int Version,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CreateUserAccount(string? Username, string? DisplayName, string? Role, string? Password);
public sealed record UpdateUserAccount(string? DisplayName, string? Role, string? Password, int Version);
public sealed record ChangeAccountLock(int Version);
