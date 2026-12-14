using Grid.Domain.Comum;
using NetTopologySuite.Geometries;

namespace Grid.Domain.Modulos.Localizacao.Entidades;

/// <summary>Entidade anêmica representando uma rota ou segmento cronometrado (Ponto A para Ponto B ou circuito).</summary>
public class Rota : EntidadeBase
{
    public Guid? CriadoPorPilotoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public decimal DistanciaMetros { get; set; }

    public Point PontoLargada { get; set; } = null!;
    public Point PontoChegada { get; set; } = null!;
    public string? NomeLocalLargada { get; set; }
    public string? NomeLocalChegada { get; set; }
    public LineString Trajeto { get; set; } = null!;

    public double RaioLargadaMetros { get; set; } = 25.0;
    public double RaioChegadaMetros { get; set; } = 25.0;
    public double ToleranciaDesvioMetros { get; set; } = 35.0;

    public bool Oficial { get; set; }
    public bool Publica { get; set; } = true;
    public string? Cidade { get; set; }
    public string? Estado { get; set; }
}
