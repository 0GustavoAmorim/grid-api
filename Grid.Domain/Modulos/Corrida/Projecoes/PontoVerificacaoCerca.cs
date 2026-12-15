namespace Grid.Domain.Modulos.Corrida.Projecoes;

/// <summary>Projeção de entrada com coordenada e índice sequencial para verificação espacial de cercas em lote.</summary>
public sealed record PontoVerificacaoCerca(int Indice, double Longitude, double Latitude);
