using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Grid.Application.Modulos.Localizacao.Interfaces;
using Grid.Application.Modulos.Localizacao.Modelos;
using Grid.Infrastructure.Modulos.Localizacao.Configuracoes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Grid.Infrastructure.Modulos.Localizacao.Servicos;

/// <summary>Cliente HTTP para validação e cálculo de trajetos dirigíveis utilizando a API OSRM.</summary>
public sealed class OsrmRoteamentoService : IServicoRoteamento
{
    private readonly HttpClient _httpClient;
    private readonly RoteamentoOpcoes _opcoes;
    private readonly ILogger<OsrmRoteamentoService> _logger;

    public OsrmRoteamentoService(
        HttpClient httpClient,
        IOptions<RoteamentoOpcoes> opcoes,
        ILogger<OsrmRoteamentoService> logger)
    {
        _httpClient = httpClient;
        _opcoes = opcoes.Value;
        _logger = logger;
    }

    public async Task<ResultadoRoteamento> CalcularTrajetoAsync(
        IReadOnlyList<CoordenadaRoteamento> pontos,
        double distanciaMaximaSnapMetros,
        CancellationToken cancellationToken)
    {
        if (pontos.Count < 2)
        {
            return CriarResultadoTrajetoInvalido();
        }

        var coordenadasFormatadas = string.Join(
            ';',
            pontos.Select(p => string.Create(
                CultureInfo.InvariantCulture,
                $"{p.Longitude},{p.Latitude}")));

        var caminhoRelativo = $"route/v1/driving/{coordenadasFormatadas}?overview=full&geometries=geojson&continue_straight=true";

        try
        {
            using var respostaHttp = await _httpClient.GetAsync(caminhoRelativo, cancellationToken);
            if (!respostaHttp.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "OSRM retornou status HTTP {StatusCode} ao calcular trajeto ({UrlBase}).",
                    (int)respostaHttp.StatusCode,
                    _opcoes.UrlBase);

                if (respostaHttp.StatusCode == HttpStatusCode.TooManyRequests || (int)respostaHttp.StatusCode >= 500)
                {
                    return CriarResultadoServicoIndisponivel();
                }

                return CriarResultadoTrajetoInvalido();
            }

            var respostaOsrm = await respostaHttp.Content.ReadFromJsonAsync<RespostaOsrm>(cancellationToken);
            if (respostaOsrm is null
                || !string.Equals(respostaOsrm.Code, "Ok", StringComparison.OrdinalIgnoreCase)
                || respostaOsrm.Routes is null
                || respostaOsrm.Routes.Count == 0)
            {
                return CriarResultadoTrajetoInvalido();
            }

            var maiorDesvioSnapMetros = respostaOsrm.Waypoints is { Count: > 0 }
                ? respostaOsrm.Waypoints.Max(w => w.Distance)
                : 0.0;

            if (maiorDesvioSnapMetros > distanciaMaximaSnapMetros)
            {
                return new ResultadoRoteamento(
                    false,
                    "ROTA.PONTO_FORA_DE_VIA",
                    $"Um ou mais pontos estão a {maiorDesvioSnapMetros:F1} m da via mais próxima (limite permitido: {distanciaMaximaSnapMetros:F1} m).",
                    0,
                    Array.Empty<CoordenadaRoteamento>(),
                    maiorDesvioSnapMetros);
            }

            var rota = respostaOsrm.Routes[0];
            var coordenadas = rota.Geometry?.Coordinates;
            if (coordenadas is null || coordenadas.Count < 2)
            {
                return CriarResultadoTrajetoInvalido();
            }

            var trajeto = new List<CoordenadaRoteamento>(coordenadas.Count);
            foreach (var par in coordenadas)
            {
                if (par.Length < 2)
                {
                    return CriarResultadoTrajetoInvalido();
                }

                trajeto.Add(new CoordenadaRoteamento(par[1], par[0]));
            }

            return new ResultadoRoteamento(
                true,
                null,
                null,
                rota.Distance,
                trajeto,
                maiorDesvioSnapMetros);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Falha de comunicação HTTP ao consultar serviço OSRM.");
            return CriarResultadoServicoIndisponivel();
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Timeout ao consultar serviço OSRM.");
            return CriarResultadoServicoIndisponivel();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Resposta JSON inválida recebida do serviço OSRM.");
            return CriarResultadoServicoIndisponivel();
        }
    }

    private static ResultadoRoteamento CriarResultadoTrajetoInvalido()
    {
        return new ResultadoRoteamento(
            false,
            "ROTA.TRAJETO_INVALIDO_OU_CONTRAMAO",
            "Não foi possível traçar um trajeto dirigível válido respeitando o sentido das vias.",
            0,
            Array.Empty<CoordenadaRoteamento>(),
            0);
    }

    private static ResultadoRoteamento CriarResultadoServicoIndisponivel()
    {
        return new ResultadoRoteamento(
            false,
            "ROTA.SERVICO_ROTEAMENTO_INDISPONIVEL",
            "Serviço de validação de vias temporariamente indisponível. Tente novamente em instantes.",
            0,
            Array.Empty<CoordenadaRoteamento>(),
            0);
    }

    private sealed class RespostaOsrm
    {
        [JsonPropertyName("code")]
        public string? Code { get; init; }

        [JsonPropertyName("routes")]
        public List<RotaOsrm>? Routes { get; init; }

        [JsonPropertyName("waypoints")]
        public List<WaypointOsrm>? Waypoints { get; init; }
    }

    private sealed class RotaOsrm
    {
        [JsonPropertyName("distance")]
        public double Distance { get; init; }

        [JsonPropertyName("geometry")]
        public GeometriaOsrm? Geometry { get; init; }
    }

    private sealed class GeometriaOsrm
    {
        [JsonPropertyName("coordinates")]
        public List<double[]>? Coordinates { get; init; }
    }

    private sealed class WaypointOsrm
    {
        [JsonPropertyName("distance")]
        public double Distance { get; init; }
    }
}
