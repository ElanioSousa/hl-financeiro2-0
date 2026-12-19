using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;
using HLFinance.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HLFinance.API.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireTenantAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var tenantContext = context.HttpContext.RequestServices.GetRequiredService<ITenantContext>();
        if (!tenantContext.HasTenant)
        {
            throw new TenantAccessDeniedException("Cabeçalho X-Tenant-Id obrigatório para acessar este recurso.");
        }

        await next();
    }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireTenantRoleAttribute : Attribute, IAsyncActionFilter
{
    private readonly TenantRole[] _allowedRoles;

    public RequireTenantRoleAttribute(params TenantRole[] allowedRoles)
    {
        _allowedRoles = allowedRoles;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var tenantContext = context.HttpContext.RequestServices.GetRequiredService<ITenantContext>();
        if (!tenantContext.HasTenant || !tenantContext.Role.HasValue)
        {
            throw new TenantAccessDeniedException("Contexto de empresa obrigatório.");
        }

        if (!_allowedRoles.Contains(tenantContext.Role.Value))
        {
            throw new TenantAccessDeniedException("Seu perfil nesta empresa não possui permissão para esta operação.");
        }

        await next();
    }
}
