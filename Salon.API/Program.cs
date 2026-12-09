using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Salon.API.Authorization;
using Salon.API.Email;
using Salon.API.Hosting;
using Salon.API.Messaging;
using Salon.API.Security;
using Salon.API.Middleware;
using Salon.API.Scheduling;
using Salon.Application.Auth;
using Salon.Application.Email;
using Salon.Application.Messaging;
using Salon.Application.Scheduling;
using Salon.Application;
using Salon.Application.Security;
using Salon.Infrastructure;
using Salon.Application.Common.Interfaces;
using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Security;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/salon-.log", rollingInterval: RollingInterval.Day));

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddSingleton<ISalonHours, SalonHoursStore>();
    builder.Services.AddSingleton<IEmailTemplateStore, EmailTemplateStore>();
    builder.Services.AddScoped<IBookingMailer, SmtpBookingMailer>();
    builder.Services.AddSingleton(builder.Configuration.GetSection("WhatsApp").Get<WhatsAppSettings>() ?? new WhatsAppSettings());
    builder.Services.AddHttpClient<IWhatsAppSender, MetaWhatsAppSender>();
    builder.Services.AddSingleton<PublicActionQuota>();
    builder.Services.AddSingleton<IRolePermissionStore, RolePermissionStore>();

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("auth", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        options.AddPolicy("looks", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 8,
                    Window = TimeSpan.FromMinutes(10),
                    QueueLimit = 0
                }));
    });

    builder.Services.AddHostedService<FrontendDevServerHostedService>();
    builder.Services.AddHostedService<BirthdayMailHostedService>();
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo { Title = "Salon API", Version = "v1" });
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter: Bearer {your JWT token}"
        });
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? new[] { "http://localhost:5174", "http://localhost:3000", "http://localhost:5173" };

    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var identitySync = scope.ServiceProvider.GetRequiredService<IIdentitySyncService>();

        if (db.Database.IsRelational())
            await db.Database.MigrateAsync();

        await identitySync.EnsureRolesAsync();

        await OwnerBootstrapper.EnsureOwnerAsync(
            db,
            hasher,
            identitySync,
            app.Configuration,
            app.Environment,
            app.Logger);

        // Never auto-insert demo/sample business data (security: no hardcoded people/emails/passwords).
        await SalonSeeder.SeedAsync(db, app.Logger);

        foreach (var user in db.DomainUsers.AsNoTracking().ToList())
            await identitySync.SyncUserAsync(user);
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Salon API v1"));
    }

    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseCors();
    app.UseMiddleware<ExceptionMiddleware>();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseMiddleware<BranchContextMiddleware>();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
