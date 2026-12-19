using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HLFinance.Application.Common.Interfaces;
using HLFinance.Domain.Exceptions;
using HLFinance.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace HLFinance.API.Middlewares;

public sealed class TenantResolutionMiddleware
{
    public const string TenantHeaderName = "X-Tenant-Id";
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, TenantContext tenantContext, IAppDbContext db)
    {
        tenantContext.Clear();

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userIdRaw = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (Guid.TryParse(userIdRaw, out var userId))
            {
                tenantContext.SetUser(userId);

                if (context.Request.Headers.TryGetValue(TenantHeaderName, out var headerValues))
                {
                    var rawTenantId = headerValues.FirstOrDefault();
                    if (!Guid.TryParse(rawTenantId, out var tenantId) || tenantId == Guid.Empty)
                    {
                        throw new TenantAccessDeniedException("Cabeçalho X-Tenant-Id inválido.");
                    }

                    var membership = await db.TenantUsers
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .Where(tu => tu.UserId == userId
                                     && tu.TenantId == tenantId
                                     && tu.IsActive
                                     && tu.Tenant.IsActive)
                        .Select(tu => new { tu.TenantId, tu.Role })
                        .FirstOrDefaultAsync(context.RequestAborted);

                    if (membership is null)
                    {
                        throw new TenantAccessDeniedException("Usuário não possui acesso autorizado à empresa informada.");
                    }

                    tenantContext.SetTenant(membership.TenantId, membership.Role);
                }
            }
        }

        await _next(context);
    }
}
