using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

/// <summary>Resultado da simulação de relação peso/potência e classe competitiva.</summary>
public sealed record SimulacaoClasseCarroResponse(
    int PotenciaCv,
    decimal PesoKg,
    decimal RelacaoPesoPotenciaKgPorCv,
    decimal RelacaoPotenciaPesoCvPorTon,
    ClasseCarro Classe,
    string DescricaoFaixa);
