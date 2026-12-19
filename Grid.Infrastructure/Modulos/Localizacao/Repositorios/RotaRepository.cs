using Dapper;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Grid.Domain.Modulos.Localizacao.Projecoes;
using Grid.Domain.Modulos.Localizacao.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NetTopologySuite.Geometries;

namespace Grid.Infrastructure.Modulos.Localizacao.Repositorios;

/// <summary>Implementação EF Core + Dapper/PostGIS do repositório de rotas cronometradas.</summary>
public sealed class RotaRepository : IRotaRepository
{
    private readonly AppDbContext _dbContext;

    public RotaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResultadoPaginado<RotaResumoLeitura>> ListarPublicasAsync(
        int pagina,
        int tamanhoPagina,
        FiltroRotasProximas? filtroProximidade,
        CancellationToken cancellationToken)
    {
        if (filtroProximidade is not null)
        {
            return await ListarProximasAsync(pagina, tamanhoPagina, filtroProximidade, cancellationToken);
        }

        var consulta = _dbContext.Rotas
            .AsNoTracking()
            .Where(r => r.Publica);

        var totalItens = await consulta.CountAsync(cancellationToken);
        if (totalItens == 0)
        {
            return new ResultadoPaginado<RotaResumoLeitura>(
                Array.Empty<RotaResumoLeitura>(),
                pagina,
                tamanhoPagina,
                0);
        }

        var itens = await consulta
            .OrderByDescending(r => r.Oficial)
            .ThenBy(r => r.Nome)
            .ThenBy(r => r.Id)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .Select(r => new RotaResumoLeitura(
                r.Id,
                r.Nome,
                r.DistanciaMetros,
                r.PontoLargada,
                r.PontoChegada,
                r.NomeLocalLargada,
                r.NomeLocalChegada,
                r.Oficial,
                r.Cidade,
                r.Estado,
                r.CriadoEm,
                null))
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<RotaResumoLeitura>(itens, pagina, tamanhoPagina, totalItens);
    }

    public async Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Rotas
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    private async Task<ResultadoPaginado<RotaResumoLeitura>> ListarProximasAsync(
        int pagina,
        int tamanhoPagina,
        FiltroRotasProximas filtroProximidade,
        CancellationToken cancellationToken)
    {
        const string sqlContagem = """
            SELECT COUNT(*)::int
            FROM rotas
            WHERE publica = TRUE
              AND ST_DWithin(
                  ponto_largada,
                  ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography,
                  @RaioMetros);
            """;

        const string sqlConsulta = """
            SELECT
                id AS Id,
                nome AS Nome,
                distancia_metros AS DistanciaMetros,
                ST_X(ponto_largada::geometry) AS LargadaLongitude,
                ST_Y(ponto_largada::geometry) AS LargadaLatitude,
                ST_X(ponto_chegada::geometry) AS ChegadaLongitude,
                ST_Y(ponto_chegada::geometry) AS ChegadaLatitude,
                nome_local_largada AS NomeLocalLargada,
                nome_local_chegada AS NomeLocalChegada,
                oficial AS Oficial,
                cidade AS Cidade,
                estado AS Estado,
                criado_em AS CriadoEm,
                ST_Distance(
                    ponto_largada,
                    ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography
                ) AS DistanciaAteLargadaMetros
            FROM rotas
            WHERE publica = TRUE
              AND ST_DWithin(
                  ponto_largada,
                  ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography,
                  @RaioMetros)
            ORDER BY
                DistanciaAteLargadaMetros ASC,
                oficial DESC,
                nome ASC,
                id ASC
            LIMIT @TamanhoPagina OFFSET @Offset;
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();

        var comandoContagem = new CommandDefinition(
            sqlContagem,
            new
            {
                filtroProximidade.Longitude,
                filtroProximidade.Latitude,
                filtroProximidade.RaioMetros
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var totalItens = await conexao.QuerySingleAsync<int>(comandoContagem);
        if (totalItens == 0)
        {
            return new ResultadoPaginado<RotaResumoLeitura>(
                Array.Empty<RotaResumoLeitura>(),
                pagina,
                tamanhoPagina,
                0);
        }

        var offset = (pagina - 1) * tamanhoPagina;
        var comandoConsulta = new CommandDefinition(
            sqlConsulta,
            new
            {
                filtroProximidade.Longitude,
                filtroProximidade.Latitude,
                filtroProximidade.RaioMetros,
                TamanhoPagina = tamanhoPagina,
                Offset = offset
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var linhas = await conexao.QueryAsync<RotaProximaLinha>(comandoConsulta);
        var itens = linhas.Select(ParaProjecao).ToArray();

        return new ResultadoPaginado<RotaResumoLeitura>(itens, pagina, tamanhoPagina, totalItens);
    }

    private static RotaResumoLeitura ParaProjecao(RotaProximaLinha linha)
    {
        return new RotaResumoLeitura(
            linha.Id,
            linha.Nome,
            linha.DistanciaMetros,
            new Point(linha.LargadaLongitude, linha.LargadaLatitude) { SRID = 4326 },
            new Point(linha.ChegadaLongitude, linha.ChegadaLatitude) { SRID = 4326 },
            linha.NomeLocalLargada,
            linha.NomeLocalChegada,
            linha.Oficial,
            linha.Cidade,
            linha.Estado,
            new DateTimeOffset(DateTime.SpecifyKind(linha.CriadoEm, DateTimeKind.Utc)),
            linha.DistanciaAteLargadaMetros);
    }

    private sealed class RotaProximaLinha
    {
        public Guid Id { get; init; }
        public string Nome { get; init; } = string.Empty;
        public decimal DistanciaMetros { get; init; }
        public double LargadaLongitude { get; init; }
        public double LargadaLatitude { get; init; }
        public double ChegadaLongitude { get; init; }
        public double ChegadaLatitude { get; init; }
        public string? NomeLocalLargada { get; init; }
        public string? NomeLocalChegada { get; init; }
        public bool Oficial { get; init; }
        public string? Cidade { get; init; }
        public string? Estado { get; init; }
        public DateTime CriadoEm { get; init; }
        public double DistanciaAteLargadaMetros { get; init; }
    }
}
