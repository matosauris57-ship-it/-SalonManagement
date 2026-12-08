using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Salon.Application.Behaviors;
using Salon.Application.UseCases.Analytics;
using Salon.Application.UseCases.Auth;
using Salon.Application.UseCases.Auth.Users;
using Salon.Application.UseCases.Bookings;
using Salon.Application.UseCases.Branches;
using Salon.Application.UseCases.CashDrawer;
using Salon.Application.UseCases.Categories;
using Salon.Application.UseCases.Commissions;
using Salon.Application.UseCases.Customers;
using Salon.Application.UseCases.Inventory;
using Salon.Application.UseCases.Reconciliation;
using Salon.Application.UseCases.Reports;
using Salon.Application.UseCases.Sales;
using Salon.Application.UseCases.Services;
using Salon.Application.UseCases.StaffManagement;
using Salon.Application.UseCases.StaffSchedules;
using Salon.Application.UseCases.Users;

namespace Salon.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // Existing handler-style use cases (kept for controllers during MediatR migration)
        services.AddScoped<CreateBookingHandler>();
        services.AddScoped<CreateServiceHandler>();
        services.AddScoped<CreateStaffHandler>();
        services.AddScoped<GetBookingByIdHandler>();
        services.AddScoped<GetBookingsHandler>();
        services.AddScoped<CreateCustomerHandler>();
        services.AddScoped<GetAllCustomersHandler>();
        services.AddScoped<GetServiceByIdHandler>();
        services.AddScoped<GetServicesHandler>();
        services.AddScoped<GetStaffHandler>();
        services.AddScoped<GetStaffByIdHandler>();
        services.AddScoped<CreateSaleHandler>();
        services.AddScoped<GetSalesHandler>();
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<RefreshTokenHandler>();
        services.AddScoped<UpdateBookingHandler>();
        services.AddScoped<ConfirmBookingHandler>();
        services.AddScoped<CancelBookingHandler>();
        services.AddScoped<DeleteBookingHandler>();
        services.AddScoped<GetAuditLogsHandler>();
        services.AddScoped<UpdateServiceHandler>();
        services.AddScoped<DeleteServiceHandler>();
        services.AddScoped<GetServiceAuditLogsHandler>();
        services.AddScoped<RefundSaleHandler>();
        services.AddScoped<VoidSaleHandler>();
        services.AddScoped<GetSaleByIdHandler>();
        services.AddScoped<GetSalesByBookingHandler>();
        services.AddScoped<GetSaleAuditLogsHandler>();
        services.AddScoped<UpdateStaffHandler>();
        services.AddScoped<DeleteStaffHandler>();
        services.AddScoped<GetStaffScheduleHandler>();
        services.AddScoped<GetStaffAuditLogsHandler>();
        services.AddScoped<UpdateCustomerHandler>();
        services.AddScoped<UpdateCustomerNotesHandler>();
        services.AddScoped<DeleteCustomerHandler>();
        services.AddScoped<GetCustomerByIdHandler>();
        services.AddScoped<SearchCustomersHandler>();
        services.AddScoped<GetCustomerProfileHandler>();
        services.AddScoped<GetCustomerAuditLogsHandler>();
        services.AddScoped<CompleteBookingHandler>();
        services.AddScoped<GetWeeklyScheduleHandler>();
        services.AddScoped<UpsertStaffScheduleHandler>();
        services.AddScoped<DeleteStaffScheduleHandler>();
        services.AddScoped<CalculateCommissionHandler>();
        services.AddScoped<AdjustCommissionOnRefundHandler>();
        services.AddScoped<MarkCommissionPaidHandler>();
        services.AddScoped<GetStaffCommissionsHandler>();
        services.AddScoped<UpsertCommissionRuleHandler>();
        services.AddScoped<GetCommissionRulesHandler>();
        services.AddScoped<GetUsersHandler>();
        services.AddScoped<CreateUserHandler>();
        services.AddScoped<ResetPasswordHandler>();
        services.AddScoped<ChangePasswordHandler>();
        services.AddScoped<UpdateUserStatusHandler>();
        services.AddScoped<DeleteUserHandler>();
        services.AddScoped<GetDashboardAnalyticsHandler>();
        services.AddScoped<GetFinancialReportHandler>();
        services.AddScoped<GetDailyReconciliationHandler>();
        services.AddScoped<CloseDayHandler>();
        services.AddScoped<GetRecentReconciliationsHandler>();
        services.AddScoped<GetBranchesHandler>();
        services.AddScoped<CreateBranchHandler>();
        services.AddScoped<UpdateBranchHandler>();
        services.AddScoped<SetBranchActiveHandler>();
        services.AddScoped<CreateProductHandler>();
        services.AddScoped<GetProductsHandler>();
        services.AddScoped<AdjustStockHandler>();
        services.AddScoped<CreateCategoryHandler>();
        services.AddScoped<GetCategoriesHandler>();
        services.AddScoped<OpenCashDrawerHandler>();
        services.AddScoped<CloseCashDrawerHandler>();
        services.AddScoped<GetCashDrawerSessionsHandler>();

        return services;
    }
}
