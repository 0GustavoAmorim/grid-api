using Grid.Application.Modulos.AuthGaragem.DTOs.Requests;
using Grid.Application.Modulos.AuthGaragem.DTOs.Responses;

namespace Grid.Application.Modulos.AuthGaragem.Interfaces;

/// <summary>Contrato de serviço para gerenciamento da garagem virtual do piloto e simulação de classes.</summary>
public interface IGaragemService
{
    /// <summary>Lista os carros ativos pertencentes ao piloto autenticado.</summary>
    Task<IReadOnlyList<CarroResponse>> ListarMeusCarrosAsync(CancellationToken cancellationToken);

    /// <summary>Obtém os detalhes de um carro ativo pertencente ao piloto autenticado.</summary>
    Task<CarroResponse> ObterPorIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Cadastra um novo carro na garagem do piloto calculando sua classe competitiva.</summary>
    Task<CarroResponse> CadastrarAsync(CadastrarCarroRequest request, CancellationToken cancellationToken);

    /// <summary>Atualiza as especificações de um carro do piloto recalculando sua classe competitiva.</summary>
    Task<CarroResponse> AtualizarAsync(Guid id, AtualizarCarroRequest request, CancellationToken cancellationToken);

    /// <summary>Define o carro informado como o veículo principal do piloto.</summary>
    Task DefinirPrincipalAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Remove logicamente um carro da garagem do piloto.</summary>
    Task RemoverAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Simula a classe competitiva (D a S) para potência e peso informados.</summary>
    SimulacaoClasseCarroResponse SimularClasse(SimularClasseCarroRequest request);
}
