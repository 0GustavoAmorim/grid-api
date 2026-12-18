namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Resposta com o líder atual (recordista) de uma rota cronometrada.</summary>
public sealed record LiderRotaResponse(
    Guid RotaId,
    string NomeRota,
    bool PossuiLider,
    ItemRankingRotaResponse? Lider);
