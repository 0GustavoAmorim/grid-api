namespace Grid.Infrastructure.Modulos.Corrida.Configuracoes;

/// <summary>Configurações do cache distribuído Redis para o ranking de rotas.</summary>
public sealed class CacheRankingOpcoes
{
    public const string Secao = "CacheRanking";

    public bool Habilitado { get; set; } = false;
    public string? ConnectionString { get; set; }
    public int TempoExpiracaoMinutos { get; set; } = 10;
    public int LimiteMaximoItensCache { get; set; } = 500;
}
