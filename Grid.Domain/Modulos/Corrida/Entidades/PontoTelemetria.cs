using Grid.Domain.Comum;
using NetTopologySuite.Geometries;

namespace Grid.Domain.Modulos.Corrida.Entidades;

/// <summary>Entidade anêmica representando um ponto de telemetria GPS capturado durante uma tentativa de rota.</summary>
public class PontoTelemetria : EntidadeBase
{
    public Guid TentativaRotaId { get; set; }
    public int Sequencia { get; set; }
    public Point Posicao { get; set; } = null!;
    public double VelocidadeKmh { get; set; }
    public double DirecaoGraus { get; set; }
    public double? AltitudeMetros { get; set; }
    public double? PrecisaoHorizontalMetros { get; set; }
    public DateTimeOffset RegistradoEm { get; set; }
}
