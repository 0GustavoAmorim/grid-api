using Grid.Domain.Comum;

namespace Grid.Domain.Modulos.AuthGaragem.Entidades;

/// <summary>Entidade anêmica representando um token de atualização (refresh token) persistido com hash SHA-256 e família de rotação.</summary>
public class TokenAtualizacao : EntidadeBase
{
    public Guid UsuarioId { get; set; }
    public Guid FamiliaId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiraEm { get; set; }
    public DateTimeOffset? RevogadoEm { get; set; }
    public string? SubstituidoPorTokenHash { get; set; }
    public string? DispositivoInfo { get; set; }
}
