namespace Grid.Application.Modulos.Localizacao.Configuracoes;

/// <summary>Opções de configuração para busca de rotas cronometradas por proximidade.</summary>
public sealed class RotasOpcoes
{
    public const string Secao = "Rotas";

    public double RaioMinimoBuscaKm { get; set; } = 1;
    public double RaioMaximoBuscaKm { get; set; } = 100;
}
