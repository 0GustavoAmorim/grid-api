using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.AuthGaragem.Servicos;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Xunit;

namespace Grid.Tests.Unitarios;

public sealed class CalculadoraClasseCarroServiceTests
{
    private readonly CalculadoraClasseCarroService _calculadora = new();

    [Theory]
    [InlineData(500, 1500, 3.000, 333.33, ClasseCarro.S)]
    [InlineData(400, 1400, 3.500, 285.71, ClasseCarro.S)]
    [InlineData(300, 1500, 5.000, 200.00, ClasseCarro.A)]
    [InlineData(200, 1400, 7.000, 142.86, ClasseCarro.B)]
    [InlineData(150, 1500, 10.000, 100.00, ClasseCarro.C)]
    [InlineData(100, 1200, 12.000, 83.33, ClasseCarro.D)]
    public void Calcular_DeveClassificarECalcularRelacoesComArredondamentoCorreto(
        int potenciaCv,
        decimal pesoKg,
        decimal kgPorCvEsperado,
        decimal cvPorTonEsperado,
        ClasseCarro classeEsperada)
    {
        var resultado = _calculadora.Calcular(potenciaCv, pesoKg);

        Assert.Equal(kgPorCvEsperado, resultado.RelacaoPesoPotenciaKgPorCv);
        Assert.Equal(cvPorTonEsperado, resultado.RelacaoPotenciaPesoCvPorTon);
        Assert.Equal(classeEsperada, resultado.Classe);
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(150, 0)]
    [InlineData(-100, 1000)]
    public void Calcular_DeveLancarRegraNegocioException_QuandoPotenciaOuPesoForemInvalidos(int potenciaCv, decimal pesoKg)
    {
        var ex = Assert.Throws<RegraNegocioException>(() => _calculadora.Calcular(potenciaCv, pesoKg));
        Assert.Equal("GARAGEM.DADOS_CALCULO_INVALIDOS", ex.Codigo);
    }
}
