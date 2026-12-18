using Grid.Domain.Comum;

namespace Grid.Domain.Modulos.AuthGaragem.Entidades;

/// <summary>Entidade anêmica representando o perfil competitivo de um piloto na plataforma GRID.</summary>
public class Piloto : EntidadeBase
{
    public Guid UsuarioId { get; set; }
    public string Apelido { get; set; } = string.Empty;
    public string ApelidoNormalizado { get; set; } = string.Empty;
    public string? NomeCompleto { get; set; }
    public string? UrlAvatar { get; set; }
    public string? Regiao { get; set; }
    public int PontuacaoElo { get; set; } = 1200;

    public bool AceitouTermoSeguranca { get; set; }
    public string? VersaoTermoSeguranca { get; set; }
    public DateTimeOffset? TermoSegurancaAceitoEm { get; set; }

    public Usuario? Usuario { get; set; }
}
