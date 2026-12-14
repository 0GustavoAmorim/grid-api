namespace Grid.Application.Comum.Excecoes;

/// <summary>Exceção lançada quando um recurso solicitado não é encontrado.</summary>
public sealed class RecursoNaoEncontradoException : Exception
{
    public RecursoNaoEncontradoException(string mensagem)
        : base(mensagem)
    {
    }
}
