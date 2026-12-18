using Grid.Application.Modulos.AuthGaragem.Modelos;

namespace Grid.Application.Modulos.AuthGaragem.Interfaces;

/// <summary>Contrato para cálculo da relação peso/potência e classificação de carros nas categorias D a S.</summary>
public interface ICalculadoraClasseCarroService
{
    /// <summary>Calcula kg/cv, cv/ton e a classe competitiva correspondente.</summary>
    ResultadoCalculoClasseCarro Calcular(int potenciaCv, decimal pesoKg);
}
