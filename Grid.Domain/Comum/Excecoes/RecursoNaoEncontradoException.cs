namespace Grid.Domain.Comum.Excecoes;

/// <summary>Exceção lançada quando um recurso solicitado não é encontrado.</summary>
public sealed class RecursoNaoEncontradoException(string mensagem) : Exception(mensagem);
