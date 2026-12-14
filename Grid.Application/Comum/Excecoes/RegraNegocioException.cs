namespace Grid.Application.Comum.Excecoes;

/// <summary>Exceção lançada por serviços quando uma regra de negócio é violada.</summary>
public sealed class RegraNegocioException : Exception
{
    public RegraNegocioException(string codigo, string mensagem)
        : base(mensagem)
    {
        Codigo = codigo;
    }

    public string Codigo { get; }
}
