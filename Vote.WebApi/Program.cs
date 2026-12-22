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
    });

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Vote Api",
        Version = "v1",
        Description = """
            Multi-tenant voting API routed by single-label subdomain.

            ### Subdomain & Portal Resolution
            The API resolves the active portal from `Origin`, then `Referer`, then the request `Host` against `AppSettings:Domain:Base` (`localhost` in development):

            | Portal | Subdomain Pattern | Example (Local) | Purpose |
            | --- | --- | --- | --- |
            | **Admin** | `<AppSettings:Domain:Admin>.<Base>` | `http://admin.localhost:5290` | Admin login, user management, election-admin assignment, candidate writes, S3 presigned upload |
            | **Voter (Election)** | `<election-slug>.<Base>` | `http://bem-2026.localhost:5290` | Voter login and election-scoped operations resolved by slug |
            | **Public / Shared** | Any portal | `http://localhost:5290` | Public `GET` candidate endpoints, `/api/auth/refresh`, `/api/profile` |

            ### Testing in Swagger UI
            - Open Swagger via `http://admin.localhost:5290/swagger` when testing Admin-portal endpoints (`[RequirePortal(PortalType.Admin)]`).
            - Requests from bare `localhost` without a subdomain are rejected on portal-restricted endpoints unless `AppSettings:BypassPortalValidation` is `true` (development only).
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

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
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
        s => !string.IsNullOrWhiteSpace(s.Domain.Base) &&
             !string.IsNullOrWhiteSpace(s.Domain.Admin),
        "AppSettings:Domain:Base and AppSettings:Domain:Admin is required.")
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
                var suffix = "." + normalizedBase;

                if (!isValidScheme || !uri.Host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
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