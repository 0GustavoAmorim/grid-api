using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato para o serviço orquestrador das regras anti-trapaça.</summary>
public interface IValidadorAntiTrapacaService
{
    /// <summary>Executa todas as regras anti-trapaça cadastradas e consolida o resultado.</summary>
    Task<ResultadoAntiTrapaca> ValidarAsync(ContextoAntiTrapaca contexto, CancellationToken cancellationToken);
}
