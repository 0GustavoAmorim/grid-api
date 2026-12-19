using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Grid.Application.Comum.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class RotasProximasIntegrationTests : IAsyncLifetime
{
    private const string ChaveJwtTeste = "chave-teste-integracao-grid-api-com-mais-de-32-bytes-2026";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_rotas_proximas_testes")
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
        var seedService = scope.ServiceProvider.GetRequiredService<ISeedRotasService>();
        await seedService.ExecutarAsync();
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
    public async Task GetRotasComProximidade_DeveFiltrarOrdenarPorDistanciaEValidarRaioMaximo()
    {
        var client = _factory!.CreateClient();

        // Autenticação JWT obrigatória para endpoints de rotas
        var respCadastro = await client.PostAsJsonAsync(
            "/api/v1/auth/cadastrar",
            new CadastrarRequest("rotas.proximas@grid.dev", "SenhaForte@2026", "RotasProx", null, null, true, TermoSegurancaConstantes.VersaoAtual));
        Assert.Equal(HttpStatusCode.Created, respCadastro.StatusCode);
        var auth = await respCadastro.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.TokenAcesso);

        // 1. Raio 10 km próximo a Interlagos -> apenas Interlagos (< 2000 m)
        var resp10Km = await client.GetAsync("/api/v1/rotas?latitude=-23.7036&longitude=-46.6997&raioKm=10");
        Assert.Equal(HttpStatusCode.OK, resp10Km.StatusCode);

        var lista10Km = await resp10Km.Content.ReadFromJsonAsync<ListaPaginadaResponse<RotaResumoResponse>>();
        Assert.NotNull(lista10Km);
        Assert.Equal(1, lista10Km.TotalItens);
        var interlagos = Assert.Single(lista10Km.Itens);
        Assert.Equal("Interlagos - S do Senna a Reta Oposta", interlagos.Nome);
        Assert.NotNull(interlagos.DistanciaAteLargadaMetros);
        Assert.True(interlagos.DistanciaAteLargadaMetros.Value < 2000.0);

        // 2. Raio 60 km -> Interlagos em 1o, Franco da Rocha em 2o, sem Curitiba
        var resp60Km = await client.GetAsync("/api/v1/rotas?latitude=-23.7036&longitude=-46.6997&raioKm=60");
        Assert.Equal(HttpStatusCode.OK, resp60Km.StatusCode);

        var lista60Km = await resp60Km.Content.ReadFromJsonAsync<ListaPaginadaResponse<RotaResumoResponse>>();
        Assert.NotNull(lista60Km);
        Assert.Equal(2, lista60Km.TotalItens);
        Assert.Equal(2, lista60Km.Itens.Count);
        Assert.Equal("Interlagos - S do Senna a Reta Oposta", lista60Km.Itens[0].Nome);
        Assert.Equal("Franco da Rocha - ETEC a Ponte da Barragem de Mairipora", lista60Km.Itens[1].Nome);
        Assert.True(lista60Km.Itens[0].DistanciaAteLargadaMetros < lista60Km.Itens[1].DistanciaAteLargadaMetros);

        // 3. Raio 500 km (acima do limite de 100 km) -> 422 ProblemDetails
        var resp500Km = await client.GetAsync("/api/v1/rotas?latitude=-23.7036&longitude=-46.6997&raioKm=500");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp500Km.StatusCode);

        var problem = await resp500Km.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(422, problem.Status);
    }
}
