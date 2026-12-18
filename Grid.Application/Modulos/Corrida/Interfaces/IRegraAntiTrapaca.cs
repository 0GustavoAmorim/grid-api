using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Interfaces;

/// <summary>Contrato para regras individuais de detecção de trapaça em tentativas de rota.</summary>
public interface IRegraAntiTrapaca
{
    /// <summary>Nome identificador da regra anti-trapaça.</summary>
    string Nome { get; }

    /// <summary>Avalia a tentativa e retorna se foi aprovada ou o motivo da reprovação.</summary>
    Task<ResultadoRegraAntiTrapaca> ValidarAsync(ContextoAntiTrapaca contexto, CancellationToken cancellationToken);
}
