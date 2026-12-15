using Grid.Application.Modulos.Corrida.Interfaces;
using Grid.Application.Modulos.Corrida.Modelos;

namespace Grid.Application.Modulos.Corrida.Servicos.AntiTrapaca;

/// <summary>Serviço orquestrador que executa todas as regras anti-trapaça e consolida os motivos de rejeição.</summary>
public sealed class ValidadorAntiTrapacaService : IValidadorAntiTrapacaService
{
    private readonly IReadOnlyList<IRegraAntiTrapaca> _regras;

    public ValidadorAntiTrapacaService(IEnumerable<IRegraAntiTrapaca> regras)
    {
        ArgumentNullException.ThrowIfNull(regras);
        _regras = regras.ToArray();
    }

    public async Task<ResultadoAntiTrapaca> ValidarAsync(
        ContextoAntiTrapaca contexto,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var motivos = new List<string>();

        foreach (var regra in _regras)
        {
            var resultado = await regra.ValidarAsync(contexto, cancellationToken);
            if (!resultado.Aprovada)
            {
                motivos.Add(string.IsNullOrWhiteSpace(resultado.Motivo)
                    ? $"Regra '{regra.Nome}' reprovada."
                    : resultado.Motivo);
            }
        }

        return new ResultadoAntiTrapaca(
            Aprovada: motivos.Count == 0,
            Motivos: motivos.AsReadOnly());
    }
}
