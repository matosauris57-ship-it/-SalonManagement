using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Salon.Application.Auth;
using Salon.Application.Common.Interfaces;
using Salon.Application.Security;
using Salon.Domain.Commissions;
using Salon.Domain.Interfaces;
using Salon.Infrastructure.Identity;
using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Persistence.Repository;
using Salon.Infrastructure.Persistence.Services;
using Salon.Application.Reports;
using Salon.Infrastructure.Reports;
using Salon.Infrastructure.Repositories;
using Salon.Infrastructure.Security;
using Salon.Infrastructure.Services;
using AppPasswordHasher = Salon.Infrastructure.Security.PasswordHasher;

namespace Salon.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<SalonDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Default"),
                sql => sql.EnableRetryOnFailure()));

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<SalonDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IPasswordHasher<ApplicationUser>, IdentityPasswordHasher>();
        services.AddScoped<IPasswordHasher, AppPasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IIdentitySyncService, IdentitySyncService>();

        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IStaffRepository, StaffRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IStaffScheduleRepository, StaffScheduleRepository>();
        services.AddScoped<ICommissionRepository, CommissionRepository>();
        services.AddScoped<ICommissionRuleRepository, CommissionRuleRepository>();
        services.AddScoped<ICommissionStrategyResolver, CommissionStrategyResolver>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IStockMovementRepository, StockMovementRepository>();
        services.AddScoped<IServiceCategoryRepository, ServiceCategoryRepository>();
        services.AddScoped<ICashDrawerRepository, CashDrawerRepository>();
        services.AddScoped<IDailyReconciliationRepository, DailyReconciliationRepository>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<ICurrentBranch, CurrentBranch>();
        services.AddScoped<IFinancialReportDocument, FinancialReportDocument>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        var jwtKey = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
            throw new InvalidOperationException(
                "Jwt:Key is missing or too short (min 32 chars). Configure it with User Secrets (Development) or environment variables (Production).");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.OwnerOnly, p => p.RequireRole(Roles.Owner));
            options.AddPolicy(AuthorizationPolicies.OwnerOrReception, p => p.RequireRole(Roles.Owner, Roles.Reception));
            options.AddPolicy(AuthorizationPolicies.AuthenticatedStaff,
                p => p.RequireRole(Roles.Owner, Roles.Reception, Roles.Staff));
        });

        return services;
    }
}
