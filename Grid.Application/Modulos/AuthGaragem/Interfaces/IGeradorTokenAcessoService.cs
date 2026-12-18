using Grid.Application.Modulos.AuthGaragem.Modelos;
using Grid.Domain.Modulos.AuthGaragem.Entidades;

namespace Grid.Application.Modulos.AuthGaragem.Interfaces;

/// <summary>Contrato para emissão de JWT HS256 e geração/hash de refresh tokens.</summary>
public interface IGeradorTokenAcessoService
{
    /// <summary>Gera o token de acesso JWT assinado e os instantes de expiração configurados.</summary>
    TokenAcessoGerado GerarTokenAcesso(Usuario usuario, Piloto piloto);

    /// <summary>Gera um refresh token criptograficamente aleatório de 64 bytes.</summary>
    string GerarTokenAtualizacaoBruto();

    /// <summary>Calcula o hash SHA-256 em hexadecimal minúsculo do refresh token bruto.</summary>
    string CalcularHashToken(string tokenBruto);
}
