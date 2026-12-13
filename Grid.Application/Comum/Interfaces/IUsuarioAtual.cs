namespace Grid.Application.Comum.Interfaces;

/// <summary>Abstração para obter a identidade do piloto na requisição atual.</summary>
public interface IUsuarioAtual
{
    Guid PilotoId { get; }
    bool EstaAutenticado { get; }
}
