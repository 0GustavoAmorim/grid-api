namespace Grid.Api.Configuracoes;

/// <summary>Opções de configuração para emissão e validação de tokens JWT HS256.</summary>
public sealed class JwtOpcoes
{
    public const string Secao = "Jwt";

    public string Emissor { get; set; } = "grid-api";
    public string Audiencia { get; set; } = "grid-clientes";
    public string ChaveAssinatura { get; set; } = string.Empty;
    public int ExpiracaoTokenAcessoMinutos { get; set; } = 15;
    public int ExpiracaoRefreshTokenDias { get; set; } = 30;
}
