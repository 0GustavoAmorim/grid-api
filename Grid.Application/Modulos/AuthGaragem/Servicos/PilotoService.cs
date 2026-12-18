using Grid.Application.Comum.Excecoes;
using Grid.Application.Comum.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Constantes;
using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Mappers;
using Grid.Domain.Modulos.AuthGaragem.Repositorios;

namespace Grid.Application.Modulos.AuthGaragem.Servicos;

/// <summary>Serviço de consulta e atualização do perfil do piloto autenticado.</summary>
public sealed class PilotoService : IPilotoService
{
    private readonly IPilotoRepository _pilotoRepository;
    private readonly IUsuarioAtual _usuarioAtual;

    public PilotoService(
        IPilotoRepository pilotoRepository,
        IUsuarioAtual usuarioAtual)
    {
        _pilotoRepository = pilotoRepository;
        _usuarioAtual = usuarioAtual;
    }

    /// <inheritdoc />
    public async Task<PilotoResponse> ObterPerfilAtualAsync(CancellationToken cancellationToken)
    {
        if (!_usuarioAtual.EstaAutenticado)
        {
            throw new UnauthorizedAccessException("Autenticação obrigatória.");
        }

        var piloto = await _pilotoRepository.ObterPorIdAsync(_usuarioAtual.PilotoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException($"Piloto '{_usuarioAtual.PilotoId}' não encontrado.");

        return piloto.ParaResponse();
    }

    /// <inheritdoc />
    public async Task<PilotoResponse> AceitarTermoSegurancaAsync(
        AceitarTermoSegurancaRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_usuarioAtual.EstaAutenticado)
        {
            throw new UnauthorizedAccessException("Autenticação obrigatória.");
        }

        if (!request.Aceitou || request.Versao != TermoSegurancaConstantes.VersaoAtual)
        {
            throw new RegraNegocioException(
                "AUTH.TERMO_SEGURANCA_OBRIGATORIO",
                $"É obrigatório aceitar a versão vigente ({TermoSegurancaConstantes.VersaoAtual}) do Termo de Segurança.");
        }

        var piloto = await _pilotoRepository.ObterPorIdAsync(_usuarioAtual.PilotoId, cancellationToken)
            ?? throw new RecursoNaoEncontradoException($"Piloto '{_usuarioAtual.PilotoId}' não encontrado.");

        var agora = DateTimeOffset.UtcNow;
        piloto.AceitouTermoSeguranca = true;
        piloto.VersaoTermoSeguranca = TermoSegurancaConstantes.VersaoAtual;
        piloto.TermoSegurancaAceitoEm = agora;
        piloto.AtualizadoEm = agora;

        await _pilotoRepository.AtualizarAsync(piloto, cancellationToken);

        return piloto.ParaResponse();
    }
}
