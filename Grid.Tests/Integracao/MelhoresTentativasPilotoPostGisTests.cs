using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Entidades;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Infrastructure.Dados;
using Grid.Infrastructure.Dados.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Grid.Tests.Integracao;

public sealed class MelhoresTentativasPilotoPostGisTests : IAsyncLifetime
{
    private const string ChaveJwtTeste = "chave-teste-integracao-grid-api-com-mais-de-32-bytes-2026";
    private static readonly Guid IdInterlagos = Guid.Parse("11111111-1111-4111-8111-111111111101");
    private static readonly JsonSerializerOptions OpcoesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:16-3.4")
        .WithDatabase("grid_integracao_melhores_tentativas_testes")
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
    public async Task EndpointMinhasMelhoresTentativas_DeveExigirJwtRetornarTop3ComDeltaEFiltroPorClasse()
    {
        var client = _factory!.CreateClient();

        // 1. Sem JWT: /minhas-melhores-tentativas, /ranking e /lider -> 401 Unauthorized
        var semTokenMinhas = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/minhas-melhores-tentativas");
        Assert.Equal(HttpStatusCode.Unauthorized, semTokenMinhas.StatusCode);

        var semTokenRanking = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/ranking");
        Assert.Equal(HttpStatusCode.Unauthorized, semTokenRanking.StatusCode);

        var semTokenLider = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/lider");
        Assert.Equal(HttpStatusCode.Unauthorized, semTokenLider.StatusCode);

        // 2. Cadastrar piloto autenticado e outro piloto líder
        var respCadastroPiloto = await client.PostAsJsonAsync(
            "/api/v1/auth/cadastrar",
            new CadastrarRequest("meu.piloto@grid.dev", "SenhaForte@2026", "MeuPiloto", null, null, true, TermoSegurancaConstantes.VersaoAtual));
        Assert.Equal(HttpStatusCode.Created, respCadastroPiloto.StatusCode);
        var authMeuPiloto = await respCadastroPiloto.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authMeuPiloto);

        var respCadastroLider = await client.PostAsJsonAsync(
            "/api/v1/auth/cadastrar",
            new CadastrarRequest("lider.piloto@grid.dev", "SenhaForte@2026", "LiderPiloto", null, null, true, TermoSegurancaConstantes.VersaoAtual));
        Assert.Equal(HttpStatusCode.Created, respCadastroLider.StatusCode);
        var authLider = await respCadastroLider.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(authLider);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var agora = DateTimeOffset.UtcNow;

            var carroB = new Carro
            {
                Id = Guid.CreateVersion7(),
                PilotoId = authMeuPiloto.Piloto.Id,
                Marca = "Honda",
                Modelo = "Civic Si",
                Ano = 2008,
                Tracao = TipoTracao.FWD,
                PotenciaCv = 200,
                PesoKg = 1300m,
                Preparacao = EstagioPreparacao.Original,
                RelacaoPesoPotenciaKgPorCv = 6.500m,
                RelacaoPotenciaPesoCvPorTon = 153.85m,
                Classe = ClasseCarro.B,
                Principal = true,
                Ativo = true,
                CriadoEm = agora,
                AtualizadoEm = agora
            };
            var carroS = new Carro
            {
                Id = Guid.CreateVersion7(),
                PilotoId = authLider.Piloto.Id,
                Marca = "Porsche",
                Modelo = "911 GT3",
                Ano = 2023,
                Tracao = TipoTracao.RWD,
                PotenciaCv = 510,
                PesoKg = 1435m,
                Preparacao = EstagioPreparacao.Pista,
                RelacaoPesoPotenciaKgPorCv = 2.814m,
                RelacaoPotenciaPesoCvPorTon = 355.40m,
                Classe = ClasseCarro.S,
                Principal = true,
                Ativo = true,
                CriadoEm = agora,
                AtualizadoEm = agora
            };

