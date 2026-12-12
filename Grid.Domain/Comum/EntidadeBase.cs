namespace Grid.Domain.Comum;

/// <summary>Classe base anêmica para entidades persistidas com chave GUID e auditoria em UTC.</summary>
public abstract class EntidadeBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset AtualizadoEm { get; set; } = DateTimeOffset.UtcNow;
}
