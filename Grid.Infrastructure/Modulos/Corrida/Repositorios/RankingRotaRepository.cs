using Dapper;
using Grid.Domain.Comum.Projecoes;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Enums;
using Grid.Domain.Modulos.Corrida.Projecoes;
using Grid.Domain.Modulos.Corrida.Repositorios;
using Grid.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Grid.Infrastructure.Modulos.Corrida.Repositorios;

/// <summary>Implementação Dapper para consulta de ranking e liderança de rotas cronometradas.</summary>
public sealed class RankingRotaRepository : IRankingRotaRepository
{
    private readonly AppDbContext _dbContext;

    public RankingRotaRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResultadoPaginado<ItemRankingRotaLeitura>> ObterRankingAsync(
        Guid rotaId,
        int pagina,
        int tamanhoPagina,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        const string sqlContagem = """
            SELECT COUNT(DISTINCT piloto_id)::int
            FROM tentativas_rota
            WHERE rota_id = @RotaId
              AND status = @StatusVerificada
              AND (@ClasseCarro IS NULL OR classe_carro = @ClasseCarro);
            """;

        const string sqlRanking = """
            WITH melhores_tentativas AS (
                SELECT DISTINCT ON (t.piloto_id)
                    t.id AS tentativa_id,
                    t.piloto_id,
                    t.carro_id,
                    t.classe_carro,
                    t.tempo_total,
                    t.velocidade_media_kmh,
                    t.velocidade_maxima_kmh,
                    t.zero_a_cem_segundos,
                    t.criado_em AS registrada_em
                FROM tentativas_rota t
                WHERE t.rota_id = @RotaId
                  AND t.status = @StatusVerificada
                  AND (@ClasseCarro IS NULL OR t.classe_carro = @ClasseCarro)
                ORDER BY t.piloto_id, t.tempo_total ASC, t.criado_em ASC, t.id ASC
            )
            SELECT
                ROW_NUMBER() OVER (ORDER BY m.tempo_total ASC, m.registrada_em ASC, m.tentativa_id ASC)::int AS Posicao,
                m.tentativa_id AS TentativaId,
                m.piloto_id AS PilotoId,
                p.apelido AS ApelidoPiloto,
                m.tempo_total AS TempoTotal,
                m.velocidade_media_kmh AS VelocidadeMediaKmh,
                m.velocidade_maxima_kmh AS VelocidadeMaximaKmh,
                m.zero_a_cem_segundos AS ZeroACemSegundos,
                m.registrada_em AS RegistradaEm,
                m.classe_carro AS ClasseCarro,
                CASE
                    WHEN c.id IS NOT NULL THEN TRIM(c.marca || ' ' || c.modelo)
                    ELSE NULL
                END AS ModeloCarro
            FROM melhores_tentativas m
            LEFT JOIN pilotos p ON p.id = m.piloto_id
            LEFT JOIN carros c ON c.id = m.carro_id
            ORDER BY m.tempo_total ASC, m.registrada_em ASC, m.tentativa_id ASC
            LIMIT @TamanhoPagina OFFSET @Offset;
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var statusVerificada = nameof(StatusTentativa.Verificada);
        var classeFiltro = classe?.ToString();

        var comandoContagem = new CommandDefinition(
            sqlContagem,
            new { RotaId = rotaId, StatusVerificada = statusVerificada, ClasseCarro = classeFiltro },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var totalItens = await conexao.QuerySingleAsync<int>(comandoContagem);
        if (totalItens == 0)
        {
            return new ResultadoPaginado<ItemRankingRotaLeitura>(
                Array.Empty<ItemRankingRotaLeitura>(),
                pagina,
                tamanhoPagina,
                0);
        }

        var offset = (pagina - 1) * tamanhoPagina;
        var comandoRanking = new CommandDefinition(
            sqlRanking,
            new
            {
                RotaId = rotaId,
                StatusVerificada = statusVerificada,
                ClasseCarro = classeFiltro,
                TamanhoPagina = tamanhoPagina,
                Offset = offset
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var linhas = await conexao.QueryAsync<ItemRankingRotaLinha>(comandoRanking);
        var itens = linhas.Select(ParaProjecao).ToArray();

        return new ResultadoPaginado<ItemRankingRotaLeitura>(itens, pagina, tamanhoPagina, totalItens);
    }

    public async Task<ItemRankingRotaLeitura?> ObterLiderAsync(
        Guid rotaId,
        ClasseCarro? classe,
        CancellationToken cancellationToken)
    {
        const string sqlLider = """
            WITH melhores_tentativas AS (
                SELECT DISTINCT ON (t.piloto_id)
                    t.id AS tentativa_id,
                    t.piloto_id,
                    t.carro_id,
                    t.classe_carro,
                    t.tempo_total,
                    t.velocidade_media_kmh,
                    t.velocidade_maxima_kmh,
                    t.zero_a_cem_segundos,
                    t.criado_em AS registrada_em
                FROM tentativas_rota t
                WHERE t.rota_id = @RotaId
                  AND t.status = @StatusVerificada
                  AND (@ClasseCarro IS NULL OR t.classe_carro = @ClasseCarro)
                ORDER BY t.piloto_id, t.tempo_total ASC, t.criado_em ASC, t.id ASC
            )
            SELECT
                1::int AS Posicao,
                m.tentativa_id AS TentativaId,
                m.piloto_id AS PilotoId,
                p.apelido AS ApelidoPiloto,
                m.tempo_total AS TempoTotal,
                m.velocidade_media_kmh AS VelocidadeMediaKmh,
                m.velocidade_maxima_kmh AS VelocidadeMaximaKmh,
                m.zero_a_cem_segundos AS ZeroACemSegundos,
                m.registrada_em AS RegistradaEm,
                m.classe_carro AS ClasseCarro,
                CASE
                    WHEN c.id IS NOT NULL THEN TRIM(c.marca || ' ' || c.modelo)
                    ELSE NULL
                END AS ModeloCarro
            FROM melhores_tentativas m
            LEFT JOIN pilotos p ON p.id = m.piloto_id
            LEFT JOIN carros c ON c.id = m.carro_id
            ORDER BY m.tempo_total ASC, m.registrada_em ASC, m.tentativa_id ASC
            LIMIT 1;
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var comando = new CommandDefinition(
            sqlLider,
            new
            {
                RotaId = rotaId,
                StatusVerificada = nameof(StatusTentativa.Verificada),
                ClasseCarro = classe?.ToString()
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var linha = await conexao.QuerySingleOrDefaultAsync<ItemRankingRotaLinha>(comando);
        return linha is null ? null : ParaProjecao(linha);
    }

    public async Task<IReadOnlyList<MelhorTentativaPilotoLeitura>> ObterMelhoresTentativasPilotoAsync(
        Guid rotaId,
        Guid pilotoId,
        ClasseCarro? classe,
        int limite,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                ROW_NUMBER() OVER (ORDER BY t.tempo_total ASC, t.criado_em ASC, t.id ASC)::int AS PosicaoPessoal,
                t.id AS TentativaId,
                t.tempo_total AS TempoTotal,
                t.velocidade_media_kmh AS VelocidadeMediaKmh,
                t.velocidade_maxima_kmh AS VelocidadeMaximaKmh,
                t.zero_a_cem_segundos AS ZeroACemSegundos,
                t.criado_em AS RegistradaEm,
                t.classe_carro AS ClasseCarro,
                CASE
                    WHEN c.id IS NOT NULL THEN TRIM(c.marca || ' ' || c.modelo)
                    ELSE NULL
                END AS ModeloCarro
            FROM tentativas_rota t
            LEFT JOIN carros c ON c.id = t.carro_id
            WHERE t.rota_id = @RotaId
              AND t.piloto_id = @PilotoId
              AND t.status = @StatusVerificada
              AND (@ClasseCarro IS NULL OR t.classe_carro = @ClasseCarro)
            ORDER BY t.tempo_total ASC, t.criado_em ASC, t.id ASC
            LIMIT @Limite;
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var comando = new CommandDefinition(
            sql,
            new
            {
                RotaId = rotaId,
                PilotoId = pilotoId,
                StatusVerificada = nameof(StatusTentativa.Verificada),
                ClasseCarro = classe?.ToString(),
                Limite = limite
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var linhas = await conexao.QueryAsync<MelhorTentativaPilotoLinha>(comando);
        return linhas.Select(ParaMelhorTentativaProjecao).ToArray();
    }

    public async Task<IReadOnlyList<PontoTelemetriaLeitura>> ObterPontosTelemetriaTentativaAsync(
        Guid tentativaId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                sequencia AS Ordem,
                ST_Y(posicao::geometry) AS Latitude,
                ST_X(posicao::geometry) AS Longitude,
                registrado_em AS Timestamp,
                velocidade_kmh AS VelocidadeKmh
            FROM pontos_telemetria
            WHERE tentativa_rota_id = @TentativaId
            ORDER BY sequencia ASC;
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var comando = new CommandDefinition(
            sql,
            new { TentativaId = tentativaId },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var linhas = await conexao.QueryAsync<PontoTelemetriaLinha>(comando);
        return linhas.Select(ParaPontoTelemetriaProjecao).ToArray();
    }

    public async Task<IReadOnlyList<ItemRankingRotaLeitura>> ObterRankingCompletoParaCacheAsync(
        Guid rotaId,
        ClasseCarro? classe,
        int limiteMaximo,
        CancellationToken cancellationToken)
    {
        const string sql = """
            WITH melhores_tentativas AS (
                SELECT DISTINCT ON (t.piloto_id)
                    t.id AS tentativa_id,
                    t.piloto_id,
                    t.carro_id,
                    t.classe_carro,
                    t.tempo_total,
                    t.velocidade_media_kmh,
                    t.velocidade_maxima_kmh,
                    t.zero_a_cem_segundos,
                    t.criado_em AS registrada_em
                FROM tentativas_rota t
                WHERE t.rota_id = @RotaId
                  AND t.status = @StatusVerificada
                  AND (@ClasseCarro IS NULL OR t.classe_carro = @ClasseCarro)
                ORDER BY t.piloto_id, t.tempo_total ASC, t.criado_em ASC, t.id ASC
            )
            SELECT
                ROW_NUMBER() OVER (ORDER BY m.tempo_total ASC, m.registrada_em ASC, m.tentativa_id ASC)::int AS Posicao,
                m.tentativa_id AS TentativaId,
                m.piloto_id AS PilotoId,
                p.apelido AS ApelidoPiloto,
                m.tempo_total AS TempoTotal,
                m.velocidade_media_kmh AS VelocidadeMediaKmh,
                m.velocidade_maxima_kmh AS VelocidadeMaximaKmh,
                m.zero_a_cem_segundos AS ZeroACemSegundos,
                m.registrada_em AS RegistradaEm,
                m.classe_carro AS ClasseCarro,
                CASE
                    WHEN c.id IS NOT NULL THEN TRIM(c.marca || ' ' || c.modelo)
                    ELSE NULL
                END AS ModeloCarro
            FROM melhores_tentativas m
            LEFT JOIN pilotos p ON p.id = m.piloto_id
            LEFT JOIN carros c ON c.id = m.carro_id
            ORDER BY m.tempo_total ASC, m.registrada_em ASC, m.tentativa_id ASC
            LIMIT @LimiteMaximo;
            """;

        var conexao = _dbContext.Database.GetDbConnection();
        var transacao = _dbContext.Database.CurrentTransaction?.GetDbTransaction();
        var comando = new CommandDefinition(
            sql,
            new
            {
                RotaId = rotaId,
                StatusVerificada = nameof(StatusTentativa.Verificada),
                ClasseCarro = classe?.ToString(),
                LimiteMaximo = limiteMaximo
            },
            transaction: transacao,
            cancellationToken: cancellationToken);

        var linhas = await conexao.QueryAsync<ItemRankingRotaLinha>(comando);
        return linhas.Select(ParaProjecao).ToArray();
    }

    private static ItemRankingRotaLeitura ParaProjecao(ItemRankingRotaLinha linha)
    {
        return new ItemRankingRotaLeitura(
            linha.Posicao,
            linha.TentativaId,
            linha.PilotoId,
            linha.ApelidoPiloto,
            linha.TempoTotal,
            linha.VelocidadeMediaKmh,
            linha.VelocidadeMaximaKmh,
            linha.ZeroACemSegundos,
            new DateTimeOffset(DateTime.SpecifyKind(linha.RegistradaEm, DateTimeKind.Utc)),
            ConverterClasseCarro(linha.ClasseCarro),
            linha.ModeloCarro);
    }

    private static MelhorTentativaPilotoLeitura ParaMelhorTentativaProjecao(MelhorTentativaPilotoLinha linha)
    {
        return new MelhorTentativaPilotoLeitura(
            linha.PosicaoPessoal,
            linha.TentativaId,
            linha.TempoTotal,
            linha.VelocidadeMediaKmh,
            linha.VelocidadeMaximaKmh,
            linha.ZeroACemSegundos,
            new DateTimeOffset(DateTime.SpecifyKind(linha.RegistradaEm, DateTimeKind.Utc)),
            ConverterClasseCarro(linha.ClasseCarro),
            linha.ModeloCarro);
    }

    private static ClasseCarro? ConverterClasseCarro(string? classeCarro)
    {
        return Enum.TryParse<ClasseCarro>(classeCarro, ignoreCase: false, out var classeConvertida)
            ? classeConvertida
            : null;
    }

    private sealed class ItemRankingRotaLinha
    {
        public int Posicao { get; init; }
        public Guid TentativaId { get; init; }
        public Guid PilotoId { get; init; }
        public string? ApelidoPiloto { get; init; }
        public TimeSpan TempoTotal { get; init; }
        public double VelocidadeMediaKmh { get; init; }
        public double VelocidadeMaximaKmh { get; init; }
        public double? ZeroACemSegundos { get; init; }
        public DateTime RegistradaEm { get; init; }
        public string? ClasseCarro { get; init; }
        public string? ModeloCarro { get; init; }
    }

    private static PontoTelemetriaLeitura ParaPontoTelemetriaProjecao(PontoTelemetriaLinha linha)
    {
        return new PontoTelemetriaLeitura(
            linha.Ordem,
            linha.Latitude,
            linha.Longitude,
            new DateTimeOffset(DateTime.SpecifyKind(linha.Timestamp, DateTimeKind.Utc)),
            linha.VelocidadeKmh);
    }

    private sealed class PontoTelemetriaLinha
    {
        public int Ordem { get; init; }
        public double Latitude { get; init; }
        public double Longitude { get; init; }
        public DateTime Timestamp { get; init; }
        public double VelocidadeKmh { get; init; }
    }

    private sealed class MelhorTentativaPilotoLinha
    {
        public int PosicaoPessoal { get; init; }
        public Guid TentativaId { get; init; }
        public TimeSpan TempoTotal { get; init; }
        public double VelocidadeMediaKmh { get; init; }
        public double VelocidadeMaximaKmh { get; init; }
        public double? ZeroACemSegundos { get; init; }
        public DateTime RegistradaEm { get; init; }
        public string? ClasseCarro { get; init; }
        public string? ModeloCarro { get; init; }
    }
}
