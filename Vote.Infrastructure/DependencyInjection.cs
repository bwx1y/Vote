using System.Text;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Vote.Application.Abstraction.Persistence;
using Vote.Application.Abstraction.Persistence.Caching;
using Vote.Infrastructure.Authentication;
using Vote.Infrastructure.Caching;
using Vote.Infrastructure.Persistence;
using Vote.Infrastructure.Persistence.Interceptor;

namespace Vote.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddAuth(configuration)
            .AddStorage(configuration)
            .AddServicesByConvention();

        return services;
    }
    
    private static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("Connection string 'DefaultConnection' tidak ditemukan.");

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.UseMySql(
                connectionString,
                ServerVersion.AutoDetect(connectionString),
                mysqlOptions => mysqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));

            options.AddInterceptors(sp.GetRequiredService<SoftDeleteInterceptor>());
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IElectionSlugCache, MemoryElectionSlugCache>();
        services.AddScoped<SoftDeleteInterceptor>();

        return services;
    }
    
    private static IServiceCollection AddAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtSetting.SectionName);
        services.Configure<JwtSetting>(jwtSection);

        var jwtSettings = jwtSection.Get<JwtSetting>()
                          ?? throw new InvalidOperationException("Konfigurasi 'JwtSettings' tidak ditemukan.");

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();

        return services;
    }
    
    private static IServiceCollection AddStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var s3Section = configuration.GetSection("S3Settings");
        var accessKey = s3Section["AccessKey"];
        var secretKey = s3Section["SecretKey"];
        var region = s3Section["Region"] ?? "ap-southeast-1";
        var serviceUrl = s3Section["ServiceUrl"]; 

        services.AddSingleton<IAmazonS3>(_ =>
        {
            var config = new AmazonS3Config();

            if (!string.IsNullOrWhiteSpace(serviceUrl))
            {
                config.ServiceURL = serviceUrl;
                config.ForcePathStyle = true;
            }
            else
            {
                config.RegionEndpoint = RegionEndpoint.GetBySystemName(region);
            }

            if (!string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secretKey))
            {
                var credentials = new BasicAWSCredentials(accessKey, secretKey);
                return new AmazonS3Client(credentials, config);
            }

            return new AmazonS3Client(config);
        });

        return services;
    }
    
    private static IServiceCollection AddServicesByConvention(this IServiceCollection services)
    {
        services.Scan(scan => scan
            .FromAssemblies(typeof(DependencyInjection).Assembly)
            .AddClasses(classes => classes.Where(type =>
                type.Name.EndsWith("Repository") ||
                type.Name.EndsWith("Service") ||
                type.Name.EndsWith("Generator") ||
                type.Name.EndsWith("Hasher")))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        return services;
    }
}