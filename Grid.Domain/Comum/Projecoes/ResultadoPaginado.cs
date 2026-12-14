namespace Grid.Domain.Comum.Projecoes;

/// <summary>Representa uma página de resultados de consulta com metadados de paginação.</summary>
public sealed record ResultadoPaginado<T>(
    IReadOnlyList<T> Itens,
    int Pagina,
    int TamanhoPagina,
    int TotalItens);
