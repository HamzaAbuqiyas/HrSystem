using BuildingBlocks.Observability;
using BuildingBlocks.Auth;
using BuildingBlocks.Email;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Seeding;
using Identity.Api.Data;
using Identity.Api.Endpoints;
using Identity.Api.Models;
using Identity.Api.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("identity-api");

builder.Services.AddDbContext<IdentityContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityDb")));

// ASP.NET Core Identity "core": UserManager / RoleManager + password rules + lockout.
// (No cookies and no UI: this service only hands out JWTs.)
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<IdentityContext>()
    .AddDefaultTokenProviders(); // token makers: password reset, email confirmation...

// Data-protection keys sign the reset tokens. By default they live inside the container and die with it
// (every rebuild = all open reset links broken). Docker keeps them on a volume instead.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrEmpty(keysPath))
    builder.Services.AddDataProtection().SetApplicationName("HrSystem.Identity").PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// Password reset links expire after 1 hour (the default is 1 day: too long for a secret sent by email).
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));

// Forgot password: a queue + a background sender (see PasswordResetMailer for why).
builder.Services.AddEmail(builder.Configuration);
builder.Services.AddSingleton<PasswordResetQueue>();
builder.Services.AddHostedService<PasswordResetMailer>();

builder.Services.AddSeedFiles(); // seed/demo/logins.json (demo logins, only when Seed:Demo=true)
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<RefreshTokenService>();

// Identity also READS tokens (for /me and the admin endpoints).
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<IdentityContext>();

var app = builder.Build();

await IdentitySeeder.SeedAsync(app.Services, app.Configuration);

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

public partial class Program; // for WebApplicationFactory in tests
