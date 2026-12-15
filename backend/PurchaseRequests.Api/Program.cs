using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PurchaseRequests.Api;
using PurchaseRequests.Api.Dashboard;
using PurchaseRequests.Api.Orders;
using PurchaseRequests.Api.Quotations;
using PurchaseRequests.Api.Requests;

if (args is ["hash-password"])
{
    var password = Console.ReadLine();
    if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("A password must be provided through stdin.");
    Console.WriteLine(PasswordHashes.Hash(password));
    return;
}

var builder = WebApplication.CreateBuilder(args);
// Railway supplies PORT; bind every interface when launched without the Docker entrypoint.
if (int.TryParse(builder.Configuration["PORT"], out var port) && port is > 0 and <= 65535)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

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
builder.Services.AddScoped<UserStore>();
var databaseConnection = builder.Configuration.GetConnectionString("PurchaseRequests");
var sqliteDevelopment = builder.Environment.IsDevelopment() &&
    string.Equals(builder.Configuration["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(databaseConnection))
    throw new InvalidOperationException("ConnectionStrings:PurchaseRequests is required outside Development.");
builder.Services.AddDbContext<RequestDbContext>(options =>
{
    if (sqliteDevelopment) options.UseSqlite(databaseConnection ?? "Data Source=ssi03-dev.db");
    else options.UseNpgsql(databaseConnection ?? "Host=127.0.0.1;Database=ssi03");
});
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info.Title = "Purchase Request and Approval API";
    document.Info.Description = "SSI-03 REST API. Login to obtain a JWT, then use Authorize for protected endpoints.";
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the JWT access token returned by /api/auth/login."
    };
    foreach (var path in document.Paths)
    {
        if (path.Value.Operations is null) continue;
        foreach (var (method, operation) in path.Value.Operations)
        {
            ApiDocumentation.Describe(path.Key, method.ToString().ToUpperInvariant(), operation);
            if (path.Key is "/health" or "/api/auth/login") continue;
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        }
    }
    return Task.CompletedTask;
}));
builder.Services.AddProblemDetails();
var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Concat((builder.Configuration["ALLOWED_ORIGINS"] ?? "")
        .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries))
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var username = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
                var version = context.Principal?.FindFirstValue("auth_version");
                var db = context.HttpContext.RequestServices.GetRequiredService<RequestDbContext>();
                var user = username is null ? null : await db.Users.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Username == username && !x.IsDeleted && !x.IsLocked);
                if (user is null || user.Role != role || user.AuthVersion.ToString() != version)
                    context.Fail("Account is no longer active or the token has been revoked.");
            },
            OnChallenge = context =>
            {
                context.HandleResponse();
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication requires a valid token.").ExecuteAsync(context.HttpContext);
            },
            OnForbidden = context =>
                Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                    title: "This account is not authorized to perform this action.").ExecuteAsync(context.HttpContext)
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
    .AddPolicy(Policies.BudgetReader, policy => policy.RequireRole(Roles.FinanceOfficer, Roles.Administrator))
    .AddPolicy(Policies.Administrator, policy => policy.RequireRole(Roles.Administrator));

var app = builder.Build();

// Only enable this for a dedicated, empty PostgreSQL database. Never migrate the
// separate team database whose tables and migration history use a different model.
if (!sqliteDevelopment && builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<RequestDbContext>();
    var knownMigrations = db.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
    var appliedMigrations = db.Database.GetAppliedMigrations().ToArray();
    if (appliedMigrations.Any(migration => !knownMigrations.Contains(migration)))
        throw new InvalidOperationException("Database contains migrations from another application. Use a dedicated database.");
    if (appliedMigrations.Length == 0)
    {
        db.Database.OpenConnection();
        try
        {
            using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE'";
            if (Convert.ToInt32(command.ExecuteScalar()) != 0)
                throw new InvalidOperationException("Database is not empty. Use a dedicated empty database for the API migrations.");
        }
        finally
        {
            db.Database.CloseConnection();
        }
    }
    db.Database.Migrate();
}

if (sqliteDevelopment)
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<RequestDbContext>().Database.EnsureCreated();
}
// Configured accounts bootstrap an empty database once. Subsequent admin edits remain authoritative.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RequestDbContext>();
    if (!db.Users.Any())
    {
        db.Users.AddRange(auth.Users.Select(x => new AppUser
        {
            Username = x.Username.Trim().ToLowerInvariant(),
            DisplayName = x.DisplayName,
            Role = x.Role,
            PasswordHash = x.PasswordHash
        }));
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("ApiDocs:Enabled"))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "SSI-03 API v1"));
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous();

app.MapPost("/api/auth/login", async (LoginRequest request, UserStore users, AuthOptions settings) =>
{
    var user = await users.ValidateCredentials(request.Username, request.Password);
    if (user is null)
        return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
            title: "Invalid username or password.");

    var now = DateTime.UtcNow;
    var expires = now.AddMinutes(settings.TokenLifetimeMinutes);
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Username),
        new Claim(ClaimTypes.NameIdentifier, user.Username),
        new Claim(ClaimTypes.Name, user.DisplayName),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim("auth_version", user.AuthVersion.ToString()),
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
app.MapUserManagementEndpoints();

app.MapCatalogEndpoints();
app.MapRequestEndpoints();
app.MapQuotationEndpoints();
app.MapOrderEndpoints();
app.MapFoDashboardEndpoints();

app.Run();

public partial class Program;
