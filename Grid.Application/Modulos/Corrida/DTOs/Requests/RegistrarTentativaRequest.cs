namespace Grid.Application.Modulos.Corrida.DTOs.Requests;

/// <summary>Requisição para registrar uma tentativa cronometrada em uma rota.</summary>
public sealed record RegistrarTentativaRequest(
    IReadOnlyList<PontoTelemetriaRequest> Pontos,
    Guid? CarroId = null);
