using System.Net;
using System.Text;
using Grid.Application.Modulos.Localizacao.Modelos;
using Grid.Infrastructure.Modulos.Localizacao.Configuracoes;
using Grid.Infrastructure.Modulos.Localizacao.Servicos;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class OsrmRoteamentoServiceTests
{
    private static readonly IReadOnlyList<CoordenadaRoteamento> PontosPadrao =
    [
        new CoordenadaRoteamento(-23.70110, -46.69725),
        new CoordenadaRoteamento(-23.70615, -46.69295)
    ];

    [Fact]
    public async Task CalcularTrajetoAsync_DeveRetornarSucessoComDistanciaECoordenadasConvertidas_QuandoOsrmResponderOk()
    {
        const string json = """
            {
              "code": "Ok",
              "waypoints": [
                { "distance": 2.4 },
                { "distance": 8.1 }
              ],
              "routes": [
                {
                  "distance": 1285.4,
                  "geometry": {
                    "coordinates": [
                      [-46.69725, -23.70110],
                      [-46.69500, -23.70350],
                      [-46.69295, -23.70615]
                    ]
                  }
                }
              ]
            }
            """;

        var service = CriarService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        var resultado = await service.CalcularTrajetoAsync(PontosPadrao, 30.0, CancellationToken.None);

        Assert.True(resultado.Sucesso);
        Assert.Null(resultado.CodigoErro);
        Assert.Equal(1285.4, resultado.DistanciaMetros);
        Assert.Equal(8.1, resultado.MaiorDesvioSnapMetros);
        Assert.Equal(3, resultado.Trajeto.Count);
        Assert.Equal(-23.70110, resultado.Trajeto[0].Latitude);
        Assert.Equal(-46.69725, resultado.Trajeto[0].Longitude);
        Assert.Equal(-23.70615, resultado.Trajeto[2].Latitude);
        Assert.Equal(-46.69295, resultado.Trajeto[2].Longitude);
    }

    [Fact]
    public async Task CalcularTrajetoAsync_DeveRetornarPontoForaDeVia_QuandoSnapExcederLimite()
    {
        const string json = """
            {
              "code": "Ok",
              "waypoints": [
                { "distance": 5.0 },
                { "distance": 45.2 }
              ],
              "routes": [
                {
                  "distance": 1000.0,
                  "geometry": {
                    "coordinates": [[-46.69725, -23.70110], [-46.69295, -23.70615]]
                  }
                }
              ]
            }
            """;

        var service = CriarService(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        var resultado = await service.CalcularTrajetoAsync(PontosPadrao, 30.0, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Equal("ROTA.PONTO_FORA_DE_VIA", resultado.CodigoErro);
        Assert.Equal(45.2, resultado.MaiorDesvioSnapMetros);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"code":"InvalidQuery"}""")]
    [InlineData(HttpStatusCode.OK, """{"code":"NoRoute","routes":[]}""")]
    public async Task CalcularTrajetoAsync_DeveRetornarTrajetoInvalidoOuContramao_QuandoOsrmRejeitar(
        HttpStatusCode status,
        string json)
    {
        var service = CriarService(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });

        var resultado = await service.CalcularTrajetoAsync(PontosPadrao, 30.0, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Equal("ROTA.TRAJETO_INVALIDO_OU_CONTRAMAO", resultado.CodigoErro);
    }

    [Fact]
    public async Task CalcularTrajetoAsync_DeveRetornarServicoIndisponivel_QuandoOcorrerHttpRequestException()
    {
        var service = CriarService(_ => throw new HttpRequestException("Conexao recusada"));

        var resultado = await service.CalcularTrajetoAsync(PontosPadrao, 30.0, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Equal("ROTA.SERVICO_ROTEAMENTO_INDISPONIVEL", resultado.CodigoErro);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "rate limited")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "service unavailable")]
    [InlineData(HttpStatusCode.OK, "<html>Bad Gateway</html>")]
    public async Task CalcularTrajetoAsync_DeveRetornarServicoIndisponivel_QuandoOsrmResponder429Ou5xxOuHtml(
        HttpStatusCode status,
        string corpo)
    {
        var service = CriarService(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(corpo, Encoding.UTF8, "text/html")
        });

        var resultado = await service.CalcularTrajetoAsync(PontosPadrao, 30.0, CancellationToken.None);

        Assert.False(resultado.Sucesso);
        Assert.Equal("ROTA.SERVICO_ROTEAMENTO_INDISPONIVEL", resultado.CodigoErro);
    }

    private static OsrmRoteamentoService CriarService(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        var httpClient = new HttpClient(new HttpMessageHandlerFalso(responder))
        {
            BaseAddress = new Uri("https://router.project-osrm.org/")
        };

        return new OsrmRoteamentoService(
            httpClient,
            Options.Create(new RoteamentoOpcoes()),
            NullLogger<OsrmRoteamentoService>.Instance);
    }

    private sealed class HttpMessageHandlerFalso : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public HttpMessageHandlerFalso(Func<HttpRequestMessage, HttpResponseMessage> responder)
            => _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => Task.FromResult(_responder(request));
    }
}
