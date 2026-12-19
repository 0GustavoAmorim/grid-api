using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Domain.Modulos.Corrida.Projecoes;

/// <summary>Projeção de leitura representando uma das melhores tentativas verificadas de um piloto em uma rota.</summary>
public sealed record MelhorTentativaPilotoLeitura(
    int PosicaoPessoal,
    Guid TentativaId,
    TimeSpan TempoTotal,
    double VelocidadeMediaKmh,
    double VelocidadeMaximaKmh,
    double? ZeroACemSegundos,
    DateTimeOffset RegistradaEm,
    ClasseCarro? ClasseCarro,
    string? ModeloCarro);
