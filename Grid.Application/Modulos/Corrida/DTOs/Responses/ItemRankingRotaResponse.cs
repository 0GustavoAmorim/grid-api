using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Item de posição no ranking cronometrado de uma rota.</summary>
public sealed record ItemRankingRotaResponse(
    int Posicao,
    bool EhLider,
    Guid TentativaId,
    Guid PilotoId,
    string? ApelidoPiloto,
    double TempoTotalSegundos,
    string TempoTotalFormatado,
    double VelocidadeMediaKmh,
    double VelocidadeMaximaKmh,
    double? ZeroACemSegundos,
    DateTimeOffset RegistradaEm,
    ClasseCarro? ClasseCarro = null,
    string? ModeloCarro = null);
