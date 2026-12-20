using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.DTOs.Requests;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Modelos;
using Grid.Infrastructure.Dados;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class CadastroRotasPostGisTests : IAsyncLifetime
{
    private const string ChaveJwtTeste = "chave-teste-integracao-grid-api-com-mais-de-32-bytes-2026";
    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_cadastro_rotas_testes")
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
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IServicoRoteamento>();
                    services.AddSingleton<IServicoRoteamento, ServicoRoteamentoDeterministico>();
                });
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
    public async Task CadastroRotasPublicasEPrivadas_DeveValidarDuplicidadeEAntiIdorNoPostGis()
    {
        var clientA = _factory!.CreateClient();
        var clientB = _factory.CreateClient();

        var tokenA = await CadastrarPilotoAsync(clientA, "piloto.a@grid.dev", "PilotoA");
        var tokenB = await CadastrarPilotoAsync(clientB, "piloto.b@grid.dev", "PilotoB");
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        // 1. Rota pública criada por A -> 201; duplicada pública por B -> 422 ROTA.DUPLICADA
        var reqPublica = CriarRequest("Rota Publica A", -23.5500, -46.6300, -23.5400, -46.6200, publica: true);
        var respPubA = await clientA.PostAsJsonAsync("/api/v1/rotas", reqPublica);
        Assert.Equal(HttpStatusCode.Created, respPubA.StatusCode);

        var respPubDup = await clientB.PostAsJsonAsync("/api/v1/rotas", reqPublica with { Nome = "Rota Publica B" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, respPubDup.StatusCode);
        var problemDupPub = await respPubDup.Content.ReadFromJsonAsync<ProblemDetails>(OpcoesJson);
        Assert.NotNull(problemDupPub);
        Assert.Equal("ROTA.DUPLICADA", problemDupPub.Extensions["codigoErro"]?.ToString());

        // 2. Rota privada de A -> 201; privada de B nas mesmas coordenadas -> 201; duplicar própria privada de A -> 422
        var reqPrivadaA = CriarRequest("Rota Privada A", -23.6000, -46.6500, -23.5900, -46.6400, publica: false);
        var respPrivA = await clientA.PostAsJsonAsync("/api/v1/rotas", reqPrivadaA);
        Assert.Equal(HttpStatusCode.Created, respPrivA.StatusCode);
        var rotaPrivadaA = await respPrivA.Content.ReadFromJsonAsync<RotaDetalheResponse>(OpcoesJson);
        Assert.NotNull(rotaPrivadaA);
        Assert.False(rotaPrivadaA.Publica);

        var respPrivB = await clientB.PostAsJsonAsync("/api/v1/rotas", reqPrivadaA with { Nome = "Rota Privada B" });
        Assert.Equal(HttpStatusCode.Created, respPrivB.StatusCode);

        var respPrivADup = await clientA.PostAsJsonAsync("/api/v1/rotas", reqPrivadaA with { Nome = "Rota Privada A2" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, respPrivADup.StatusCode);

        // 3. Anti-IDOR: Piloto B recebe 404 em detalhe, ranking, lider e minhas-melhores-tentativas da rota privada de A
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}/ranking")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}/lider")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientB.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}/minhas-melhores-tentativas")).StatusCode);

        // Piloto A (criador) acessa normalmente -> 200 OK
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}/ranking")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}/lider")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync($"/api/v1/rotas/{rotaPrivadaA.Id}/minhas-melhores-tentativas")).StatusCode);
    }

    private static async Task<string> CadastrarPilotoAsync(HttpClient client, string email, string apelido)
    {
        var resp = await client.PostAsJsonAsync(
            "/api/v1/auth/cadastrar",
            new CadastrarRequest(email, "SenhaForte@2026", apelido, null, null, true, TermoSegurancaConstantes.VersaoAtual));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>(OpcoesJson);
        Assert.NotNull(auth);
        return auth.TokenAcesso;
    }

    private static CriarRotaRequest CriarRequest(
        string nome,
        double latLargada,
        double lonLargada,
        double latChegada,
        double lonChegada,
        bool publica)
        => new CriarRotaRequest(
            Nome: nome,
            Descricao: "Rota criada no teste de integracao",
            PontoLargada: new PontoCoordenadaRequest(latLargada, lonLargada),
            PontoChegada: new PontoCoordenadaRequest(latChegada, lonChegada),
            PontosIntermediarios: null,
            NomeLocalLargada: "Largada",
            NomeLocalChegada: "Chegada",
            Cidade: "Sao Paulo",
            Estado: "SP",
            Publica: publica);

    private sealed class ServicoRoteamentoDeterministico : IServicoRoteamento
    {
        public Task<ResultadoRoteamento> CalcularTrajetoAsync(
            IReadOnlyList<CoordenadaRoteamento> pontos,
            double distanciaMaximaSnapMetros,
            CancellationToken cancellationToken)
        {
            var inicio = pontos[0];
            var fim = pontos[^1];
            var meio = new CoordenadaRoteamento((inicio.Latitude + fim.Latitude) / 2.0, (inicio.Longitude + fim.Longitude) / 2.0);
            return Task.FromResult(new ResultadoRoteamento(
                Sucesso: true,
                CodigoErro: null,
                MensagemErro: null,
                DistanciaMetros: 1850.0,
                Trajeto: [inicio, meio, fim],
                MaiorDesvioSnapMetros: 2.0));
        }
    }
}
