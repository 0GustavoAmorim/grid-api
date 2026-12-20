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

    public async Task<ResultadoPaginado<RotaResumoLeitura>> ListarVisiveisAsync(
        int pagina,
        int tamanhoPagina,
        FiltroRotasProximas? filtroProximidade,
        Guid? pilotoId,
        CancellationToken cancellationToken)
    {
        if (filtroProximidade is not null)
        {
            return await ListarProximasAsync(pagina, tamanhoPagina, filtroProximidade, pilotoId, cancellationToken);
        }

        var consulta = _dbContext.Rotas
            .AsNoTracking()
            .Where(r => r.Publica || (pilotoId.HasValue && r.CriadoPorPilotoId == pilotoId.Value));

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
                null,
                r.Publica,
                r.CriadoPorPilotoId))
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<RotaResumoLeitura>(itens, pagina, tamanhoPagina, totalItens);
    }

    public async Task<Rota?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Rotas
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<bool> ExisteDuplicadaAsync(
        double latitudeLargada,
        double longitudeLargada,
        double latitudeChegada,
        double longitudeChegada,
        double toleranciaMetros,
        bool novaRotaPublica,
        Guid pilotoCriadorId,
        CancellationToken cancellationToken)
    {
        var filtroVisibilidade = novaRotaPublica
            ? "(publica = TRUE OR oficial = TRUE)"
            : "publica = FALSE AND criado_por_piloto_id = @PilotoCriadorId";

        var sql = $"""
            SELECT EXISTS (
                SELECT 1
                FROM rotas
                WHERE {filtroVisibilidade}
                  AND ST_DWithin(
                      ponto_largada,
                      ST_SetSRID(ST_MakePoint(@LongitudeLargada, @LatitudeLargada), 4326)::geography,
                      @ToleranciaMetros)
                  AND ST_DWithin(
                      ponto_chegada,
                      ST_SetSRID(ST_MakePoint(@LongitudeChegada, @LatitudeChegada), 4326)::geography,
                      @ToleranciaMetros)
            );
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();

        var comando = new CommandDefinition(
            sql,
            new
            {
                LongitudeLargada = longitudeLargada,
                LatitudeLargada = latitudeLargada,
                LongitudeChegada = longitudeChegada,
                LatitudeChegada = latitudeChegada,
                ToleranciaMetros = toleranciaMetros,
                PilotoCriadorId = pilotoCriadorId
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        return await conexao.QuerySingleAsync<bool>(comando);
    }

    public async Task AdicionarAsync(Rota rota, CancellationToken cancellationToken)
    {
        _dbContext.Rotas.Add(rota);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<ResultadoPaginado<RotaResumoLeitura>> ListarProximasAsync(
        int pagina,
        int tamanhoPagina,
        FiltroRotasProximas filtroProximidade,
        Guid? pilotoId,
        CancellationToken cancellationToken)
    {
        const string sqlContagem = """
            SELECT COUNT(*)::int
            FROM rotas
            WHERE (publica = TRUE OR (@PilotoId IS NOT NULL AND criado_por_piloto_id = @PilotoId))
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
                publica AS Publica,
                criado_por_piloto_id AS CriadoPorPilotoId,
                ST_Distance(
                    ponto_largada,
                    ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography
                ) AS DistanciaAteLargadaMetros
            FROM rotas
            WHERE (publica = TRUE OR (@PilotoId IS NOT NULL AND criado_por_piloto_id = @PilotoId))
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
                PilotoId = pilotoId,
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
                PilotoId = pilotoId,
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
            linha.DistanciaAteLargadaMetros,
            linha.Publica,
            linha.CriadoPorPilotoId);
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
        public bool Publica { get; init; }
        public Guid? CriadoPorPilotoId { get; init; }
        public double DistanciaAteLargadaMetros { get; init; }
    }
}
