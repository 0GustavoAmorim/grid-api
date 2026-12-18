using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.AuthGaragem.Modelos;

/// <summary>Resultado do cálculo de relação peso/potência e classe competitiva do carro.</summary>
public sealed record ResultadoCalculoClasseCarro(
    decimal RelacaoPesoPotenciaKgPorCv,
    decimal RelacaoPotenciaPesoCvPorTon,
    ClasseCarro Classe);
