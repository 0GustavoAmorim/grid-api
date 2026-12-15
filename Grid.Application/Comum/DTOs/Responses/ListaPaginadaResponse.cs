namespace Grid.Application.Comum.DTOs.Responses;

/// <summary>Envelope genérico de resposta paginada.</summary>
public sealed record ListaPaginadaResponse<T>(
    IReadOnlyList<T> Itens,
    int Pagina,
    int TamanhoPagina,
    int TotalItens,
    int TotalPaginas,
    bool TemProximaPagina);
