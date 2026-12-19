using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Infrastructure.Dados;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class AuthIntegrationTests : IAsyncLifetime
{
    private const string ChaveJwtTeste = "chave-teste-integracao-grid-api-com-mais-de-32-bytes-2026";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_auth_testes")
        .Build();

    private WebApplicationFactory<Program>? _factory;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:DefaultConnection", _container.GetConnectionString());
                builder.UseSetting("Jwt:ChaveAssinatura", ChaveJwtTeste);
                builder.UseSetting("Seed:ExecutarNaInicializacao", "false");
            });

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }

    [Fact]
    public async Task FluxoCompletoAuthSeguranca_DeveValidarJwtRotacaoReusoLockoutERateLimit()
    {
        var client = _factory!.CreateClient();

        // 1. Rotas públicas (/api/v1/saude) vs protegidas (FallbackPolicy / [Authorize])
        var respostaSaude = await client.GetAsync("/api/v1/saude");
        Assert.Equal(HttpStatusCode.OK, respostaSaude.StatusCode);

        var respostaRotasSemToken = await client.GetAsync("/api/v1/rotas");
        Assert.Equal(HttpStatusCode.Unauthorized, respostaRotasSemToken.StatusCode);

        var respostaPerfilSemToken = await client.GetAsync("/api/v1/pilotos/eu");
        Assert.Equal(HttpStatusCode.Unauthorized, respostaPerfilSemToken.StatusCode);

        var respostaTentativaSemToken = await client.PostAsJsonAsync(
            $"/api/v1/rotas/{Guid.NewGuid()}/tentativas",
            new { pontos = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.Unauthorized, respostaTentativaSemToken.StatusCode);

        // 2. Cadastro + acesso autenticado com JWT
        var cadastrarReq = new CadastrarRequest(
            "piloto.integracao@grid.dev",
            "SenhaForte@2026",
            "Piloto_Integ",
            "Piloto Integracao",
            "SP",
            true,
            TermoSegurancaConstantes.VersaoAtual);

        var respostaCadastro = await client.PostAsJsonAsync("/api/v1/auth/cadastrar", cadastrarReq);
        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var authCadastro = await respostaCadastro.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authCadastro);
        Assert.False(string.IsNullOrWhiteSpace(authCadastro.TokenAcesso));
        Assert.False(string.IsNullOrWhiteSpace(authCadastro.RefreshToken));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authCadastro.TokenAcesso);
        var respostaPerfilComToken = await client.GetAsync("/api/v1/pilotos/eu");
        Assert.Equal(HttpStatusCode.OK, respostaPerfilComToken.StatusCode);
        client.DefaultRequestHeaders.Authorization = null;

        // 3. Rotação de Refresh Token + Detecção de Reuso (revoga família inteira)
        var respostaRenovar = await client.PostAsJsonAsync(
            "/api/v1/auth/renovar",
            new RenovarTokenRequest(authCadastro.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, respostaRenovar.StatusCode);

        var authRenovado = await respostaRenovar.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authRenovado);
        Assert.NotEqual(authCadastro.RefreshToken, authRenovado.RefreshToken);

        // Reutilizar o refresh token antigo -> 401 e revoga a família
        var respostaReuso = await client.PostAsJsonAsync(
            "/api/v1/auth/renovar",
            new RenovarTokenRequest(authCadastro.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, respostaReuso.StatusCode);

        // O token novo da mesma família também deve estar revogado -> 401
        var respostaTokenDaFamiliaRevogada = await client.PostAsJsonAsync(
            "/api/v1/auth/renovar",
            new RenovarTokenRequest(authRenovado.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, respostaTokenDaFamiliaRevogada.StatusCode);

        // 4. Lockout após 5 falhas de login
        for (var i = 0; i < 5; i++)
        {
            var falha = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new LoginRequest("piloto.integracao@grid.dev", "SenhaErrada@2026"));
            Assert.Equal(HttpStatusCode.Unauthorized, falha.StatusCode);
        }

        var bloqueado = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("piloto.integracao@grid.dev", "SenhaForte@2026"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, bloqueado.StatusCode);

        // 5. Rate Limiting ("auth": 10 req/min por IP; já fizemos 10 acima -> próximas devem dar 429)
        var rateLimited = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest("piloto.integracao@grid.dev", "SenhaForte@2026"));
        Assert.Equal(HttpStatusCode.TooManyRequests, rateLimited.StatusCode);
    }
}
