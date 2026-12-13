using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.Localizacao.DTOs.Responses;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Mappers;
using Grid.Domain.Modulos.Localizacao.Repositorios;

namespace Grid.Application.Modulos.Localizacao.Servicos;

/// <summary>Implementação do serviço de leitura de rotas cronometradas.</summary>
public sealed class RotaService : IRotaService
{
    private readonly IRotaRepository _rotaRepository;

    public RotaService(IRotaRepository rotaRepository)
    {
        _rotaRepository = rotaRepository;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RotaResumoResponse>> ListarPublicasAsync(CancellationToken cancellationToken)
    {
        var rotas = await _rotaRepository.ListarPublicasAsync(cancellationToken);

        return rotas
            .Select(rota => rota.ParaResumo())
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<RotaDetalheResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var rota = await _rotaRepository.ObterPorIdAsync(id, cancellationToken);

        if (rota is null || !rota.Publica)
        {
            throw new RecursoNaoEncontradoException($"Rota '{id}' não encontrada.");
        }

        return rota.ParaDetalhe();
    }
}
