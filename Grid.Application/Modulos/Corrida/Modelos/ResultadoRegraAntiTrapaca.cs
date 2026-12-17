namespace Grid.Application.Modulos.Corrida.Modelos;

/// <summary>Resultado da avaliação de uma regra individual anti-trapaça.</summary>
public sealed record ResultadoRegraAntiTrapaca(
    bool Aprovada,
    string? Motivo);
