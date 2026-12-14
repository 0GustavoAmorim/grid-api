using Grid.Application.Modulos.Corrida.DTOs.Requests;
using Grid.Application.Modulos.Corrida.Validadores;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class RegistrarTentativaRequestValidatorTests
{
    private readonly RegistrarTentativaRequestValidator _validador = new();

    [Fact]
    public void Validate_DeveSerValido_QuandoPontosForemConsistentes()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var request = new RegistrarTentativaRequest(
        [
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 200.0, 775.0, 4.0, t0),
            new PontoTelemetriaRequest(2, -46.69295, -23.70615, 120.0, 140.0, 768.0, 4.0, t0.AddSeconds(15))
        ]);

        var resultado = _validador.Validate(request);

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Validate_DeveFalhar_QuandoHouverMenosDeDoisPontos()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var request = new RegistrarTentativaRequest(
        [
            new PontoTelemetriaRequest(1, -46.69725, -23.70110, 0.0, 200.0, null, null, t0)
        ]);

        var resultado = _validador.Validate(request);

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public void Validate_DeveFalhar_QuandoCoordenadaOuSequenciaForemInvalidas()
    {
        var t0 = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var request = new RegistrarTentativaRequest(
        [
            new PontoTelemetriaRequest(2, -190.0, -23.70110, 0.0, 200.0, null, null, t0),
            new PontoTelemetriaRequest(2, -46.69295, 95.0, 120.0, 140.0, null, null, t0.AddSeconds(-1))
        ]);

        var resultado = _validador.Validate(request);

        Assert.False(resultado.IsValid);
        Assert.True(resultado.Errors.Count >= 3);
    }
}
