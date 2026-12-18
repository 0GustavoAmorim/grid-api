using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Domain.Modulos.Corrida.Projecoes;

/// <summary>Projeção de leitura representando a melhor tentativa verificada de um piloto no ranking da rota.</summary>
public sealed record ItemRankingRotaLeitura(
    int Posicao,
    Guid TentativaId,
    Guid PilotoId,
    string? ApelidoPiloto,
    TimeSpan TempoTotal,
    double VelocidadeMediaKmh,
    double VelocidadeMaximaKmh,
    double? ZeroACemSegundos,
    DateTimeOffset RegistradaEm,
    ClasseCarro? ClasseCarro,
    string? ModeloCarro);
