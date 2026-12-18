using Grid.Domain.Comum;

namespace Grid.Domain.Modulos.AuthGaragem.Entidades;

/// <summary>Entidade anêmica representando as credenciais de acesso de um usuário.</summary>
public class Usuario : EntidadeBase
{
    public string Email { get; set; } = string.Empty;
    public string EmailNormalizado { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;
    public int TentativasFalhasLogin { get; set; }
    public DateTimeOffset? BloqueadoAte { get; set; }

    public Piloto? Piloto { get; set; }
}
