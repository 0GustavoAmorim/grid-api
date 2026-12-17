using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

namespace Grid.Application.Modulos.AuthGaragem.Interfaces;

/// <summary>Contrato de serviço para consulta e atualização do perfil do piloto autenticado.</summary>
public interface IPilotoService
{
    /// <summary>Obtém o perfil do piloto autenticado na requisição atual.</summary>
    Task<PilotoResponse> ObterPerfilAtualAsync(CancellationToken cancellationToken);

    /// <summary>Registra o aceite explícito da versão vigente do Termo de Segurança pelo piloto.</summary>
    Task<PilotoResponse> AceitarTermoSegurancaAsync(
        AceitarTermoSegurancaRequest request,
        CancellationToken cancellationToken);
}
