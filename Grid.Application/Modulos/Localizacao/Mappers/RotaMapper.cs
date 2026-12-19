using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using NetTopologySuite.Geometries;

namespace Grid.Application.Modulos.Localizacao.Mappers;

/// <summary>Métodos de extensão para mapeamento nativo entre entidades de localização e DTOs de resposta.</summary>
public static class RotaMapper
{
    /// <summary>Converte uma projeção <see cref="RotaResumoLeitura"/> para <see cref="RotaResumoResponse"/>.</summary>
    public static RotaResumoResponse ParaResumo(this RotaResumoLeitura rota)
    {
        ArgumentNullException.ThrowIfNull(rota);

        return new RotaResumoResponse(
            Id: rota.Id,
            Nome: rota.Nome,
            DistanciaMetros: rota.DistanciaMetros,
            PontoLargada: rota.PontoLargada.ParaCoordenada(),
            PontoChegada: rota.PontoChegada.ParaCoordenada(),
            NomeLocalLargada: rota.NomeLocalLargada,
            NomeLocalChegada: rota.NomeLocalChegada,
            Oficial: rota.Oficial,
            Cidade: rota.Cidade,
            Estado: rota.Estado,
            CriadoEm: rota.CriadoEm,
            DistanciaAteLargadaMetros: rota.DistanciaAteLargadaMetros.HasValue
                ? Math.Round(rota.DistanciaAteLargadaMetros.Value, 2)
                : null,
            Publica: rota.Publica,
            CriadoPorPilotoId: rota.CriadoPorPilotoId);
    }

    /// <summary>Converte uma entidade <see cref="Rota"/> para <see cref="RotaDetalheResponse"/>.</summary>
    public static RotaDetalheResponse ParaDetalhe(this Rota rota)
    {
        ArgumentNullException.ThrowIfNull(rota);

        return new RotaDetalheResponse(
            Id: rota.Id,
            Nome: rota.Nome,
            Descricao: rota.Descricao,
            DistanciaMetros: rota.DistanciaMetros,
            PontoLargada: rota.PontoLargada.ParaCoordenada(),
            PontoChegada: rota.PontoChegada.ParaCoordenada(),
            NomeLocalLargada: rota.NomeLocalLargada,
            NomeLocalChegada: rota.NomeLocalChegada,
            Trajeto: rota.Trajeto.Coordinates
                .Select(coordenada => new CoordenadaResponse(
                    Longitude: coordenada.X,
                    Latitude: coordenada.Y))
                .ToArray(),
            RaioLargadaMetros: rota.RaioLargadaMetros,
            RaioChegadaMetros: rota.RaioChegadaMetros,
            ToleranciaDesvioMetros: rota.ToleranciaDesvioMetros,
            Oficial: rota.Oficial,
            Cidade: rota.Cidade,
            Estado: rota.Estado,
            CriadoEm: rota.CriadoEm,
            Publica: rota.Publica,
            CriadoPorPilotoId: rota.CriadoPorPilotoId);
    }

    /// <summary>Converte um <see cref="Point"/> do NetTopologySuite para <see cref="CoordenadaResponse"/>.</summary>
    public static CoordenadaResponse ParaCoordenada(this Point ponto)
    {
        ArgumentNullException.ThrowIfNull(ponto);

        return new CoordenadaResponse(
            Longitude: ponto.X,
            Latitude: ponto.Y);
    }
}
