using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Enums;

namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Resposta resumida de uma tentativa de rota cronometrada.</summary>
public sealed record TentativaResponse(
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
    int QuantidadePontos,
    DateTimeOffset CriadoEm,
    Guid? CarroId = null,
    ClasseCarro? ClasseCarro = null);
