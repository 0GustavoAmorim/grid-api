using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Localizacao.DTOs;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using NetTopologySuite.Geometries;

namespace Grid.Application.Modulos.Localizacao.Servicos;

/// <summary>Implementação do serviço de leitura e mapeamento de rotas cronometradas.</summary>
public sealed class RotaService(IRotaRepository rotaRepository) : IRotaService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<RotaResumoResponse>> ListarPublicasAsync(CancellationToken cancellationToken)
    {
        var rotas = await rotaRepository.ListarPublicasAsync(cancellationToken);

        return rotas
            .Select(MapearParaResumo)
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<RotaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var rota = await rotaRepository.ObterPorIdAsync(id, cancellationToken);

        if (rota is null || !rota.Publica)
        {
            throw new RecursoNaoEncontradoException($"Rota '{id}' não encontrada.");
        }

        return MapearParaDetalhe(rota);
    }

    private static RotaResumoResponse MapearParaResumo(Rota rota) =>
        new(
            Id: rota.Id,
            Nome: rota.Nome,
            DistanciaMetros: rota.DistanciaMetros,
            PontoLargada: MapearPonto(rota.PontoLargada),
            PontoChegada: MapearPonto(rota.PontoChegada),
            NomeLocalLargada: rota.NomeLocalLargada,
            NomeLocalChegada: rota.NomeLocalChegada,
            Oficial: rota.Oficial,
            Cidade: rota.Cidade,
            Estado: rota.Estado,
            CriadoEm: rota.CriadoEm);

    private static RotaDetalheResponse MapearParaDetalhe(Rota rota) =>
        new(
            Id: rota.Id,
            Nome: rota.Nome,
            Descricao: rota.Descricao,
            DistanciaMetros: rota.DistanciaMetros,
            PontoLargada: MapearPonto(rota.PontoLargada),
            PontoChegada: MapearPonto(rota.PontoChegada),
            NomeLocalLargada: rota.NomeLocalLargada,
            NomeLocalChegada: rota.NomeLocalChegada,
            Trajeto: MapearTrajeto(rota.Trajeto),
            RaioLargadaMetros: rota.RaioLargadaMetros,
            RaioChegadaMetros: rota.RaioChegadaMetros,
            ToleranciaDesvioMetros: rota.ToleranciaDesvioMetros,
            Oficial: rota.Oficial,
            Cidade: rota.Cidade,
            Estado: rota.Estado,
            CriadoEm: rota.CriadoEm);

    private static CoordenadaResponse MapearPonto(Point ponto) =>
        new(Longitude: ponto.X, Latitude: ponto.Y);

    private static IReadOnlyList<CoordenadaResponse> MapearTrajeto(LineString trajeto) =>
        trajeto.Coordinates
            .Select(coordenada => new CoordenadaResponse(Longitude: coordenada.X, Latitude: coordenada.Y))
            .ToArray();
}
