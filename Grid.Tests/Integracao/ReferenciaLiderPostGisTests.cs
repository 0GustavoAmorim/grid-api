using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class ReferenciaLiderPostGisTests : IAsyncLifetime
{
    private const int SridWgs84 = 4326;
    private const string ChaveJwtTeste = "chave-teste-integracao-grid-api-com-mais-de-32-bytes-2026";
    private static readonly Guid IdInterlagos = Guid.Parse("11111111-1111-4111-8111-111111111101");
    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_referencia_lider_testes")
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
    public async Task GetReferenciaLider_DeveExigirJwtERetornarAmostrasDeTelemetriaDoLider()
    {
        var client = _factory!.CreateClient();

        // 1. Sem JWT -> 401 Unauthorized
        var respSemToken = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/lider/referencia");
        Assert.Equal(HttpStatusCode.Unauthorized, respSemToken.StatusCode);

        // 2. Cadastrar piloto e registrar tentativa verificada com pontos reais no PostGIS
        var respCadastro = await client.PostAsJsonAsync(
            "/api/v1/auth/cadastrar",
            new CadastrarRequest("ghost.piloto@grid.dev", "SenhaForte@2026", "GhostPiloto", null, null, true, TermoSegurancaConstantes.VersaoAtual));
        Assert.Equal(HttpStatusCode.Created, respCadastro.StatusCode);
        var auth = await respCadastro.Content.ReadFromJsonAsync<AuthResponse>(OpcoesJson);
        Assert.NotNull(auth);

        var tentativaId = Guid.CreateVersion7();
        var t0 = DateTimeOffset.UtcNow.AddMinutes(-5);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.TentativasRota.Add(new TentativaRota
            {
                Id = tentativaId,
                RotaId = IdInterlagos,
                PilotoId = auth.Piloto.Id,
                Status = StatusTentativa.Verificada,
                IniciadaEm = t0,
                FinalizadaEm = t0.AddSeconds(20),
                TempoTotal = TimeSpan.FromSeconds(20),
                VelocidadeMediaKmh = 115.0,
                VelocidadeMaximaKmh = 172.0,
                DistanciaPercorridaMetros = 640.0,
                CriadoEm = t0,
                AtualizadoEm = t0,
                Pontos =
                [
                    new PontoTelemetria
                    {
                        Id = Guid.CreateVersion7(),
                        TentativaRotaId = tentativaId,
                        Sequencia = 1,
                        Posicao = new Point(-46.69725, -23.70110) { SRID = SridWgs84 },
                        VelocidadeKmh = 0.0,
                        DirecaoGraus = 180.0,
                        RegistradoEm = t0
                    },
                    new PontoTelemetria
                    {
                        Id = Guid.CreateVersion7(),
                        TentativaRotaId = tentativaId,
                        Sequencia = 2,
                        Posicao = new Point(-46.69860, -23.70245) { SRID = SridWgs84 },
                        VelocidadeKmh = 110.0,
                        DirecaoGraus = 210.0,
                        RegistradoEm = t0.AddSeconds(10)
                    },
                    new PontoTelemetria
                    {
                        Id = Guid.CreateVersion7(),
                        TentativaRotaId = tentativaId,
                        Sequencia = 3,
                        Posicao = new Point(-46.69295, -23.70615) { SRID = SridWgs84 },
                        VelocidadeKmh = 172.0,
                        DirecaoGraus = 140.0,
                        RegistradoEm = t0.AddSeconds(20)
                    }
                ]
            });

            await db.SaveChangesAsync();
        }

        // 3. Autenticado -> 200 OK com PossuiLider == true e amostras crescentes
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.TokenAcesso);
        var respOk = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/lider/referencia");
        Assert.Equal(HttpStatusCode.OK, respOk.StatusCode);

        var referencia = await respOk.Content.ReadFromJsonAsync<ReferenciaLiderRotaResponse>(OpcoesJson);
        Assert.NotNull(referencia);
        Assert.True(referencia.PossuiLider);
        Assert.Equal(tentativaId, referencia.TentativaLiderId);
        Assert.True(referencia.Amostras.Count >= 2);
        Assert.Equal(0.0, referencia.Amostras[0].DistanciaAcumuladaMetros);
        Assert.Equal(0.0, referencia.Amostras[0].TempoDecorridoSegundos);
        Assert.True(referencia.Amostras[^1].DistanciaAcumuladaMetros > 0.0);
        Assert.True(referencia.Amostras[^1].TempoDecorridoSegundos > 0.0);
    }
}
