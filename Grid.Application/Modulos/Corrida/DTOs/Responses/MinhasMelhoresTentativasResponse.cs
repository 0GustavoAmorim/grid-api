using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Resumo das top 3 melhores tentativas do piloto autenticado e delta para o líder da rota.</summary>
public sealed record MinhasMelhoresTentativasResponse(
    Guid RotaId,
    string NomeRota,
    ClasseCarro? ClasseFiltro,
    double? TempoLiderSegundos,
    double? DeltaParaLiderSegundos,
    bool EhLiderAtual,
    IReadOnlyList<MelhorTentativaPilotoResponse> MelhoresTentativas);
