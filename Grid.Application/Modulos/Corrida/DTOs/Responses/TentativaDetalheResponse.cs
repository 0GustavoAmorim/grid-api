using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Enums;

namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Resposta detalhada de uma tentativa de rota incluindo seus pontos de telemetria.</summary>
public sealed record TentativaDetalheResponse(
    Guid Id,
    Guid RotaId,
    Guid PilotoId,
    StatusTentativa Status,
    string? MotivoRejeicao,
    DateTimeOffset IniciadaEm,
    DateTimeOffset FinalizadaEm,
    TimeSpan TempoTotal,
    double VelocidadeMediaKmh,
    double VelocidadeMaximaKmh,
    double? ZeroACemSegundos,
    double DistanciaPercorridaMetros,
    IReadOnlyList<PontoTelemetriaResponse> Pontos,
    DateTimeOffset CriadoEm,
    Guid? CarroId = null,
    ClasseCarro? ClasseCarro = null);
