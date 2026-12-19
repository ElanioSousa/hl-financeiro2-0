using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using HLFinance.Application.Auth;
using HLFinance.Application.Categories;
using HLFinance.Application.Contacts;
using HLFinance.Application.FinancialAccounts;
using HLFinance.Application.Reports;
using HLFinance.Application.Titles;
using HLFinance.Domain.Enums;

namespace HLFinance.Tests.Integration;

public sealed class FinancialCoreIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public FinancialCoreIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task FullFinancialLifecycle_ShouldMaintainBalances_Idempotency_Reversals_And_Transfers()
    {
        var auth = await RegisterTenantAsync("fin_core@hlsoft.com.br", "Mercantil Senador Pompeu");
        var tenantId = auth.User.Tenants[0].Id;

        // 1. Criar Contas Financeiras (Caixa = 1000, Banco = 500)
        var caixa = await PostAsync<FinancialAccountDto>("/api/v1/financial-accounts", auth.AccessToken, tenantId,
            new CreateFinancialAccountRequest("Caixa Loja", AccountType.Cash, null, null, null, 1000.00m, new DateOnly(2026, 12, 1)));
        var banco = await PostAsync<FinancialAccountDto>("/api/v1/financial-accounts", auth.AccessToken, tenantId,
            new CreateFinancialAccountRequest("Banco do Brasil", AccountType.Checking, "Banco do Brasil", "1234", "99999-0", 500.00m, new DateOnly(2026, 12, 1)));

        // 2. Criar Categorias e Contato
        var catReceita = await PostAsync<CategoryDto>("/api/v1/categories", auth.AccessToken, tenantId,
            new CreateCategoryRequest("Vendas de Produtos", CategoryType.Income));
        var catDespesa = await PostAsync<CategoryDto>("/api/v1/categories", auth.AccessToken, tenantId,
            new CreateCategoryRequest("Fornecedores", CategoryType.Expense));
        var cliente = await PostAsync<ContactDto>("/api/v1/contacts", auth.AccessToken, tenantId,
            new CreateContactRequest("Maria Silva", "12345678901", ContactType.Customer, "88999990000", null, null, null));

        // 3. Criar Conta a Receber parcelada em 2x (600,00 = 2x 300,00)
        var receivables = await PostAsync<List<FinancialTitleDto>>("/api/v1/receivables", auth.AccessToken, tenantId,
            new CreateTitleRequest("Venda a prazo", cliente.Id, catReceita.Id, caixa.Id, 600.00m,
                new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 15), Installments: 2));

        receivables.Should().HaveCount(2);
        receivables.Sum(r => r.Amount).Should().Be(600.00m);

        // Parcelamento NÃO deve reconhecer dinheiro recebido antes da baixa
        var summaryBefore = await GetAsync<DashboardSummaryDto>(
            "/api/v1/dashboard/summary?startDate=2026-12-01&endDate=2026-12-31", auth.AccessToken, tenantId);
        summaryBefore.AvailableBalance.Should().Be(1500.00m);
        summaryBefore.RealizedIncome.Should().Be(0m);
        summaryBefore.PredictedIncome.Should().Be(300.00m); // 1ª parcela vence em dez/2026

        // 4. Baixa parcial da 1ª parcela (100,00) com Idempotency-Key
        var idempKey = Guid.NewGuid().ToString();
        var settleReq = new SettleTitleRequest(caixa.Id, 100.00m, new DateOnly(2026, 12, 10), PaymentMethod.Pix, "Entrada Pix");
        var settled1 = await PostAsync<FinancialTitleDto>(
            $"/api/v1/receivables/{receivables[0].Id}/settlements", auth.AccessToken, tenantId, settleReq, idempKey);
        var settled1Duplicate = await PostAsync<FinancialTitleDto>(
            $"/api/v1/receivables/{receivables[0].Id}/settlements", auth.AccessToken, tenantId, settleReq, idempKey);

        settled1.PaidAmount.Should().Be(100.00m);
        settled1.Status.Should().Be(TitleStatus.PartiallyPaid);
        settled1Duplicate.PaidAmount.Should().Be(100.00m); // Idempotência impediu duplicidade!

        // Baixa restante (200,00)
        var settledFull = await PostAsync<FinancialTitleDto>(
            $"/api/v1/receivables/{receivables[0].Id}/settlements", auth.AccessToken, tenantId,
            new SettleTitleRequest(caixa.Id, 200.00m, new DateOnly(2026, 12, 12), PaymentMethod.Cash, "Restante"));
        settledFull.Status.Should().Be(TitleStatus.Paid);

        // 5. Conta a Pagar (250,00) + Baixa + Estorno
        var payables = await PostAsync<List<FinancialTitleDto>>("/api/v1/payables", auth.AccessToken, tenantId,
            new CreateTitleRequest("Compra de estoque", null, catDespesa.Id, banco.Id, 250.00m,
                new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 10)));

        var paidTitle = await PostAsync<FinancialTitleDto>(
            $"/api/v1/payables/{payables[0].Id}/settlements", auth.AccessToken, tenantId,
            new SettleTitleRequest(banco.Id, 250.00m, new DateOnly(2026, 12, 10), PaymentMethod.BankTransfer, "TED"));
        paidTitle.Status.Should().Be(TitleStatus.Paid);

        // Estornar pagamento
        var settlementId = paidTitle.Settlements[0].Id;
        var reversedTitle = await PostAsync<FinancialTitleDto>(
            $"/api/v1/payables/{payables[0].Id}/settlements/{settlementId}/reverse", auth.AccessToken, tenantId,
            new ReverseSettlementRequest("Pagamento lançado na conta errada"));
        reversedTitle.PaidAmount.Should().Be(0m);
        reversedTitle.Settlements[0].IsReversed.Should().BeTrue();

        // 6. Transferência entre contas (Caixa -> Banco: 400,00)
        var transfer = await PostAsync<TransferResponse>("/api/v1/financial-accounts/transfers", auth.AccessToken, tenantId,
            new TransferRequest(caixa.Id, banco.Id, 400.00m, new DateOnly(2026, 12, 15), "Depósito bancário"));

        transfer.SourceNewBalance.Should().Be(900.00m); // 1000 + 300 - 400
        transfer.DestinationNewBalance.Should().Be(900.00m); // 500 - 250 + 250 + 400

        // 7. Verificar Dashboard final (transferência não afeta receitas nem despesas)
        var summaryAfter = await GetAsync<DashboardSummaryDto>(
            "/api/v1/dashboard/summary?startDate=2026-12-01&endDate=2026-12-31", auth.AccessToken, tenantId);

        summaryAfter.AvailableBalance.Should().Be(1800.00m); // 900 + 900
        summaryAfter.RealizedIncome.Should().Be(300.00m);
        summaryAfter.RealizedExpense.Should().Be(0m); // Pagamento foi estornado!
        summaryAfter.PeriodResult.Should().Be(300.00m);
    }

    [Fact]
    public async Task MultiTenancy_FinancialData_ShouldBeStrictlyIsolated()
    {
        var authA = await RegisterTenantAsync($"isoA_{Guid.NewGuid():N}@hlsoft.com.br", "Empresa A");
        var tenantA = authA.User.Tenants[0].Id;

        var authB = await RegisterTenantAsync($"isoB_{Guid.NewGuid():N}@hlsoft.com.br", "Empresa B");
        var tenantB = authB.User.Tenants[0].Id;

        var catA = await PostAsync<CategoryDto>("/api/v1/categories", authA.AccessToken, tenantA,
            new CreateCategoryRequest("Serviços A", CategoryType.Income));
        var titlesA = await PostAsync<List<FinancialTitleDto>>("/api/v1/receivables", authA.AccessToken, tenantA,
            new CreateTitleRequest("Fatura A", null, catA.Id, null, 150.00m, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 20)));

        // Usuário B tentando acessar título da Empresa A usando seu próprio tenantB -> 404 NotFound
        var req = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/receivables/{titlesA[0].Id}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);
        req.Headers.Add("X-Tenant-Id", tenantB.ToString());
        var res = await _client.SendAsync(req);
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Usuário B tentando forjar X-Tenant-Id = tenantA -> 403 Forbidden
        var reqSpoof = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/receivables/{titlesA[0].Id}");
        reqSpoof.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);
        reqSpoof.Headers.Add("X-Tenant-Id", tenantA.ToString());
        var resSpoof = await _client.SendAsync(reqSpoof);
        resSpoof.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<AuthResponse> RegisterTenantAsync(string email, string companyName)
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "Gestor", email, "SenhaForte@2026", companyName, companyName, "12345678000199"));
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private async Task<T> PostAsync<T>(string url, string token, Guid tenantId, object body, string? idempotencyKey = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Headers.Add("X-Tenant-Id", tenantId.ToString());
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
            req.Headers.Add("Idempotency-Key", idempotencyKey);
        req.Content = JsonContent.Create(body);

        var res = await _client.SendAsync(req);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> GetAsync<T>(string url, string token, Guid tenantId)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Headers.Add("X-Tenant-Id", tenantId.ToString());
        var res = await _client.SendAsync(req);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }
}
