using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

namespace Grid.Application.Modulos.AuthGaragem.Interfaces;

/// <summary>Contrato de serviço para cadastro, login, renovação e encerramento de sessão.</summary>
public interface IAuthService
{
    /// <summary>Cadastra um novo usuário e piloto com aceite obrigatório do Termo de Segurança.</summary>
    Task<AuthResponse> CadastrarAsync(
        CadastrarRequest request,
        string? dispositivoInfo,
        CancellationToken cancellationToken);

    /// <summary>Autentica um usuário existente com proteção contra força bruta e ataques de tempo.</summary>
    Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? dispositivoInfo,
        CancellationToken cancellationToken);

    /// <summary>Rotaciona o refresh token vigente e detecta reutilização de tokens revogados.</summary>
    Task<AuthResponse> RenovarAsync(
        RenovarTokenRequest request,
        string? dispositivoInfo,
        CancellationToken cancellationToken);

    /// <summary>Revoga o refresh token informado encerrando a sessão atual.</summary>
    Task SairAsync(SairRequest request, CancellationToken cancellationToken);
}
