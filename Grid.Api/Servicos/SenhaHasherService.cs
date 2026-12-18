using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Microsoft.AspNetCore.Identity;

namespace Grid.Api.Servicos;

/// <summary>Implementação de hash de senhas baseada em PBKDF2 (<see cref="PasswordHasher{TUser}"/>) com proteção anti-timing.</summary>
public sealed class SenhaHasherService : ISenhaHasherService
{
    private static readonly PasswordHasher<Usuario> Hasher = new();
    private static readonly Usuario UsuarioSimulado = new();
    private static readonly string HashSimulado = Hasher.HashPassword(UsuarioSimulado, "SenhaSimuladaAntiTiming#2026!");

    public string GerarHash(Usuario usuario, string senha)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        return Hasher.HashPassword(usuario, senha);
    }

    public bool VerificarSenha(Usuario usuario, string senhaHash, string senhaFornecida, out bool precisaRehash)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        var resultado = Hasher.VerifyHashedPassword(usuario, senhaHash, senhaFornecida);
        precisaRehash = resultado == PasswordVerificationResult.SuccessRehashNeeded;
        return resultado is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public void VerificarSenhaSimulada(string senhaFornecida)
    {
        _ = Hasher.VerifyHashedPassword(UsuarioSimulado, HashSimulado, senhaFornecida);
    }
}
