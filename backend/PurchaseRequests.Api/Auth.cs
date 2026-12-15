using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PurchaseRequests.Api.Requests;

namespace PurchaseRequests.Api;

public static class Roles
{
    public const string Requester = "Requester";
    public const string Approver = "Approver";
    public const string ProcurementOfficer = "ProcurementOfficer";
    public const string FinanceOfficer = "FinanceOfficer";
    public const string Administrator = "Administrator";

    public static readonly HashSet<string> All = [
        Requester, Approver, ProcurementOfficer, FinanceOfficer, Administrator];
}

public static class Policies
{
    public const string Requester = "RequesterOnly";
    public const string Approver = "ApproverOnly";
    public const string ProcurementOfficer = "ProcurementOfficerOnly";
    public const string FinanceOfficer = "FinanceOfficerOnly";
    public const string Administrator = "AdministratorOnly";
    public const string BudgetReader = "BudgetReader";
}

public sealed class AuthOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string SigningKey { get; set; } = "";
    public int TokenLifetimeMinutes { get; set; } = 60;
    public List<ConfiguredUser> Users { get; set; } = [];

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience) ||
            string.IsNullOrWhiteSpace(SigningKey) ||
            Encoding.UTF8.GetByteCount(SigningKey) < 32)
            throw new InvalidOperationException("Auth:Issuer, Auth:Audience, and Auth:SigningKey (at least 32 bytes) are required.");
        if (TokenLifetimeMinutes is < 1 or > 1440)
            throw new InvalidOperationException("Auth:TokenLifetimeMinutes must be between 1 and 1440.");
        if (Roles.All.Except(Users.Select(user => user.Role)).Any() || Users.Any(user =>
                string.IsNullOrWhiteSpace(user.Username) ||
                string.IsNullOrWhiteSpace(user.DisplayName) ||
                !Roles.All.Contains(user.Role) ||
                !PasswordHashes.IsValidFormat(user.PasswordHash)) ||
            Users.Select(user => user.Username).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Users.Count)
            throw new InvalidOperationException("Auth:Users must contain valid accounts with unique usernames and PBKDF2-hashed passwords.");
    }
}

public sealed class ConfiguredUser
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public sealed class UserStore(RequestDbContext db)
{
    public async Task<AppUser?> ValidateCredentials(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password)) return null;
        var normalized = username.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(candidate =>
            candidate.Username == normalized && !candidate.IsDeleted && !candidate.IsLocked);
        return user is not null && PasswordHashes.Verify(password, user.PasswordHash) ? user : null;
    }
}

public static class PasswordHashes
{
    private const int Iterations = 210_000;
    private const int SaltBytes = 16;
    private const int KeyBytes = 32;

    public static string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeyBytes);
        return $"pbkdf2-sha256:{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(key)}";
    }

    public static bool IsValidFormat(string encoded) => TryParse(encoded, out _, out _, out _);

    public static bool Verify(string password, string encoded)
    {
        if (!TryParse(encoded, out var iterations, out var salt, out var expected)) return false;
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeyBytes);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static bool TryParse(string encoded, out int iterations, out byte[] salt, out byte[] key)
    {
        iterations = 0;
        salt = [];
        key = [];
        var parts = encoded?.Split(':');
        if (parts is not { Length: 4 } || parts[0] != "pbkdf2-sha256" ||
            !int.TryParse(parts[1], out iterations) || iterations is < 100_000 or > 2_000_000)
            return false;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            key = Convert.FromBase64String(parts[3]);
            return salt.Length == SaltBytes && key.Length == KeyBytes;
        }
        catch (FormatException) { return false; }
    }
}

public sealed record LoginRequest(string? Username, string? Password);
public sealed record UserResponse(string Username, string DisplayName, string Role);
public sealed record LoginResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc, UserResponse User);
