using Library.Service.TaskServices;
using Library.Service.BackGroundService;
using Library.Service.CacheService;
using Data.ApplicationDbContext;
using Interazioni.Services;
using Manga.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Posts.Services;
using Squadre.Services;
using Utenti.Services;
using Cron.Services;

public static class BuilderService
{
    public static WebApplicationBuilder GetBuilderService(WebApplicationBuilder builder)
    {
        string allowedHosts =
            builder.Configuration["AllowedHosts"]
            ?? throw new InvalidOperationException(
                "AllowedHosts non configurato"
            );

        string[] hostNames = allowedHosts
            .Split(';', StringSplitOptions.RemoveEmptyEntries |
                        StringSplitOptions.TrimEntries);
        if (hostNames.Length == 0 || hostNames.Any(host => host.Contains('*')))
        {
            throw new InvalidOperationException(
                "AllowedHosts deve indicare gli host del backend"
            );
        }

        string[] allowedOrigins =
            builder.Configuration
                .GetSection("Cors:AllowedOrigins")
                .Get<string[]>()
            ?? [];

        if (allowedOrigins.Length == 0)
        {
            throw new InvalidOperationException(
                "Cors:AllowedOrigins non configurato"
            );
        }

        string[] normalizedOrigins = allowedOrigins
            .Select(origin => origin.TrimEnd('/'))
            .ToArray();

        foreach (string origin in normalizedOrigins)
        {
            if (
                origin.Contains('*') ||
                !Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttps &&
                 !(builder.Environment.IsDevelopment() &&
                   uri.Scheme == Uri.UriSchemeHttp)) ||
                uri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment)
            )
            {
                throw new InvalidOperationException(
                    $"Origine CORS non valida: {origin}"
                );
            }
        }

        string connectionString =
            builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection non configurata"
            );

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        builder.Services.AddDbContextFactory<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        }, lifetime: ServiceLifetime.Scoped);

        builder.Services.AddScoped<AppTaskService>();
        builder.Services.AddScoped<CacheService>();
        builder.Services.AddScoped<BackGroundService>();
        builder.Services.AddScoped<SquadreService>();
        builder.Services.AddScoped<PostsService>();
        builder.Services.AddScoped<MangaService>();
        builder.Services.AddScoped<InterazioniService>();
        builder.Services.AddScoped<UtentiService>();
        builder.Services.AddScoped<CronService>();
        builder.Services.AddHttpClient();
        builder.Services.AddControllers();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 8,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }
                )
            );
        });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGenWithSecurity();
        builder.Services.AddMemoryCache();

        builder.Services.AddCors(corsOptions =>
        {
            corsOptions.AddDefaultPolicy(policy =>
            {
                policy
                    .WithOrigins(normalizedOrigins)
                    .AllowAnyHeader()
                    .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS");
            });
        });

        return builder;
    }
}