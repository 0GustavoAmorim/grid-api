using Grid.Application.Modulos.Corrida.DTOs.Requests;

namespace Grid.Application.Modulos.Corrida.Modelos;

/// <summary>Contexto com os dados da tentativa avaliados pelas regras anti-trapaça.</summary>
public sealed record ContextoAntiTrapaca(
    Guid RotaId,
    IReadOnlyList<PontoTelemetriaRequest> PontosTrecho);
