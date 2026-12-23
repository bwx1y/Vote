using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi.Models;
using Vote.Application;
using Vote.Application.Abstraction.Common.Context;
using Vote.Application.Abstraction.Security;
using Vote.Domain.Entities;
using Vote.Domain.Enums;
using Vote.Infrastructure;
using Vote.Infrastructure.Persistence;
using Vote.WebApi.Common;
using Vote.WebApi.Common.Models;
using Vote.WebApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto |
                               ForwardedHeaders.XForwardedHost;
    
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();

    options.ForwardLimit = 2;
});

// Add services to the container
builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<ApiResponseStatusCodeFilter>();
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<AuthorizeOperationFilter>();
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Vote Api",
        Version = "v1",
        Description = """
            Multi-tenant voting API routed by single-label subdomain.

            ### Subdomain & Portal Resolution
            The API resolves the active portal from `Origin`, then `Referer`, then the request `Host` against `AppSettings:Domain:Base` (`localhost` in development):

            | Portal | Host / Subdomain Pattern | Example (Local) | Purpose |
            | --- | --- | --- | --- |
            | **Admin** | `<AppSettings:Domain:Admin>.<Base>` (or `<Base>` when `Admin` is empty) | `http://admin.localhost:5290` or `http://localhost:5290` | Admin login, `/api/users`, `/api/voters`, `/api/admin/*`, `/api/superadmin/*`, election/candidate/DPT writes, `/api/storage/presigned-image` |
            | **Voter (Election)** | `<election-slug>.<Base>` | `http://bem-2026.localhost:5290` | Voter login, `/api/portal/config`, `/api/votes/status`, `POST /api/votes` |
            | **Public / Shared** | Any portal | `http://localhost:5290` | `/api/portal/config`, `GET /api/elections`, `GET /api/elections/{electionId}/candidates`, `GET /api/elections/{electionId}/results`, `/api/auth/refresh`, `/api/auth/logout`, `/api/profile` |

            ### Testing in Swagger UI
            - Open Swagger via `http://admin.localhost:5290/swagger` (or `http://localhost:5290/swagger` when `AppSettings:Domain:Admin` is empty) when testing Admin-portal endpoints (`[RequirePortal(PortalType.Admin)]`).
            - Requests from bare `localhost` without a subdomain are rejected on Admin-portal endpoints when `AppSettings:Domain:Admin` is configured, unless `AppSettings:BypassPortalValidation` is `true` (development only).
            """
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter the JWT token from the login endpoint (without the 'Bearer ' prefix)",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };
    
    options.AddSecurityDefinition("Bearer", securityScheme);
});

builder.Services.AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IRequestContext, HttpRequestContext>();

builder.Services
    .AddOptions<AppSettings>()
    .BindConfiguration(AppSettings.SectionName)
    .Validate(
        s => !string.IsNullOrWhiteSpace(s.Domain.Base),
        "AppSettings:Domain:Base is required.")
    .ValidateOnStart();

var appSettings = builder.Configuration
    .GetSection(AppSettings.SectionName)
    .Get<AppSettings>() ?? new AppSettings();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                if (appSettings.AllowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                    return true;

                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                    return false;

                var isValidScheme = builder.Environment.IsDevelopment()
                    ? uri.Scheme is "http" or "https"
                    : uri.Scheme == "https";

                var normalizedBase = appSettings.Domain.Base.TrimStart('.');
                if (!isValidScheme)
                    return false;

                if (string.IsNullOrWhiteSpace(appSettings.Domain.Admin) &&
                    string.Equals(uri.Host, normalizedBase, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var suffix = "." + normalizedBase;
                if (!uri.Host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    return false;

                var subdomain = uri.Host[..^suffix.Length];
                return !string.IsNullOrWhiteSpace(subdomain) && !subdomain.Contains('.');
            })
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseMiddleware<ExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.EnablePersistAuthorization();
    });
}
else
{
    app.UseHttpsRedirection();
}

using (var scope = app.Services.CreateScope())
{
    if (scope.ServiceProvider.GetService<ApplicationDbContext>() is {} dbContext)
    {
        dbContext.Database.EnsureCreated();
        BootstrapSuperAdmin(dbContext, scope.ServiceProvider, app.Configuration);
    }
}
app.UseCors("FrontendPolicy");
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static void BootstrapSuperAdmin(ApplicationDbContext dbContext, IServiceProvider services, IConfiguration configuration)
{
    var password = configuration["BootstrapSuperAdmin:Password"];
    if (string.IsNullOrWhiteSpace(password))
        return;

    if (dbContext.Admins.Any(admin => admin.Role == AdminRole.SuperAdmin))
        return;

    const string username = "superadmin";
    if (dbContext.Admins.Any(admin => admin.Username == username))
        throw new InvalidOperationException("Cannot bootstrap Super Admin: username 'superadmin' is already in use.");

    var hasher = services.GetRequiredService<IPasswordHasher>();
    var hash = hasher.Hash(password);
    dbContext.Admins.Add(Admin.Create(username, hash, AdminRole.SuperAdmin));
    dbContext.SaveChanges();
}