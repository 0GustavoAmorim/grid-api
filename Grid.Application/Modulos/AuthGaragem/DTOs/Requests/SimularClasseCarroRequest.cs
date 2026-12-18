namespace Grid.Application.Modulos.AuthGaragem.DTOs.Requests;

/// <summary>Requisição para simular a classe competitiva de um veículo a partir de potência e peso.</summary>
public sealed record SimularClasseCarroRequest(
    int PotenciaCv,
    decimal PesoKg);
