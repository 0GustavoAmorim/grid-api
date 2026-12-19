using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Application.Modulos.Corrida.DTOs.Responses;

/// <summary>Representa uma das melhores tentativas verificadas do piloto em uma rota.</summary>
public sealed record MelhorTentativaPilotoResponse(
    int PosicaoPessoal,
    Guid TentativaId,
    double TempoTotalSegundos,
    string TempoTotalFormatado,
    double VelocidadeMediaKmh,
    double VelocidadeMaximaKmh,
    double? ZeroACemSegundos,
    DateTimeOffset RegistradaEm,
    ClasseCarro? ClasseCarro,
    string? ModeloCarro);
