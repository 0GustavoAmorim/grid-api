namespace Grid.Domain.Modulos.Corrida.Projecoes;

/// <summary>Resultado da verificação espacial de aderência dos pontos de telemetria ao trajeto oficial da rota.</summary>
public sealed record ResultadoAderenciaTrajeto(int QuantidadePontosFora, double MaiorDesvioMetros);
