using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PurchaseRequests.Api;
using PurchaseRequests.Api.Requests;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Orders;

if (args is ["hash-password"])
{
    var password = Console.ReadLine();
    if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("Cần nhập mật khẩu qua stdin.");
    Console.WriteLine(PasswordHashes.Hash(password));
    return;
}

var builder = WebApplication.CreateBuilder(args);
var auth = builder.Configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions();
var demoPassword = builder.Configuration["Auth:DemoPassword"];
if (builder.Environment.IsDevelopment() && auth.Users.Count == 0 && !string.IsNullOrEmpty(demoPassword))
{
    auth.Users = Roles.All.Select(role => new ConfiguredUser
    {
        Username = role.ToLowerInvariant(),
        DisplayName = $"Demo {role}",
        Role = role,
        PasswordHash = PasswordHashes.Hash(demoPassword)
    }).ToList();
}
auth.Validate();

builder.Services.AddSingleton(auth);
builder.Services.AddSingleton<UserStore>();
var databaseConnection = builder.Configuration.GetConnectionString("PurchaseRequests");
var sqliteDevelopment = builder.Environment.IsDevelopment() &&
    string.Equals(builder.Configuration["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(databaseConnection))
    throw new InvalidOperationException("ConnectionStrings:PurchaseRequests là bắt buộc ngoài Development.");
builder.Services.AddDbContext<RequestDbContext>(options =>
{
    if (sqliteDevelopment) options.UseSqlite(databaseConnection ?? "Data Source=ssi03-dev.db");
    else options.UseNpgsql(databaseConnection ?? "Host=127.0.0.1;Database=ssi03");
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.HandleResponse();
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "Cần đăng nhập bằng token hợp lệ.").ExecuteAsync(context.HttpContext);
            },
            OnForbidden = context =>
                Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                    title: "Tài khoản không có quyền thực hiện thao tác này.").ExecuteAsync(context.HttpContext)
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = auth.Issuer,
            ValidateAudience = true,
            ValidAudience = auth.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Requester, policy => policy.RequireRole(Roles.Requester))
    .AddPolicy(Policies.Approver, policy => policy.RequireRole(Roles.Approver))
    .AddPolicy(Policies.ProcurementOfficer, policy => policy.RequireRole(Roles.ProcurementOfficer))
    .AddPolicy(Policies.FinanceOfficer, policy => policy.RequireRole(Roles.FinanceOfficer))
    .AddPolicy(Policies.Administrator, policy => policy.RequireRole(Roles.Administrator));

var app = builder.Build();

if (sqliteDevelopment)
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<RequestDbContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous();

app.MapPost("/api/auth/login", (LoginRequest request, UserStore users, AuthOptions settings) =>
{
    var user = users.ValidateCredentials(request.Username, request.Password);
    if (user is null)
        return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
            title: "Tên đăng nhập hoặc mật khẩu không đúng.");

    var now = DateTime.UtcNow;
    var expires = now.AddMinutes(settings.TokenLifetimeMinutes);
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Username),
        new Claim(ClaimTypes.NameIdentifier, user.Username),
        new Claim(ClaimTypes.Name, user.DisplayName),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
    };
    var token = new JwtSecurityToken(
        issuer: settings.Issuer,
        audience: settings.Audience,
        claims: claims,
        notBefore: now,
        expires: expires,
        signingCredentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
            SecurityAlgorithms.HmacSha256));
    return Results.Ok(new LoginResponse(
        new JwtSecurityTokenHandler().WriteToken(token),
        "Bearer", expires, new UserResponse(user.Username, user.DisplayName, user.Role)));
}).AllowAnonymous();

app.MapGet("/api/auth/me", (ClaimsPrincipal principal) =>
    Results.Ok(new UserResponse(
        principal.FindFirstValue(ClaimTypes.NameIdentifier)!,
        principal.FindFirstValue(ClaimTypes.Name)!,
        principal.FindFirstValue(ClaimTypes.Role)!)))
    .RequireAuthorization();

app.MapGet("/api/admin/access-check", () => Results.Ok(new { allowed = true }))
    .RequireAuthorization(Policies.Administrator);

app.MapRequestEndpoints();
app.MapQuotationEndpoints();
app.MapOrderEndpoints();

app.Run();

public partial class Program;
