using System.Net;
using System.Security.Cryptography.X509Certificates;

using EsbOne.Config;
using EsbOne.Exceptions;
using EsbOne.Handler;
using EsbOne.Middleware;
using EsbOne.Policy;
using EsbOne.Repository;
using EsbOne.Service;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EsbOne;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        ConfigureServices(builder);

        var app = builder.Build();

        ConfigurePipeline(app);

        app.Run();
    }

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var config = builder.Configuration;

        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        services.AddTransient<LoggingHandler>();

        // DbContext
        services.AddDbContext<EsbDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("Default")));

        // Polly HttpClient
        services.AddHttpClient("esb")
            .AddHttpMessageHandler<LoggingHandler>()
            .ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestVersion = HttpVersion.Version11;
                client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                SslProtocols = System.Security.Authentication.SslProtocols.Tls13
            });

        // DI Services
        services.AddScoped<UserRepository>();
        services.AddScoped<TokenRepository>();
        services.AddScoped<TokenService>();
        services.AddScoped<UserSubscriptionRepository>();
        services.AddScoped<UserSubscriptionService>();
        services.AddScoped<UserService>();
        services.AddScoped<ServiceContextRepository>();
        services.AddScoped<ServiceContextService>();

        // Options
        services.AddOptions<AppSettings>()
            .Bind(config)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // API Behavior
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressModelStateInvalidFilter = true;
        });

        ConfigureJwt(builder);
        ConfigureAuth(services, config);
        ConfigureKestrel(builder);
    }

    private static void ConfigureJwt(WebApplicationBuilder builder)
    {
        var jwt = builder.Configuration.GetSection("Jwt").Get<Jwt>();

        if (jwt?.SigningKey?.Path is null)
            throw new InvalidCertificatePathExceptions();

        var certPath = Path.Combine(Environment.CurrentDirectory, jwt.SigningKey.Path);
        var cert = new X509Certificate2(certPath, jwt.SigningKey.Password);

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    ValidateLifetime = true,

                    ValidateIssuerSigningKey = false,
                    IssuerSigningKey = new X509SecurityKey(cert),

                    RequireSignedTokens = true
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = ctx =>
                    {
                        Console.WriteLine("❌ JWT FAIL: " + ctx.Exception.Message);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = ctx =>
                    {
                        Console.WriteLine("✅ JWT OK");
                        return Task.CompletedTask;
                    }
                };
            });
    }

    private static void ConfigureAuth(IServiceCollection services, IConfiguration config)
    {
        // Placeholder for future policies / authorization
    }

    private static void ConfigureKestrel(WebApplicationBuilder builder)
    {
        var gateway = builder.Configuration.GetSection("Gateway").Get<Gateway>();

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.ListenAnyIP(gateway!.Listener.Port);
        });
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        // =========================
        // ZORVAN API PIPELINE
        // =========================
        app.MapWhen(ctx => ctx.Request.Path.StartsWithSegments("/zorvan"), zorvan =>
        {
            zorvan.UseRouting();

            zorvan.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        });

        // =========================
        // ESB PIPELINE
        // =========================
        app.MapWhen(ctx =>
                !ctx.Request.Path.StartsWithSegments("/zorvan") &&
                !ctx.Request.Path.StartsWithSegments("/swagger"),
            esbApp =>
            {
                esbApp.UseAuthentication();
                esbApp.UseAuthorization();

                esbApp.UseMiddleware<InitiateMiddleware>();
                esbApp.UseMiddleware<EdgeSecurityMiddleware>();
                esbApp.UseMiddleware<AuthMiddleware>();
                esbApp.UseMiddleware<ServiceContextMiddleware>();
                esbApp.UseMiddleware<SubscriptionMiddleware>();
                esbApp.UseMiddleware<CredentialEnrichmentMiddleware>();
                esbApp.UseMiddleware<DynamicProxyMiddleware>();
            });
    }
}