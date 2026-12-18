using Grid.Application.Comum.Excecoes;
using Grid.Application.Modulos.AuthGaragem.Interfaces;
using Grid.Application.Modulos.AuthGaragem.Modelos;
using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.AuthGaragem.Servicos;

/// <summary>Calculadora oficial de relação peso/potência e classe competitiva (D a S) do GRID.</summary>
public sealed class CalculadoraClasseCarroService : ICalculadoraClasseCarroService
{
    public ResultadoCalculoClasseCarro Calcular(int potenciaCv, decimal pesoKg)
    {
        if (potenciaCv <= 0 || pesoKg <= 0m)
        {
            throw new RegraNegocioException(
                "GARAGEM.DADOS_CALCULO_INVALIDOS",
                "Potência e peso devem ser maiores que zero para calcular a classe do carro.");
        }

        var kgPorCv = Math.Round(pesoKg / potenciaCv, 3, MidpointRounding.AwayFromZero);
        var cvPorTon = Math.Round((potenciaCv / pesoKg) * 1000m, 2, MidpointRounding.AwayFromZero);

        var classe = kgPorCv switch
        {
            <= 3.50m => ClasseCarro.S,
            <= 5.00m => ClasseCarro.A,
            <= 7.00m => ClasseCarro.B,
            <= 10.00m => ClasseCarro.C,
            _ => ClasseCarro.D
        };

        return new ResultadoCalculoClasseCarro(
            RelacaoPesoPotenciaKgPorCv: kgPorCv,
            RelacaoPotenciaPesoCvPorTon: cvPorTon,
            Classe: classe);
    }
}
