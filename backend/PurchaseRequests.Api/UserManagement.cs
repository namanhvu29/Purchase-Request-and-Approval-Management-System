using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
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
        users.MapDelete("/{username}", Delete);
    }

    private static UserAccountResponse Response(AppUser user) => new(user.Username, user.DisplayName,
        user.Role, user.AuthVersion, user.CreatedAtUtc, user.UpdatedAtUtc);
    private static IResult Bad(string title) => Results.Problem(statusCode: 400, title: title);
    private static IResult Conflict(string title) => Results.Problem(statusCode: 409, title: title);
    private static IResult Missing() => Results.Problem(statusCode: 404, title: "User not found.");
    private static string Normalize(string username) => username.Trim().ToLowerInvariant();
    private static bool ValidPassword(string? password) => password is { Length: >= 8 and <= 128 };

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
        var user = await db.Users.FirstOrDefaultAsync(x => x.Username == Normalize(username) && !x.IsDeleted);
        if (user is null) return Missing();
        if (input.Version != user.AuthVersion) return Conflict("User version has changed.");
        if (string.IsNullOrWhiteSpace(input.DisplayName) || input.DisplayName.Trim().Length > 200 ||
            !Roles.All.Contains(input.Role ?? "") ||
            input.Password is not null && !ValidPassword(input.Password))
            return Bad("Display name, role, or password is invalid.");
        if (user.Role == Roles.Administrator && input.Role != Roles.Administrator &&
            !await db.Users.AnyAsync(x => x.Username != user.Username && !x.IsDeleted && x.Role == Roles.Administrator))
            return Conflict("The last administrator cannot be demoted.");
        user.DisplayName = input.DisplayName.Trim();
        user.Role = input.Role!;
        if (input.Password is not null) user.PasswordHash = PasswordHashes.Hash(input.Password);
        user.AuthVersion++;
        user.UpdatedAtUtc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("User version has changed."); }
        return Results.Ok(Response(user));
    }

    private static async Task<IResult> Delete(string username, int version, RequestDbContext db, ClaimsPrincipal principal)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Username == Normalize(username) && !x.IsDeleted);
        if (user is null) return Missing();
        if (user.Username == principal.FindFirstValue(ClaimTypes.NameIdentifier))
            return Conflict("You cannot delete your own account.");
        if (version != user.AuthVersion) return Conflict("User version has changed.");
        if (user.Role == Roles.Administrator &&
            !await db.Users.AnyAsync(x => x.Username != user.Username && !x.IsDeleted && x.Role == Roles.Administrator))
            return Conflict("The last administrator cannot be deleted.");
        user.IsDeleted = true;
        user.AuthVersion++;
        user.UpdatedAtUtc = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("User version has changed."); }
        return Results.NoContent();
    }
}

public sealed record UserAccountResponse(string Username, string DisplayName, string Role, int Version,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CreateUserAccount(string? Username, string? DisplayName, string? Role, string? Password);
public sealed record UpdateUserAccount(string? DisplayName, string? Role, string? Password, int Version);
