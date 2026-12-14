namespace Grid.Infrastructure.Dados.Seeds;

/// <summary>Serviço responsável por popular de forma idempotente as rotas iniciais a partir do arquivo GeoJSON.</summary>
public interface ISeedRotasService
{
    /// <summary>Executa a carga idempotente das rotas iniciais e retorna a quantidade de rotas inseridas.</summary>
    Task<int> ExecutarAsync(CancellationToken cancellationToken = default);
}
