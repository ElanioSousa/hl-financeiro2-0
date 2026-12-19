using FluentAssertions;
using HLFinance.Domain.Exceptions;
using HLFinance.Infrastructure.Services;

namespace HLFinance.Tests.Unit;

public sealed class FoundationTests
{
    [Fact]
    public void TenantContext_ShouldStartEmpty_AndSetTenantProperly()
    {
        var context = new TenantContext();
        context.HasTenant.Should().BeFalse();
        context.TenantId.Should().BeNull();

        var tenantId = Guid.CreateVersion7();
        context.SetTenant(tenantId);

        context.HasTenant.Should().BeTrue();
        context.TenantId.Should().Be(tenantId);

        context.Clear();
        context.HasTenant.Should().BeFalse();
    }

    [Fact]
    public void TenantAccessDeniedException_ShouldExposeExpectedCode()
    {
        var ex = new TenantAccessDeniedException();
        ex.Code.Should().Be("tenant_access_denied");
    }

    [Fact]
    public void DateTimeProvider_ShouldReturnBrazilDate()
    {
        var provider = new DateTimeProvider();
        provider.UtcNow.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
        provider.TodayBrazil.Year.Should().BeGreaterThanOrEqualTo(2026);
    }
}
