using Grid.Domain.Comum;
using Grid.Domain.Modulos.AuthGaragem.Enums;

namespace Grid.Domain.Modulos.AuthGaragem.Entidades;

/// <summary>Entidade anêmica representando um veículo cadastrado na garagem virtual de um piloto.</summary>
public class Carro : EntidadeBase
{
    public Guid PilotoId { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public int Ano { get; set; }
    public TipoTracao Tracao { get; set; }
    public int PotenciaCv { get; set; }
    public decimal PesoKg { get; set; }
    public EstagioPreparacao Preparacao { get; set; }
    public decimal RelacaoPesoPotenciaKgPorCv { get; set; }
    public decimal RelacaoPotenciaPesoCvPorTon { get; set; }
    public ClasseCarro Classe { get; set; }
    public string? UrlFoto { get; set; }
    public bool Principal { get; set; }
    public bool Ativo { get; set; } = true;
}
