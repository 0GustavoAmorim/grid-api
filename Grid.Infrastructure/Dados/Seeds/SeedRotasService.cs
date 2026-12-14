using System.Text.Json;
using System.Text.Json.Serialization;
using Grid.Domain.Modulos.Localizacao.Entidades;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Grid.Infrastructure.Dados.Seeds;

/// <summary>Carrega rotas iniciais a partir do recurso embutido rotas-iniciais.geojson de forma 100% idempotente.</summary>
public sealed class SeedRotasService : ISeedRotasService
{
    private const int SridWgs84 = 4326;
    private const string SufixoRecursoGeoJson = "Dados.Seeds.rotas-iniciais.geojson";

    private static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly GeometryFactory FabricaGeometria =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: SridWgs84);

    private readonly AppDbContext _dbContext;

    public SeedRotasService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> ExecutarAsync(CancellationToken cancellationToken = default)
    {
        var colecao = await CarregarGeoJsonAsync(cancellationToken);

        if (colecao.Feicoes.Count == 0)
        {
            return 0;
        }

        var rotasCandidatas = colecao.Feicoes
            .Select(ConverterParaRota)
            .ToList();

        var idsCandidatos = rotasCandidatas
            .Select(r => r.Id)
            .ToList();

        var idsExistentes = await _dbContext.Rotas
            .AsNoTracking()
            .Where(r => idsCandidatos.Contains(r.Id))
            .Select(r => r.Id)
            .ToHashSetAsync(cancellationToken);

        var novasRotas = rotasCandidatas
            .Where(r => !idsExistentes.Contains(r.Id))
            .ToList();

        if (novasRotas.Count == 0)
        {
            return 0;
        }

        _dbContext.Rotas.AddRange(novasRotas);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return novasRotas.Count;
    }

    private static async Task<ColecaoFeicoesGeoJson> CarregarGeoJsonAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(SeedRotasService).Assembly;
        var nomeRecurso = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(nome => nome.EndsWith(SufixoRecursoGeoJson, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"Recurso embutido '{SufixoRecursoGeoJson}' não encontrado no assembly '{assembly.GetName().Name}'.");

        await using var stream = assembly.GetManifestResourceStream(nomeRecurso)
            ?? throw new InvalidOperationException($"Não foi possível abrir o recurso embutido '{nomeRecurso}'.");

        var colecao = await JsonSerializer.DeserializeAsync<ColecaoFeicoesGeoJson>(
            stream,
            OpcoesJson,
            cancellationToken);

        return colecao
            ?? throw new InvalidOperationException("O arquivo GeoJSON de rotas iniciais está vazio ou inválido.");
    }

    private static Rota ConverterParaRota(FeicaoGeoJson feicao)
    {
        if (feicao.Propriedades.Id == Guid.Empty)
        {
            throw new InvalidOperationException("A rota do GeoJSON deve possuir um Id válido.");
        }

        if (!string.Equals(feicao.Geometria.Tipo, "LineString", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"A rota '{feicao.Propriedades.Nome}' deve possuir geometria do tipo LineString.");
        }

        if (feicao.Geometria.Coordenadas.Count < 2)
        {
            throw new InvalidOperationException(
                $"A rota '{feicao.Propriedades.Nome}' deve possuir pelo menos duas coordenadas.");
        }

        var coordenadas = feicao.Geometria.Coordenadas
            .Select(par =>
            {
                if (par.Length < 2)
                {
                    throw new InvalidOperationException(
                        $"Coordenada inválida na rota '{feicao.Propriedades.Nome}'. Esperado [longitude, latitude].");
                }

                return new Coordinate(par[0], par[1]);
            })
            .ToArray();

        var pontoLargada = FabricaGeometria.CreatePoint(coordenadas[0]);
        var pontoChegada = FabricaGeometria.CreatePoint(coordenadas[^1]);
        var trajeto = FabricaGeometria.CreateLineString(coordenadas);

        return new Rota
        {
            Id = feicao.Propriedades.Id,
            Nome = feicao.Propriedades.Nome,
            Descricao = feicao.Propriedades.Descricao,
            NomeLocalLargada = feicao.Propriedades.NomeLocalLargada,
            NomeLocalChegada = feicao.Propriedades.NomeLocalChegada,
            DistanciaMetros = feicao.Propriedades.DistanciaMetros,
            PontoLargada = pontoLargada,
            PontoChegada = pontoChegada,
            Trajeto = trajeto,
            RaioLargadaMetros = feicao.Propriedades.RaioLargadaMetros,
            RaioChegadaMetros = feicao.Propriedades.RaioChegadaMetros,
            ToleranciaDesvioMetros = feicao.Propriedades.ToleranciaDesvioMetros,
            Oficial = feicao.Propriedades.Oficial,
            Publica = feicao.Propriedades.Publica,
            Cidade = feicao.Propriedades.Cidade,
            Estado = feicao.Propriedades.Estado
        };
    }

    private sealed record ColecaoFeicoesGeoJson
    {
        [JsonPropertyName("features")]
        public List<FeicaoGeoJson> Feicoes { get; init; } = [];
    }

    private sealed record FeicaoGeoJson
    {
        [JsonPropertyName("properties")]
        public PropriedadesRotaGeoJson Propriedades { get; init; } = new();

        [JsonPropertyName("geometry")]
        public GeometriaLineStringGeoJson Geometria { get; init; } = new();
    }

    private sealed record PropriedadesRotaGeoJson
    {
        public Guid Id { get; init; }
        public string Nome { get; init; } = string.Empty;
        public string? Descricao { get; init; }
        public string? NomeLocalLargada { get; init; }
        public string? NomeLocalChegada { get; init; }
        public decimal DistanciaMetros { get; init; }
        public double RaioLargadaMetros { get; init; } = 25.0;
        public double RaioChegadaMetros { get; init; } = 25.0;
        public double ToleranciaDesvioMetros { get; init; } = 35.0;
        public bool Oficial { get; init; }
        public bool Publica { get; init; } = true;
        public string? Cidade { get; init; }
        public string? Estado { get; init; }
    }

    private sealed record GeometriaLineStringGeoJson
    {
        [JsonPropertyName("type")]
        public string Tipo { get; init; } = string.Empty;

        [JsonPropertyName("coordinates")]
        public List<double[]> Coordenadas { get; init; } = [];
    }
}
