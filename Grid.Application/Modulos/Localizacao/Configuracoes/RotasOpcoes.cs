namespace Grid.Application.Modulos.Localizacao.Configuracoes;

/// <summary>Opções de configuração para busca de rotas cronometradas por proximidade.</summary>
public sealed class RotasOpcoes
{
    public const string Secao = "Rotas";

    public double RaioMinimoBuscaKm { get; set; } = 1;
    public double RaioMaximoBuscaKm { get; set; } = 100;
    public double DistanciaMinimaKm { get; set; } = 0.5;
    public double DistanciaMaximaKm { get; set; } = 30;
    public double DistanciaMaximaSnapViaMetros { get; set; } = 30;
    public double ToleranciaDuplicacaoMetros { get; set; } = 50;
    public int MaximoPontosIntermediarios { get; set; } = 10;
}
