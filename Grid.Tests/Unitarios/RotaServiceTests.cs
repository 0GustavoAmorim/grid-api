using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Localizacao.Servicos;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class RotaServiceTests
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public async Task ListarPublicasAsync_DeveRetornarRotasMapeadasParaResumo()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 18, 30, 0, TimeSpan.Zero);
        var rota = CriarRotaExemplo(
            id: Guid.Parse("11111111-1111-4111-8111-111111111101"),
            publica: true,
            criadoEm: criadoEm);

        var repositorio = new RotaRepositoryFalso([rota]);
        var service = new RotaService(repositorio);
        using var cts = new CancellationTokenSource();

        var resultado = await service.ListarPublicasAsync(cts.Token);

        Assert.Equal(cts.Token, repositorio.UltimoCancellationToken);
        var item = Assert.Single(resultado);
        Assert.Equal(rota.Id, item.Id);
        Assert.Equal(rota.Nome, item.Nome);
        Assert.Equal(rota.DistanciaMetros, item.DistanciaMetros);
        Assert.Equal(-46.69725, item.PontoLargada.Longitude);
        Assert.Equal(-23.70110, item.PontoLargada.Latitude);
        Assert.Equal(-46.69295, item.PontoChegada.Longitude);
        Assert.Equal(-23.70615, item.PontoChegada.Latitude);
        Assert.Equal(rota.NomeLocalLargada, item.NomeLocalLargada);
        Assert.Equal(rota.NomeLocalChegada, item.NomeLocalChegada);
        Assert.True(item.Oficial);
        Assert.Equal("São Paulo", item.Cidade);
        Assert.Equal("SP", item.Estado);
        Assert.Equal(criadoEm, item.CriadoEm);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveRetornarDetalhesComTrajetoEmLongitudeLatitude_QuandoRotaPublicaExistir()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 19, 0, 0, TimeSpan.Zero);
        var rota = CriarRotaExemplo(
            id: Guid.Parse("11111111-1111-4111-8111-111111111101"),
            publica: true,
            criadoEm: criadoEm);

        var repositorio = new RotaRepositoryFalso([rota]);
        var service = new RotaService(repositorio);
        using var cts = new CancellationTokenSource();

        var detalhe = await service.ObterPorIdAsync(rota.Id, cts.Token);

        Assert.Equal(cts.Token, repositorio.UltimoCancellationToken);
        Assert.Equal(rota.Id, detalhe.Id);
        Assert.Equal(rota.Nome, detalhe.Nome);
        Assert.Equal(rota.Descricao, detalhe.Descricao);
        Assert.Equal(rota.DistanciaMetros, detalhe.DistanciaMetros);
        Assert.Equal(-46.69725, detalhe.PontoLargada.Longitude);
        Assert.Equal(-23.70110, detalhe.PontoLargada.Latitude);
        Assert.Equal(-46.69295, detalhe.PontoChegada.Longitude);
        Assert.Equal(-23.70615, detalhe.PontoChegada.Latitude);
        Assert.Equal(rota.RaioLargadaMetros, detalhe.RaioLargadaMetros);
        Assert.Equal(rota.RaioChegadaMetros, detalhe.RaioChegadaMetros);
        Assert.Equal(rota.ToleranciaDesvioMetros, detalhe.ToleranciaDesvioMetros);
        Assert.Equal(criadoEm, detalhe.CriadoEm);

        Assert.Equal(3, detalhe.Trajeto.Count);
        Assert.Equal(-46.69725, detalhe.Trajeto[0].Longitude);
        Assert.Equal(-23.70110, detalhe.Trajeto[0].Latitude);
        Assert.Equal(-46.69860, detalhe.Trajeto[1].Longitude);
        Assert.Equal(-23.70245, detalhe.Trajeto[1].Latitude);
        Assert.Equal(-46.69295, detalhe.Trajeto[2].Longitude);
        Assert.Equal(-23.70615, detalhe.Trajeto[2].Latitude);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoExistir()
    {
        var repositorio = new RotaRepositoryFalso([]);
        var service = new RotaService(repositorio);
        var idInexistente = Guid.Parse("99999999-9999-4999-8999-999999999999");

        var excecao = await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterPorIdAsync(idInexistente, CancellationToken.None));

        Assert.Contains(idInexistente.ToString(), excecao.Message);
    }

    [Fact]
    public async Task ObterPorIdAsync_DeveLancarRecursoNaoEncontradoException_QuandoRotaNaoForPublica()
    {
        var rotaPrivada = CriarRotaExemplo(
            id: Guid.Parse("22222222-2222-4222-8222-222222222201"),
            publica: false,
            criadoEm: DateTimeOffset.UtcNow);

        var repositorio = new RotaRepositoryFalso([rotaPrivada]);
        var service = new RotaService(repositorio);

        await Assert.ThrowsAsync<RecursoNaoEncontradoException>(
            () => service.ObterPorIdAsync(rotaPrivada.Id, CancellationToken.None));
    }

    private static Rota CriarRotaExemplo(Guid id, bool publica, DateTimeOffset criadoEm)
    {
        var coordenadas = new[]
        {
            new Coordinate(-46.69725, -23.70110),
            new Coordinate(-46.69860, -23.70245),
            new Coordinate(-46.69295, -23.70615)
        };

        return new Rota
        {
            Id = id,
            Nome = "Interlagos - S do Senna a Reta Oposta",
            Descricao = "Trecho clássico em Interlagos.",
            DistanciaMetros = 1280.00m,
            PontoLargada = FabricaGeometria.CreatePoint(coordenadas[0]),
            PontoChegada = FabricaGeometria.CreatePoint(coordenadas[^1]),
            NomeLocalLargada = "Entrada do S do Senna",
            NomeLocalChegada = "Fim da Reta Oposta",
            Trajeto = FabricaGeometria.CreateLineString(coordenadas),
            RaioLargadaMetros = 25.0,
            RaioChegadaMetros = 25.0,
            ToleranciaDesvioMetros = 35.0,
            Oficial = true,
            Publica = publica,
            Cidade = "São Paulo",
            Estado = "SP",
            CriadoEm = criadoEm,
            AtualizadoEm = criadoEm
        };
    }

    private sealed class RotaRepositoryFalso : IRotaRepository
    {
        private readonly IReadOnlyList<Rota> _rotas;

        public RotaRepositoryFalso(IReadOnlyList<Rota> rotas)
        {
            _rotas = rotas;
        }

        public CancellationToken UltimoCancellationToken { get; private set; }

        public Task<IReadOnlyList<RotaResumoLeitura>> ListarPublicasAsync(CancellationToken cancellationToken)
        {
            UltimoCancellationToken = cancellationToken;
            IReadOnlyList<RotaResumoLeitura> publicas = _rotas
                .Where(r => r.Publica)
                .OrderByDescending(r => r.Oficial)
                .ThenBy(r => r.Nome)
                .Select(r => new RotaResumoLeitura(
                    r.Id,
                    r.Nome,
                    r.DistanciaMetros,
                    r.PontoLargada,
                    r.PontoChegada,
                    r.NomeLocalLargada,
                    r.NomeLocalChegada,
                    r.Oficial,
                    r.Cidade,
                    r.Estado,
                    r.CriadoEm))
                .ToArray();

            return Task.FromResult(publicas);
        }

        public Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
        {
            UltimoCancellationToken = cancellationToken;
            var rota = _rotas.FirstOrDefault(r => r.Id == id);
            return Task.FromResult(rota);
        }
    }
}
