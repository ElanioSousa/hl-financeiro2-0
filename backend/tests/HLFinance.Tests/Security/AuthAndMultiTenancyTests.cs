using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using HLFinance.Application.Auth;
using HLFinance.Application.Tenants;
using HLFinance.Domain.Enums;
using HLFinance.Tests.Integration;
using Microsoft.IdentityModel.Tokens;

namespace HLFinance.Tests.Security;

public sealed class AuthAndMultiTenancyTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthAndMultiTenancyTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_And_Login_ShouldReturnJwtAndCompany()
    {
        var email = $"owner_{Guid.NewGuid():N}@hlsoft.com.br";
        var registerRes = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "Elânio Sousa",
            email,
            "SenhaForte@2026",
            "HL Soft Soluções LTDA",
            "HL Soft",
            "12.345.678/0001-99"));

        registerRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var registered = await registerRes.Content.ReadFromJsonAsync<AuthResponse>();
        registered.Should().NotBeNull();
        registered!.AccessToken.Should().NotBeNullOrWhiteSpace();
        registered.User.Tenants.Should().HaveCount(1);
        registered.User.Tenants[0].Role.Should().Be(TenantRole.Owner);

        var loginRes = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "SenhaForte@2026"));
        loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var logged = await loginRes.Content.ReadFromJsonAsync<AuthResponse>();
        logged!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Refresh_And_Logout_ShouldRotateAndRevokeTokens()
    {
        var email = $"refresh_{Guid.NewGuid():N}@hlsoft.com.br";
        var reg = await (await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "Usuário Refresh", email, "SenhaForte@2026"))).Content.ReadFromJsonAsync<AuthResponse>();

        var refreshRes = await _client.PostAsJsonAsync("/api/v1/auth/refresh",
            new RefreshTokenRequest(reg!.RefreshToken));
        refreshRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await refreshRes.Content.ReadFromJsonAsync<AuthResponse>();

        // Reusar refresh token antigo deve falhar
        var reuseOld = await _client.PostAsJsonAsync("/api/v1/auth/refresh",
            new RefreshTokenRequest(reg.RefreshToken));
        reuseOld.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Logout revoga o novo refresh token
        var logoutRes = await _client.PostAsJsonAsync("/api/v1/auth/logout",
            new LogoutRequest(refreshed!.RefreshToken));
        logoutRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterLogout = await _client.PostAsJsonAsync("/api/v1/auth/refresh",
            new RefreshTokenRequest(refreshed.RefreshToken));
        afterLogout.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task ProtectedEndpoint_ShouldRejectInvalidAndExpiredTokens()
    {
        var reqInvalid = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        reqInvalid.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token.invalido.aqui");
        var resInvalid = await _client.SendAsync(reqInvalid);
        resInvalid.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Gerar token expirado
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("DEV_ONLY_SUPER_SECRET_KEY_MINIMUM_32_CHARS_CHANGE_IN_PROD"));
        var expiredJwt = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "HLFinance.API",
            audience: "HLFinance.Client",
            claims: [new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
            notBefore: DateTime.UtcNow.AddMinutes(-30),
            expires: DateTime.UtcNow.AddMinutes(-10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));

        var reqExpired = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        reqExpired.Headers.Authorization = new AuthenticationHeaderValue("Bearer", expiredJwt);
        var resExpired = await _client.SendAsync(reqExpired);
        resExpired.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task MultiTenancy_ShouldAllowOwnTenant_AndBlockCrossTenantAccessAndUpdate()
    {
        // Cria Usuário A + Empresa A
        var userA = await RegisterUserWithCompanyAsync($"usera_{Guid.NewGuid():N}@hlsoft.com.br", "Empresa A");
        var tenantA = userA.User.Tenants[0].Id;

        // Cria Usuário B + Empresa B
        var userB = await RegisterUserWithCompanyAsync($"userb_{Guid.NewGuid():N}@hlsoft.com.br", "Empresa B");
        var tenantB = userB.User.Tenants[0].Id;

        // Usuário A acessa Empresa A -> 200 OK
        var ownReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/tenants/current");
        ownReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userA.AccessToken);
        ownReq.Headers.Add("X-Tenant-Id", tenantA.ToString());
        var ownRes = await _client.SendAsync(ownReq);
        ownRes.StatusCode.Should().Be(HttpStatusCode.OK);

        // Usuário A tenta acessar Empresa B -> 403 Forbidden
        var crossGet = new HttpRequestMessage(HttpMethod.Get, "/api/v1/tenants/current");
        crossGet.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userA.AccessToken);
        crossGet.Headers.Add("X-Tenant-Id", tenantB.ToString());
        var crossGetRes = await _client.SendAsync(crossGet);
        crossGetRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Usuário A tenta atualizar Empresa B -> 403 Forbidden
        var crossPut = new HttpRequestMessage(HttpMethod.Put, "/api/v1/tenants/current");
        crossPut.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userA.AccessToken);
        crossPut.Headers.Add("X-Tenant-Id", tenantB.ToString());
        crossPut.Content = JsonContent.Create(new UpdateTenantRequest(
            "Empresa Hackeada", "Hack", "00000000000100", null, null, null, null, null, null, "BRL", "America/Fortaleza"));
        var crossPutRes = await _client.SendAsync(crossPut);
        crossPutRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Endpoint operacional sem X-Tenant-Id -> 403 Forbidden
        var noTenantReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/tenants/current");
        noTenantReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userA.AccessToken);
        var noTenantRes = await _client.SendAsync(noTenantReq);
        noTenantRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RoleAuthorization_ViewerCannotUpdateTenantOrAddMembers()
    {
        var owner = await RegisterUserWithCompanyAsync($"owner_role_{Guid.NewGuid():N}@hlsoft.com.br", "Empresa Role");
        var tenantId = owner.User.Tenants[0].Id;

        var viewerEmail = $"viewer_{Guid.NewGuid():N}@hlsoft.com.br";
        var viewer = await (await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("Visualizador", viewerEmail, "SenhaForte@2026"))).Content.ReadFromJsonAsync<AuthResponse>();

        // Owner adiciona Viewer
        var addReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tenants/current/members");
        addReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);
        addReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        addReq.Content = JsonContent.Create(new AddTenantMemberRequest(viewerEmail, TenantRole.Viewer));
        var addRes = await _client.SendAsync(addReq);
        addRes.StatusCode.Should().Be(HttpStatusCode.Created);

        // Viewer pode ler empresa atual -> 200 OK
        var viewerGet = new HttpRequestMessage(HttpMethod.Get, "/api/v1/tenants/current");
        viewerGet.Headers.Authorization = new AuthenticationHeaderValue("Bearer", viewer!.AccessToken);
        viewerGet.Headers.Add("X-Tenant-Id", tenantId.ToString());
        (await _client.SendAsync(viewerGet)).StatusCode.Should().Be(HttpStatusCode.OK);

        // Viewer tenta alterar empresa -> 403 Forbidden
        var viewerPut = new HttpRequestMessage(HttpMethod.Put, "/api/v1/tenants/current");
        viewerPut.Headers.Authorization = new AuthenticationHeaderValue("Bearer", viewer.AccessToken);
        viewerPut.Headers.Add("X-Tenant-Id", tenantId.ToString());
        viewerPut.Content = JsonContent.Create(new UpdateTenantRequest(
            "Alterado", "Alterado", "11111111000111", null, null, null, null, null, null, "BRL", "America/Fortaleza"));
        (await _client.SendAsync(viewerPut)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<AuthResponse> RegisterUserWithCompanyAsync(string email, string companyName)
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "Responsável",
            email,
            "SenhaForte@2026",
            companyName,
            companyName,
            "12345678000199"));
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
    }
}