            db.Carros.AddRange(carroB, carroS);
            db.TentativasRota.AddRange(
                // Líder geral (Classe S): 35.0s
                CriarTentativa(authLider.Piloto.Id, carroS.Id, ClasseCarro.S, StatusTentativa.Verificada, TimeSpan.FromSeconds(35), agora.AddMinutes(-10)),
                // Meu piloto: 5 verificadas (40s, 42s, 45s, 48s, 52s) + 1 rejeitada mais rápida (10s)
                CriarTentativa(authMeuPiloto.Piloto.Id, carroB.Id, ClasseCarro.B, StatusTentativa.Rejeitada, TimeSpan.FromSeconds(10), agora.AddMinutes(-9)),
                CriarTentativa(authMeuPiloto.Piloto.Id, carroB.Id, ClasseCarro.B, StatusTentativa.Verificada, TimeSpan.FromSeconds(52), agora.AddMinutes(-8)),
                CriarTentativa(authMeuPiloto.Piloto.Id, carroB.Id, ClasseCarro.B, StatusTentativa.Verificada, TimeSpan.FromSeconds(42), agora.AddMinutes(-7)),
                CriarTentativa(authMeuPiloto.Piloto.Id, carroB.Id, ClasseCarro.B, StatusTentativa.Verificada, TimeSpan.FromSeconds(48), agora.AddMinutes(-6)),
                CriarTentativa(authMeuPiloto.Piloto.Id, carroB.Id, ClasseCarro.B, StatusTentativa.Verificada, TimeSpan.FromSeconds(40), agora.AddMinutes(-5)),
                CriarTentativa(authMeuPiloto.Piloto.Id, carroB.Id, ClasseCarro.B, StatusTentativa.Verificada, TimeSpan.FromSeconds(45), agora.AddMinutes(-4)));

            await db.SaveChangesAsync();
        }

        // 3. Autenticado: /ranking e /lider -> 200; /minhas-melhores-tentativas -> top 3 (40s, 42s, 45s), delta = 5.0s, EhLiderAtual = false
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authMeuPiloto.TokenAcesso);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/ranking")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/lider")).StatusCode);

        var respGeral = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/minhas-melhores-tentativas");
        Assert.Equal(HttpStatusCode.OK, respGeral.StatusCode);

        var geral = await respGeral.Content.ReadFromJsonAsync<MinhasMelhoresTentativasResponse>(OpcoesJson);
        Assert.NotNull(geral);
        Assert.False(geral.EhLiderAtual);
        Assert.Equal(35.0, geral.TempoLiderSegundos);
        Assert.Equal(5.0, geral.DeltaParaLiderSegundos);
        Assert.Equal(3, geral.MelhoresTentativas.Count);
        Assert.Equal([1, 2, 3], geral.MelhoresTentativas.Select(t => t.PosicaoPessoal).ToArray());
        Assert.Equal([40.0, 42.0, 45.0], geral.MelhoresTentativas.Select(t => t.TempoTotalSegundos).ToArray());
        Assert.All(geral.MelhoresTentativas, t => Assert.Equal("Honda Civic Si", t.ModeloCarro));

        // 4. Filtro ?classe=B -> meu piloto é líder na classe B (EhLiderAtual = true, delta = 0)
        var respClasseB = await client.GetAsync($"/api/v1/rotas/{IdInterlagos}/minhas-melhores-tentativas?classe=B");
        Assert.Equal(HttpStatusCode.OK, respClasseB.StatusCode);

        var classeB = await respClasseB.Content.ReadFromJsonAsync<MinhasMelhoresTentativasResponse>(OpcoesJson);
        Assert.NotNull(classeB);
        Assert.Equal(ClasseCarro.B, classeB.ClasseFiltro);
        Assert.True(classeB.EhLiderAtual);
        Assert.Equal(40.0, classeB.TempoLiderSegundos);
        Assert.Equal(0.0, classeB.DeltaParaLiderSegundos);
        Assert.Equal(3, classeB.MelhoresTentativas.Count);
    }

    private static TentativaRota CriarTentativa(
        Guid pilotoId,
        Guid carroId,
        ClasseCarro classe,
        StatusTentativa status,
        TimeSpan tempoTotal,
        DateTimeOffset criadaEm)
    {
        return new TentativaRota
        {
            Id = Guid.CreateVersion7(),
            RotaId = IdInterlagos,
            PilotoId = pilotoId,
            CarroId = carroId,
            ClasseCarro = classe,
            Status = status,
            MotivoRejeicao = status == StatusTentativa.Rejeitada ? "Salto de GPS" : null,
            IniciadaEm = criadaEm,
            FinalizadaEm = criadaEm.Add(tempoTotal),
            TempoTotal = tempoTotal,
            VelocidadeMediaKmh = 110.0,
            VelocidadeMaximaKmh = 175.0,
            DistanciaPercorridaMetros = 1280.0,
            CriadoEm = criadaEm,
            AtualizadoEm = criadaEm
        };
    }
}
