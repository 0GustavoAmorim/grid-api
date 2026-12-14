using Grid.Application.Modulos.Localizacao.Mappers;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class RotaMapperTests
{
    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public void ParaCoordenada_DeveConverterPointEmLongitudeELatitude()
    {
        var ponto = FabricaGeometria.CreatePoint(new Coordinate(-46.69725, -23.70110));

        var coordenada = ponto.ParaCoordenada();

        Assert.Equal(-46.69725, coordenada.Longitude);
        Assert.Equal(-23.70110, coordenada.Latitude);
    }

    [Fact]
    public void ParaResumo_DeveMapearTodosOsCamposDaProjecaoDeLeitura()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 18, 30, 0, TimeSpan.Zero);
        var rota = CriarRotaExemplo(criadoEm);
        var projecao = new RotaResumoLeitura(
            Id: rota.Id,
            Nome: rota.Nome,
            DistanciaMetros: rota.DistanciaMetros,
            PontoLargada: rota.PontoLargada,
            PontoChegada: rota.PontoChegada,
            NomeLocalLargada: rota.NomeLocalLargada,
            NomeLocalChegada: rota.NomeLocalChegada,
            Oficial: rota.Oficial,
            Cidade: rota.Cidade,
            Estado: rota.Estado,
            CriadoEm: rota.CriadoEm);

        var resumo = projecao.ParaResumo();

        Assert.Equal(rota.Id, resumo.Id);
        Assert.Equal(rota.Nome, resumo.Nome);
        Assert.Equal(rota.DistanciaMetros, resumo.DistanciaMetros);
        Assert.Equal(-46.69725, resumo.PontoLargada.Longitude);
        Assert.Equal(-23.70110, resumo.PontoLargada.Latitude);
        Assert.Equal(-46.69295, resumo.PontoChegada.Longitude);
        Assert.Equal(-23.70615, resumo.PontoChegada.Latitude);
        Assert.Equal(rota.NomeLocalLargada, resumo.NomeLocalLargada);
        Assert.Equal(rota.NomeLocalChegada, resumo.NomeLocalChegada);
        Assert.True(resumo.Oficial);
        Assert.Equal("São Paulo", resumo.Cidade);
        Assert.Equal("SP", resumo.Estado);
        Assert.Equal(criadoEm, resumo.CriadoEm);
    }

    [Fact]
    public void ParaDetalhe_DeveMapearTodosOsCamposESequenciaDeTrajetoEmLongitudeLatitude()
    {
        var criadoEm = new DateTimeOffset(2026, 12, 12, 19, 0, 0, TimeSpan.Zero);
        var rota = CriarRotaExemplo(criadoEm);

        var detalhe = rota.ParaDetalhe();

        Assert.Equal(rota.Id, detalhe.Id);
        Assert.Equal(rota.Nome, detalhe.Nome);
        Assert.Equal(rota.Descricao, detalhe.Descricao);
        Assert.Equal(rota.DistanciaMetros, detalhe.DistanciaMetros);
        Assert.Equal(-46.69725, detalhe.PontoLargada.Longitude);
        Assert.Equal(-23.70110, detalhe.PontoLargada.Latitude);
        Assert.Equal(-46.69295, detalhe.PontoChegada.Longitude);
        Assert.Equal(-23.70615, detalhe.PontoChegada.Latitude);
        Assert.Equal(rota.NomeLocalLargada, detalhe.NomeLocalLargada);
        Assert.Equal(rota.NomeLocalChegada, detalhe.NomeLocalChegada);
        Assert.Equal(rota.RaioLargadaMetros, detalhe.RaioLargadaMetros);
        Assert.Equal(rota.RaioChegadaMetros, detalhe.RaioChegadaMetros);
        Assert.Equal(rota.ToleranciaDesvioMetros, detalhe.ToleranciaDesvioMetros);
        Assert.True(detalhe.Oficial);
        Assert.Equal("São Paulo", detalhe.Cidade);
        Assert.Equal("SP", detalhe.Estado);
        Assert.Equal(criadoEm, detalhe.CriadoEm);

        Assert.Equal(3, detalhe.Trajeto.Count);
        Assert.Equal(-46.69725, detalhe.Trajeto[0].Longitude);
        Assert.Equal(-23.70110, detalhe.Trajeto[0].Latitude);
        Assert.Equal(-46.69860, detalhe.Trajeto[1].Longitude);
        Assert.Equal(-23.70245, detalhe.Trajeto[1].Latitude);
        Assert.Equal(-46.69295, detalhe.Trajeto[2].Longitude);
        Assert.Equal(-23.70615, detalhe.Trajeto[2].Latitude);
    }

    private static Rota CriarRotaExemplo(DateTimeOffset criadoEm)
    {
        var coordenadas = new[]
        {
            new Coordinate(-46.69725, -23.70110),
            new Coordinate(-46.69860, -23.70245),
            new Coordinate(-46.69295, -23.70615)
        };

        return new Rota
        {
            Id = Guid.Parse("11111111-1111-4111-8111-111111111101"),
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
            Publica = true,
            Cidade = "São Paulo",
            Estado = "SP",
            CriadoEm = criadoEm,
            AtualizadoEm = criadoEm
        };
    }
}
