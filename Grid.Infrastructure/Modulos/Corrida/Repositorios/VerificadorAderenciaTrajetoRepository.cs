using Dapper;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Grid.Infrastructure.Modulos.Corrida.Repositorios;

/// <summary>Implementação Dapper + PostGIS para verificação em lote da aderência de pontos ao trajeto da rota.</summary>
public sealed class VerificadorAderenciaTrajetoRepository : IVerificadorAderenciaTrajetoRepository
{
    private readonly AppDbContext _dbContext;

    public VerificadorAderenciaTrajetoRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResultadoAderenciaTrajeto> VerificarAderenciaAsync(
        Guid rotaId,
        IReadOnlyList<PontoVerificacaoCerca> pontos,
        CancellationToken cancellationToken)
    {
        if (pontos.Count == 0)
        {
            return new ResultadoAderenciaTrajeto(0, 0);
        }

        const string sql = """
            WITH pontos_entrada AS (
                SELECT
                    ST_SetSRID(ST_MakePoint(u.longitude, u.latitude), 4326)::geography AS ponto
                FROM UNNEST(@Longitudes::double precision[], @Latitudes::double precision[])
                    AS u(longitude, latitude)
            ),
            distancias AS (
                SELECT
                    ST_Distance(r.trajeto, p.ponto) AS distancia_metros,
                    NOT ST_DWithin(r.trajeto, p.ponto, r.tolerancia_desvio_metros) AS fora_trajeto
                FROM pontos_entrada p
                INNER JOIN rotas r ON r.id = @RotaId
            )
            SELECT
                COALESCE(COUNT(*) FILTER (WHERE fora_trajeto), 0)::int AS QuantidadePontosFora,
                COALESCE(MAX(distancia_metros), 0)::double precision AS MaiorDesvioMetros
            FROM distancias;
            """;

        var longitudes = pontos.Select(p => p.Longitude).ToArray();
        var latitudes = pontos.Select(p => p.Latitude).ToArray();

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var comando = new CommandDefinition(
            sql,
            new
            {
                RotaId = rotaId,
                Longitudes = longitudes,
                Latitudes = latitudes
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var resultado = await conexao.QuerySingleAsync<ResultadoAderenciaTrajetoLinha>(comando);
        return new ResultadoAderenciaTrajeto(resultado.QuantidadePontosFora, resultado.MaiorDesvioMetros);
    }

    private sealed class ResultadoAderenciaTrajetoLinha
    {
        public int QuantidadePontosFora { get; init; }
        public double MaiorDesvioMetros { get; init; }
    }
}
