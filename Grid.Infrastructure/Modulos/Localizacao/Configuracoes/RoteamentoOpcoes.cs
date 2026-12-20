namespace Grid.Infrastructure.Modulos.Localizacao.Configuracoes;

/// <summary>Configurações de integração com o serviço externo de roteamento viário (OSRM).</summary>
public sealed class RoteamentoOpcoes
{
    public const string Secao = "Roteamento";

    public string UrlBase { get; set; } = "https://router.project-osrm.org";
    public int TimeoutSegundos { get; set; } = 10;
}
