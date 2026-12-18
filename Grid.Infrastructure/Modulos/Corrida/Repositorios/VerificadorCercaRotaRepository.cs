using Dapper;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Modulos.Corrida.Repositorios;

/// <summary>Implementação Dapper + PostGIS para verificação em lote de passagem pelas cercas de largada e chegada.</summary>
public sealed class VerificadorCercaRotaRepository : IVerificadorCercaRotaRepository
{
    private readonly AppDbContext _dbContext;

    public VerificadorCercaRotaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResultadoPassagemCercas> VerificarPassagemLargadaChegadaAsync(
        Guid rotaId,
        IReadOnlyList<PontoVerificacaoCerca> pontos,
        CancellationToken cancellationToken)
    {
        if (pontos.Count == 0)
        {
            return new ResultadoPassagemCercas(null, null);
        }

        const string sql = """
            WITH pontos_entrada AS (
                SELECT
                    u.indice,
                    ST_SetSRID(ST_MakePoint(u.longitude, u.latitude), 4326)::geography AS ponto
                FROM UNNEST(@Indices::int[], @Longitudes::double precision[], @Latitudes::double precision[])
                    AS u(indice, longitude, latitude)
            ),
            largada AS (
                SELECT MIN(p.indice) AS indice_largada
                FROM pontos_entrada p
                INNER JOIN rotas r ON r.id = @RotaId
                WHERE ST_DWithin(r.ponto_largada, p.ponto, r.raio_largada_metros)
            ),
            chegada AS (
                SELECT MIN(p.indice) AS indice_chegada
                FROM pontos_entrada p
                INNER JOIN rotas r ON r.id = @RotaId
                CROSS JOIN largada l
                WHERE l.indice_largada IS NOT NULL
                  AND p.indice > l.indice_largada
                  AND ST_DWithin(r.ponto_chegada, p.ponto, r.raio_chegada_metros)
            )
            SELECT
                l.indice_largada AS IndiceLargada,
                c.indice_chegada AS IndiceChegada
            FROM largada l
            CROSS JOIN chegada c;
            """;

        var indices = pontos.Select(p => p.Indice).ToArray();
        var longitudes = pontos.Select(p => p.Longitude).ToArray();
        var latitudes = pontos.Select(p => p.Latitude).ToArray();

        var conexao = _dbContext.Database.GetDbConnection();
        var comando = new CommandDefinition(
            sql,
            new
            {
                RotaId = rotaId,
                Indices = indices,
                Longitudes = longitudes,
                Latitudes = latitudes
            },
            cancellationToken: cancellationToken);

        var resultado = await conexao.QuerySingleAsync<ResultadoPassagemCercasLinha>(comando);
        return new ResultadoPassagemCercas(resultado.IndiceLargada, resultado.IndiceChegada);
    }

    private sealed class ResultadoPassagemCercasLinha
    {
        public int? IndiceLargada { get; init; }
        public int? IndiceChegada { get; init; }
    }
}
