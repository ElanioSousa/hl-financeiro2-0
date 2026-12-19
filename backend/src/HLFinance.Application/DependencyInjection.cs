using FluentValidation;
using HLFinance.Application.Auth;
using HLFinance.Application.Categories;
using HLFinance.Application.Contacts;
using HLFinance.Application.FinancialAccounts;
using HLFinance.Application.Reports;
using HLFinance.Application.Tenants;
using HLFinance.Application.Titles;
using Microsoft.Extensions.DependencyInjection;

namespace HLFinance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<AuthService>();
        services.AddScoped<TenantService>();
        services.AddScoped<FinancialAccountService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<ContactService>();
        services.AddScoped<FinancialTitleService>();
        services.AddScoped<DashboardAndReportsService>();
        return services;
    }
}
