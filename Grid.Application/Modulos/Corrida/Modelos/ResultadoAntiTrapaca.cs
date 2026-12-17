namespace Grid.Application.Modulos.Corrida.Modelos;

/// <summary>Resultado consolidado da validação anti-trapaça de uma tentativa.</summary>
public sealed record ResultadoAntiTrapaca(
    bool Aprovada,
    IReadOnlyList<string> Motivos);
