namespace Grid.Application.Modulos.Localizacao.Modelos;

/// <summary>Resultado do cálculo e validação viária de um trajeto via serviço de roteamento.</summary>
public sealed record ResultadoRoteamento(
    bool Sucesso,
    string? CodigoErro,
    string? MensagemErro,
    double DistanciaMetros,
    IReadOnlyList<CoordenadaRoteamento> Trajeto,
    double MaiorDesvioSnapMetros);
