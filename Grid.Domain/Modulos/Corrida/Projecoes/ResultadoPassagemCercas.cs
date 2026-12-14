namespace Grid.Domain.Modulos.Corrida.Projecoes;

/// <summary>Resultado da verificação espacial de passagem pelas cercas de largada e chegada da rota.</summary>
public sealed record ResultadoPassagemCercas(int? IndiceLargada, int? IndiceChegada);
