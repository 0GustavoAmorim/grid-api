using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Grid.Api.Configuracoes;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Modelos;
using Grid.Domain.Modulos.AuthGaragem.Entidades;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Grid.Api.Servicos;

/// <summary>Gerador de tokens JWT HS256 e refresh tokens criptográficos SHA-256.</summary>
public sealed class GeradorTokenAcessoService : IGeradorTokenAcessoService
{
    private readonly JwtOpcoes _opcoes;

    public GeradorTokenAcessoService(IOptions<JwtOpcoes> opcoes)
    {
        _opcoes = opcoes.Value;
    }

    public TokenAcessoGerado GerarTokenAcesso(Usuario usuario, Piloto piloto)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        ArgumentNullException.ThrowIfNull(piloto);

        var agora = DateTimeOffset.UtcNow;
        var expiraAcesso = agora.AddMinutes(_opcoes.ExpiracaoTokenAcessoMinutos);
        var expiraRefresh = agora.AddDays(_opcoes.ExpiracaoRefreshTokenDias);

        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opcoes.ChaveAssinatura));
        var credenciais = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim("piloto_id", piloto.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
            new Claim("apelido", piloto.Apelido),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _opcoes.Emissor,
            audience: _opcoes.Audiencia,
            claims: claims,
            notBefore: agora.UtcDateTime,
            expires: expiraAcesso.UtcDateTime,
            signingCredentials: credenciais);

        var tokenSerializado = new JwtSecurityTokenHandler().WriteToken(token);

        return new TokenAcessoGerado(
            TokenAcesso: tokenSerializado,
            TokenAcessoExpiraEm: expiraAcesso,
            RefreshTokenExpiraEm: expiraRefresh);
    }

    public string GerarTokenAtualizacaoBruto()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    public string CalcularHashToken(string tokenBruto)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenBruto);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(tokenBruto));
        return Convert.ToHexStringLower(bytes);
    }
}
