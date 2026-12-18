using Grid.Domain.Comum;
using Grid.Domain.Modulos.AuthGaragem.Enums;
using Grid.Domain.Modulos.Corrida.Enums;

namespace Grid.Domain.Modulos.Corrida.Entidades;

/// <summary>Entidade anêmica representando uma tentativa cronometrada de um piloto em uma rota.</summary>
public class TentativaRota : EntidadeBase
{
    public Guid RotaId { get; set; }
    public Guid PilotoId { get; set; }
    public Guid? CarroId { get; set; }
    public ClasseCarro? ClasseCarro { get; set; }
    public StatusTentativa Status { get; set; } = StatusTentativa.Pendente;
    public string? MotivoRejeicao { get; set; }
    public DateTimeOffset IniciadaEm { get; set; }
    public DateTimeOffset FinalizadaEm { get; set; }
    public TimeSpan TempoTotal { get; set; }
    public double VelocidadeMediaKmh { get; set; }
    public double VelocidadeMaximaKmh { get; set; }
    public double? ZeroACemSegundos { get; set; }
    public double DistanciaPercorridaMetros { get; set; }
    public List<PontoTelemetria> Pontos { get; set; } = new List<PontoTelemetria>();
}
