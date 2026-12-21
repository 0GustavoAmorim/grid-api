using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Referência telemétrica do líder atual da rota para comparação em tempo real (Ghost Delta).</summary>
public sealed record ReferenciaLiderRotaResponse(
    Guid RotaId,
    string NomeRota,
    ClasseCarro? ClasseFiltro,
    bool PossuiLider,
    Guid? TentativaLiderId,
    Guid? PilotoLiderId,
    string? ApelidoPiloto,
    double? TempoTotalSegundos,
    double? DistanciaTotalMetros,
    IReadOnlyList<AmostraReferenciaLiderResponse> Amostras);
