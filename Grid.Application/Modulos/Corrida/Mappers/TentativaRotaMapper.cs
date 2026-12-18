using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.DTOs.Responses;
using Grid.Domain.Modulos.Corrida.Entidades;
using NetTopologySuite.Geometries;

namespace Grid.Application.Modulos.Corrida.Mappers;

/// <summary>Métodos de extensão para mapeamento nativo entre entidades de corrida e DTOs.</summary>
public static class TentativaRotaMapper
{
    /// <summary>Converte uma entidade <see cref="TentativaRota"/> para <see cref="TentativaResponse"/>.</summary>
    public static TentativaResponse ParaResponse(this TentativaRota tentativa)
    {
        ArgumentNullException.ThrowIfNull(tentativa);

        return new TentativaResponse(
            Id: tentativa.Id,
            RotaId: tentativa.RotaId,
            PilotoId: tentativa.PilotoId,
            Status: tentativa.Status,
            MotivoRejeicao: tentativa.MotivoRejeicao,
            IniciadaEm: tentativa.IniciadaEm,
            FinalizadaEm: tentativa.FinalizadaEm,
            TempoTotal: tentativa.TempoTotal,
            VelocidadeMediaKmh: tentativa.VelocidadeMediaKmh,
            VelocidadeMaximaKmh: tentativa.VelocidadeMaximaKmh,
            ZeroACemSegundos: tentativa.ZeroACemSegundos,
            DistanciaPercorridaMetros: tentativa.DistanciaPercorridaMetros,
            QuantidadePontos: tentativa.Pontos.Count,
            CriadoEm: tentativa.CriadoEm,
            CarroId: tentativa.CarroId,
            ClasseCarro: tentativa.ClasseCarro);
    }

    /// <summary>Converte uma entidade <see cref="TentativaRota"/> para <see cref="TentativaDetalheResponse"/>.</summary>
    public static TentativaDetalheResponse ParaDetalheResponse(this TentativaRota tentativa)
    {
        ArgumentNullException.ThrowIfNull(tentativa);

        return new TentativaDetalheResponse(
            Id: tentativa.Id,
            RotaId: tentativa.RotaId,
            PilotoId: tentativa.PilotoId,
            Status: tentativa.Status,
            MotivoRejeicao: tentativa.MotivoRejeicao,
            IniciadaEm: tentativa.IniciadaEm,
            FinalizadaEm: tentativa.FinalizadaEm,
            TempoTotal: tentativa.TempoTotal,
            VelocidadeMediaKmh: tentativa.VelocidadeMediaKmh,
            VelocidadeMaximaKmh: tentativa.VelocidadeMaximaKmh,
            ZeroACemSegundos: tentativa.ZeroACemSegundos,
            DistanciaPercorridaMetros: tentativa.DistanciaPercorridaMetros,
            Pontos: tentativa.Pontos
                .OrderBy(p => p.Sequencia)
                .Select(p => p.ParaResponse())
                .ToArray(),
            CriadoEm: tentativa.CriadoEm,
            CarroId: tentativa.CarroId,
            ClasseCarro: tentativa.ClasseCarro);
    }

    /// <summary>Converte um <see cref="PontoTelemetria"/> para <see cref="PontoTelemetriaResponse"/>.</summary>
    public static PontoTelemetriaResponse ParaResponse(this PontoTelemetria ponto)
    {
        ArgumentNullException.ThrowIfNull(ponto);

        return new PontoTelemetriaResponse(
            Sequencia: ponto.Sequencia,
            Longitude: ponto.Posicao.X,
            Latitude: ponto.Posicao.Y,
            VelocidadeKmh: ponto.VelocidadeKmh,
            DirecaoGraus: ponto.DirecaoGraus,
            AltitudeMetros: ponto.AltitudeMetros,
            PrecisaoHorizontalMetros: ponto.PrecisaoHorizontalMetros,
            RegistradoEm: ponto.RegistradoEm);
    }

    /// <summary>Converte os pontos da requisição para entidades <see cref="PontoTelemetria"/> com geometria WGS84.</summary>
    public static List<PontoTelemetria> ParaEntidadePontos(
        this IReadOnlyList<PontoTelemetriaRequest> pontos,
        Guid tentativaRotaId,
        GeometryFactory fabricaGeometria,
        DateTimeOffset criadoEm)
    {
        ArgumentNullException.ThrowIfNull(pontos);
        ArgumentNullException.ThrowIfNull(fabricaGeometria);

        var entidades = new List<PontoTelemetria>(pontos.Count);

        foreach (var ponto in pontos)
        {
            entidades.Add(new PontoTelemetria
            {
                Id = Guid.CreateVersion7(),
                TentativaRotaId = tentativaRotaId,
                Sequencia = ponto.Sequencia,
                Posicao = fabricaGeometria.CreatePoint(new Coordinate(ponto.Longitude, ponto.Latitude)),
                VelocidadeKmh = ponto.VelocidadeKmh,
                DirecaoGraus = ponto.DirecaoGraus,
                AltitudeMetros = ponto.AltitudeMetros,
                PrecisaoHorizontalMetros = ponto.PrecisaoHorizontalMetros,
                RegistradoEm = ponto.RegistradoEm,
                CriadoEm = criadoEm,
                AtualizadoEm = criadoEm
            });
        }

        return entidades;
    }
}
