using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Writers;
using Serilog;
using StackExchange.Redis;
using System.Net;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Zurvan.Audit;
using Zurvan.Auth;
using Zurvan.Cache;
using Zurvan.Config;
using Zurvan.Context;
using Zurvan.Exceptions;
using Zurvan.Handler;
using Zurvan.Hosting;
using Zurvan.Middleware;
using Zurvan.Repository;
using Zurvan.Repository.Admin;
using Zurvan.Security;
using Zurvan.Security.PasswordHashing;
using Zurvan.Service;
using Zurvan.Swagger;

// TODO: Test core and UI functionality across different types of REST services
namespace Zurvan;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        ConfigureServices(builder);
        ConfigureCors(builder);
        ConfigureLogger(builder);

        var app = builder.Build();

        VerifyDatabaseConnectivity(app);
        AdminRoleInitializer.InitializeAsync(app.Services, app.Environment).GetAwaiter().GetResult();

        ConfigureBaseAddress(app);
        ConfigureHealthCheck(app);
        ConfigurePipelines(app);

        app.Run();
    }

    private static void ConfigureCors(WebApplicationBuilder builder)
    {
        var corsSettings = builder.Configuration.GetSection("Cors").Get<Cors>();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("GatewayCors", policy =>
            {
                policy
                    .WithOrigins(corsSettings.AllowedOrigins.ToArray())
                    .WithMethods(corsSettings.AllowedMethods.ToArray())
                    .WithHeaders(corsSettings.AllowedHeaders.ToArray());

                if (corsSettings.AllowCredentials)
                {
                    policy.AllowCredentials();
                }
            });
        });
    }

    private static void VerifyDatabaseConnectivity(WebApplication app)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EsbDbContext>();
            if (!db.Database.CanConnect())
            {
                throw new InvalidOperationException("Database.CanConnect() returned false.");
            }

            Log.Information("PostgreSQL connection verified.");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex,
                "Cannot connect to PostgreSQL. Check ConnectionStrings:Default in appsettings.json " +
                "(Host, Port, username, password). Ensure the server is running and reachable from this machine, " +
                "then run: dotnet ef database update");
            throw;
        }
    }

    private static void ConfigureLogger(WebApplicationBuilder builder)
    {
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()


            // =========================
            // 🟢 AUDIT LOGS
            // =========================
            .WriteTo.Logger(lc => lc
                .Filter.ByIncludingOnly("SourceContext = 'AuditLogger'")
                .WriteTo.Async(a => a.File("logs/audit-.log", rollingInterval: RollingInterval.Day))
            )

            // =========================
            // 🟢 API LOGS
            // =========================
            .WriteTo.Logger(lc => lc
                .Filter.ByIncludingOnly("SourceContext = 'RequestLogger'")
                .WriteTo.Async(a => a.File("logs/api-.log", rollingInterval: RollingInterval.Day))
            )

            // =========================
            // 🔴 SECURITY LOGS
            // =========================
            .WriteTo.Logger(lc => lc
                .Filter.ByIncludingOnly("SourceContext = 'SecurityLogger'")
                .WriteTo.Async(a => a.File("logs/security-.log", rollingInterval: RollingInterval.Day))
            )

            // =========================
            // 🔵 TECHNICAL LOGS
            // =========================
            .WriteTo.Logger(lc => lc
                .Filter.ByExcluding("SourceContext = 'RequestLogger' or SourceContext = 'SecurityLogger' or SourceContext = 'AuditLogger'")
                .WriteTo.Async(a => a.File("logs/tech-.log", rollingInterval: RollingInterval.Day))
            )

            .CreateLogger();

        builder.Host.UseSerilog();
    }

    private static void ConfigureBaseAddress(WebApplication app)
    {
        var gateway = app.Configuration.GetSection("Gateway").Get<Gateway>();

        app.Map("/", () => Results.Ok(new
        {
            service = gateway!.NodeName,
            timestamp = DateTime.UtcNow
        }));
    }

    private static void ConfigureHealthCheck(WebApplication app)
    {
        var gateway = app.Configuration.GetSection("Gateway").Get<Gateway>();

        app.Map("/health/live", () => Results.Ok("Alive"));

        app.Map("/health/ready", async (EsbDbContext db, IConnectionMultiplexer redis) =>
        {
            var canConnect = await db.Database.CanConnectAsync();
            var redisReady = redis.IsConnected;


            return canConnect & redisReady
                ? Results.Ok(new { status = "Ready" })
                : Results.StatusCode(503);
        });

        app.Map("/health", () => Results.Ok(new
        {
            status = "Healthy",
            service = gateway!.NodeName,
            timestamp = DateTime.UtcNow
        }));
    }

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var config = builder.Configuration;

        services.AddControllersWithViews();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddStackExchangeRedisCache(options =>
        {
            var redis = config.GetSection("Redis").Get<Config.Redis>()
                ?? throw new InvalidOperationException("Redis configuration is missing.");
            options.Configuration = redis.Configuration;
            options.InstanceName = redis.InstanceName;
        });
        services.AddSingleton<RedisCacheService>();
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var redis = config.GetSection("Redis").Get<Config.Redis>()
                ?? throw new InvalidOperationException("Redis configuration is missing.");
            return ConnectionMultiplexer.Connect(redis.Configuration);
        });
        services.AddSingleton<ServiceCallStatsCache>();
        services.AddTransient<LoggingHandler>();
        services.AddMemoryCache();
        services.AddScoped<AdminAuthService>();
        services.AddScoped<ICaptchaService, CaptchaService>();

            services.AddHttpContextAccessor();
        services.AddScoped<IAuditUserContext, AuditUserContext>();

        // Sql Server DbContext
        //services.AddDbContext<EsbDbContext>(options =>
        //    options.UseSqlServer(config.GetConnectionString("Default")));

        services.AddDbContext<EsbDbContext>(options =>
        {
            var connectionString = config.GetConnectionString("Default")
                ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
                npgsql.CommandTimeout(60);
            });
        });

        // Polly HttpClient
        services.AddHttpClient("esb")
            .AddHttpMessageHandler<LoggingHandler>()
            .ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestVersion = HttpVersion.Version11;
                client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;
            })
                .ConfigurePrimaryHttpMessageHandler(sp =>
                {
                    var options = sp.GetRequiredService<IOptions<AppSettings>>().Value;
                    var env = sp.GetRequiredService<IWebHostEnvironment>();

                    var handler = new HttpClientHandler();

                    var tls = options.Gateway.TLS;

                    if (tls != null)
                    {
                        if (!string.IsNullOrWhiteSpace(tls.Protocols))
                        {
                            var protocols = tls.Protocols
                                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .Select(p => Enum.Parse<SslProtocols>(p.Trim(), true))
                                .Aggregate((current, next) => current | next);

                            handler.SslProtocols = protocols;
                        }

                        if (env.IsDevelopment() || tls.SkipCertificateValidation)
                        {
                            handler.ServerCertificateCustomValidationCallback =
                                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
                        }
                    }

                    return handler;
                });

        services.AddSingleton<ServiceCallLogWriter>();
        services.AddScoped<PortalUsageService>();
        services.AddScoped<AdminMonitoringService>();
        services.AddHostedService<ServiceCallAggregationHostedService>();

        // DI Services
        services.AddScoped<UserRepository>();
        services.AddScoped<TokenRepository>();
        services.AddScoped<TokenService>();
        services.AddScoped<UserSubscriptionRepository>();
        services.AddScoped<UserSubscriptionService>();
        services.AddScoped<UserService>();
        services.AddScoped<ServiceContextRepository>();
        services.AddScoped<ServiceContextService>();
        services.AddScoped<ServiceAdminRepository>();
        services.AddScoped<UserAdminRepository>();
        services.AddScoped<SecurityAdminRepository>();
        services.AddScoped<SubscriptionAdminRepository>();
        services.AddScoped<SwaggerBuilder>();
        services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
        services.AddScoped<IMD5Hasher, MD5Hasher>();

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
        var security = builder.Configuration.GetSection("Security").Get<Config.Security>();

        if (security?.Jwt.SigningKey.Path is null)
            throw new InvalidCertificatePathExceptions();

        var certPath = Path.Combine(Environment.CurrentDirectory, security.Jwt.SigningKey.Path);
        var cert = new X509Certificate2(certPath, security?.Jwt.SigningKey.Password);

            var adminAuth = builder.Configuration.GetSection("AdminAuth").Get<AdminAuthSettings>() ?? new AdminAuthSettings();

            builder.Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = security?.Jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = security?.Jwt.Audience,

                    ValidateLifetime = true,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new X509SecurityKey(cert),

                    RequireSignedTokens = true
                };

                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = ctx => Task.CompletedTask,
                        OnTokenValidated = ctx => Task.CompletedTask
                    };
                })
                .AddCookie(PortalAuthConstants.Scheme, options =>
                {
                    options.Cookie.Name = PortalAuthConstants.CookieName;
                    options.LoginPath = "/Zurvan/portal/account/login";
                    options.AccessDeniedPath = "/Zurvan/portal/account/login";
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                })
                .AddCookie(AdminAuthConstants.Scheme, options =>
                {
                    options.Cookie.Name = AdminAuthConstants.CookieName;
                    options.LoginPath = "/Zurvan/admin/account/login";
                    options.AccessDeniedPath = "/Zurvan/admin/account/login";
                    options.ExpireTimeSpan = TimeSpan.FromHours(adminAuth.SessionHours);
                    options.SlidingExpiration = true;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Strict;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                });
        }

        private static void ConfigureAuth(IServiceCollection services, IConfiguration config)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(AdminAuthConstants.Policy, policy =>
                {
                    policy.AddAuthenticationSchemes(AdminAuthConstants.Scheme);
                    policy.RequireRole(AdminAuthConstants.AdminRole, AdminAuthConstants.SuperAdminRole);
                });

                options.AddPolicy(AdminAuthConstants.SuperAdminPolicy, policy =>
                {
                    policy.AddAuthenticationSchemes(AdminAuthConstants.Scheme);
                    policy.RequireRole(AdminAuthConstants.SuperAdminRole);
                });
            });
        }

    private static void ConfigureKestrel(WebApplicationBuilder builder)
    {
        var gateway = builder.Configuration.GetSection("Gateway").Get<Gateway>();

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.ListenAnyIP(gateway!.Listener.Port);
            options.Limits.MaxConcurrentConnections = 10000;
            options.Limits.MaxRequestBodySize = 10 * 1024 * 1024;
            //options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(1);
            //options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
            //options.Limits.Http2.MaxStreamsPerConnection = 100;
        });
    }

    private static void ConfigurePipelines(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(
                c =>
                {
                    // Controller Swagger
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Controller APIs");

                    // Dynamic Swagger
                    c.SwaggerEndpoint("/swagger/dynamic.json", "Zurvan Dynamic APIs");
                }
                );
        }

        app.UseStaticFiles();

        app.MapGet("/swagger/dynamic.json", async (SwaggerBuilder builder) =>
        {
            var doc = await builder.BuildOpenApi();
            var stream = new MemoryStream();
            var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true);
            var jsonWriter = new OpenApiJsonWriter(writer);
            doc.SerializeAsV3(jsonWriter);
            await writer.FlushAsync();
            stream.Position = 0;

            return Results.Stream(stream, "application/json");
        }).ExcludeFromDescription();

        // =========================
        // Zurvan API PIPELINE
        // =========================
        app.MapWhen(ctx => ctx.Request.Path.StartsWithSegments("/Zurvan"), zurvan =>
        {
            // TODO: Please review and validate the CORS policy configuration for the frontend (UI).
            // TODO: Ensure it correctly handles allowed origins, headers, and credentials if required.
            // TODO: The token endpoint (/zurvan/auth/token) is currently under the Admin UI pipeline.
            zurvan.UseCors("GatewayCors");
            zurvan.UseMiddleware<AdminAuditMiddleware>();
            zurvan.UseRouting();
            zurvan.UseAuthentication();
            zurvan.UseAuthorization();

            zurvan.UseEndpoints(endpoints =>
            {
                endpoints.MapAreaControllerRoute(
                    name: "portal",
                    areaName: "Portal",
                    pattern: "Zurvan/portal/{controller=Home}/{action=Index}/{id?}");
                endpoints.MapAreaControllerRoute(
                    name: "admin",
                    areaName: "Admin",
                    pattern: "Zurvan/admin/{controller=Home}/{action=Index}/{id?}");
                endpoints.MapControllers();
            });
        });

        // =========================
        // ESB PIPELINE
        // =========================
        app.MapWhen(ctx =>
                !ctx.Request.Path.StartsWithSegments("/Zurvan") &&
                !ctx.Request.Path.StartsWithSegments("/swagger") &&
                !ctx.Request.Path.StartsWithSegments("/") &&
                !ctx.Request.Path.StartsWithSegments("/health"),
            esbApp =>
            {
                esbApp.UseCors("GatewayCors");
                esbApp.UseAuthentication();
                esbApp.UseAuthorization();
                esbApp.UseMiddleware<GlobalExceptionMiddleware>();
                esbApp.UseMiddleware<InitiateMiddleware>();
                esbApp.UseMiddleware<RequestLoggingMiddleware>();
                esbApp.UseMiddleware<EdgeSecurityMiddleware>();
                esbApp.UseMiddleware<AuthMiddleware>();
                esbApp.UseMiddleware<ServiceContextMiddleware>();
                esbApp.UseMiddleware<SubscriptionMiddleware>();
                esbApp.UseMiddleware<SubscriptionRateLimitMiddleware>();
                esbApp.UseMiddleware<CredentialEnrichmentMiddleware>();
                esbApp.UseMiddleware<DynamicProxyMiddleware>();
            });
    }
}