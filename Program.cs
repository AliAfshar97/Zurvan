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
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using Polly;

using Yarp.ReverseProxy.Transforms;

namespace EsbOne
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddTransient<LoggingHandler>();

            builder.Services.AddDbContext<EsbDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
            builder.Services.AddHttpClient("esb")
                .AddHttpMessageHandler<LoggingHandler>()
                .ConfigureHttpClient(client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(30);
                    client.DefaultRequestVersion = HttpVersion.Version11;
                    client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;
                })
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    SslProtocols = System.Security.Authentication.SslProtocols.Tls13,
                    //ServerCertificateCustomValidationCallback =
                    //    HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                });
            //.AddPolicyHandler(HttpClientPolicy.GetRetryPolicy())
            //.AddPolicyHandler(HttpClientPolicy.GetCircuitBreakerPolicy());

            AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
            builder.Services.AddScoped<UserRepository>();
            builder.Services.AddScoped<TokenRepository>();
            builder.Services.AddScoped<TokenService>();
            builder.Services.AddScoped<UserSubscriptionRepository>();
            builder.Services.AddScoped<UserSubscriptionService>();
            builder.Services.AddScoped<UserService>();
            builder.Services.AddScoped<ServiceContextRepository>();
            builder.Services.AddScoped<ServiceContextService>();


            builder.Services
                .AddOptions<AppSettings>()
                .Bind(builder.Configuration)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.Configure<ApiBehaviorOptions>(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });

            var jwt = builder.Configuration.GetSection("Jwt").Get<Jwt>();
            var signingCertificatePfxPath = jwt?.SigningKey.Path;
            var signingCertificatePfxPassword = jwt?.SigningKey.Password;

            if (signingCertificatePfxPath is null)
                throw new InvalidCertificatePathExceptions();

            builder.Services.AddAuthentication("Bearer")
                .AddJwtBearer("Bearer", options =>
                {
                    var cert = new X509Certificate2(Path.Combine(Environment.CurrentDirectory, signingCertificatePfxPath)
                        ,
                        signingCertificatePfxPassword
                    );

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt?.Issuer,

                        ValidateAudience = true,
                        ValidAudience = jwt?.Audience,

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

            builder.WebHost.ConfigureKestrel(options =>
            {
                options.AddServerHeader = false;
            });

            var app = builder.Build();


            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.MapWhen(ctx => ctx.Request.Path.StartsWithSegments("/zorvan"), app =>
            {
                app.UseRouting();
                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllers();
                });

            });

            app.MapWhen(ctx => !ctx.Request.Path.StartsWithSegments("/zorvan") &&
                               !ctx.Request.Path.StartsWithSegments("/swagger"), esbApp =>
            {
                app.UseAuthentication();
                app.UseAuthorization();

                esbApp.UseMiddleware<AuthMiddleware>();
                esbApp.UseMiddleware<ServiceContextMiddleware>();
                esbApp.UseMiddleware<SubscriptionMiddleware>();
                esbApp.UseMiddleware<SecurityMiddleware>();
                esbApp.UseMiddleware<DynamicProxyMiddleware>();
            });

            //app.UseHttpsRedirection();
            app.Run();
        }

    }
}
