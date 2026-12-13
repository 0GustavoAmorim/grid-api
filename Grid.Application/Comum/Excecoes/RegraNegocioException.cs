namespace Grid.Application.Comum.Excecoes;

/// <summary>Exceção lançada por serviços quando uma regra de negócio é violada.</summary>
public sealed class RegraNegocioException(string codigo, string mensagem) : Exception(mensagem)
{
    public string Codigo { get; } = codigo;
}
