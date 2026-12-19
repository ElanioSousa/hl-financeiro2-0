using FluentAssertions;
using HLFinance.Application.Titles;
using HLFinance.Domain.Entities;
using HLFinance.Domain.Enums;
using HLFinance.Domain.Exceptions;

namespace HLFinance.Tests.Unit;

public sealed class FinancialDomainTests
{
    [Fact]
    public void SplitInstallments_ShouldPreserveExactTotalWithoutLosingCents()
    {
        var installments = FinancialTitleService.SplitInstallments(100.00m, 3);

        installments.Should().HaveCount(3);
        installments.Sum().Should().Be(100.00m);
        installments.Should().ContainInOrder(33.34m, 33.33m, 33.33m);
    }

    [Fact]
    public void RegisterSettlement_ShouldHandlePartialAndFull_AndRejectOverpayment()
    {
        var today = new DateOnly(2026, 12, 19);
        var title = new FinancialTitle
        {
            TitleType = TitleType.Receivable,
            Description = "Venda de serviço",
            Amount = 500.00m,
            IssueDate = today,
            DueDate = today.AddDays(10)
        };

        title.RegisterSettlement(200.00m, today);
        title.Status.Should().Be(TitleStatus.PartiallyPaid);
        title.PaidAmount.Should().Be(200.00m);
        title.RemainingAmount.Should().Be(300.00m);

        var overpay = () => title.RegisterSettlement(300.01m, today);
        overpay.Should().Throw<DomainException>()
            .Which.Code.Should().Be("settlement_exceeds_balance");

        title.RegisterSettlement(300.00m, today);
        title.Status.Should().Be(TitleStatus.Paid);
        title.RemainingAmount.Should().Be(0m);
    }

    [Fact]
    public void RegisterSettlement_OnCanceledTitle_ShouldThrow()
    {
        var today = new DateOnly(2026, 12, 19);
        var title = new FinancialTitle
        {
            TitleType = TitleType.Payable,
            Description = "Aluguel",
            Amount = 1000m,
            Status = TitleStatus.Canceled,
            IssueDate = today,
            DueDate = today
        };

        var act = () => title.RegisterSettlement(100m, today);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("title_canceled");
    }
}
